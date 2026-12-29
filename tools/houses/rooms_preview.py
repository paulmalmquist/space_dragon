"""Photograph a few windows of the street houses up close, from two places a step apart, so the room behind
each window can be judged (VIS-05) and its movement against the window frame seen.

    python3 tools/houses/rooms_preview.py OUT [names...] [--samples N]

OUT is a houses.py output folder (it reads OUT/houses.blend). Writes OUT/rooms/<name>-w<k>-<left|right>.png.
Same light as preview.py: the game's daylight.hdr and a sun at about 45 degrees, Cycles on the CPU.
Cycles closes each room off the way a sealed box would, darker than Unity, which lights the inside with the scene's
ambient light and no occlusion. So each photographed window gets a weak point light 1.4 m inside (25 W, the same
for the old dark card and the new room), standing in for that ambient light and the house's other windows.
"""
import importlib.util
import math
import pathlib
import sys

import bpy
from mathutils import Vector

REPO = pathlib.Path(__file__).resolve().parents[2]


def main(argv):
    samples = 24
    if '--samples' in argv:
        i = argv.index('--samples'); samples = int(argv[i + 1]); del argv[i:i + 2]
    out = pathlib.Path(argv[0])
    names = argv[1:] or ['c0', 'c3', 's0']
    spec = importlib.util.spec_from_file_location('preview', REPO / 'assets/source/houses/v1/preview.py')
    pv = importlib.util.module_from_spec(spec); spec.loader.exec_module(pv)
    bpy.ops.wm.open_mainfile(filepath=str(out / 'houses.blend'))
    pv.world()
    sc = bpy.context.scene
    sc.cycles.samples = samples
    sc.render.resolution_x, sc.render.resolution_y = 800, 600
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 32
    (out / 'rooms').mkdir(exist_ok=True)
    for name in names:
        for ob in bpy.data.objects:
            if ob.type == 'MESH':
                ob.hide_render = not ob.name.startswith(f'house.{name}.LOD0')
        ob = bpy.data.objects[f'house.{name}.LOD0']
        mw = ob.matrix_world
        me = ob.data
        idx = [i for i, m in enumerate(me.materials) if m and m.name.startswith('house.blinds')]
        wins = []
        for p in me.polygons:
            if p.material_index in idx:
                c = mw @ p.center
                n = (mw.to_3x3() @ p.normal).normalized()
                if c.z < 3:
                    wins.append((c, n))
        # the blinds face the street side; a window seen from outside has its blinds' front towards the viewer
        wins.sort(key=lambda w: (round(w[1].x, 1), round(w[1].y, 1), w[0].x))
        picked = wins[::max(1, len(wins) // 3)][:3]
        for k, (c, n) in enumerate(picked):
            out_dir = n if n.dot(c - (mw @ Vector((0, 0, 0)))) > 0 else -n
            side = Vector((0, 0, 1)).cross(out_dir).normalized()
            fill = bpy.data.objects.new(f'fill{k}', bpy.data.lights.new(f'fill{k}', 'POINT'))
            fill.data.energy = 25; fill.data.color = (1, .93, .84); fill.data.shadow_soft_size = .4
            fill.location = c - out_dir * 1.4 + Vector((0, 0, .3)); sc.collection.objects.link(fill)
            for tag, s in (('left', -1.2), ('right', 1.2)):
                eye = c + out_dir * 3.6 + side * s
                eye.z = 1.6
                cam.location = eye
                cam.rotation_euler = (c - eye).to_track_quat('-Z', 'Y').to_euler()
                sc.render.filepath = str(out / 'rooms' / f'{name}-w{k}-{tag}.png')
                bpy.ops.render.render(write_still=True)
                print('wrote', sc.render.filepath)
            bpy.data.objects.remove(fill)


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    main(argv)
