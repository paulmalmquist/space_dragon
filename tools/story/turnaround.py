# Renders the game's family figures as turnaround line-ups: front, 3/4, left, back, right, in neutral light.
# python3.11 tools/story/turnaround.py -- <repo> <out folder> clothes|suit   (needs pip bpy==4.3.0 "numpy<2")
# Lyla uses Luna's body and the shared girl head, as the game does. Suit colours copy suit_view.py; the game's shaders differ.
import bpy, sys, math, struct, numpy as np, os
REPO=sys.argv[sys.argv.index('--')+1]; OUT=sys.argv[sys.argv.index('--')+2]; LOOK=sys.argv[sys.argv.index('--')+3]
sys.path.insert(0,REPO+'/tools/story'); import sdm
SD=REPO+'/unity/SpaceDragon/StoryData/'
def P(x,y,z): return (-x,-z,y)
def suitread(path):
    d=open(path,'rb').read(); assert d[:4]==b'SUIT'; n,k=struct.unpack_from('<ii',d,4); p=12
    def arr(t,c):
        nonlocal p; a=np.frombuffer(d,t,c,p); p+=a.nbytes; return a
    V=arr('<f4',n*3).reshape(-1,3); arr('i1',n*4); arr('i1',n*4); arr('<f4',n*2); arr('u1',n*4); arr('u1',n*4)
    parts={}
    for kind in ('under','plate','glow'):
        c,=struct.unpack_from('<i',d,p); p+=4; F=arr('<u4',c).reshape(-1,3); arr('<f4',c//3); parts[kind]=F
    return V,parts
looks=dict(paul=('#141518','#ff2a12','#1a1b1f'),maria=('#6a3aa8','#d9b6ff','#2b1c40'),luke=('#1f4f9e','#ffb03a','#14202f'),luna=('#f07aa8','#ffd9ea','#7a3352'),lyla=('#d9dde2','#bfeaff','#4a5058'))
def hexc(h): h=h.lstrip('#'); return tuple(int(h[i:i+2],16)/255 for i in (0,2,4))+(1,)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
def mat(name,col=None,img=None,rough=.55,metal=0,emit=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']
    if img:
        t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(img); m.node_tree.links.new(t.outputs['Color'],b.inputs['Base Color'])
    else: b.inputs['Base Color'].default_value=hexc(col)
    b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    if emit: b.inputs['Emission Color'].default_value=hexc(col); b.inputs['Emission Strength'].default_value=emit
    return m
def obj(name,V,F,uv,m,off):
    me=bpy.data.meshes.new(name); me.from_pydata([P(*x) for x in V],[],[(int(a),int(c),int(b)) for a,b,c in F]); me.update()
    if uv is not None:
        l=me.uv_layers.new(name='UVMap'); vi=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',vi); u=uv[vi].copy(); l.data.foreach_set('uv',u.ravel())
    for p in me.polygons: p.use_smooth=True
    o=bpy.data.objects.new(name,me); o.data.materials.append(m); o.location=(off,0,0); sc.collection.objects.link(o); return o
order=['paul','maria','luke','lyla','luna']; x=-2.0
for who in order:
    A=sdm.read(SD+('luna' if who=='lyla' else who)+'.sdm'); V=A['v']
    head=dict(paul='paul',maria='maria',luke='luke',luna='girl',lyla='girl')[who]
    for name,F in A['parts']:
        if LOOK=='suit' and name=='body': continue
        img=SD+(who+'_body.jpg' if name=='body' else head+'_head.jpg')
        obj(who+name,V,F,A['uv'],mat(who+name,img=img),x)
    if LOOK=='suit':
        SV,parts=suitread(SD+who+'.suit'); a,g,u=looks[who]
        obj(who+'under',SV,parts['under'],None,mat(who+'u',u,rough=.6),x)
        obj(who+'plate',SV,parts['plate'],None,mat(who+'p',a,rough=.28,metal=.6),x)
        obj(who+'glow',SV,parts['glow'],None,mat(who+'g',g,emit=6),x)
    x+=1.0
# floor, light, world
bpy.ops.mesh.primitive_plane_add(size=40); fl=bpy.context.object; fl.data.materials.append(mat('floor','#8a8f96',rough=.8))
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs['Color'].default_value=(.55,.6,.68,1); w.node_tree.nodes['Background'].inputs['Strength'].default_value=.6
for loc,e,s in [((-4,-6,7),900,4),((5,-3,4),350,3),((0,6,5),500,3)]:
    L=bpy.data.lights.new('l','AREA'); L.energy=e; L.size=s; lo=bpy.data.objects.new('l',L); lo.location=loc; sc.collection.objects.link(lo)
    lo.rotation_euler=(0,0,0); c=lo.constraints.new('TRACK_TO'); c.target=fl; c.track_axis='TRACK_NEGATIVE_Z'
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=5.6; co=bpy.data.objects.new('c',cam); sc.collection.objects.link(co); sc.camera=co
sc.render.engine='CYCLES'; sc.cycles.samples=48; sc.cycles.device='CPU'; sc.render.resolution_x=1600; sc.render.resolution_y=760; sc.render.film_transparent=False
sc.view_settings.view_transform='AgX' if 'AgX' in [i.identifier for i in sc.view_settings.bl_rna.properties['view_transform'].enum_items] else 'Filmic'
views=[('front',0),('three-quarter',35),('left',90),('back',180),('right',270)]
co.location=(0,-12,0.95); co.rotation_euler=(math.radians(90),0,0)
people=[o for o in sc.objects if o.type=='MESH' and o.name!='Plane']
for name,deg in views:
    for o in people: o.rotation_euler=(0,0,math.radians(-deg))
    sc.render.filepath=f'{OUT}/{LOOK}-{name}.png'; bpy.ops.render.render(write_still=True); print('wrote',name)
