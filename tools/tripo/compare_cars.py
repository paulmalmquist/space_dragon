"""Today's traffic car beside the Tripo car, same lane, same camera, the house preview's light."""
import bpy, sys, json, pathlib
REPO = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / 'assets/source/houses/v1'))
import preview as P
pairs = json.loads(sys.argv[1]); views = pathlib.Path(sys.argv[2]); views.mkdir(parents=True, exist_ok=True)
old_dir = REPO / 'unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Meshes'
new = REPO / 'assets/game/cars/tripo-v1/cars.gltf'
def stage(path, keep):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and not keep(o.name): bpy.data.objects.remove(o)
    for o in bpy.data.objects:
        if o.type == 'MESH':
            m = o.matrix_world.copy(); o.parent = None; o.matrix_world = m
def set_scene():
    P.world(); bpy.context.scene.cycles.samples = 32
    road = P.flat('asphalt', (.11, .11, .11), .85); walk = P.flat('walk', (.55, .54, .51), .9)
    P.plane('road', -30, -40, 30, 40, 0, road)
    P.plane('kerb', 3.6, -40, 6, 40, .12, walk)
for new_name, old_kind in pairs:
    for tag, path, keep in (('old', old_dir / f'traffic-{old_kind}.glb', lambda n: '.near.' in n),
                            ('new', new, lambda n, k=new_name: n == f'car.tripo-{k}.LOD0')):
        stage(path, keep)
        if tag == 'old':
            for m in bpy.data.materials:
                if 'paint' in m.name and m.node_tree:
                    b = m.node_tree.nodes.get('Principled BSDF')
                    if b: b.inputs['Base Color'].default_value = (.55, .56, .58, 1)
        set_scene()
        P.camera((4.2, -6.5, 1.3), (0, 0, .75), lens=26)   # the lane beside, ahead, as the minivan passes
        P.render(views / f'{tag}-{new_name}-street.png')
        P.camera((-3.2, 3.8, 1.25), (0, .3, .7), lens=30)   # behind, at a stop
        P.render(views / f'{tag}-{new_name}-behind.png')
