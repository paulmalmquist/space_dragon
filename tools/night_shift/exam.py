"""Build ten calibration pairs in a scratch directory.

    python tools/night_shift/exam.py OUTPUT

Original test scenes only. Cases 01–04 reconstruct recorded preferences, not
historical screenshots or an assertion that Paul chose these specific renders.
Keep key.json and the file order away from readers. Shuffle identifiers before
showing either presentation. Never put these scenes in the game.
"""
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import sys

# Each entry names the preferred file, not its eventual left/right position.
CASES = {
    # docs/decisions/2026-10-31-near-orbit-dragon-art.md (SD-078)
    "01": ("b", "View from a ship skimming a planet's upper atmosphere."),
    # docs/decisions/2026-10-30-town-drive-lived-in-streets.md (SD-057)
    "02": ("a", "A white minivan for the town drive."),
    # docs/decisions/2026-10-30-asteroids-mechanical-crash.md (SD-053)
    # and ideas/INBOX.md, 2026-10-31 SD-078, positive feedback on the rocks.
    "03": ("a", "A natural rocky asteroid seen at close range."),
    # docs/decisions/2026-11-01-town-drive-reference-road-assets.md (SD-074)
    "04": ("b", "A straight stretch of asphalt where yellow divider paint is required."),
    "05": ("b", "A four-legged side table, ready to stand on its own."),
    "06": ("a", "A woven seat pad in focus. The individual yarns should be visible."),
    "07": ("b", "A normal mouse beside a desktop keyboard, both full size."),
    "08": ("a", "A soft cushion in plain, naturally creased fabric."),
    "09": ("tie", "A pair of stacked books. Judge visible differences only."),
    "10": ("b", "A new table from the same set as the two outer tables."),
}


def setup(width, target=(0, 0, .65), offset=(3.4, -7, 3), space=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 10
    scene.cycles.max_bounces = 2
    scene.cycles.use_denoising = False
    scene.cycles.use_adaptive_sampling = False
    scene.render.resolution_percentage = 100
    scene.render.resolution_x, scene.render.resolution_y = 432, 300
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 94
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.color = (.004, .006, .015) if space else (.36, .4, .46)
    bpy.ops.object.camera_add(location=Vector(target) + Vector(offset))
    cam = scene.camera = bpy.context.object
    cam.rotation_euler = (-Vector(offset)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = width
    bpy.ops.object.light_add(type='AREA', location=(-4, -3, 6))
    light = bpy.context.object
    light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()
    light.data.energy = 1050
    light.data.shape = 'DISK'
    light.data.size = 3
    if not space:
        box((0, 0, -.1), (100, 100, .2), (.51, .47, .4), 0)


def paint(color):
    obj = bpy.context.object
    material = bpy.data.materials.new('Surface')
    material.use_nodes = True
    material.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*color, 1)
    obj.data.materials.append(material)
    return obj


def box(at, size, color, radius=.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at)
    obj = paint(color)
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if radius:
        bevel = obj.modifiers.new('Corners', 'BEVEL')
        bevel.width, bevel.segments = radius, 5
    return obj


wood = (.36, .14, .058)
ink = (.012, .019, .028)
teal = (.04, .22, .25)


def table(x, color, broken=False):
    box((x, 0, 1.02), (1.55, 1.12, .13), color)
    for dx in (-.63, .63):
        for y in (-.43, .43):
            if not (broken and dx > 0 and y < 0):
                box((x + dx, y, .48), (.13, .13, .96), color, .01)


def cushion(woven=False, blurred=False, ridges=False):
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=192, y_subdivisions=96)
    pad = paint(teal)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.extrude_region_move(TRANSFORM_OT_translate={"value": (0, 0, 1)})
    bpy.ops.object.mode_set(mode='OBJECT')
    for v in pad.data.vertices:
        x, y = v.co.x, v.co.y
        fold = .036 * math.sin(x*40) if ridges else (
            .015*math.sin(17*x + y) + .01*math.sin(x*39 + y*4)) * abs(y)**5
        v.co = (1.4*x*(1-.07*y**8), y*(1-.07*x**8),
                (.34 + .14*(1-x**4)*(1-y**4) + fold) * v.co.z)
    edge = pad.modifiers.new('Seams', 'BEVEL')
    edge.width, edge.segments = .055, 4
    if woven:
        # Two bandwidths of the same yarn pattern, independent of camera focus.
        y, x = np.mgrid[:512, :512]
        bands = .45 + .16*np.cos(y*.075) + .25*np.sin((x+y)*.55) * np.cos((x-y)*.38)
        if blurred:
            f = np.fft.fftfreq(512)**2
            bands = np.fft.ifft2(np.fft.fft2(bands) * np.exp(-900*(f[:, None]+f))).real
        image = bpy.data.images.new('Weave', 512, 512)
        rgba = np.stack([bands*.48, bands*.93, bands, np.ones_like(x)], axis=-1)
        image.pixels.foreach_set(rgba.astype('f').ravel())
        tree = pad.data.materials[0].node_tree
        tex = tree.nodes.new('ShaderNodeTexImage')
        tex.image = image
        tree.links.new(tex.outputs[0], tree.nodes['Principled BSDF'].inputs['Base Color'])


