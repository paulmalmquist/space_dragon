"""One object through the asset workflow: the living-room sofa. A rough trial, not a tool.

    python sofa.py before <repo> <materials> <out>
    python sofa.py after  <repo> <materials> <out>

"before" rebuilds the sofa exactly as Runtime/ContactHome.cs draws it. "after" builds the same sofa, in the same
footprint and colours, the way furniture is made: a detailed version with seams, puckers and a dip where people sit,
then a light version that carries that detail in two baked maps, plus one small shared close-up of scanned wool.
Both are rendered in the same corner, under the same light, by Blender (not Unity).

<repo> needs the integration branch's Imported/Surfaces. <materials> needs poly_wool_herringbone from fetch.py.
Runs with `pip install bpy` or Blender's own Python.
"""
import bpy,sys,math,json,time,os
import numpy as np
from mathutils import Vector
mode,REPO,MATERIALS,OUT=sys.argv[-4:]; T0=time.time(); OUT=os.path.join(os.path.abspath(OUT),''); os.makedirs(OUT,exist_ok=True); SURF=os.path.join(os.path.abspath(REPO),'unity/SpaceDragon/Assets/SpaceDragon/Imported/Surfaces/')
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; S.render.engine='CYCLES'; S.cycles.device='CPU'
hexc=lambda h:tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 if int(h[i:i+2],16)>10 else int(h[i:i+2],16)/255/12.92 for i in (0,2,4))
COL=dict(Granite='827f7c',Mist='b7b0a5',Plum='552642',Orange='e5773c',Cocoa='593728')
# Parts exactly as ContactHome.cs places them: colour, centre (x, up, z), half size, tilt.
PARTS=[('deck','Granite',(-4.6,.412,-1.82),(1.40,.19,.55),0)]+[(f'seat{i}','Mist',(-5.412+.812*i,.647,-1.696),(.406,.101,.458),0) for i in range(3)]+[(f'back{i}','Mist',(-5.412+.812*i,.931,-2.185),(.41,.326,.165),0) for i in range(3)]+[(f'arm{s}','Granite',(-4.6+s*1.298,.741,-1.81),(.123,.253,.535),0) for s in(-1,1)]+[('plum','Plum',(-3.928,.895,-1.89),(.226,.182,.137),-12),('orange','Orange',(-4.198,.841,-1.675),(.189,.116,.172),8)]
B=lambda p:(p[0],-p[2],p[1])                       # game (x, up, z) to Blender (x, y, z up), front of the sofa toward -Y
def obj(name,v,f,smooth=True):
    m=bpy.data.meshes.new(name); m.from_pydata([tuple(p) for p in v],[],f); m.validate(); m.update(); o=bpy.data.objects.new(name,m); S.collection.objects.link(o)
    if smooth: m.polygons.foreach_set('use_smooth',[True]*len(m.polygons))
    return o
def flat(name,c,rough=.74):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=rough; return m
def box(name,c,h,mat):
    x,y,z=B(c); a,b_,c_=h[0],h[2],h[1]; v=[(x+sx*a,y+sy*b_,z+sz*c_) for sx in(-1,1) for sy in(-1,1) for sz in(-1,1)]
    o=obj(name,v,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],False); o.data.materials.append(mat); return o
def swatch_cushion(name,col,c,r,tilt):              # the game's own rounded shape: 20 around, 10 up
    cu=lambda t:math.copysign(abs(t)**.44,t); v=[]; f=[]; ca,sa=math.cos(math.radians(tilt)),math.sin(math.radians(tilt))
    for j in range(11):
        lat=(j-5)*math.pi/10; w=cu(math.cos(lat)) if 0<j<10 else 0
        for i in range(20):
            a=i*math.pi/10; p=(r[0]*w*cu(math.sin(a)),r[1]*(cu(math.sin(lat)) if 0<j<10 else (-1 if j==0 else 1)),r[2]*w*cu(math.cos(a)))
            p=(p[0]*ca-p[1]*sa,p[0]*sa+p[1]*ca,p[2]); v.append(B((c[0]+p[0],c[1]+p[1],c[2]+p[2])))
    for j in range(10):
        for i in range(20): f.append((j*20+i,j*20+(i+1)%20,(j+1)*20+(i+1)%20,(j+1)*20+i))
    o=obj(name,v,f); o.data.materials.append(flat(name,hexc(COL[col]))); return o
