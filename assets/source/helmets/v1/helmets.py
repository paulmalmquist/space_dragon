"""Five family helmets (SD-163): one sleek family, set apart by colour and one detail each.

    blender -b --factory-startup --python-exit-code 1 -P assets/source/helmets/v1/helmets.py -- OUT [paul maria ...]

Writes OUT/<member>.glb, four views each in OUT/views/<member>-<view>.png, OUT/lineup.png with all five side by
side, and OUT/facts.json with triangle counts and sizes. Built from nothing every time: no scans, no downloads.

Paul's words, December 27: "Put helmets on everyone (more daft punk than power ranger looking)". So: a smooth
one-piece shell and a dark wraparound visor, no sculpted mouth, fins or crest. These are original shapes. No
real act's visor cut, colour scheme or logo is copied, and nothing on them can be read.

Placeholders, not likenesses: each helmet sits empty on the floor. Lyla's suit colour is OPEN, so hers is a
neutral pearl. Helmets are part of the suits, which are on Paul's protected list: none of this switches on in
the game until Paul has seen it (docs/plans/HELMETS_BRIEF.md).

Metres. Blender's -Y is the front, which is Unity's +Z after the glTF export.
"""
import json
import math
import pathlib
import sys

import bmesh
import bpy
from mathutils import Vector

ORDER = ('paul', 'maria', 'luke', 'luna', 'lyla')
# Half-width, half-depth, half-height of a grown-up's helmet; children's are scaled down, never reshaped.
ADULT = (0.124, 0.148, 0.172)
SCALE = {'paul': 1.0, 'maria': .96, 'luke': .88, 'luna': .84, 'lyla': .84}
# Linear RGB. Paul black with red trim (SD-092); Maria purple and Luna pink (confirmed); Luke red, blue and gold
# (the v0.1 candidate, not locked); Lyla pearl (placeholder, her colour is OPEN).
SHELL = {'paul': (.012, .012, .014), 'maria': (.20, .06, .42), 'luke': (.34, .01, .015), 'luna': (.80, .25, .45), 'lyla': (.78, .78, .80)}
VISOR_TINT = {'paul': (.05, .008, .008), 'maria': (.03, .02, .06), 'luke': (.01, .02, .05), 'luna': (.05, .02, .04), 'lyla': (.02, .03, .035)}
# Turn and tilt in degrees. A product-shot height, high enough to see the floor meet the shell all round.
VIEWS = {'front': (0, 18), 'three-quarter': (-38, 20), 'side': (90, 18), 'back': (150, 22)}
SEGMENTS, RINGS = 56, 28
NECK = -.66            # the neck opening, in unit-sphere height
VISOR = (-.46, .34)    # bottom and top of the visor at the front, in unit-sphere height
WRAP = 1.72            # how far the visor wraps round each side from the front, in radians


def shape(v, size):
    """Unit sphere to helmet: a little narrower at the jaw with the chin brought forward, and a crown that's
    slightly flatter than an egg's, so it reads as a helmet and not a ball."""
    x, y, z = v
    jaw, crown = max(0.0, -z), max(0.0, z)
    x *= (1 - .16 * jaw) * (1 - .05 * crown)
    y = y * (1 - .05 * jaw) - .07 * jaw * (1 if y < 0 else 0)
    z *= 1 - .07 * crown * crown
    return Vector((x * size[0], y * size[1], z * size[2]))


def visor_edges(angle):
    """The visor is a face window, not a stripe: tallest at the front, narrowing as it wraps to the sides."""
    side = min(1.0, abs(angle) / WRAP)
    return VISOR[0] + .16 * side * side, VISOR[1] - .10 * side * side


def band(name, size, reach, lower, upper, grow, mat, thickness, across=72, up=10):
    """A strip of the helmet's surface between two curves of height, built on its own grid so its edges are
    smooth curves instead of the sphere's stair steps. `reach` is how far it wraps each side of the front."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rows = []
    for i in range(across + 1):
        a = -reach + 2 * reach * i / across
        lo, hi = lower(a), upper(a)
        row = []
        for j in range(up + 1):
            z = lo + (hi - lo) * j / up
            r = math.sqrt(max(0.0, 1 - z * z))
            row.append(bm.verts.new(shape(Vector((math.sin(a) * r, -math.cos(a) * r, z)), size) * grow))
        rows.append(row)
    for i in range(across):
        for j in range(up):
            bm.faces.new((rows[i][j], rows[i + 1][j], rows[i + 1][j + 1], rows[i][j + 1]))   # wound to face outward
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    solid = obj.modifiers.new('thickness', 'SOLIDIFY')
    solid.thickness, solid.offset = thickness, -1
    return obj


def material(name, colour, metallic=0.0, rough=.2, coat=1.0, emit=None, strength=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*colour, 1)
    p.inputs['Metallic'].default_value = metallic
    p.inputs['Roughness'].default_value = rough
    p.inputs['Coat Weight'].default_value = coat
    p.inputs['Coat Roughness'].default_value = .05
    if emit:
        p.inputs['Emission Color'].default_value = (*emit, 1)
        p.inputs['Emission Strength'].default_value = strength
    return m


def region(name, size, keep, grow, mat, thickness):
    """A piece of the helmet's surface: the faces `keep` likes, pushed out by `grow`, smooth, with thickness."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=SEGMENTS, v_segments=RINGS, radius=1)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if not keep(f.calc_center_median())], context='FACES')
    for v in bm.verts:
        v.co = shape(v.co, size) * grow
    bm.to_mesh(mesh)
    bm.free()
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    solid = obj.modifiers.new('thickness', 'SOLIDIFY')
    solid.thickness, solid.offset = thickness, -1
    return obj


