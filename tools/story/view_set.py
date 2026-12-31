# Draws a composed set (out/<name>.sds and its pictures) the way the game draws it before any live light:
# each surface shows only its baked light, times the set's range. No family, no lamps, no screen picture.
#   blender -b --factory-startup -P view_set.py -- <name> <shots.txt> <out folder> [range]
# shots.txt lines: name  eye x y z  look x y z  fov   (game metres, as cfg/hum-room-shots.txt)
import sys, os, struct, math, numpy as np, bpy
from mathutils import Vector
a=sys.argv[sys.argv.index('--')+1:]; name,shots,dest=a[0],a[1],a[2]; rng=float(a[3]) if len(a)>3 else 3.0
O='/home/claude/story/out/'
def P(x,y,z): return Vector((-x,-z,y))
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.view_settings.view_transform='Standard'
s.world=bpy.data.worlds.new('World'); s.world.use_nodes=True; s.world.node_tree.nodes['Background'].inputs['Strength'].default_value=0
d=open(O+name+'.sds','rb').read(); assert d[:4]==b'SDT1'; at=4
count=struct.unpack_from('<i',d,at)[0]; at+=4
for g in range(count):
    n=d[at]; part=d[at+1:at+1+n].decode(); at+=1+n
    verts,subs=struct.unpack_from('<ii',d,at); at+=8
    pts=np.frombuffer(d,'<f4',verts*3,at).reshape(-1,3); at+=verts*12
    at+=verts*4                                                   # normals, four signed bytes each
    uv=np.frombuffer(d,'<u2',verts*2,at).reshape(-1,2)/65535.0; at+=verts*4
    sheet=part.split('+')[0]
    img=bpy.data.images.load(O+f'{name}_{sheet}_l.jpg')
    m=bpy.data.materials.new(part); m.use_nodes=True; nt=m.node_tree; nt.nodes.clear()
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=img; e=nt.nodes.new('ShaderNodeEmission'); e.inputs['Strength'].default_value=rng; o_=nt.nodes.new('ShaderNodeOutputMaterial')
    nt.links.new(t.outputs['Color'],e.inputs['Color']); nt.links.new(e.outputs['Emission'],o_.inputs['Surface'])
    faces=[]
    for k in range(subs):
        c=struct.unpack_from('<i',d,at)[0]; at+=4; f=np.frombuffer(d,'<i4',c,at).reshape(-1,3); at+=c*4; faces.append(f)
    f=np.concatenate(faces)
    me=bpy.data.meshes.new(part); me.from_pydata([P(*p) for p in pts],[],[tuple(int(i) for i in (r[0],r[2],r[1])) for r in f]); me.update()
    lay=me.uv_layers.new(name='UVMap')
    loop_v=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',loop_v); lay.data.foreach_set('uv',uv[loop_v].astype(np.float32).ravel())
    ob=bpy.data.objects.new(part,me); ob.data.materials.append(m); s.collection.objects.link(ob)
os.makedirs(dest,exist_ok=True)
for line in open(shots):
    k=line.split()
    if len(k)<8 or line.startswith('#'): continue
    cam=bpy.data.cameras.new('cam'); o=bpy.data.objects.new('cam',cam); s.collection.objects.link(o); s.camera=o
    o.location=P(*map(float,k[1:4])); o.rotation_euler=(P(*map(float,k[4:7]))-o.location).to_track_quat('-Z','Y').to_euler(); cam.sensor_fit='VERTICAL'; cam.angle=math.radians(float(k[7]))
    s.render.resolution_x=640; s.render.resolution_y=360; s.cycles.samples=8; s.cycles.max_bounces=0; s.render.image_settings.file_format='JPEG'; s.render.filepath=os.path.join(dest,k[0]+'.jpg')
    bpy.ops.render.render(write_still=True); bpy.data.objects.remove(o)