rng=np.random.default_rng(7)
def noise(p,scale,seed):                           # smooth value noise from a few random waves
    r=np.random.default_rng(seed); n=np.zeros(len(p))
    for _ in range(48): k=r.normal(size=3)*scale; n+=np.sin(p@k+r.uniform(0,6.28))
    return n/48**.5
def grid(n):                                       # six faces of a cube, n x n each, no shared seams needed for shading because normals come from positions
    t=np.linspace(-1,1,n+1); V=[];F=[];o=0
    for ax in range(3):
        for sg in(-1,1):
            u,w=np.meshgrid(t,t,indexing='ij'); p=np.zeros((n+1,n+1,3)); p[...,ax]=sg; p[...,(ax+1)%3]=u; p[...,(ax+2)%3]=w; V.append(p.reshape(-1,3))
            i=np.arange((n+1)**2).reshape(n+1,n+1)+o; q=np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,4); F.append(q if sg>0 else q[:,::-1]); o+=(n+1)**2
    return np.concatenate(V),np.concatenate(F)
def cushion(n,h,puff,seed,wr,fine,lean=0,round_=.045,sit=0):   # h: half size (x, depth, up). A stuffed, seamed cushion.
    c,F=grid(n); c=np.sign(c)*np.abs(c)**.92; h=np.array(h); r=min(round_,h.min()*.9); q=c*h; inner=np.clip(q,-(h-r),h-r); d=q-inner; L=np.linalg.norm(d,axis=1,keepdims=True); p=inner+np.where(L>1e-9,d/np.maximum(L,1e-9)*r,0)
    for ax in range(3):                            # stuffing pushes every face out in the middle
        a,b=(ax+1)%3,(ax+2)%3; bulge=(1-np.abs(p[:,a]/h[a]).clip(0,1)**2.6)*(1-np.abs(p[:,b]/h[b]).clip(0,1)**2.6); p[:,ax]+=np.sign(p[:,ax])*(np.abs(c[:,ax])>.999)*bulge*puff[ax]*h[ax]
    if fine:
        nrm=d/np.maximum(L,1e-9); nrm[L[:,0]<1e-9]=np.eye(3)[np.abs(c[L[:,0]<1e-9]).argmax(1)]*np.sign(c[L[:,0]<1e-9])
        edge=np.sort(1-np.abs(c),axis=1)[:,1]; along=np.argsort(np.abs(c),axis=1)[:,0]; t=p[np.arange(len(p)),along]; g=np.random.default_rng(seed+50); pk=sum(np.sin(t*g.uniform(45,150)+g.uniform(0,6.28))*g.uniform(.4,1) for _ in range(9))/3; reach=.09+.05*noise(p,9,seed+4)
        p+=nrm*((pk*.0026*np.exp(-np.abs(edge-.035)/reach.clip(.03))+noise(p,4.5,seed+3)*.0052+noise(p,17,seed)*.0011)*wr)[:,None]; p[:,2]-=sit*np.exp(-((p[:,0]/.20)**2+((p[:,1]+.05)/.20)**2))*(c[:,2]>.5)
        seam=np.exp(-((edge*h.max()-.0)/.006)**2); p+=nrm*(seam*.0045)[:,None]          # piping along the seams
    if lean: a=math.radians(lean); y,z=p[:,1].copy(),p[:,2].copy(); p[:,1]=y*math.cos(a)-z*math.sin(a); p[:,2]=y*math.sin(a)+z*math.cos(a)
    return p,F
