# Shared pieces for building the story's sets in Blender, in the game's own coordinates.
import bpy, bmesh, math, os, random, json
import numpy as np
from mathutils import Vector, Matrix, Euler
PH='/home/claude/ph/'
# STORY_DRAFT=1 lays a set out without its scans: flat colors and grey boxes where a
# Poly Haven file is missing, for checking places and camera shots. Never bake a draft.
DRAFT=os.environ.get('STORY_DRAFT')=='1'
def P(x,y,z): return Vector((-x,-z,y))                      # game -> Blender
def clean():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.render.threads_mode='AUTO'
    s.view_settings.view_transform='AgX'; s.world=bpy.data.worlds.new('World'); s.world.use_nodes=True; return s
_img={}
def image(path,data=False):
    k=(path,data)
    if k not in _img:
        i=bpy.data.images.load(path); i.colorspace_settings.name='Non-Color' if data else 'sRGB'; _img[k]=i
    return _img[k]
def node(nt,kind,loc=(0,0),**k):
    n=nt.nodes.new(kind)
    for a,b in k.items(): setattr(n,a,b)
    return n
def mat(name,color=(.8,.8,.8),rough=.5,metal=0,emit=None,power=0,tex=None,scale=1.0,tint=None,bump=.6,normal=True,box=True,sat=1,val=1,rot=0,transmission=0,coat=0,texpath=None,sheen=0):
    """A plain color, or a scanned surface laid out in metres."""
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']
    def lin(c): return tuple(((v/12.92) if v<=.04045 else ((v+.055)/1.055)**2.4) for v in c)
    if isinstance(color,str): color=tuple(int(color.lstrip('#')[i:i+2],16)/255 for i in (0,2,4))
    b.inputs['Base Color'].default_value=(*lin(color),1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    b.inputs['Transmission Weight'].default_value=transmission; b.inputs['Coat Weight'].default_value=coat; b.inputs['Sheen Weight'].default_value=sheen
    if emit is not None:
        if isinstance(emit,str): emit=tuple(int(emit.lstrip('#')[i:i+2],16)/255 for i in (0,2,4))
        b.inputs['Emission Color'].default_value=(*lin(emit),1); b.inputs['Emission Strength'].default_value=power
    if (tex or texpath) and DRAFT and not os.path.exists((texpath or PH+'textures/'+tex+'/')+'color.jpg'):
        if tint: b.inputs['Base Color'].default_value=(*lin(tint if not isinstance(tint,str) else tuple(int(tint.lstrip('#')[i:i+2],16)/255 for i in (0,2,4))),1)
        tex=texpath=None
    if tex or texpath:
        base=texpath or PH+'textures/'+tex+'/'
        co=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(1/scale,)*3; mp.inputs['Rotation'].default_value=(0,0,math.radians(rot)) if box else (0,0,0)
        geo=nt.nodes.new('ShaderNodeNewGeometry')
        nt.links.new(geo.outputs['Position'] if box else co.outputs['UV'],mp.inputs['Vector'])
        def T(f,data):
            t=nt.nodes.new('ShaderNodeTexImage'); t.image=image(base+f,data)
            if box: t.projection='BOX'; t.projection_blend=.15
            nt.links.new(mp.outputs['Vector'],t.inputs['Vector']); return t
        c=T('color.jpg',False).outputs['Color']
        if sat!=1 or val!=1:
            h=nt.nodes.new('ShaderNodeHueSaturation'); h.inputs['Saturation'].default_value=sat; h.inputs['Value'].default_value=val; nt.links.new(c,h.inputs['Color']); c=h.outputs['Color']
        if tint:
            if isinstance(tint,str): tint=tuple(int(tint.lstrip('#')[i:i+2],16)/255 for i in (0,2,4))
            x=nt.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs['Factor'].default_value=1; nt.links.new(c,x.inputs['A']); x.inputs['B'].default_value=(*lin(tint),1); c=x.outputs['Result']
        nt.links.new(c,b.inputs['Base Color'])
        if os.path.exists(base+'rough.jpg'):
            r=T('rough.jpg',True); mr=nt.nodes.new('ShaderNodeMath'); mr.operation='MULTIPLY'; mr.inputs[1].default_value=rough*2; mr.use_clamp=True; nt.links.new(r.outputs['Color'],mr.inputs[0]); nt.links.new(mr.outputs[0],b.inputs['Roughness'])
        if normal and os.path.exists(base+'height.jpg'):
            hgt=T('height.jpg',True); bp=nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.02*scale; nt.links.new(hgt.outputs['Color'],bp.inputs['Height']); nt.links.new(bp.outputs['Normal'],b.inputs['Normal'])
    return m
def obj(name,me,m=None):
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    if m: me.materials.append(m)
    return o
def box(name,m,x,y,z,w,h,d,yaw=0,tilt=0,bevel=.006,seg=2,pitch=0):
    """Center and size in game metres."""
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bmesh.ops.scale(bm,vec=(w,d,h),verts=bm.verts)
    if bevel>0: bmesh.ops.bevel(bm,geom=bm.edges[:]+bm.verts[:],offset=min(bevel,min(w,h,d)*.45),segments=seg,profile=.5,affect='EDGES')
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth=bevel>0
    o=obj(name,me,m); o.location=P(x,y,z); o.rotation_euler=Euler((math.radians(-pitch),math.radians(tilt),math.radians(-yaw)))
    if bevel>0: me.set_sharp_from_angle(angle=math.radians(40))
    return o
def tube(name,m,pts,r,sides=16,cap=True):
    cu=bpy.data.curves.new(name,'CURVE'); cu.dimensions='3D'; cu.bevel_depth=r; cu.bevel_resolution=max(1,sides//4); cu.use_fill_caps=cap
    s=cu.splines.new('POLY'); s.points.add(len(pts)-1)
    for p,q in zip(s.points,pts): p.co=(*P(*q),1)
    o=bpy.data.objects.new(name,cu); bpy.context.scene.collection.objects.link(o); cu.materials.append(m); return tomesh(o)
def tomesh(o):
    dg=bpy.context.evaluated_depsgraph_get(); me=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); mats=[s.material for s in o.material_slots]; mw=o.matrix_world.copy(); n=o.name
    bpy.data.objects.remove(o); new=bpy.data.objects.new(n,me); bpy.context.scene.collection.objects.link(new); new.matrix_world=mw
    for p in me.polygons: p.use_smooth=True
    return new
def lathe(name,m,x,y,z,profile,sides=48,smooth=40):
    """profile: list of (radius, height)."""
    bm=bmesh.new(); rings=[]
    for r,h in profile: rings.append([bm.verts.new((r*math.cos(a),r*math.sin(a),h)) for a in [2*math.pi*i/sides for i in range(sides)]])
    for a,b in zip(rings,rings[1:]):
        for i in range(sides):
            j=(i+1)%sides
            try: bm.faces.new((a[i],a[j],b[j],b[i]))
            except ValueError: pass
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth=True
    me.set_sharp_from_angle(angle=math.radians(smooth)); o=obj(name,me,m); o.location=P(x,y,z); return o
def prop(name,x,y,z,yaw=0,scale=1.0,pick=None,drop=(),tilt=0,pitch=0,tint=None):
    """A scanned thing from Poly Haven, standing on its own base."""
    path=name if name.startswith('/') else f'{PH}models/{name}/{name}.gltf'
    if DRAFT and not os.path.exists(path):
        w,h,d=STAND_IN.get(name.split('/')[-1].split('.')[0],(.4,.4,.4)); return [box(name.split('/')[-1],mat('standin','#9a9a9a',.8),x,y+h*scale/2,z,w*scale,h*scale,d*scale,yaw=yaw,bevel=0)]
    before=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=path); new=[o for o in bpy.data.objects if o not in before]
    keep=[]
    for o in new:
        if o.type!='MESH': continue
        if pick is not None and not any(p==o.name.split('.')[0] or p in o.name for p in pick): continue
        keep.append(o)
    mats=[]
    for o in keep:
        mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
    for o in new:
        if o not in keep: bpy.data.objects.remove(o)
    bpy.context.view_layer.update()
    lo=Vector((1e9,)*3); hi=-lo
    for o in keep:
        for c in o.bound_box:
            w=o.matrix_world@Vector(c); lo=Vector(map(min,lo,w)); hi=Vector(map(max,hi,w))
    mid=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z)); T=Matrix.Translation(P(x,y,z))@Euler((math.radians(-pitch),math.radians(tilt),math.radians(-yaw))).to_matrix().to_4x4()@Matrix.Scale(scale,4)@Matrix.Translation(-mid)
    for o in keep:
        o.matrix_world=T@o.matrix_world
        for i,s in enumerate(o.material_slots):
            if s.material and any(d in s.material.name for d in drop):
                bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.material_index==i],context='FACES'); bm.to_mesh(o.data); bm.free()
    if tint:
        for o in keep:
            for s in o.material_slots:
                nt=s.material.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); l=b.inputs['Base Color'].links
                if l and not s.material.get('tinted'):
                    src=l[0].from_socket; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; nt.links.new(src,mx.inputs['A']); mx.inputs['B'].default_value=(*tint,1); nt.links.new(mx.outputs['Result'],b.inputs['Base Color']); s.material['tinted']=1
    return keep
