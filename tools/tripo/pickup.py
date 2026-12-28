"""Rebuild PALMETTO's near traffic bodies from their original Tripo exports.

blender -b --factory-startup --python-exit-code 1 -P tools/tripo/pickup.py
The game reuses the original paint atlas and far mesh. Add -- --review for local
source and two camera checks per vehicle under artifacts/palmetto/pickup.
Optionally append vehicle keys c00, c01 or c03 to rebuild only those models.
"""
from math import cos, sin, tau, radians
from pathlib import Path
import json
import sys

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "assets/game/cars/tripo-v1"
REVIEW = ROOT / "artifacts/palmetto/pickup"
RENDER = "--review" in sys.argv


def load_body(key, name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(SOURCE / "cars.gltf"), import_shading="NORMALS")
    vehicle = bpy.data.objects[f"car.tripo-{key}.LOD0"]
    vehicle.parent = None
    for ob in list(bpy.data.objects):
        if ob != vehicle:
            bpy.data.objects.remove(ob, do_unlink=True)
    vehicle.name = vehicle.data.name = name
    # The scan's UV islands duplicate vertices with subtly different shading.
    # Share their average normal, retaining the artist's normals at hard edges.
    mesh = vehicle.data
    normals = [n.vector.copy() for n in mesh.corner_normals]
    groups = {}
    for loop in mesh.loops:
        key = tuple(round(v, 5) for v in mesh.vertices[loop.vertex_index].co)
        groups.setdefault(key, []).append(loop.index)
    for group in groups.values():
        average = sum((normals[i] for i in group), Vector()).normalized()
        if all(normals[i].dot(average) > .94 for i in group):
            for i in group:
                normals[i] = average
    mesh.normals_split_custom_set(normals)
    return vehicle


# Small neutral swatches within the original 2048px paint atlas, Blender UV origin.
# No additional material slot or texture is needed for the wheel details.
# Each specification supplies the axle positions in Blender Y, tire radius, lateral
# adjustment in metres, spoke pairs, driver-view target height and atlas coordinates.
BODIES = {
    "c03": ("pickup-v002", (1.473, -1.668), .391, 0, 6, 1.13,
            [(125, 5), (9, 103), (121, 171), (27, 81), (29, 91)]),
    "c01": ("sedan-v002", (1.34, -1.419), .344, -.022, 5, .80,
            [(139, 125), (1, 143), (171, 171), (229, 33), (115, 179)]),
    "c00": ("van-v002", (1.51, -1.579), .376, -.020, 7, 1.19,
            [(139, 243), (235, 131), (11, 11), (35, 55), (5, 233)]),
}


def wheels(vehicle, axles, radius, lateral, pairs, patches):
    rubber, sidewall, hub, metal, lip = [(x / 256., y / 256.) for x, y in patches]
    vertices, faces, swatches, smooth = [], [], [], []
    segments = 48

    def point(x, r, angle):
        r *= radius / .391
        vertices.append((side * (x + lateral), axle + r * cos(angle), max(0, radius - .002 + r * sin(angle))))
        return len(vertices) - 1

    def face(indices, swatch, rounded=False):
        faces.append(indices if side > 0 else indices[::-1])
        swatches.append(swatch)
        smooth.append(rounded)

    def lathe(profile, paint, rounded=True):
        # Clockwise in the radius/axle plane, starting on the inside sidewall.
        rings = [[point(x, r, tau * i / segments) for i in range(segments)] for x, r in profile]
        for a, b in zip(rings, rings[1:]):
            for i in range(segments):
                j = (i + 1) % segments
                face((a[i], a[j], b[j], b[i]), paint, rounded)

    for side in (-1, 1):
        for axle in axles:
            lathe([(.635, .371), (.666, .391), (.79, .391), (.819, .38),
                   (.833, .349), (.835, .302), (.829, .262)], rubber)
            lathe([(.832, .345), (.837, .34), (.837, .336), (.832, .333)], sidewall)
            lathe([(.829, .265), (.842, .253), (.842, .241), (.831, .232)], lip)
            lathe([(.83, .24), (.83, .048)], sidewall, False)
            lathe([(.831, .078), (.847, .069), (.849, .054)], metal)
            center = point(.848, 0, 0)
            cap = [point(.848, .055, tau * i / segments) for i in range(segments)]
            for i in range(segments):
                face((center, cap[i], cap[(i + 1) % segments]), hub)
            for k in range(pairs):
                # Paired, tapered alloy spokes with a recessed center.
                for offset in (-.115, .115):
                    a = tau * k / pairs + offset
                    left = point(.841, .067, a - .106)
                    right = point(.841, .067, a + .106)
                    end = point(.84, .244, a + .076)
                    start = point(.84, .244, a - .076)
                    face((left, start, end, right), metal)
                    face((point(.831, .067, a - .106), point(.831, .244, a - .076), start, left), hub)
                    face((right, end, point(.831, .244, a + .076), point(.831, .067, a + .106)), hub)

    mesh = bpy.data.meshes.new("Wheel details")
    mesh.from_pydata(vertices, [], faces)
    uv = mesh.uv_layers.new(name=vehicle.data.uv_layers.active.name)
    for poly, (u, v), use_smooth in zip(mesh.polygons, swatches, smooth):
        poly.use_smooth = use_smooth
        for corner, i in enumerate(poly.loop_indices):
            uv.data[i].uv = (u + (.0005 if corner in (1, 2) else -.0005),
                             v + (.0005 if corner in (2, 3) else -.0005))
    mesh.materials.append(vehicle.data.materials[0])
    detail = bpy.data.objects.new("Wheels", mesh)
    bpy.context.collection.objects.link(detail)
    detail.select_set(True)
    vehicle.select_set(True)
    bpy.context.view_layer.objects.active = vehicle
    bpy.ops.object.join()
    assert len(vehicle.data.materials) == 1


