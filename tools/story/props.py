# Things that move: the fallen fence, the blocks, the pod and what's inside it, small helpers.
import sys, os, struct; sys.path.insert(0,'/home/claude/story/tools')
from setlib import *
W='/home/claude/story/work/props/'; O='/home/claude/story/out/'; os.makedirs(W,exist_ok=True)
only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
s=clean(); GROUP={}
def begin(): return set(bpy.data.objects)
def done(name,before,size=512,ao=.75):
    os_=[o for o in bpy.data.objects if o not in before and o.type=='MESH']; bpy.ops.object.select_all(action='DESELECT'); dg=bpy.context.evaluated_depsgraph_get()
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active=os_[0]; bpy.ops.object.join() if len(os_)>1 else None; o=os_[0]; o.name='P.'+name; o.data.transform(o.matrix_world); o.matrix_world=Matrix(); GROUP[name]=(o,size,ao)
rnd=random.Random(4)
cedar=mat('cedar',rough=.8,tex='weathered_planks',scale=1.6,tint='#f2d9bd',bump=.5,val=1.75,sat=.8); post=mat('postwood',rough=.75,tex='weathered_planks',scale=1.4,tint='#f0cda6',bump=.4,val=1.9)
b=begin()
for i in range(14):
    x=-1.02+.0725+i*.1457; h=1.62+rnd.uniform(-.012,.012); box('bd',cedar,x,h/2,0,.136,h,.019,tilt=rnd.uniform(-.5,.5),bevel=.003,seg=1)
for y in (.31,1.39): box('rl',post,0,y,-.030,2.04,.085,.04,bevel=.004)
done('fence',b,1024)
# --- the pod. Six petals, a bowl, and a small turning heart.
shell=mat('shell','#1c2430',.30,.0,coat=.5); inner=mat('inner','#8fa4b8',.35); lightm=mat('LIGHT','#ffffff',.4,emit='#8fe3ff',power=1); metal=mat('metal','#8a94a0',.28); bowlm=mat('bowl','#141a22',.45)
def egg(lat,phi,k=1.0):
    """lat -1 bottom .. 1 top"""
    a=lat*math.pi/2; r=.46*math.cos(a)**.86; y=.40+.42*math.copysign(abs(math.sin(a))**.94,a); return np.array([r*k*math.sin(phi),y if k==1 else .40+(y-.40)*k,r*k*math.cos(phi)])
def petal():
    n,m=22,14; g=math.radians(28.6); V=[];F=[];lab=[]
    lat0=-.36
    for side,k in ((0,1.0),(1,.925)):
        for i in range(n+1):
            t=i/n; lat=lat0+(1.0-lat0)*t; w=g*(1-.02*t)
            for j in range(m+1): phi=-w+2*w*j/m; e=min(1,min(j,m-j)/1.6); kk=k if side else k-.014*(1-e)**2-.010*(1-min(1,t*9))**2; V.append(egg(min(lat,.985),phi,kk))
    c=(n+1)*(m+1); q=lambda s_,i,j:s_*c+i*(m+1)+j
    for i in range(n):
        for j in range(m): F.append((q(0,i,j),q(0,i,j+1),q(0,i+1,j+1),q(0,i+1,j))); lab.append(0); F.append((q(1,i,j),q(1,i+1,j),q(1,i+1,j+1),q(1,i,j+1))); lab.append(1)
    for i in range(n): F+= [(q(0,i,0),q(0,i+1,0),q(1,i+1,0),q(1,i,0)),(q(0,i,m),q(1,i,m),q(1,i+1,m),q(0,i+1,m))]; lab+=[2,2]
    for j in range(m): F+=[(q(0,0,j),q(1,0,j),q(1,0,j+1),q(0,0,j+1))]; lab+=[1]
    me=bpy.data.meshes.new('petal'); me.from_pydata([P(*v) for v in V],[],F); me.update(); o=obj('petal',me,shell); me.materials.append(inner); me.materials.append(lightm)
    for p,l in zip(me.polygons,lab): p.material_index=l; p.use_smooth=l<2
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); me.set_sharp_from_angle(angle=math.radians(50)); return o
b=begin(); petal()
# raised ribs and a row of small lights down the middle
for lat in (-.12,.16,.44): 
    a=egg(lat,-.36,1.012); c=egg(lat,.36,1.012); pts=[tuple(egg(lat,p,1.006)) for p in np.linspace(-.36,.36,9)]; tube('rib',metal,pts,.0045,8)