def pillow(n,w,ht,t,seed,fine):
    u=np.linspace(-1,1,n+1); X,Z=np.meshgrid(u,u,indexing='ij'); V=[];F=[];o=0
    for sg in(-1,1):
        th=((1-np.abs(X)**2.2)*(1-np.abs(Z)**2.2)).clip(0)**.62; p=np.stack([X*w*(1-.07*(1-Z**2)),sg*t*th,Z*ht*(1-.07*(1-X**2))],-1).reshape(-1,3)
        if fine: e=np.minimum(1-np.abs(X),1-np.abs(Z)).reshape(-1); p[:,1]+=sg*(noise(p,22,seed)*.002-np.abs(noise(p*np.array([1.5,1,1.5]),24,seed+1))*.006*np.exp(-e/.22))*(e>0)
        V.append(p); i=np.arange((n+1)**2).reshape(n+1,n+1)+o; q=np.stack([i[:-1,:-1],i[1:,:-1],i[1:,1:],i[:-1,1:]],-1).reshape(-1,4); F.append(q[:,::-1] if sg>0 else q); o+=(n+1)**2
    return np.concatenate(V),np.concatenate(F)
def realistic(n,fine):                             # the same sofa and the same footprint, built like furniture
    out=[]
    def add(name,col,pf,at,rz=0,rx=0,ry=0):
        p,F=pf; p=p.copy()
        for ax,deg in((0,rx),(1,ry),(2,rz)):
            a=math.radians(deg); i,j=(ax+1)%3,(ax+2)%3; pi,pj=p[:,i].copy(),p[:,j].copy(); p[:,i]=pi*math.cos(a)-pj*math.sin(a); p[:,j]=pi*math.sin(a)+pj*math.cos(a)
        o=obj(name,p+np.array(at),F.tolist()); o['col']=col; out.append(o)
    x0,y0=-4.6,1.79
    add('frame','Granite',cushion(max(6,n),(1.40,.50,.135),(0,0,0),1,.35,fine,round_=.02),(x0,y0+.02,.235))
    add('rear','Granite',cushion(max(6,n),(1.40,.085,.30),(0,.05,.01),2,.5,fine,round_=.04),(x0,y0+.50,.56))
    for i,s in enumerate((-1,1)): add(f'arm{i}','Granite',cushion(n,(.115,.545,.245),(.10,.01,.03),3+i,.7,fine,round_=.05),(x0+s*1.30,y0,.42))
    for i in range(3):
        add(f'seat{i}','Mist',cushion(n,(.391,.44,.088),(.01,.02,.24),10+i,1.0,fine,round_=.05,sit=[.012,.004,.009][i]),(x0+.79*(i-1),y0-.10,.462+.004*i),rz=[.6,-.4,.8][i])
        add(f'back{i}','Mist',cushion(n,(.388,.095,.235),(.01,.55,.05),20+i,1.15,fine,round_=.06),(x0+.79*(i-1),y0+.318,.745),rx=-11,rz=[-.8,.9,-.5][i])
    add('plum','Plum',pillow(11 if not fine else n,.245,.235,.095,31,fine),(-3.86,y0+.12,.765),rx=-24,ry=9,rz=-14)
    add('orange','Orange',pillow(11 if not fine else n,.20,.19,.08,33,fine),(-4.17,y0+.04,.725),rx=-30,ry=-12,rz=9)
    return out
info={}
if mode=='before':
    parts=[box('base',(-4.60,.182,-1.83),(1.32,.095,.48),flat('base',hexc(COL['Cocoa'])))]+[swatch_cushion(*p) for p in PARTS]