def export(vehicle, expected):
    # Give glTFast one named material for pipeline validation. The Unity importer
    # binds the car's existing atlas, avoiding a second copy of the texture set.
    path = SOURCE / (vehicle.name + ".gltf")
    original = vehicle.data.materials[0]
    vehicle.data.materials[0] = bpy.data.materials.new("Traffic atlas slot")
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLTF_SEPARATE", use_selection=True,
                              export_animations=False, export_texcoords=True, export_normals=True)
    vehicle.data.materials[0] = original
    gltf = json.loads(path.read_text())
    assert len(gltf["meshes"]) == len(gltf["materials"]) == 1 and not gltf.get("images")
    primitive, = gltf["meshes"][0]["primitives"]
    assert primitive["material"] == 0 and {"TEXCOORD_0", "NORMAL"} <= primitive["attributes"].keys()
    assert gltf["accessors"][primitive["indices"]]["count"] == expected * 3
    if RENDER:
        REVIEW.mkdir(parents=True, exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(REVIEW / (vehicle.name + ".blend")))


def review(name, height):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 5
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 2
    scene.render.resolution_x = 940
    scene.render.resolution_y = 529
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Sky")
    scene.world.color = (.39, .46, .6)
    bpy.ops.mesh.primitive_plane_add(size=60)
    ground = bpy.data.materials.new("Road")
    ground.diffuse_color = (.12, .13, .14, 1)
    bpy.context.object.data.materials.append(ground)
    bpy.ops.object.light_add(type="SUN", location=(2, 3, 7))
    lamp = bpy.context.object
    lamp.rotation_euler = Vector((-4, -4, -7)).to_track_quat("-Z", "Y").to_euler()
    lamp.data.energy = 4
    lamp.data.angle = .055
    bpy.ops.object.camera_add()
    cam = bpy.context.object
    cam.data.sensor_fit = "VERTICAL"
    scene.camera = cam
    for tag, eye, fov in (("rear", (3.85, 5.05, 2.43), 39), ("near", (3.48, -4.51, 1.46), 42)):
        cam.location = eye
        cam.rotation_euler = (Vector((0, 0, height)) - cam.location).to_track_quat("-Z", "Y").to_euler()
        cam.data.angle = radians(fov)
        scene.render.filepath = str(REVIEW / (name + "-" + tag + ".png"))
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    keys = [arg for arg in sys.argv if arg in BODIES] or list(BODIES)
    for key in keys:
        name, axles, radius, lateral, pairs, height, patches = BODIES[key]
        car = load_body(key, name)
        original = len(car.data.loop_triangles)
        wheels(car, axles, radius, lateral, pairs, patches)
        export(car, original + 4 * (1488 + pairs * 12))
        if RENDER:
            review(name, height)