def around(c):
    """Angle round the head from the front, in radians."""
    return math.atan2(c.x, -c.y)


def ring(name, radius_x, radius_y, height, tube, mat):
    bpy.ops.mesh.primitive_torus_add(major_radius=1, minor_radius=tube, major_segments=48, minor_segments=8, location=(0, 0, height))
    obj = bpy.context.active_object
    obj.name = obj.data.name = name
    obj.scale = (radius_x, radius_y, 1)
    bpy.ops.object.transform_apply(scale=True)
    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.materials.append(mat)
    return obj


def build(member):
    s = SCALE[member]
    size = tuple(a * s for a in ADULT)
    shell = material(member + '.shell', SHELL[member], metallic=.35 if member in ('paul', 'lyla') else .1, rough=.22)
    visor = material(member + '.visor', VISOR_TINT[member], metallic=1.0, rough=.05, coat=1.0)
    parts = [
        region(member + '.shell', size, lambda c: c.z > NECK, 1.0, shell, .006 * s),
        band(member + '.visor', size, WRAP, lambda a: visor_edges(a)[0], lambda a: visor_edges(a)[1], 1.012, visor, .004 * s),
    ]
    neck_z, neck_r = NECK * size[2] + .004, math.sqrt(1 - NECK * NECK)
    trim = None
    if member == 'paul':
        trim = material('paul.trim', (.05, 0, 0), emit=(1, 0, 0), strength=2.5)
        parts.append(band('paul.brow', size, WRAP - .08, lambda a: visor_edges(a)[1] + .01, lambda a: visor_edges(a)[1] + .03, 1.016, trim, .002, up=2))
    elif member == 'maria':
        # A soft glow: the collar sits at the neck, and a bright one would light whatever is under it.
        trim = material('maria.trim', (.6, .5, .9), emit=(.78, .65, 1), strength=1.5)
        parts.append(ring('maria.collar', neck_r * size[0] * .9, neck_r * size[1] * .9, neck_z, .007, trim))
    elif member == 'luke':
        trim = material('luke.gold', (.9, .62, .2), metallic=1.0, rough=.18)
        parts.append(ring('luke.collar', neck_r * size[0] * .92, neck_r * size[1] * .92, neck_z, .009 * s, trim))
        blue = material('luke.blue', (.02, .06, .32), metallic=.1, rough=.22)
        parts.append(region('luke.jaw', size, lambda c: NECK < c.z < VISOR[0] - .02, 1.004, blue, .003))
    elif member == 'luna':
        trim = material('luna.pods', (.95, .62, .78), metallic=.05, rough=.25)
        for side in (-1, 1):
            bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1, location=(side * size[0] * .98, 0, .02 * s))
            pod = bpy.context.active_object
            pod.name = pod.data.name = 'luna.pod.' + ('left' if side < 0 else 'right')
            pod.scale = (.018 * s, .045 * s, .05 * s)
            bpy.ops.object.transform_apply(scale=True)
            for p in pod.data.polygons:
                p.use_smooth = True
            pod.data.materials.append(trim)
            parts.append(pod)
    elif member == 'lyla':
        trim = material('lyla.scan', (.5, .55, .6), emit=(.85, .95, 1), strength=3)
        parts.append(band('lyla.brow', size, .9, lambda a: visor_edges(a)[1] + .06, lambda a: visor_edges(a)[1] + .08, 1.014, trim, .002, up=2))
    # Sit it on the floor on its neck opening.
    bpy.context.view_layer.update()
    low = min((o.matrix_world @ Vector(c)).z for o in parts for c in o.bound_box)
    for o in parts:
        o.location.z -= low
    return parts


def triangles(objects):
    graph = bpy.context.evaluated_depsgraph_get()
    total = 0
    for o in objects:
        mesh = o.evaluated_get(graph).to_mesh()
        mesh.calc_loop_triangles()
        total += len(mesh.loop_triangles)
        o.evaluated_get(graph).to_mesh_clear()
    return total


def bounds(objects):
    bpy.context.view_layer.update()
    corners = [o.matrix_world @ Vector(c) for o in objects for c in o.bound_box]
    return Vector([min(c[i] for c in corners) for i in range(3)]), Vector([max(c[i] for c in corners) for i in range(3)])


