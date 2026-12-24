"""Photograph models that are already in the game, in the same plain light, and write down the facts.

    blender -b -P tools/asset-workshop/look.py -- OUT            every model in models.json
    blender -b -P tools/asset-workshop/look.py -- OUT drone suv  only those

For each model it writes OUT/<name>.png and OUT/<name>.json. It reads the game's files and changes
none of them. It also runs without Blender's program, as `python look.py OUT`, after `pip install bpy`.
"""
import json
import math
import pathlib
import re
import sys
import time

import bpy
from mathutils import Vector

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
FAR = re.compile(r"\.(far|distant)\b|LOD[1-9]")      # lighter copies the game shows from farther away
WIDTH, HEIGHT, SAMPLES, TURN, TILT = 600, 480, 64, 38, 11   # pixels, light samples, camera degrees


def close_up_meshes():
    """The parts a player sees up close: no far-away copies, no helper shapes the importer adds."""
    helpers = {o for c in bpy.data.collections if c.name.startswith("glTF_not_exported") for o in c.objects}
    parts = []
    for item in [o for o in bpy.data.objects if o.type == "MESH"]:
        if item in helpers or FAR.search(item.name):
            item.hide_render = True
        else:
            parts.append(item)
    return parts


def facts(parts):
    triangles = 0
    materials = set()
    for part in parts:
        part.data.calc_loop_triangles()
        triangles += len(part.data.loop_triangles)
        materials.update(m for m in part.data.materials if m)
    images = set()
    for material in materials:
        if material.node_tree:
            images.update(n.image for n in material.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and n.image.size[0])
    return {"triangles": triangles, "materials": len(materials), "textures": len(images),
            "largest_texture": max((max(i.size) for i in images), default=0)}


def box(parts):
    corners = [p.matrix_world @ Vector(c) for p in parts for c in p.bound_box]
    return (Vector([min(c[i] for c in corners) for i in range(3)]), Vector([max(c[i] for c in corners) for i in range(3)]))


def stage(low, high, turn):
    """One floor, one soft sun and one pale sky, the same for a drone and for a palm tree."""
    scene = bpy.context.scene
    middle, reach = (low + high) / 2, (high - low).length
    bpy.ops.mesh.primitive_plane_add(size=reach * 60, location=(middle.x, middle.y, low.z))
    floor = bpy.data.materials.new("floor")
    floor.use_nodes = True
    floor.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.42, .42, .41, 1)
    floor.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .9
    bpy.context.object.data.materials.append(floor)

    sun = bpy.data.lights.new("sun", "SUN")
    sun.energy, sun.angle, sun.color = 3.4, math.radians(9), (1, .95, .88)
    lamp = bpy.data.objects.new("sun", sun)
    lamp.rotation_euler = (math.radians(48), math.radians(6), math.radians(-52))
    scene.collection.objects.link(lamp)

    world = bpy.data.worlds.new("sky")
    scene.world = world
    world.use_nodes = True
    nodes, links = world.node_tree.nodes, world.node_tree.links
    place, split, ramp = (nodes.new(n) for n in ("ShaderNodeTexCoord", "ShaderNodeSeparateXYZ", "ShaderNodeValToRGB"))
    links.new(place.outputs["Generated"], split.inputs[0])
    links.new(split.outputs["Z"], ramp.inputs[0])
    links.new(ramp.outputs[0], nodes["Background"].inputs[0])
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (.72, .73, .74, 1), (.30, .40, .56, 1)
    ramp.color_ramp.elements[1].position = .6

    lens = bpy.data.cameras.new("camera")
    lens.lens = 60
    camera = bpy.data.objects.new("camera", lens)
    turn, tilt = math.radians(turn), math.radians(TILT)
    toward = Vector((-math.sin(turn) * math.cos(tilt), -math.cos(turn) * math.cos(tilt), math.sin(tilt)))
    camera.rotation_euler = toward.to_track_quat("Z", "Y").to_euler()
    right, up = (camera.rotation_euler.to_matrix() @ Vector(axis) for axis in ((1, 0, 0), (0, 1, 0)))
    wide = math.tan(lens.angle / 2) * .88
    tall = wide * HEIGHT / WIDTH
    away = 0
    for i in range(8):                                 # step back until all eight corners fit
        corner = Vector([(low, high)[i >> axis & 1][axis] for axis in range(3)]) - middle
        away = max(away, corner.dot(toward) + max(abs(corner.dot(right)) / wide, abs(corner.dot(up)) / tall))
    camera.location = middle + toward * away
    lens.clip_end = away * 80
    scene.collection.objects.link(camera)
    scene.camera = camera


def photograph(model, out):
    began = time.time()
    source = ROOT / model["file"]
    if source.read_bytes()[:8] == b"version ":
        raise SystemExit(f"{model['name']}: only a pointer is here. Run git lfs pull for {model['file']}")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source), loglevel=40)
    parts = close_up_meshes()
    low, high = box(parts)
    record = {"name": model["name"], "title": model["title"], "file": model["file"], **facts(parts),
              "size_m": [round(high.x - low.x, 2), round(high.y - low.y, 2), round(high.z - low.z, 2)]}
    stage(low, high, model.get("turn", TURN))
    render = bpy.context.scene.render
    render.engine = "CYCLES"
    bpy.context.scene.cycles.samples, bpy.context.scene.cycles.use_denoising = SAMPLES, True
    bpy.context.scene.view_settings.view_transform = "AgX"
    render.resolution_x, render.resolution_y = WIDTH, HEIGHT
    render.filepath = str(out / f"{model['name']}.png")
    bpy.ops.render.render(write_still=True)
    record["seconds"] = round(time.time() - began, 1)
    (out / f"{model['name']}.json").write_text(json.dumps(record, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(record))


if __name__ == "__main__":
    target, *names = sys.argv[sys.argv.index("--") + 1 if "--" in sys.argv else 1:]
    folder = pathlib.Path(target).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    listed = json.loads((HERE / "models.json").read_text(encoding="utf-8"))["models"]
    unknown = set(names) - {m["name"] for m in listed}
    if unknown:
        raise SystemExit(f"Not in models.json: {', '.join(sorted(unknown))}")
    for item in listed:
        if not names or item["name"] in names:
            photograph(item, folder)
