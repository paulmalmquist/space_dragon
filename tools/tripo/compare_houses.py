"""Old v1 house beside the Tripo house, one camera, the preview's own light and lot."""
import bpy, sys, json, pathlib
REPO = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / 'assets/source/houses/v1'))
import preview as P
pairs = json.loads(sys.argv[1]); views = pathlib.Path(sys.argv[2]); views.mkdir(parents=True, exist_ok=True)
v1 = REPO / 'assets/game/houses/v1/houses.gltf'; new = REPO / 'assets/game/houses/tripo-v1/houses.gltf'
facts = json.loads((REPO / 'assets/game/houses/v1/houses.json').read_text())
size = {s['name']: s for s in facts['sizes']}
def stage(path, node):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    keep = bpy.data.objects.get(node)
    for o in list(bpy.data.objects):
        if o != keep and o.type == 'MESH': bpy.data.objects.remove(o)
    keep.parent = None
    keep.location = (0, 0, 0); keep.rotation_euler = (0, 0, 0)
for new_name, old_name in pairs:
    v = next(x for x in facts['variants'] if x['name'] == old_name)
    W, D = size[v['size']]['width'], size[v['size']]['depth']
    for tag, path, node in (('old', v1, f'house.{old_name}.LOD0'), ('new', new, f'house.tripo-{new_name}.LOD0')):
        if tag == 'old' and (views / f'old-{new_name}-close.png').exists(): continue
        stage(path, node)
        P.world(); P.cull_backfaces(); bpy.context.scene.cycles.samples = 32
        y_st = D / 2 + 7.6
        P.street_set(W, D, y_st)
        P.camera((W * .9, y_st + 4.5, 1.3), (0, 0, 2.2), lens=20)
        P.render(views / f'{tag}-{new_name}-street.png')
        P.camera((-W * .35, y_st + 1.0, 1.6), (-W * .1, 0, 2.0), lens=18)
        P.render(views / f'{tag}-{new_name}-close.png')
