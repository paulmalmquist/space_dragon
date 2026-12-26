# Turns a Blender set into something the game can draw at once: every surface with
# its light already on it. Runs itself in Blender and in plain Python by turns.
#   python3 bake.py <set.blend> <name> [samples] [light size] [color size]
import sys, os, subprocess, json, math, time
W='/home/claude/story/work/'; B='blender'
inside='--' in sys.argv
if inside:
    import bpy, bmesh, numpy as np
    from mathutils import Vector
    a=sys.argv[sys.argv.index('--')+1:]; stage,name=a[0],a[1]; D=W+name+'/'
    plan=json.load(open(D+'plan.json'))
    def group_of(o):
        for g in plan['groups']:
            for pat,w in g['take']:
                if o.name.lower().startswith(pat.lower()): return g['name'],w
        g=plan['groups'][-1]; return g['name'],1.0
    if stage=='split':
        bpy.ops.wm.open_mainfile(filepath=plan['blend'])
        dg=bpy.context.evaluated_depsgraph_get(); sets={g['name']:[] for g in plan['groups']}
        for o in list(bpy.data.objects):
            if o.type!='MESH' or o.hide_render: continue
            if any(o.name.lower().startswith(s.lower()) for s in plan.get('skip',[])): continue
            r=next((r for p,r in plan.get('thin',{}).items() if o.name.lower().startswith(p.lower())),None)
            if r: m=o.modifiers.new('thin','DECIMATE'); m.ratio=r; dg=bpy.context.evaluated_depsgraph_get()
            me=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); me.transform(o.matrix_world)
            if o.matrix_world.determinant()<0: me.flip_normals()
            if not me.uv_layers: me.uv_layers.new(name='UVMap')
            while len(me.uv_layers)>1: me.uv_layers.remove(me.uv_layers[-1])
            me.uv_layers[0].name='UVMap'
            bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.dissolve_degenerate(bm,dist=1e-6,edges=bm.edges); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
            if not me.polygons: continue
            g,w=group_of(o); print('PIECE',g,w,o.name,len(me.polygons)); n=bpy.data.objects.new(o.name,me); n['w']=w; bpy.context.scene.collection.objects.link(n); sets[g].append(n); bpy.data.objects.remove(o)
        for g,os_ in sets.items():
            if not os_: continue
            v=[];f=[];sz=[];w=[];base=0
            for o in os_:
                me=o.data; c=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',c); t=np.empty(len(me.polygons)*3,int); me.polygons.foreach_get('vertices',t)
                v.append(c.reshape(-1,3)); f.append(t.reshape(-1,3)); sz.append((len(me.vertices),len(me.polygons))); w.append(o['w'])
            np.savez(D+g+'.parts.npz',v=np.concatenate(v),f=np.concatenate(f),sz=np.array(sz),w=np.array(w))
            bpy.ops.object.select_all(action='DESELECT'); 
            for o in os_: o.select_set(True)
            bpy.context.view_layer.objects.active=os_[0]; bpy.ops.object.join(); os_[0].name='SET.'+g; print('GROUP',g,'tris',len(os_[0].data.polygons),'materials',len(os_[0].material_slots))
        bpy.ops.wm.save_as_mainfile(filepath=D+'split.blend')
    if stage=='cull':
        bpy.ops.wm.open_mainfile(filepath=D+'split.blend')
        for g in plan['groups']:
            o=bpy.data.objects.get('SET.'+g['name'])
            if o is None: continue
            keep=np.load(D+g['name']+'.keep.npy'); bm=bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[f for f,k in zip(bm.faces,keep) if not k],context='FACES_ONLY'); bm.to_mesh(o.data); bm.free(); print('GROUP',g['name'],'kept',int(keep.sum()),'of',len(keep),len(o.data.polygons))
        bpy.ops.wm.save_as_mainfile(filepath=D+'split.blend')
    if stage=='bake':
        bpy.ops.wm.open_mainfile(filepath=D+'split.blend'); s=bpy.context.scene; [bpy.data.objects.remove(l) for l in list(bpy.data.objects) if l.type=='LIGHT' and any(l.name.startswith(k) for k in plan.get('dark',[]))]; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.render.bake.margin=6; s.render.bake.margin_type='EXTEND'; s.cycles.use_denoising=False; s.cycles.max_bounces=plan.get('bounces',5); s.cycles.diffuse_bounces=plan.get('bounces',5); s.cycles.caustics_reflective=False; s.cycles.caustics_refractive=False; s.cycles.sample_clamp_indirect=4
        what=a[2]; only=a[3].split(',') if len(a)>3 else None
        # metal has no color of its own to bake, so let it be paint
        for m in bpy.data.materials:
            if m.use_nodes:
                for n in m.node_tree.nodes:
                    if n.type=='BSDF_PRINCIPLED': 
                        for l in list(n.inputs['Metallic'].links): m.node_tree.links.remove(l)
                        n.inputs['Metallic'].default_value=0; n.inputs['Transmission Weight'].default_value=0
        for g in plan['groups']:
            o=bpy.data.objects.get('SET.'+g['name'])
            if o is None or only and g['name'] not in only: continue
            me=o.data; uvs=np.load(D+g['name']+'.uv.npz')['uv']; L=me.uv_layers.get('bake') or me.uv_layers.new(name='bake'); L.data.foreach_set('uv',uvs.reshape(-1).astype(np.float32)); 
            for l in me.uv_layers: l.active_render=(l.name=='UVMap')
            me.uv_layers.active=me.uv_layers['bake']
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
            lz=g.get('light',plan['light']); spp_=g.get('samples',plan['samples']); jobs=[('color',plan['color'],4),('emit',lz,2),('light',lz,spp_)] if what=='day' else [('light',1024,3)] if what=='probe' else [('light',lz,spp_)]
            for kind,size,spp in jobs:
                img=bpy.data.images.new(g['name']+kind,size,size,float_buffer=True); img.colorspace_settings.name='Non-Color'
                for sl in o.material_slots:
                    nt=sl.material.node_tree; t=nt.nodes.get('BAKE') or nt.nodes.new('ShaderNodeTexImage'); t.name='BAKE'; t.image=img; nt.nodes.active=t
                    for n in nt.nodes: n.select=(n==t)
                s.cycles.samples=spp; t0=time.time()
                if kind=='color': bpy.ops.object.bake(type='DIFFUSE',pass_filter={'COLOR'},use_clear=True,uv_layer='bake')
                elif kind=='emit': bpy.ops.object.bake(type='EMIT',use_clear=True,uv_layer='bake')
                else: bpy.ops.object.bake(type='DIFFUSE',pass_filter={'DIRECT','INDIRECT'},use_clear=True,uv_layer='bake')
                px=np.empty(size*size*4,np.float32); img.pixels.foreach_get(px); np.save(D+f"{g['name']}.{kind}{'' if what=='day' or kind!='light' else '.'+what}.npy",px.reshape(size,size,4)[...,:3].astype(np.float16)); bpy.data.images.remove(img); print('BAKED',g['name'],kind,size,spp,round(time.time()-t0),'s'); sys.stdout.flush()
            # what each triangle is made of, for shine
        if what=='day':
            for g in plan['groups']:
                o=bpy.data.objects.get('SET.'+g['name'])
                if o is None: continue
                me=o.data; n=len(me.polygons); mi=np.empty(n,int); me.polygons.foreach_get('material_index',mi); rough=[]
                for sl in o.material_slots:
                    b=next((n for n in sl.material.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None); r=.8 if b is None else b.inputs['Roughness'].default_value; rough.append(r if b is not None and not b.inputs['Roughness'].links else max(r,.45) if b is None else r)
                v=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',v); f=np.empty(n*3,int); me.polygons.foreach_get('vertices',f); nr=np.empty(len(me.loops)*3); me.corner_normals.foreach_get('vector',nr)
                np.savez(D+g['name']+'.geo.npz',v=v.reshape(-1,3),f=f.reshape(-1,3),n=nr.reshape(-1,3),m=mi,rough=np.array(rough),names=np.array([sl.material.name for sl in o.material_slots]))
    if stage=='clean':
        # Intel's denoiser, the one inside Blender, over each sheet of light
        bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.use_nodes=True; nt=s.node_tree
        for f in a[2:]:
            px=np.load(f).astype(np.float32); h,w=px.shape[:2]; img=bpy.data.images.new('n',w,h,float_buffer=True); img.colorspace_settings.name='Non-Color'; img.pixels.foreach_set(np.concatenate([px,np.ones((h,w,1),np.float32)],-1).reshape(-1)); img.update()
            nt.nodes.clear(); i=nt.nodes.new('CompositorNodeImage'); i.image=img; d=nt.nodes.new('CompositorNodeDenoise'); d.use_hdr=True; d.prefilter='NONE'; v=nt.nodes.new('CompositorNodeViewer'); c=nt.nodes.new('CompositorNodeComposite'); nt.links.new(i.outputs[0],d.inputs[0]); nt.links.new(d.outputs[0],v.inputs[0]); nt.links.new(d.outputs[0],c.inputs[0])
            s.render.resolution_x=w; s.render.resolution_y=h; s.render.resolution_percentage=100; s.render.image_settings.file_format='OPEN_EXR'; s.render.image_settings.color_depth='32'; s.render.filepath=f+'.exr'; s.view_settings.view_transform='Raw'; bpy.ops.render.render(write_still=True)
            r=bpy.data.images.load(f+'.exr'); r.colorspace_settings.name='Non-Color'; q=np.empty(w*h*4,np.float32); r.pixels.foreach_get(q); np.save(f[:-4]+'.clean.npy',q.reshape(h,w,4)[...,:3].astype(np.float16)); os.remove(f+'.exr'); print('CLEAN',f)
    sys.exit()
import numpy as np
def run(*k):
    r=subprocess.Popen([B,'-b','--factory-startup','-P',os.path.abspath(__file__),'--',*k],stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True)
    for l in r.stdout:
        l=l.rstrip()
        if l.startswith(('GROUP','BAKED','CLEAN')) or 'Error' in l or 'Traceback' in l or 'line ' in l and 'File' in l: print(l,flush=True)
    r.wait()
def unwrap(D,plan):
    import xatlas
    for g in plan['groups']:
        p=D+g['name']+'.parts.npz'
        if not os.path.exists(p): continue
        z=np.load(p); t0=time.time(); at=xatlas.Atlas(); vo=fo=0; per=[]
        full=[i for i,(nv,nf) in enumerate(z['sz']) if nf>0]
        for (nv,nf),w in zip(z['sz'],z['w']):
            if nf==0: vo+=nv; continue
            at.add_mesh((z['v'][vo:vo+nv]*w).astype(np.float32),z['f'][fo:fo+nf].astype(np.uint32)); vo+=nv; fo+=nf
        co=xatlas.ChartOptions(); co.max_iterations=2; co.normal_deviation_weight=2.5; po=xatlas.PackOptions(); po.resolution=plan['light']; po.padding=2; po.bilinear=True; po.bruteForce=False
        lo,hi=None,None; at.generate(co,po)
        # one sheet per group: ease the scale until everything fits
        tpu=at.texels_per_unit if hasattr(at,'texels_per_unit') else 0
        tries=0
        while at.atlas_count>1 and tries<8:
            tries+=1; tpu=(tpu or 60)*.93; po.texels_per_unit=tpu; at=xatlas.Atlas(); vo=fo=0
            for (nv,nf),w in zip(z['sz'],z['w']):
                if nf>0: at.add_mesh((z['v'][vo:vo+nv]*w).astype(np.float32),z['f'][fo:fo+nf].astype(np.uint32))
                vo+=nv; fo+=nf
            at.generate(co,po)
        uv=[]
        for i in range(len(full)): _,ix,u=at[i]; uv.append(u[ix].reshape(-1,2))
        uv=np.concatenate(uv); np.savez(D+g['name']+'.uv.npz',uv=uv); print('UNWRAP',g['name'],'sheets',at.atlas_count,'texels/m',round(float(tpu),1),'use',round(float(np.mean([at.utilization])) if np.isscalar(at.utilization) else float(at.utilization[0]),2),'size',at.width,at.height,round(time.time()-t0),'s',flush=True)
if __name__=='__main__':
    plan=json.load(open(sys.argv[1])); name=plan['name']; D=W+name+'/'; os.makedirs(D,exist_ok=True); json.dump(plan,open(D+'plan.json','w'))
    todo=sys.argv[2].split(',') if len(sys.argv)>2 else ['split','unwrap','cull','bake','clean']
    if 'split' in todo: run('split',name)
    if 'unwrap' in todo: unwrap(D,plan)
    if 'cull' in todo:
        run('bake',name,'probe')
        for g in plan['groups']:
            p=D+g['name']+'.light.probe.npy'
            if not os.path.exists(p): continue
            L=np.load(p).astype(np.float32).max(-1); n=L.shape[0]; uv=np.load(D+g['name']+'.uv.npz')['uv'].reshape(-1,3,2); hit=np.zeros(len(uv),bool)
            for w in ((1/3,1/3,1/3),(.8,.1,.1),(.1,.8,.1),(.1,.1,.8),(.5,.5,0),(0,.5,.5),(.5,0,.5)):
                q=(uv*np.array(w)[None,:,None]).sum(1); x=np.clip((q[:,0]*n).astype(int),0,n-1); y=np.clip((q[:,1]*n).astype(int),0,n-1); hit|=L[y,x]>plan.get('black',1e-4)
            np.save(D+g['name']+'.keep.npy',hit); z=np.load(D+g['name']+'.parts.npz'); at=np.repeat(np.arange(len(z['sz'])),z['sz'][:,1]); f=z['f'][hit]; cnt=np.bincount(at[hit],minlength=len(z['sz'])); np.savez(D+g['name']+'.parts.npz',v=z['v'],f=f,sz=np.stack([z['sz'][:,0],cnt],1),w=z['w'])
        run('cull',name); unwrap(D,plan)
    if 'bake' in todo: run('bake',name,'day')
    if 'clean' in todo: run('clean',name,*[D+g['name']+'.light.npy' for g in plan['groups'] if os.path.exists(D+g['name']+'.light.npy')])