def stage():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 64
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 600, 480
    scene.view_settings.view_transform = 'AgX'
    world = bpy.data.worlds.new('sky')
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (.42, .46, .52, 1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value = .8
    scene.world = world
    # Big enough that its far edge sits above every view, so the only edge on the floor is the helmet's own.
    bpy.ops.mesh.primitive_plane_add(size=400, location=(0, 0, 0))
    floor = bpy.context.active_object
    floor.name = 'floor'
    # A charcoal studio floor: the pale helmets need the contrast, and every shadow reads against it.
    floor.data.materials.append(material('floor', (.11, .11, .115), rough=.55, coat=0))
    # A big soft light overhead, as in a product studio: the shell's shadow pools under it all the way round,
    # so the helmet sits on the floor from every side instead of only where a low sun throws its shadow.
    bpy.ops.object.light_add(type='AREA', location=(0, 0, 1.6))
    top = bpy.context.active_object
    top.name = 'top'
    top.data.energy, top.data.size = 120, 1.0
    # The key light moves with the camera, 40 degrees to its left and above, as a product photographer would
    # set it for every shot, so the back of a helmet is lit the way its front is.
    bpy.ops.object.light_add(type='AREA')
    key = bpy.context.active_object
    key.name = 'key'
    key.data.energy, key.data.size = 110, 1.2
    # A weak fill on the other side, also moving with the camera: the plain back of a dark shell otherwise
    # goes flat (Maria's back view scored 44.1 on lighting against the 45 floor). Weak enough to keep the shape.
    bpy.ops.object.light_add(type='AREA')
    fill = bpy.context.active_object
    fill.name = 'fill'
    fill.data.energy, fill.data.size = 35, 1.6
    bpy.ops.object.camera_add()
    camera = bpy.context.active_object
    camera.data.lens = 70
    scene.camera = camera
    return camera, floor


def light_for(centre, turn):
    key = bpy.data.objects['key']
    t, e = math.radians(turn - 40), math.radians(42)
    key.location = centre + Vector((math.sin(t) * math.cos(e), -math.cos(t) * math.cos(e), math.sin(e))) * 2.2
    key.rotation_euler = (centre - key.location).to_track_quat('-Z', 'Y').to_euler()
    fill = bpy.data.objects['fill']
    t, e = math.radians(turn + 70), math.radians(20)
    fill.location = centre + Vector((math.sin(t) * math.cos(e), -math.cos(t) * math.cos(e), math.sin(e))) * 2.4
    fill.rotation_euler = (centre - fill.location).to_track_quat('-Z', 'Y').to_euler()


def aim(camera, centre, reach, turn, tilt, aspect=600 / 480, fill=1.15):
    angle = 2 * math.atan(36 / 2 / camera.data.lens) / aspect
    distance = reach / math.tan(angle / 2) * fill
    t, e = math.radians(turn), math.radians(tilt)
    centre = centre + Vector((0, 0, -reach * .25))   # a little low, so the floor round the helmet is in the picture
    camera.location = centre + Vector((math.sin(t) * math.cos(e), -math.cos(t) * math.cos(e), math.sin(e))) * distance
    camera.rotation_euler = (centre - camera.location).to_track_quat('-Z', 'Y').to_euler()


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['out']
    out = pathlib.Path(argv[0]).resolve()
    members = [m for m in argv[1:] if m in ORDER] or list(ORDER)
    (out / 'views').mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    camera, floor = stage()
    facts, built = {}, {}
    for member in members:
        parts = build(member)
        built[member] = parts
        low, high = bounds(parts)
        facts[member] = {'triangles': triangles(parts), 'size_m': [round(high[i] - low[i], 4) for i in range(3)],
                         'parts': [o.name for o in parts], 'provisional_colour': member == 'lyla'}
        for o in bpy.data.objects:
            o.select_set(o in parts)
        bpy.context.view_layer.objects.active = parts[0]
        bpy.ops.export_scene.gltf(filepath=str(out / (member + '.glb')), export_format='GLB', use_selection=True,
                                  export_apply=True, export_yup=True)
    for member, parts in built.items():
        for other, hide in built.items():
            for o in hide:
                o.hide_render = other != member
        low, high = bounds(parts)
        centre, reach = (low + high) / 2, (high - low).length / 2
        for view, (turn, tilt) in VIEWS.items():
            aim(camera, centre, reach, turn, tilt)
            light_for(centre, turn)
            bpy.context.scene.render.filepath = str(out / 'views' / f'{member}-{view}.png')
            bpy.ops.render.render(write_still=True)
    # All five, side by side, for Paul to see at once.
    x = 0.0
    for member in members:
        for o in built[member]:
            o.hide_render = False
            o.location.x += x
        x += .38
    low, high = bounds([o for parts in built.values() for o in parts])
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = 1400, 480
    camera.data.lens = 60
    aim(camera, (low + high) / 2, (high - low).length / 2, -12, 9, 1400 / 480, fill=.42)
    light_for((low + high) / 2, -12)
    scene.render.filepath = str(out / 'lineup.png')
    bpy.ops.render.render(write_still=True)
    (out / 'facts.json').write_text(json.dumps(facts, indent=2))
    print('HELMETS_BUILT', ' '.join(f'{m}:{facts[m]["triangles"]}' for m in members))


main()