else:
    lo=realistic(7,False); hi=realistic(150,True)
    for o in lo:                                    # colour by part, then one shared layout for the whole sofa
        a=o.data.color_attributes.new('col','FLOAT_COLOR','CORNER'); c=hexc(COL[o['col']]); a.data.foreach_set('color',[*c,1]*len(a.data))
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in lo]; bpy.context.view_layer.objects.active=lo[0]; bpy.ops.object.join(); L=lo[0]; L.name='sofa_LOD0'
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0006); bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.004); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
    me=L.data; me.calc_loop_triangles(); uv=me.uv_layers.active.data; A3=sum(p.area for p in me.polygons); A2=0
    for t in me.loop_triangles: a,b,c=[uv[i].uv for i in t.loops]; A2+=abs((b-a).cross(c-a))/2
    mpu=(A3/A2)**.5; info.update(triangles=len(me.loop_triangles),surface_m2=round(A3,2),metres_per_uv=round(mpu,2)); N=2048
    M=bpy.data.materials.new('bake'); M.use_nodes=True; nt=M.node_tree; b=nt.nodes['Principled BSDF']; me.materials.clear(); me.materials.append(M); img=nt.nodes.new('ShaderNodeTexImage'); nt.nodes.active=img
    def bake(kind,name,sel,samples,**k):
        i=bpy.data.images.new(name,N,N,alpha=False,float_buffer=False,is_data=kind!='EMIT'); img.image=i; S.cycles.samples=samples; bpy.ops.object.select_all(action='DESELECT'); [h.select_set(sel) for h in hi]; L.select_set(True); bpy.context.view_layer.objects.active=L
        bpy.ops.object.bake(type=kind,use_selected_to_active=sel,cage_extrusion=.03 if sel else 0,max_ray_distance=.07 if sel else 0,margin=12,**k); a=np.empty(N*N*4,np.float32); i.pixels.foreach_get(a); return i,a.reshape(N,N,4)
    nimg,_=bake('NORMAL','normal',True,4); _,ao=bake('AO','ao',True,24)
    [h.hide_set(True) for h in hi]; at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name='col'; em=nt.nodes.new('ShaderNodeEmission'); nt.links.new(at.outputs['Color'],em.inputs['Color']); mo=nt.nodes['Material Output']; nt.links.new(em.outputs[0],mo.inputs['Surface']); cimg,col=bake('EMIT','albedo',False,1)
    occ=ao[...,:1]; col[...,:3]*=.30+.70*occ**.9; cimg.pixels.foreach_set(col.ravel()); cimg.update()
    for i,n in((nimg,'normal'),(cimg,'albedo')): i.filepath_raw=OUT+f'sofa-{n}.png'; i.file_format='PNG'; i.save()
    info['bake_seconds']=round(time.time()-T0); [bpy.data.objects.remove(h) for h in hi]
    # what the game would show: the baked maps plus one small shared fabric close-up
    nt.nodes.clear(); mo=nt.nodes.new('ShaderNodeOutputMaterial'); b=nt.nodes.new('ShaderNodeBsdfPrincipled'); nt.links.new(b.outputs[0],mo.inputs[0]); tc=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeMapping'); k=mpu/.42; mp.inputs['Scale'].default_value=(k,k,1); nt.links.new(tc.outputs['UV'],mp.inputs[0])
    def tex(path,data,tile):
        t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(path,check_existing=True) if isinstance(path,str) else path
        if data: t.image.colorspace_settings.name='Non-Color'
        if tile: nt.links.new(mp.outputs[0],t.inputs[0])
        return t
    F=os.path.join(os.path.abspath(MATERIALS),'poly_wool_herringbone',''); al=tex(cimg,False,False); fa=tex(F+'Diffuse.jpg',False,True); bw=nt.nodes.new('ShaderNodeRGBToBW'); nt.links.new(fa.outputs[0],bw.inputs[0])
    fp=np.empty(fa.image.size[0]*fa.image.size[1]*4,np.float32); fa.image.pixels.foreach_get(fp); fp=fp.reshape(-1,4)[:,:3]; mean=float((np.where(fp>.04045,((fp+.055)/1.055)**2.4,fp/12.92)@[.2126,.7152,.0722]).mean())
    ra=nt.nodes.new('ShaderNodeMath'); ra.operation='DIVIDE'; ra.inputs[1].default_value=mean; nt.links.new(bw.outputs[0],ra.inputs[0]); mx=nt.nodes.new('ShaderNodeVectorMath'); mx.operation='SCALE'; nt.links.new(al.outputs[0],mx.inputs[0]); nt.links.new(ra.outputs[0],mx.inputs['Scale']); nt.links.new(mx.outputs[0],b.inputs['Base Color'])
    n1=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(tex(nimg,True,False).outputs[0],n1.inputs['Color']); fr=tex(F+'Rough.jpg',True,True); nt.links.new(fr.outputs[0],b.inputs['Roughness']); fn=nt.nodes.new('ShaderNodeBump'); fn.inputs['Strength'].default_value=.35; fn.inputs['Distance'].default_value=.0012; nt.links.new(bw.outputs[0],fn.inputs['Height']); nt.links.new(n1.outputs[0],fn.inputs['Normal']); nt.links.new(fn.outputs[0],b.inputs['Normal'])
    legs=flat('walnut',hexc('75462c'),.45); parts=[L]+[box(f'leg{i}',(-4.6+sx*1.28,.045,-1.79+sz*.42),(.028,.055,.028),legs) for i,(sx,sz) in enumerate(((-1,-1),(-1,1),(1,-1),(1,1)))]
    bpy.ops.object.select_all(action='DESELECT'); L.select_set(True); bpy.context.view_layer.objects.active=L
    for lvl,ratio in((1,.45),(2,.16)):
        c=L.copy(); c.data=L.data.copy(); c.name=f'sofa_LOD{lvl}'; S.collection.objects.link(c); d=c.modifiers.new('d','DECIMATE'); d.ratio=ratio; e=c.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles(); info[f'LOD{lvl}_triangles']=len(e.loop_triangles); c.hide_render=True
