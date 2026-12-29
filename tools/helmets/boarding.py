"""Run blender -b --factory-startup --python-exit-code 1 -P tools/helmets/boarding.py.

Bake the five SD-163 workshop models in metres around their head pivots.
SDH1 stores only the evaluated mesh pieces and their solid colour PBR values.
"""
import runpy
import struct
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "assets/source/helmets/v1/helmets.py"
DEST = ROOT / "unity/SpaceDragon/StoryData"


def vector(v):
    # Blender faces -Y. Rotate into Unity's +Z, keeping outward winding.
    return struct.pack("<3f", v.x, v.z, -v.y)


def export(parts):
    bpy.context.view_layer.update()
    origin = parts[0].matrix_world.translation
    graph = bpy.context.evaluated_depsgraph_get()
    data = bytearray(struct.pack("<4sI", b"SDH1", len(parts)))
    triangles = 0
    for part in parts:
        obj = part.evaluated_get(graph)
        mesh = obj.to_mesh()
        mesh.calc_loop_triangles()
        matrix = obj.matrix_world
        normal = matrix.to_3x3().inverted().transposed()
        inputs = mesh.materials[0].node_tree.nodes["Principled BSDF"].inputs
        rgb = inputs["Base Color"].default_value[:3]
        emit = [c * inputs["Emission Strength"].default_value for c in inputs["Emission Color"].default_value[:3]]
        name = part.name.encode()
        assert 0 < len(mesh.vertices) < 65536
        data.extend(struct.pack("<B", len(name)) + name)
        data.extend(struct.pack("<8fII", *rgb, inputs["Metallic"].default_value, inputs["Roughness"].default_value,
                                *emit, len(mesh.vertices), len(mesh.loop_triangles) * 3))
        for vertex in mesh.vertices:
            data.extend(vector(matrix @ vertex.co - origin))
        for vertex in mesh.vertices:
            data.extend(vector((normal @ vertex.normal).normalized()))
        for triangle in mesh.loop_triangles:
            data.extend(struct.pack("<3H", *triangle.vertices))
        triangles += len(mesh.loop_triangles)
        obj.to_mesh_clear()
    assert 0 < triangles < 12000
    return data, triangles


if __name__ == "__main__":
    if not bpy.app.background:
        raise RuntimeError("Use a new background Blender process for this export")
    workshop = runpy.run_path(str(SOURCE))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    DEST.mkdir(parents=True, exist_ok=True)
    for member in workshop["ORDER"]:
        blob, count = export(workshop["build"](member))
        (DEST / (member + ".helmet")).write_bytes(blob)
        print(member, count, "triangles,", len(blob), "bytes")