# Rough sizes (width, height, depth in metres) for a draft's stand-ins.
STAND_IN=dict(cardboard_box_01=(.42,.34,.52),dining_chair_02=(.46,.92,.5),side_table_01=(.5,.5,.5),wicker_basket_01=(.4,.3,.3),football=(.22,.2,.22),
    rubber_duck_toy=(.1,.1,.1),wall_clock=(.3,.3,.05),hanging_picture_frame_02=(.5,.6,.03),potted_plant_01=(.5,1.0,.5),potted_plant_02=(.5,.7,.5),lod0=(2.1,.85,.95),
    wooden_display_shelves_01=(1.1,1.45,.38),throw_pillows_01=(.9,.4,.3),modern_coffee_table_01=(1.2,.4,.6),Chandelier_02=(.8,.9,.8),wooden_bowl_01=(.3,.1,.3),
    gamepad=(.16,.05,.1),baseball_01=(.08,.08,.08),american_football=(.28,.17,.17),small_wooden_table_01=(.9,.5,.6),painted_wooden_chair_01=(.4,.85,.42))
_house=None
def house(names,paints,mats):
    """Pieces of the family's house as the game draws it, given real materials."""
    global _house
    if _house is None:
        _house={}; cur=None; V=[(0,0,0)]; T=[(0,0)]
        for line in open('/home/claude/run/dump/house.obj'):
            k=line.split()
            if not k: continue
            if k[0]=='v': V.append((float(k[1]),float(k[2]),float(k[3])))
            elif k[0]=='vt': T.append((float(k[1]),float(k[2])))
            elif k[0]=='o': cur=_house.setdefault(k[1].split('#')[0],[]); 
            elif k[0]=='usemtl': mtl=k[1]
            elif k[0]=='f': cur.append((mtl,tuple(int(a.split('/')[0]) for a in k[1:])))
        _house['V']=V; _house['T']=T
    V,T=_house['V'],_house['T']; out=[]
    for name in names:
        by={}
        for mtl,f in _house[name]:
            key=mtl if mtl!='Home_painted_details' else PAINT[min(23,int(T[f[0]][0]*24))]
            by.setdefault(key,[]).append(f)
        for key,faces in by.items():
            use=sorted({i for f in faces for i in f}); at={v:i for i,v in enumerate(use)}
            me=bpy.data.meshes.new(name+'.'+key); me.from_pydata([P(*V[i]) for i in use],[],[(at[a],at[c],at[b]) for a,b,c in faces]); me.update()
            o=obj(name+'.'+key,me,mats.get(key) or paints.get(key) or paints['default']); weld(o); out.append(o)
    return out
