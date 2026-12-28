"""Photograph the street houses the way the minivan sees them, and the old box at the same lot beside them.

    python3 assets/source/houses/v1/preview.py OUT [names...] [--old] [--samples N]

Needs OUT from houses.py. Writes OUT/views/<name>-street.png (driver's eye, 1.3 m up, from the lane),
OUT/views/<name>-close.png (walking past), and with --old, OUT/views/old-<lot>-street.png from the code-made
house at the same place in home-neighborhood.glb, so the screenshot judge and the blind readers see one camera.
Cycles on the CPU. Light: the game's own daylight.hdr and a sun at about 45 degrees.
"""
import math
import pathlib
import sys

import bpy
from mathutils import Vector

REPO = pathlib.Path(__file__).resolve().parents[4]
HDR = REPO / 'unity/SpaceDragon/Assets/SpaceDragon/Imported/daylight.hdr'
NEIGH = REPO / 'unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Meshes/home-neighborhood.glb'


def world(sun_az=210, sun_el=44):
    sc = bpy.context.scene
    w = bpy.data.worlds.new('sky'); sc.world = w; w.use_nodes = True
    nt = w.node_tree
    env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(str(HDR))
    bg = nt.nodes['Background']; bg.inputs['Strength'].default_value = .75
    nt.links.new(env.outputs['Color'], bg.inputs['Color'])
    sun = bpy.data.lights.new('sun', 'SUN'); sun.energy = 3.4; sun.angle = math.radians(.6); sun.color = (1, .95, .87)
    so = bpy.data.objects.new('sun', sun); sc.collection.objects.link(so)
    so.rotation_euler = (math.radians(90 - sun_el), 0, math.radians(sun_az))
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.render.resolution_x, sc.render.resolution_y = 960, 540
    sc.view_settings.view_transform = 'AgX' if 'AgX' in [t.identifier for t in type(sc.view_settings).bl_rna.properties['view_transform'].enum_items] else 'Filmic'
    sc.view_settings.look = 'None'
    try:
        sc.cycles.use_denoising = True
    except Exception:
        pass


def cull_backfaces(prefix='house.'):
    """Unity draws only the front of a one-sided material. Make Cycles do the same for the houses' materials,
    so a face turned the wrong way shows as a hole here, as it would in the game."""
    for m in bpy.data.materials:
        if not m.name.startswith(prefix) or not m.use_backface_culling or not m.node_tree:
            continue
        nt = m.node_tree
        out = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if out is None or not out.inputs['Surface'].links:
            continue
        shader = out.inputs['Surface'].links[0].from_socket
        geo = nt.nodes.new('ShaderNodeNewGeometry')
        clear = nt.nodes.new('ShaderNodeBsdfTransparent')
        mix = nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(geo.outputs['Backfacing'], mix.inputs['Fac'])
        nt.links.new(shader, mix.inputs[1])
        nt.links.new(clear.outputs['BSDF'], mix.inputs[2])
        nt.links.new(mix.outputs['Shader'], out.inputs['Surface'])


def flat(name, color, rough=.9):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Roughness'].default_value = rough
    return m


def plane(name, x0, y0, x1, y1, z, mat):
    me = bpy.data.meshes.new(name)
    me.from_pydata([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [], [(0, 1, 2, 3)])
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    return ob


def grass_mat():
    m = bpy.data.materials.new('grass'); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes['Principled BSDF']
    n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 3.
    ramp = nt.nodes.new('ShaderNodeValToRGB')
    ramp.color_ramp.elements[0].color = (.07, .13, .035, 1); ramp.color_ramp.elements[1].color = (.13, .19, .05, 1)
    nt.links.new(n.outputs['Fac'], ramp.inputs['Fac']); nt.links.new(ramp.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = .95
    return m


def street_set(W, D, y_street):
    """The lot in Blender axes after the house's 180 degree turn: the street lies towards +Y."""
    g = grass_mat()
    plane('lawn', -60, -40, 60, 60, -.01, g)
    road = flat('asphalt', (.11, .11, .11), .85)
    walk = flat('walk', (.55, .54, .51), .9)
    drive = flat('drive', (.62, .61, .58), .9)
    plane('road', -60, y_street + 2.5, 60, y_street + 10.5, .0, road)
    plane('sidewalk', -60, y_street, 60, y_street + 1.5, .005, walk)
    gx = -.27 * W  # garage at -x in Blender after the turn
    plane('driveway', gx - 2.7, D / 2, gx + 2.7, y_street + 2.5, .004, drive)
    plane('walkway', .29 * W - .6, D / 2, .29 * W + .6, y_street, .004, walk)


def camera(loc, look, lens=22):
    cd = bpy.data.cameras.new('cam'); cd.lens = lens
    cam = bpy.data.objects.new('cam', cd); bpy.context.scene.collection.objects.link(cam)
    cam.location = loc
    d = Vector(look) - Vector(loc)
    cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.camera = cam
    return cam


def render(path):
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def new_house(out, name, samples):
    bpy.ops.wm.open_mainfile(filepath=str(out / 'houses.blend'))
    for ob in list(bpy.data.objects):
        keep = ob.name == 'house.' + name or ob.name == f'house.{name}.LOD0'
        if not keep:
            bpy.data.objects.remove(ob)
    root = bpy.data.objects['house.' + name]
    root.location = (0, 0, 0)
    root.rotation_euler = (0, 0, 0)
    import json
    facts = json.loads((out / 'houses.json').read_text())
    v = next(x for x in facts['variants'] if x['name'] == name)
    W, D = v['width'], v['depth']
    world()
    cull_backfaces()
    bpy.context.scene.cycles.samples = samples
    y_st = D / 2 + 7.6
    street_set(W, D, y_st)
    return W, D, y_st


def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    samples = 48
    if '--samples' in args:
        i = args.index('--samples'); samples = int(args[i + 1]); del args[i:i + 2]
    out = pathlib.Path(args[0])
    names = [a for a in args[1:] if not a.startswith('--')]
    views = out / 'views'; views.mkdir(parents=True, exist_ok=True)
    import json
    facts = json.loads((out / 'houses.json').read_text())
    names = names or [v['name'] for v in facts['variants']]
    for name in names:
        W, D, y_st = new_house(out, name, samples)
        # driver's eye in the near lane, a little past the lot, looking back at three-quarters
        camera((W * .9, y_st + 4.5, 1.3), (0, 0, 2.2), lens=20)
        render(views / f'{name}-street.png')
        camera((-W * .35, y_st + 1.0, 1.6), (-W * .1, 0, 2.0), lens=18)
        render(views / f'{name}-close.png')


if __name__ == '__main__':
    main()
