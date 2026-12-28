import bpy, sys, math, pathlib
from mathutils import Vector
src, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=True)
for f in sorted(src.glob('*.glb')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(f))
    obs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    mn=Vector((1e9,)*3); mx=Vector((-1e9,)*3)
    for o in obs:
        for c in o.bound_box:
            w=o.matrix_world@Vector(c); mn=Vector(map(min,mn,w)); mx=Vector(map(max,mx,w))
    ctr=(mn+mx)/2; size=max(mx-mn)
    print(f.stem, 'bounds', [round(v,3) for v in mn], [round(v,3) for v in mx])
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=16; sc.cycles.device='CPU'
    sc.render.resolution_x=360; sc.render.resolution_y=270
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs['Strength'].default_value=1.0
    sun=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); sun.data.energy=3; sc.collection.objects.link(sun); sun.rotation_euler=(math.radians(40),0,math.radians(30))
    cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=35
    for name,d in [('pY',(0,1,0)),('mY',(0,-1,0)),('pX',(1,0,0)),('mX',(-1,0,0))]:
        loc=ctr+Vector(d)*size*2.2+Vector((0,0,size*.5)); cam.location=loc
        cam.rotation_euler=(ctr-loc).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(out/f'{f.stem}-{name}.png'); bpy.ops.render.render(write_still=True)