PAINT='Plaster Linen Walnut Steel Gold Blue Terracotta Fern Leaf Turquoise Rose Ink Sand Sky Pool Bark Orange Plum Granite Mist Scarlet Onyx Ivory Cocoa'.split()
def weld(o,bevel=0):
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-4); bmesh.ops.dissolve_limit(bm,angle_limit=math.radians(1),verts=bm.verts,edges=bm.edges)
    if bevel: bmesh.ops.bevel(bm,geom=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0)>.6],offset=bevel,segments=2,profile=.5,affect='EDGES')
    bm.to_mesh(o.data); bm.free()
def cut(o,test):
    """Remove faces whose center passes the test, in game coordinates."""
    bm=bmesh.new(); bm.from_mesh(o.data); mw=o.matrix_world
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if test(*(lambda c:(-c.x,c.z,-c.y))(mw@f.calc_center_median()))],context='FACES'); bm.to_mesh(o.data); bm.free()
def area(x,y,z,tx,ty,tz,w,h,color,power,name='area',spread=180):
    l=bpy.data.lights.new(name,'AREA'); l.shape='RECTANGLE'; l.size=w; l.size_y=h; l.energy=power; l.color=color; l.spread=math.radians(spread)
    o=bpy.data.objects.new(name,l); bpy.context.scene.collection.objects.link(o); o.location=P(x,y,z); o.rotation_euler=(P(tx,ty,tz)-o.location).to_track_quat('-Z','Y').to_euler(); return o
