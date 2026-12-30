"""Local-only American Suburb 395606 conversion. Run in an empty background Blender.
blender -b --factory-startup --disable-autoexec -P tools/town/suburb_export.py -- SOURCE OUTPUT
SOURCE is the Unity Asset Library's source-layout download folder. Requires ffmpeg.
Only the two named visible FBX meshes and their atlas maps are read.
"""
import hashlib
import json
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Vector


def one(root, name):
    result, = root.rglob(name)
    return result


def write_int(out, *values):
    out.write(struct.pack('<' + 'i' * len(values), *values))


def texture(folder, name, size, out, tmp):
    path = one(folder, name + '.tga')
    rgb = name.endswith('_A')
    target = tmp / (name + ('.jpg' if rgb else '.png'))
    args = ['-q:v', '2', '-pix_fmt', 'yuvj444p'] if rgb else [
        '-pix_fmt', 'rgba' if name.endswith('_MS') else 'rgb24']
    subprocess.run(['ffmpeg', '-v', 'error', '-n', '-nostdin', '-i', str(path),
                    '-vf', f'scale={size}:{size}:flags=lanczos', '-threads', '2',
                    *args, str(target)], check=True)
    data = target.read_bytes()
    write_int(out, len(data))
    out.write(data)


def level(obj, centre, scale, house, out):
    mesh = obj.data
    mesh.calc_loop_triangles()
    coords = mesh.uv_layers[0].data
    normal = obj.matrix_world.to_3x3().inverted().transposed()
    unique, indices = {}, [[] for _ in mesh.materials]
    for face in mesh.loop_triangles:
        # Collapsing narrow trim can leave a zero split normal at a seam.
        a0, b0, c0 = (mesh.vertices[i].co for i in face.vertices)
        geometric = (b0 - a0).cross(c0 - a0)
        if geometric.length_squared < 1e-20:
            continue
        # Blender +Z up, front -X. Unity +Y up, local -Z toward the street.
        for i in reversed(face.loops):
            v = obj.matrix_world @ mesh.vertices[mesh.loops[i].vertex_index].co
            x, y, z = (v - centre) * scale
            corner = mesh.corner_normals[i].vector
            a, b, c = (normal @ (corner if corner.length_squared > .5 else geometric)).normalized()
            # Compensate for the pre-existing tripo-h03 lot scale. No root changes.
            sx, sz = (.9902, .9607) if house else (1., 1.)
            # The kit lifts every lot by 16 cm. This FBX starts at grade.
            p = (-y / sx, z - .15 if house else z, x / sz)
            n = Vector((-b * sx, c, a * sz)).normalized()
            row = struct.pack('<8f', *p, *n, *coords[i].uv)
            indices[face.material_index].append(unique.setdefault(row, len(unique)))
    assert 0 < len(unique) < 65536
    write_int(out, len(unique))
    for row in unique:
        out.write(row)
    for part in indices:
        assert len(part) and len(part) % 3 == 0
        write_int(out, len(part))
        out.write(struct.pack('<' + str(len(part)) + 'H', *part))
    return sum(map(len, indices)) // 3


def export(folder, name, materials, span, out, tmp):
    path = one(folder, name + '.fbx')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(path))
    obj = bpy.context.scene.objects[name]
    assert tuple(m.name for m in obj.data.materials) == materials
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = Vector([min(v) for v in zip(*points)])
    hi = Vector([max(v) for v in zip(*points)])
    centre = (lo + hi) * .5
    centre.z = lo.z
    house = name.startswith('AS_ExteriorOnly')
    if house:
        # Keep the foundation just below grade. Reject another garage orientation.
        centre.z = 0
        obj.data.calc_loop_triangles()
        gate = []
        for face in obj.data.loop_triangles:
            if face.material_index != 1:
                continue
            a, b, c = [points[i] for i in face.vertices]
            if (b-a).cross(c-a).length > 9:
                gate.extend((a, b, c))
        assert len(gate) == 6 and all(v.y < centre.y and v.x < centre.x for v in gate)
    scale = span / (hi - lo)[1 if house else 2]
    size = (hi - lo) * scale
    if house:
        assert size.x < 11.77 and size.y < 15.50 and size.z < 8.3
    write_int(out, len(materials))
    for mat in materials:
        pixels = 2048 if mat == 'AS_Residential_Set' else 1024
        for suffix, resolution in (('_A', pixels), ('_N', pixels//2),
                                   ('_AO', pixels//4), ('_MS', pixels//4)):
            texture(folder, mat + suffix, resolution, out, tmp)
    near = level(obj, centre, scale, house, out)
    # The same pivot, atlas and seam normals at both levels.
    bpy.context.view_layer.objects.active = obj
    mod = obj.modifiers.new('Street distance', 'DECIMATE')
    mod.ratio = .39 if house else .57
    bpy.ops.object.modifier_apply(modifier=mod.name)
    far = level(obj, centre, scale, house, out)
    assert 0 < far < near
    return dict(name=name, width=size.y, depth=size.x, height=size.z,
                near=near, far=far, materials=materials, sha256=hashlib.sha256(path.read_bytes()).hexdigest())


def main():
    assert bpy.app.background and not bpy.data.filepath
    folder, target = [Path(s).resolve() for s in sys.argv[sys.argv.index('--')+1:]]
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as d:
        tmp = Path(d)
        stream = tmp / 'block'
        with stream.open('wb') as out:
            out.write(b'ASD2')
            info = [export(folder, name, mats, span, out, tmp) for name, mats, span in (
                ('AS_ExteriorOnly_House_06', ('AS_Residential_Set', 'AS_Garage_Gate'), 15.44),
                ('AS_Fire_Hydrant_01', ('AS_Urn',), .84))]
        print('SUBURB', json.dumps(info))
        if target.exists():
            raise FileExistsError(target)
        stream.rename(target)


if __name__ == '__main__':
    main()