def compose(case, preferred):
    if case == '01':
        setup(5, (0, 0, 0), (0, -12, 0), True)
        radius = 5.5 if preferred else .65
        bpy.ops.mesh.primitive_uv_sphere_add(segments=128, ring_count=80, radius=radius,
                                             location=(.35, 0, .35-radius))
        paint((.06, .4, .87))
        bpy.ops.object.shade_smooth()
        rng = np.random.default_rng(9)
        for x, z in rng.uniform((-2.5, -1.73), (2.5, 1.73), (65, 2)):
            box((x, 8, z), (.018, .02, .018), (.95, .95, .99), 0)
    elif case == '02':
        setup(6.3, (0, 0, .94))
        shell = (.92, .94, .96) if preferred else (.64, .015, .01)
        box((0, 0, .74), (4.8, 1.9, .94), shell, .22)
        box((.33, 0, 1.39), (4, 1.84, .91), shell, .32)
        box((.32, 0, 1.43), (4.08, 1.86, .6), ink, .26)
        for x in (-.51, .8, 2.11):
            box((x, 0, 1.5), (.12, 1.87, .64), shell)
        for x in (-1.5, 1.5):
            for y in (-.89, .89):
                for r, depth, color in ((.4, .24, ink), (.24, .26, (.4, .41, .42))):
                    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth,
                        location=(x, y, .4), rotation=(math.pi/2, 0, 0))
                    paint(color)
    elif case == '03':
        setup(3.7, (0, 0, 0), space=True)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=6 if preferred else 2)
        rock = paint((.35, .29, .24))
        if preferred:
            for v in rock.data.vertices:
                v.co *= 1 + .45 * noise.fractal(v.co * 1.8, 1, 2, 6, noise_basis='PERLIN_NEW')
        rock.scale = (1.14, .9, .83)
    elif case == '04':
        setup(5, (0, 0, 0), (.2, -4, 5))
        box((0, 0, .025), (4.4, 20, .05), (.063, .069, .075), 0)
        for side in (-1, 1):
            for i in range(-14, 15):
                x = side*.124 + (0 if preferred else .34*math.sin(i*.69))
                box((x, i*.2, .052), (.122, .201, .004), (.98, .6, .006), 0)
    elif case == '05':
        setup(2.6, (0, 0, .58))
        table(0, wood, broken=not preferred)
    elif case in ('06', '08'):
        setup(3.9, (0, 0, .25), (2, -5, 3.7))
        cushion(woven=case == '06', blurred=not preferred, ridges=case == '08' and not preferred)
    elif case == '07':
        setup(4, (0, 0, .08), (.2, -4, 6))
        box((-.64, 0, .058), (2.34, .84, .116), ink)
        for x in range(14):
            for y in range(5):
                box((-1.68+.16*x, -.32+.16*y, .13), (.14, .14, .08), (.22, .24, .25), .022)
        bpy.ops.mesh.primitive_uv_sphere_add(location=(1.15, 0, .09))
        mouse = paint((.88, .85, .82))
        mouse.scale = (.16, .29, .115) if preferred else (.59, 1, .37)
        box((1.15, .1 if preferred else .34, .2 if preferred else .45),
            (.032, .084, .026) if preferred else (.11, .29, .09), ink)
    elif case == '09':
        setup(2.3, (0, 0, .21))
        for z, color in ((0, wood), (.2, teal)):
            box((0, 0, z+.1), (1.24, .88, .16), (.96, .88, .68))
            for dz in (.01, .19):
                box((0, 0, z+dz), (1.3, .92, .02), color)
    elif case == '10':
        setup(6.5, (0, 0, .6), (1, -7, 3))
        for x in (-1.93, 0, 1.93):
            table(x, wood if preferred or x else teal)
    else:
        raise ValueError(case)


def strip_comments(path):
    # Blender writes timestamps in JPEG COM markers. Drop these before hashing
    # or blinding the pair, leaving the compressed pixels entirely untouched.
    data = path.read_bytes()
    pos = 2
    clean = bytearray(data[:pos])
    while data[pos:pos+2] != b'\xff\xda':
        size = int.from_bytes(data[pos+2:pos+4], 'big')
        if data[pos:pos+1] != b'\xff' or size < 2:
            raise ValueError(f'Unexpected JPEG marker in {path}')
        end = pos + size + 2
        if data[pos+1] != 0xfe:
            clean.extend(data[pos:end])
        pos = end
    path.write_bytes(clean + data[pos:])


def render(root):
    for case, (answer, _) in CASES.items():
        folder = root / case
        folder.mkdir(parents=True, exist_ok=True)
        for side in ('a', 'b'):
            path = folder / (side + '.jpg')
            if answer == 'tie' and side == 'b':
                shutil.copyfile(folder / 'a.jpg', path)
                continue
            compose(case, answer == side)
            bpy.context.scene.render.filepath = str(path)
            bpy.ops.render.render(write_still=True)
            strip_comments(path)


if __name__ == '__main__':
    if '--' in sys.argv:
        import bpy
        import numpy as np
        from mathutils import Vector, noise
        render(Path(sys.argv[-1]))
    else:
        output = Path(sys.argv[1]).resolve()
        subprocess.run([os.environ.get('BLENDER', 'blender'), '-b', '--factory-startup',
                        '-t', '4', '--python-exit-code', '1', '--python', __file__,
                        '--', str(output)], check=True, stdout=subprocess.DEVNULL)
        for index, name in enumerate(('key', 'questions')):
            payload = {case: data[index] for case, data in CASES.items()}
            (output / (name + '.json')).write_text(json.dumps(payload, indent=2) + '\n',
                                                  encoding='utf-8')