def point(x,y,z,color,power,r=.03,name='point'):
    l=bpy.data.lights.new(name,'POINT'); l.energy=power; l.color=color; l.shadow_soft_size=r; o=bpy.data.objects.new(name,l); bpy.context.scene.collection.objects.link(o); o.location=P(x,y,z); return o
def sun(x,y,z,color,power,angle=1.5,name='moon'):
    l=bpy.data.lights.new(name,'SUN'); l.energy=power; l.color=color; l.angle=math.radians(angle); o=bpy.data.objects.new(name,l); bpy.context.scene.collection.objects.link(o); o.rotation_euler=P(x,y,z).to_track_quat('-Z','Y').to_euler(); return o
def sky(path,power,rot=0,tint=(1,1,1)):
    w=bpy.context.scene.world; nt=w.node_tree
    if DRAFT and not os.path.exists(path): nt.nodes['Background'].inputs['Strength'].default_value=power*.3; return
    nt.nodes.clear(); t=nt.nodes.new('ShaderNodeTexEnvironment'); t.image=bpy.data.images.load(path); c=nt.nodes.new('ShaderNodeTexCoord'); m=nt.nodes.new('ShaderNodeMapping'); m.inputs['Rotation'].default_value=(0,0,math.radians(rot)); b=nt.nodes.new('ShaderNodeBackground'); b.inputs['Strength'].default_value=power; o=nt.nodes.new('ShaderNodeOutputWorld')
    x=nt.nodes.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs['Factor'].default_value=1; x.inputs['B'].default_value=(*tint,1)
    nt.links.new(c.outputs['Generated'],m.inputs['Vector']); nt.links.new(m.outputs['Vector'],t.inputs['Vector']); nt.links.new(t.outputs['Color'],x.inputs['A']); nt.links.new(x.outputs['Result'],b.inputs['Color']); nt.links.new(b.outputs['Background'],o.inputs['Surface'])
