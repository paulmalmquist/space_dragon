"""The real mapped street, old boxes beside new houses, from the same camera (SD-169).

    python3 assets/source/houses/v1/street.py OUT [--samples N] [--views a,b]

Imports home-neighborhood.glb and the road chunks from the Town Drive export, renders each view once as it is
today (OUT/views/old-<view>.png), then takes out the code-made house surfaces, places the new houses at the 83
mapped lots with the same choice the Unity importer makes (TownDriveHouses.Pick), and renders again
(OUT/views/new-<view>.png). The placement and the hidden materials are the ones in houses-unity.json.
"""
import json
import math
import pathlib
import sys

import bpy
import bmesh
from mathutils import Vector

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import preview  # noqa: E402
import placement  # noqa: E402

REPO = HERE.parents[3]
TD = REPO / 'unity/SpaceDragon/Assets/SpaceDragon/TownDrive'
DATA = TD / 'Data/town-drive-v001.json'
SWITCH = REPO / 'assets/game/houses/v1/houses-unity.json'


def to_blender(x, z):
    """Unity world (x, z) -> Blender world after the glTF importers: both negate."""
    return Vector((-x, -z, 0))


def import_town():
    bpy.ops.import_scene.gltf(filepath=str(TD / 'Imported/Meshes/home-neighborhood.glb'))
    for glb in sorted((TD / 'Imported/Meshes').glob('road-chunk-*.glb')):
        bpy.ops.import_scene.gltf(filepath=str(glb))
    for glb in sorted((TD / 'Imported/Meshes').glob('junction.*.glb')):
        bpy.ops.import_scene.gltf(filepath=str(glb))
    bpy.ops.import_scene.gltf(filepath=str(TD / 'Imported/Meshes/terrain.glb'))


def strip_old_houses(keep, under, near=None, lots=()):
    removed = 0
    anchors = [to_blender(l['x'], l['z']) for l in lots]
    for ob in list(bpy.data.objects):
        if ob.type != 'MESH' or not any(p.name.startswith(under) for p in [ob] + list(_parents(ob))):
            continue
        me = ob.data
        idx = {i for i, m in enumerate(me.materials) if not (m and any(k in m.name for k in keep))}
        prox = {i for i, m in enumerate(me.materials) if near and m and any(k in m.name for k in near['materials'])}
        if not idx and not prox:
            continue
        bm = bmesh.new(); bm.from_mesh(me)
        mw = ob.matrix_world
        def close(f):
            c = mw @ f.calc_center_median()
            return any((c.x - a.x) ** 2 + (c.y - a.y) ** 2 < near['radius'] ** 2 for a in anchors)
        faces = [f for f in bm.faces if f.material_index in idx or (f.material_index in prox and close(f))]
        removed += len(faces)
        bmesh.ops.delete(bm, geom=faces, context='FACES')
        bm.to_mesh(me); bm.free()
    return removed


def _parents(ob):
    while ob.parent:
        ob = ob.parent
        yield ob


def place_houses(houses_blend, lots, facts):
    with bpy.data.libraries.load(str(houses_blend)) as (src, dst):
        dst.objects = [n for n in src.objects if n.endswith('.LOD0')]
    meshes = {ob.name.split('.')[1]: ob for ob in dst.objects}
    placed = []
    for i, lot in enumerate(lots):
        pick = placement.pick(lot, facts, i, lots)
        src = meshes[pick['variant']]
        ob = src.copy()
        ob.data = recolor(src.data, pick['palette'], facts, pick['roofTint'], next(v['roof'] for v in facts['variants'] if v['name'] == pick['variant']))
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = None
        ob.location = to_blender(lot['x'], lot['z']) + Vector((0, 0, json.loads(SWITCH.read_text())['groundLift']))
        ob.rotation_euler = (0, 0, -lot['yaw'])
        ob.scale = (pick['scaleX'], pick['scaleZ'], 1)
        placed.append(pick)
    return placed


_tinted = {}


