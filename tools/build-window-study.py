"""SD-167. Run in a fresh Blender 5.2 background process from the repository root.

blender --background --factory-startup --python-exit-code 1 -P tools/build-window-study.py -- v002
Use a new version for each run. This study never writes to a Unity project.
"""
import sys
from pathlib import Path

import bpy
import numpy as np


if not bpy.app.background or bpy.data.filepath:
    raise RuntimeError("Use a fresh, unsaved background scene")
version = sys.argv[sys.argv.index("--") + 1]
if not (version.startswith("v") and version[1:].isdigit()):
    raise ValueError("Supply a fresh version such as v001")
study = "studies/sd167-" + version
source = Path("assets/source/local", study).resolve()
output = Path("assets/game/local", study).resolve()
if source.exists() or output.exists():
    raise FileExistsError("Preserve the previous study. Choose a fresh version.")
source.mkdir(parents=True)
output.mkdir(parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'

# One original color sheet. Each row is a horizontal strip, with the long
# axis running along the piece. Reserve gutters for minification.
colors = np.array([
    [213, 157, 112], [247, 232, 200], [41, 104, 100], [21, 55, 59],
    [53, 89, 110], [173, 117, 68], [31, 50, 52], [49, 110, 104],
]) / 255
y, x = np.mgrid[0:512, 0:512]
band = y // 64
t = np.clip((y % 64 - 8) / 47, 0, 1)
noise = np.random.default_rng(167).normal(size=t.shape)
tone = 1 + np.where(band == 0, .045, .012) * noise
tone[band == 4] *= (.68 + .55*t + .045*np.cos(x/45))[band == 4]
tone[band == 7] *= (.58 + .48*t)[band == 7]
color = np.clip(colors[band] * tone[:, :, None], 0, 1)
rgba = np.ones((512, 512, 4), dtype=np.float32)
rgba[:, :, :3] = color
image = bpy.data.images.new("Window_trim", 512, 512, alpha=False, float_buffer=False)
image.pixels.foreach_set(rgba.ravel())
image.filepath_raw = str(source / "window-trim.png")
image.file_format = 'PNG'
image.save()
mat = bpy.data.materials.new("Window_painted_trim")
if mat.node_tree is None:
    mat.use_nodes = True
nodes = mat.node_tree.nodes
texture = nodes.new('ShaderNodeTexImage')
texture.image = bpy.data.images.load(image.filepath_raw)
texture.image.pack()
texture.location = (-420, 240)
shader = nodes.get("Principled BSDF")
shader.inputs["Roughness"].default_value = .62
mat.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])


def window(level):
    vertices, faces, uv = [], [], []

    def box(x, depth, z, w, d, h, strip):
        # Front faces -Y. Both variants share the floor centre pivot.
        base = len(vertices)
        for c in (-1, 1):
            for a, b in ((-1,-1), (1,-1), (1,1), (-1,1)):
                vertices.append((x+a*w/2, -depth+b*d/2, z+c*h/2))
        for face in ((0,3,2,1), (4,5,6,7), (0,1,5,4), (1,2,6,5), (2,3,7,6), (3,0,4,7)):
            faces.append(tuple(base+i for i in face))
            for u, v in ((0,0), (1,0), (1,1), (0,1)):
                if h > w and strip not in (4, 7):
                    u, v = v, 1-u
                uv.append((.02+.96*u, (64*strip+8.5+47*v)/512))

    # Open wall, inset blue panel, projecting stone header and sill.
    for side in (-1, 1):
        box(side*1.05, 0, 1.4, .9, .16, 2.8, 0)
    for z in (.3, 2.5):
        box(0, 0, z, 1.2, .16, .6, 0)
    box(0, -.045, 1.4, 1.2, .05, 1.6, 4)
    for z in (.60, 2.20):
        box(0, .095, z, 1.44, .25, .105, 1)
    for side in (-1, 1):
        box(.61*side, .065, 1.4, .11, .15, 1.5, 1)
    box(0, .03, 1.4, .045, .08, 1.52, 1)
    for z in (1.15, 1.65):
        box(0, .024, z, 1.14, .056, .033, 1)
    for side in (-1, 1):
        centre = side*.91
        box(centre, .101, 1.4, .40, .042, 1.49, 3 if level == 0 else 2)
        if level == 0:
            for edge in (-1, 1):
                box(centre+edge*.182, .14, 1.4, .046, .067, 1.50, 2)
            for z in (.68, 1.40, 2.12):
                box(centre, .143, z, .32, .063, .068, 2)
            for i in range(20):
                z = .745 + i*.065 + (.072 if i >= 10 else 0)
                box(centre, .138, z, .32, .036, .052, 7)
            for z in (.82, 1.98):
                box(centre-side*.168, .19, z, .082, .027, .058, 5)
            box(.55*side, .032, 1.4, .022, .11, 1.48, 6)
    if level == 0:
        box(0, .117, 2.287, 1.55, .29, .07, 1)
        box(0, .11, .518, 1.32, .2, .06, 1)
        box(0, .236, .618, 1.47, .04, .035, 1)

    name = f"Window_LOD{level}"
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    layer = mesh.uv_layers.new(name="Trim")
    for loop, pair in zip(layer.data, uv, strict=True):
        loop.uv = pair
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    if level == 0:
        edge = obj.modifiers.new("Small edge highlights", "BEVEL")
        edge.width = .004
        edge.segments = 1
    return obj


variants = [window(0), window(1)]
for obj in variants:
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.gltf(filepath=str(output / (obj.name + ".glb")), use_selection=True,
                              export_format='GLB', export_apply=True, export_animations=False)
    obj.select_set(False)
for obj in variants:
    obj.select_set(True)
# The two nodes occupy the same space. The viewer must select one level per view.
bpy.ops.export_scene.gltf(filepath=str(output / "Window.glb"), use_selection=True,
                          export_format='GLB', export_apply=True, export_animations=False)
variants[1].hide_set(True)
variants[1].hide_render = True
bpy.ops.wm.save_as_mainfile(filepath=str(source / "Window.blend"))
bpy.ops.wm.open_mainfile(filepath=str(source / "Window.blend"))
assert set(bpy.data.objects.keys()) == {"Window_LOD0", "Window_LOD1"}
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(output / "Window.glb"))
assert len(bpy.context.scene.objects) == 2
assert len(bpy.data.materials) == 1
for level in (0, 1):
    obj = bpy.context.scene.objects[f"Window_LOD{level}"]
    assert np.allclose(obj.dimensions.xz, [3, 2.8], atol=.001)
    assert np.allclose(obj.location, [0, 0, 0])
    assert len(obj.material_slots) == 1 and obj.data.uv_layers.active
    print(obj.name, tuple(obj.dimensions), len(obj.data.loop_triangles), "triangles")