# The same corner of the room for both: the game's own oak and plaster.
def tiled(name,alb,nor,rgh,tint,sx,sy):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; b=nt.nodes['Principled BSDF']; tc=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(sx,sy,1); nt.links.new(tc.outputs['UV'],mp.inputs[0])
    def t(f,d): i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(f); i.image.colorspace_settings.name='Non-Color' if d else 'sRGB'; nt.links.new(mp.outputs[0],i.inputs[0]); return i
    mu=nt.nodes.new('ShaderNodeVectorMath'); mu.operation='MULTIPLY'; mu.inputs[1].default_value=tint; nt.links.new(t(SURF+alb,0).outputs[0],mu.inputs[0]); nt.links.new(mu.outputs[0],b.inputs['Base Color']); nm=nt.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value=.6; nt.links.new(t(SURF+nor,1).outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal']); nt.links.new(t(SURF+rgh,1).outputs[0],b.inputs['Roughness']); return m
bpy.ops.mesh.primitive_plane_add(size=1,location=(-4.2,.2,0)); fl=bpy.context.object; fl.scale=(7,6,1); fl.data.materials.append(tiled('oak','wood-albedo.png','wood-normal.png','wood-roughness.png',(.85,.69,.57),4.5,4))
bpy.ops.mesh.primitive_plane_add(size=1,location=(-4.2,2.62,1.4),rotation=(math.pi/2,0,0)); wl=bpy.context.object; wl.scale=(7,2.8,1); wl.data.materials.append(tiled('plaster','plaster-albedo.png','plaster-normal.png','plaster-roughness.png',(.8,.79,.74),3,1.3))
box('skirting',(-4.2,.065,-2.6),(3.5,.065,.014),flat('skirt',hexc('f3ebd7'),.4))
def area(loc,to,size,e,c): l=bpy.data.lights.new('a','AREA'); l.energy=e; l.size=size; l.color=c; o=bpy.data.objects.new('a',l); o.location=loc; o.rotation_euler=(Vector(to)-Vector(loc)).to_track_quat('-Z','Y').to_euler(); S.collection.objects.link(o)
area((-6.6,.9,2.1),(-4.8,1.7,.5),.35,75,(1,.70,.42)); area((-1.2,-1.6,2.0),(-4.4,1.7,.6),1.7,85,(.62,.76,1)); area((-4.2,-2.2,2.7),(-4.4,1.6,.4),2.2,38,(1,.90,.78))
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.42,.55,1); w.node_tree.nodes['Background'].inputs[1].default_value=.12
cam=bpy.data.cameras.new('c'); cam.lens=34; co=bpy.data.objects.new('c',cam); co.location=(-3.05,-1.55,1.22); co.rotation_euler=(Vector((-4.52,1.75,.56))-co.location).to_track_quat('-Z','Y').to_euler(); S.collection.objects.link(co); S.camera=co
if mode=='before': info['triangles']=sum(len(o.data.polygons)*2 for o in parts)-len(PARTS)*40
S.cycles.samples=110; S.cycles.use_denoising=True; S.render.resolution_x=1000; S.render.resolution_y=640; S.view_settings.view_transform='AgX'; S.view_settings.exposure=.35; S.render.filepath=OUT+mode+'.png'; bpy.ops.render.render(write_still=True)
info['total_seconds']=round(time.time()-T0); json.dump(info,open(OUT+mode+'.json','w')); print('INFO',mode,info)