def recolor(mesh, palette, facts, tint=0, roof='barrel'):
    """The same palette swap the Unity importer makes, by material name (houses-unity.json paletteSlots)."""
    key = (mesh.name, palette, tint)
    if key in _tinted:
        return _tinted[key]
    slots = {s['material']: (s['colour'], s['factor']) for s in json.loads(SWITCH.read_text())['paletteSlots']}
    pal = facts['palettes'][palette]
    me = mesh.copy()
    for i, m in enumerate(me.materials):
        base = m.name.split('.0')[0] if m.name.count('.') > 1 else m.name
        if base in ('house.roof', 'house.roof-cap'):
            cs = next(r['colours'] for r in facts['roofTints'] if r['roof'] == roof)
            c = tuple(cs[3 * tint:3 * tint + 3])
        else:
            slot = next((v for k, v in slots.items() if base == k), None)
            if not slot:
                continue
            colour, factor = slot
            c = tuple(min(1, x * factor) for x in pal[colour])
        mm = m.copy()
        for n in mm.node_tree.nodes:
            if n.type == 'MIX' and n.blend_type == 'MULTIPLY':
                n.inputs['B'].default_value = (*c, 1)
            elif n.type == 'BSDF_PRINCIPLED' and not n.inputs['Base Color'].is_linked:
                n.inputs['Base Color'].default_value = (*c, 1)
        me.materials[i] = mm
    _tinted[key] = me
    return me


def hide_near_proxy(eye, reach=125.0):
    """In the game the distant proxy only shows beyond 125 m (manifest lod.developmentNear); Blender draws every level
    at once, which lays black copies over the yards. Hide its faces within reach of the camera in both pictures."""
    gone = 0
    for ob in list(bpy.data.objects):
        if ob.type != 'MESH':
            continue
        me = ob.data
        idx = {i for i, m in enumerate(me.materials) if m and 'distant-buildings' in m.name}
        if not idx:
            continue
        bm = bmesh.new(); bm.from_mesh(me)
        mw = ob.matrix_world
        faces = [f for f in bm.faces if f.material_index in idx and ((mw @ f.calc_center_median()) - eye).length < reach]
        gone += len(faces)
        bmesh.ops.delete(bm, geom=faces, context='FACES')
        bm.to_mesh(me); bm.free()
    return gone


def views(lots):
    """Driver's-eye cameras beside clusters of lots: from the lot, out past the front yard to the lane."""
    out = {}
    for name, idx, along in (('court', 0, 9.0), ('row', 6, -12.0), ('turn', 20, 14.0), ('far', 40, 10.0)):
        lot = lots[min(idx, len(lots) - 1)]
        c, s = math.cos(lot['yaw']), math.sin(lot['yaw'])
        front = Vector((-s, -c))            # Unity: house-local -Z
        side = Vector((c, -s))              # Unity: house-local +X
        base = Vector((lot['x'], lot['z']))
        eye = base + front * (6.1 + 7.6 + 4.5) + side * along
        look = base + front * 2 - side * along * .15
        out[name] = (to_blender(*eye) + Vector((0, 0, 1.3)), to_blender(*look) + Vector((0, 0, 2.2)))
    return out


def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    samples, only = 32, None
    if '--samples' in args:
        i = args.index('--samples'); samples = int(args[i + 1]); del args[i:i + 2]
    if '--views' in args:
        i = args.index('--views'); only = args[i + 1].split(','); del args[i:i + 2]
    out = pathlib.Path(args[0])
    vdir = out / 'views'; vdir.mkdir(parents=True, exist_ok=True)
    facts = json.loads((out / 'houses.json').read_text())
    unity = json.loads(SWITCH.read_text())
    lots = json.loads(DATA.read_text())['context']['lots']
    cams = views(lots)
    for stage in ('old', 'new'):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        import_town()
        preview.world()
        bpy.context.scene.cycles.samples = samples
        if stage == 'new':
            n = strip_old_houses(unity['keepMaterials'], unity['stripUnder'], unity['stripNearLots'], lots)
            placed = place_houses(out / 'houses.blend', lots, facts)
            preview.cull_backfaces()
            print(f'removed {n} old house faces, placed {len(placed)} houses')
            (out / 'placement.json').write_text(json.dumps(placed, indent=1))
        for name, (eye, look) in cams.items():
            if only and name not in only:
                continue
            hide_near_proxy(eye)
            preview.camera(eye, look, lens=20)
            preview.render(vdir / f'{stage}-{name}.png')


if __name__ == '__main__':
    main()