for lat in (.02,.30): p=egg(lat,0,1.004); lathe('dot',lightm,p[0],p[1]-.012,p[2],[(0,0),(.010,.004),(.012,.012),(.010,.020),(0,.024)],12)
done('petal',b,512)
b=begin(); prof=[]
for t in np.linspace(0,1,14): lat=-1+(.64)*t; p=egg(lat,0,1.0); prof.append((max(p[2],0)*1.0,p[1]))
prof+=[(prof[-1][0]-.03,prof[-1][1]+.002),(prof[-1][0]-.075,prof[-1][1]-.05),(.20,prof[-1][1]-.13),(0,prof[-1][1]-.15)]; lathe('bowl',bowlm,0,0,0,prof,72,45); r,y=prof[13][0],prof[13][1]; tube('lip',lightm,[(r*1.004*math.sin(a),y-.004,r*1.004*math.cos(a)) for a in np.linspace(0,2*math.pi,73)],.006,8)
for i in range(3): a=2*math.pi*i/3; box('foot',metal,.30*math.sin(a),-.01,.30*math.cos(a),.10,.09,.16,yaw=math.degrees(a),bevel=.02,seg=3)
done('bowl',b,512)
b=begin(); bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=4,radius=.115); 
for v in bm.verts: n=v.co.normalized(); v.co*=1+.05*math.sin(n.x*9)*math.sin(n.y*8+1)*math.sin(n.z*9)
me=bpy.data.meshes.new('heart'); bm.to_mesh(me); bm.free(); [setattr(p,'use_smooth',True) for p in me.polygons]; obj('heart',me,lightm); done('heart',b,64)
for nm,r in (('ringA',.175),('ringB',.225)):
    b=begin(); V=[];F=[];n=64
    sec=[(-.013,-.007),(.013,-.007),(.016,0),(.013,.007),(-.013,.007),(-.016,0)]
    for i in range(n): a=2*math.pi*i/n; V+=[P((r+dy)*math.sin(a),dx*(1+.35*(i%16<3)),(r+dy)*math.cos(a)) for dx,dy in sec]
    for i in range(n):
        for j in range(6): F.append((i*6+j,((i+1)%n)*6+j,((i+1)%n)*6+(j+1)%6,i*6+(j+1)%6))
    me=bpy.data.meshes.new(nm); me.from_pydata(V,[],F); me.update(); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); [setattr(p,'use_smooth',True) for p in me.polygons]; me.set_sharp_from_angle(angle=math.radians(40)); obj(nm,me,metal)
    for i in range(4): a=math.pi/2*i+.2; box('bead',lightm,r*math.sin(a),0,r*math.cos(a),.02,.034,.02,yaw=math.degrees(a),bevel=.004)
    done(nm,b,128)
# --- Luke's extra arms: one unit long, along +z
steel=mat('steel2','#b9c0c8',.24,coat=.3); joint=mat('joint','#2a323d',.4); amber=mat('LIGHTa','#ffffff',.4,emit='#ffb03a',power=1)
def blade(nm,w0,w1,h0,h1,curve=0,tip=False):
    b=begin(); V=[];F=[];n=14;k=10
    for i in range(n+1):
        t=i/n; sw=w0+(w1-w0)*t; sh=h0+(h1-h0)*t; bul=1+.35*math.sin(math.pi*min(1,t*1.5))*(1-t); 
        if tip: sw*=(1-t)**.75+.02; sh*=(1-t)**.6+.02
        for j in range(k): a=2*math.pi*j/k; V.append(P(sw*bul*math.cos(a)*(1 if abs(math.cos(a))>.5 else .9),sh*bul*math.sin(a)+curve*math.sin(math.pi*t*.5)*t,t))
    for i in range(n):
        for j in range(k): F.append((i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j))
    F.append(tuple(range(k))); F.append(tuple(n*k+j for j in range(k))[::-1]); me=bpy.data.meshes.new(nm); me.from_pydata(V,[],F); me.update(); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); [setattr(p,'use_smooth',True) for p in me.polygons]; me.set_sharp_from_angle(angle=math.radians(42)); obj(nm,me,steel)
    if not tip: box('strip',amber,0,h0*1.18,.42,w0*.30,.010,.42,bevel=.002)
    done(nm,b,256)