def shoot(path,eye,look,fov=50,w=960,h=540,spp=32,exposure=0):
    s=bpy.context.scene; cam=bpy.data.cameras.new('cam'); o=bpy.data.objects.new('cam',cam); s.collection.objects.link(o); s.camera=o; o.location=P(*eye); o.rotation_euler=(P(*look)-o.location).to_track_quat('-Z','Y').to_euler(); cam.sensor_fit='VERTICAL'; cam.angle=math.radians(fov)
    s.render.resolution_x=w; s.render.resolution_y=h; s.cycles.samples=spp; s.cycles.use_denoising=True; s.cycles.max_bounces=6; s.view_settings.exposure=exposure; s.render.filepath=path; s.render.image_settings.file_format='PNG' if path.endswith('.png') else 'JPEG'; s.cycles.use_adaptive_sampling=True
    bpy.ops.render.render(write_still=True); bpy.data.objects.remove(o)
def palm(name,trunkm,leafm,x,z,y,h,seed,fronds=20,lean=.12,length=2.7):
    """A coconut palm: ringed trunk, drooping fronds, narrow folded leaflets."""
    r=np.random.default_rng(seed); th=r.uniform(0,6.28); ld=np.array([math.cos(th),0,math.sin(th)])*lean*h
    def T(t): return np.array([x,y,z])+np.array([0,h*t,0])+ld*t*t
    V=[];F=[];n=14; segs=26
    for i in range(segs+1):
        t=i/segs; c=T(t); rad=(.20-.085*t+.09*math.exp(-t*14))*(1+.05*(i%2))
        for k in range(n): a=2*math.pi*k/n; V.append(c+np.array([rad*math.cos(a),0,rad*math.sin(a)]))
    for i in range(segs):
        for k in range(n): a,b=i*n+k,i*n+(k+1)%n; F.append((a,b,b+n,a+n))
    me=bpy.data.meshes.new(name+'.trunk'); me.from_pydata([P(*v) for v in V],[],F); me.update(); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth=True
    obj(name+'.trunk',me,trunkm); V=[];F=[]; top=T(1)+np.array([0,.08,0])
    for i in range(fronds):
        a=i*2.39996+r.uniform(-.2,.2); up=1.15-1.75*(i/fronds)+r.uniform(-.12,.12); L=length*r.uniform(.85,1.12); d=np.array([math.cos(a),0,math.sin(a)]); s=np.array([-math.sin(a),0,math.cos(a)]); pts=[];m=22
        for j in range(m+1):
            t=j/m; e=up-t*t*(1.25+.35*max(up,0)); pts.append(top.copy() if j==0 else pts[-1]+(d*math.cos(e)+np.array([0,math.sin(e),0]))*L/m)
        pts=np.array(pts)
        for j in range(m):                                  # the rib
            w=.022*(1-j/m)+.004; o=len(V); V+=[pts[j]-s*w,pts[j]+s*w,pts[j+1]+s*w*.9,pts[j+1]-s*w*.9]; F.append((o,o+1,o+2,o+3))
        for j in range(2,m*2+1):
            t=j/(m*2); q=t*m; k=min(int(q),m-1); base=pts[k]+(pts[k+1]-pts[k])*(q-k); f=(pts[k+1]-pts[k]); f/=np.linalg.norm(f); u=np.cross(s,f); u=u if u[1]>0 else -u
            ll=(.62*math.sin(min(1,.18+t*1.05)*math.pi)**.7+.06)*L/2.7; w=.026
            for sg in (-1,1):
                dirn=s*sg*.80+f*.60+u*.10; dirn/=np.linalg.norm(dirn); droop=np.array([0,-1,0]); mid=base+dirn*ll*.5+droop*ll*.07; tip=base+dirn*ll*.92+droop*ll*(.36+r.uniform(0,.12)); e=f*w
                o=len(V); V+=[base,mid+e+u*.0,mid-e,tip,mid+u*.012]; F+=[(o,o+1,o+4),(o,o+4,o+2),(o+1,o+3,o+4),(o+4,o+3,o+2)]
    me=bpy.data.meshes.new(name+'.fronds'); me.from_pydata([P(*v) for v in V],[],F); me.update(); 
    for p in me.polygons: p.use_smooth=False
    return obj(name+'.fronds',me,leafm)
