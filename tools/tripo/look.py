import bpy, sys, math, pathlib
from mathutils import Vector
work, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
fam = sys.argv[3]
for blend in sorted((work / fam).glob('*/*.blend')):
    bpy.ops.wm.open_mainfile(filepath=str(blend))
    sc = bpy.context.scene
    for o in list(sc.objects):
        if o.name.endswith('.LOD1'): o.hide_render = True
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 16; sc.cycles.device = 'CPU'
    sc.render.resolution_x, sc.render.resolution_y = 400, 260
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs['Strength'].default_value = 1.0
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3; sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(45), 0, math.radians(200))
    me = bpy.data.meshes.new('g'); me.from_pydata([(-80,-80,0),(80,-80,0),(80,80,0),(-80,80,0)],[],[(0,1,2,3)])
    g = bpy.data.objects.new('g', me); sc.collection.objects.link(g)
    gm = bpy.data.materials.new('gm'); gm.use_nodes = True; gm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.15,.25,.08,1); me.materials.append(gm)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    big = 24 if fam == 'houses' else 7
    for tag, loc, look in [('front', (0, big * 1.15, 1.6), (0, 0, big * .12)), ('quarter', (big * .8, big * .9, big * .35), (0, 0, big * .1)),
                           ('top', (0.01, 0.01, big * 2.2), (0, 0, 0))]:
        cam.location = loc; cam.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 28
        sc.render.filepath = str(out / f'{blend.stem}-{tag}.png'); bpy.ops.render.render(write_still=True)