blade('limbA',.105,.075,.085,.060); blade('limbB',.075,.050,.060,.040); blade('limbC',.075,.030,.060,.026,-.16,True)
b=begin(); lathe('knuckle',joint,0,-.045,0,[(0,0),(.030,.004),(.045,.022),(.047,.045),(.045,.068),(.030,.086),(0,.09)],24); tube('kn',amber,[(.048*math.sin(a),0,.048*math.cos(a)) for a in np.linspace(0,2*math.pi,33)],.0035,6); done('knuckle',b,64)
# --- Maria's two helpers, Lyla's firefly, Luna's goo tank
vio=mat('vio','#7d4cc0',.30,coat=.4); pearl=mat('pearl','#e9e6f0',.25,coat=.4); lilac=mat('LIGHTv','#ffffff',.4,emit='#e3c6ff',power=1)
b=begin()
def blob(nm,m,x,y,z,rx,ry,rz,seg=28):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=seg,v_segments=seg//2,radius=1); bmesh.ops.scale(bm,vec=(rx,rz,ry),verts=bm.verts); me=bpy.data.meshes.new(nm); bm.to_mesh(me); bm.free(); [setattr(p,'use_smooth',True) for p in me.polygons]; o=obj(nm,me,m); o.location=P(x,y,z); return o
blob('body',vio,0,0,0,.050,.042,.066); blob('belly',pearl,0,-.010,.012,.043,.036,.056); blob('eye',lilac,0,.010,.052,.020,.020,.018); blob('tail',vio,0,.012,-.070,.022,.010,.030)
done('drone',b,256)
b=begin(); V=[(0,0,-.03),(0,.004,.03),(.10,.012,.012),(.115,.010,-.020),(.075,.004,-.046)]; me=bpy.data.meshes.new('wing'); me.from_pydata([P(*v) for v in V]+[P(v[0],v[1]-.006,v[2]) for v in V],[],[(0,1,2,3,4),(9,8,7,6,5),(0,5,6,1),(1,6,7,2),(2,7,8,3),(3,8,9,4),(4,9,5,0)]); me.update(); bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); obj('wing',me,pearl); done('wing',b,64)
b=begin(); silver=mat('silver','#d9dee4',.22,coat=.4); blob('fly',silver,0,0,0,.024,.022,.030,20); blob('flylight',mat('LIGHTc','#ffffff',.4,emit='#bfeaff',power=1),0,-.002,.020,.015,.015,.015,16); done('firefly',b,64)
b=begin(); goo=mat('LIGHTg','#ff7fb4',.12,emit='#ff5fa8',power=.35); white=mat('tankwhite','#f7e6ee',.3,coat=.4); blob('goo',goo,0,0,0,.066,.066,.060); tube('band',white,[(.069*math.sin(a),.069*math.cos(a),0) for a in np.linspace(0,2*math.pi,41)],.0075,10); tube('band2',white,[(.069*math.sin(a),0,.063*math.cos(a)) for a in np.linspace(0,2*math.pi,41)],.0055,10); lathe('cap',white,0,.060,0,[(0,.022),(.020,.022),(.025,.014),(.026,0),(0,-.002)],24); done('tank',b,128)
# --- a blanket for the pod
b=begin(); n=46; bl=mat('blanket',rough=.95,tex='wool_boucle',scale=.7,tint='#ffe9da',bump=.6,box=True); V=[];r2=np.random.default_rng(9)
for i in range(n+1):
    for j in range(n+1):
        u,v=i/n*2-1,j/n*2-1; w=.62*(1+.05*math.sin(v*6)); d=.52*(1+.05*math.sin(u*5+1)); r=math.hypot(u,v); y=.010+.022*max(0,math.sin(u*9+v*3)*math.sin(v*7-u*2))+.018*max(0,r-.75)*math.sin(math.atan2(v,u)*9)**2; V.append(P(u*w,y,v*d))
F=[(i*(n+1)+j,i*(n+1)+j+1,(i+1)*(n+1)+j+1,(i+1)*(n+1)+j) for i in range(n) for j in range(n)]; me=bpy.data.meshes.new('blanket'); me.from_pydata(V,[],F); me.update()
if me.polygons[0].normal.z<0: me.flip_normals()
[setattr(p,'use_smooth',True) for p in me.polygons]; obj('blanket',me,bl); done('blanket',b,1024)
b=begin(); prop('garden_sprinkler_01',0,0,0,0,1.15); done('sprinkler',b,512,.6)
# --- write them out
s.render.bake.margin=4; s.cycles.samples=12; s.render.bake.margin_type='EXTEND'
for m in bpy.data.materials:
    if m.use_nodes:
        for n_ in m.node_tree.nodes:
            if n_.type=='BSDF_PRINCIPLED':
                for l in list(n_.inputs['Metallic'].links): m.node_tree.links.remove(l)
                n_.inputs['Metallic'].default_value=0
out=[b'SDP1',b'']; count=0
for name,(o,size,ao) in GROUP.items():
    for q in GROUP.values(): q[0].hide_render=(q[0] is not o)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; me=o.data; bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(me); bm.free()
    L=me.uv_layers.new(name='bake'); me.uv_layers.active=L; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60),island_margin=.004 if size>200 else .02); bpy.ops.object.mode_set(mode='OBJECT')
    lay=[('c','DIFFUSE',{'COLOR'}),('a','AO',set())]; px={}
    for k,ty,pf in lay:
        img=bpy.data.images.new(name+k,size,size,float_buffer=True); img.colorspace_settings.name='Non-Color'
        for sl in o.material_slots:
            nt=sl.material.node_tree; t=nt.nodes.get('BAKE') or nt.nodes.new('ShaderNodeTexImage'); t.name='BAKE'; t.image=img; nt.nodes.active=t
            for n_ in nt.nodes: n_.select=(n_==t)
        for l in me.uv_layers: l.active_render=(l.name!='bake' and l.name==me.uv_layers[0].name)
        (bpy.ops.object.bake(type=ty,pass_filter=pf,use_clear=True,uv_layer='bake') if pf else bpy.ops.object.bake(type=ty,use_clear=True,uv_layer='bake')); q=np.empty(size*size*4,np.float32); img.pixels.foreach_get(q); px[k]=q.reshape(size,size,4)[...,:3]; bpy.data.images.remove(img)
    np.save(W+name+'.npy',(px['c']*(1-ao+ao*np.clip(px['a'],0,1))).astype(np.float32))
    n=len(me.polygons); uv=np.empty(len(me.loops)*2); me.uv_layers['bake'].data.foreach_get('uv',uv); uv=uv.reshape(-1,2); vi=np.empty(n*3,int); me.polygons.foreach_get('vertices',vi); co=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); nr=np.empty(n*9); me.corner_normals.foreach_get('vector',nr); nr=nr.reshape(-1,3); mi=np.empty(n,int); me.polygons.foreach_get('material_index',mi); cls=[]
    for sl in o.material_slots: r=next(x for x in sl.material.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs['Roughness']; cls.append(3 if sl.material.name.startswith('LIGHT') else 0 if r.links or r.default_value>.6 else 1 if r.default_value>.33 else 2)
    cl=np.array(cls)[mi]; f3=lambda a:np.stack([-a[:,0],a[:,2],-a[:,1]],-1); key=np.concatenate([vi[:,None],np.round(nr*63).astype(int),np.round(uv*65535).astype(int)],1); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1,3)[:,[0,2,1]]; PP=f3(co[vi[first]]).astype('<f4'); NN=np.clip(np.round(f3(nr[first])*127),-127,127).astype(np.int8)
    out+=[struct.pack('<B',len(name))+name.encode(),struct.pack('<ii',len(first),4),PP.tobytes(),np.concatenate([NN,np.zeros((len(NN),1),np.int8)],1).tobytes(),np.clip(np.round(uv[first]*65535),0,65535).astype('<u2').tobytes()]
    for k in range(4): t=inv[cl==k].astype('<u4'); out+=[struct.pack('<i',t.size),t.tobytes()]
    count+=1; print('PROP',name,'tris',n,'classes',sorted(set(cl)),flush=True)
out[1]=struct.pack('<i',count); open(O+'props.sds','wb').write(b''.join(out)); print('PROPS',count)
