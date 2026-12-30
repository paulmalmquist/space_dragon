"""Local-only American Suburb 395606 conversion. Run in an empty background Blender.
blender -b --factory-startup --disable-autoexec -P tools/town/suburb_export.py -- SOURCE OUTPUT
SOURCE is the Unity Asset Library's source-layout download folder. Requires ffmpeg.
Only the selected exterior and hydrant meshes and their shared maps are read.
"""
import hashlib
import json
import struct
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from suburb_sites import ENTRY, lots
from prepare_bays import prepare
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


def level(obj, centre, scale, out, variant):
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
        # Use another clapboard swatch of the same size. Select by entire
        # triangle, never by corner (07 extends past the edge on one gable).
        # All four maps share these UVs. Keep brick, roof and trim unchanged.
        offset = 0
        if variant >= 10 and face.material_index == 0:
            u, v = zip(*(coords[i].uv for i in face.loops))
            if max(v) <= .256 and min(v) >= 0:
                if variant in (12, 16) and min(u) >= .499 and max(u) < .75:
                    offset = .25
                elif variant in (11, 15, 17) and min(u) >= .75 and max(u) <= 1:
                    offset = -.25
        for i in reversed(face.loops):
            v = obj.matrix_world @ mesh.vertices[mesh.loops[i].vertex_index].co
            x, y, z = (v - centre) * scale
            corner = mesh.corner_normals[i].vector
            a, b, c = (normal @ (corner if corner.length_squared > .5 else geometric)).normalized()
            # In Unity, compensate the old lot scale on both renderer
            # children. The same vertex buffer can serve several sites.
            p = (-y, z, x)
            n = (-b, c, a)
            u, v = coords[i].uv
            if offset:
                edge = .75 if offset > 0 else .50
                u = max(edge + .0019, min(edge + .248, u + offset))
                v = min(v, .246)
            row = struct.pack('<8f', *p, *n, u, v)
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


def export(folder, name, materials, index, out):
    path = one(folder, name + '.fbx')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.fbx_import(filepath=str(path))
    obj = bpy.context.scene.objects[name]
    if index % 10 in (5, 7):
        prepare(obj, folder, index % 10)
    assert tuple(m.name for m in obj.data.materials) == materials
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    lo = Vector([min(v) for v in zip(*points)])
    hi = Vector([max(v) for v in zip(*points)])
    centre = (lo + hi) * .5
    centre.z = lo.z
    house = name.startswith('AS_ExteriorOnly')
    if house:
        centre.z = 0
    scale = 1.0 if house else .84 / (hi.z - lo.z)
    size = (hi - lo) * scale
    write_int(out, len(materials))
    near = level(obj, centre, scale, out, index)
    # The same pivot, atlas and seam normals at both levels.
    bpy.context.view_layer.objects.active = obj
    mod = obj.modifiers.new('Street distance', 'DECIMATE')
    mod.ratio = .39 if house else .57
    bpy.ops.object.modifier_apply(modifier=mod.name)
    far = level(obj, centre, scale, out, index)
    assert 0 < far < near
    return dict(name=name, variant=index, width=size.y, depth=size.x, height=size.z,
                near=near, far=far, materials=materials, sha256=hashlib.sha256(path.read_bytes()).hexdigest())


def main():
    assert bpy.app.background and not bpy.data.filepath
    folder, target = [Path(s).resolve() for s in sys.argv[sys.argv.index('--')+1:]]
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as d:
        tmp = Path(d)
        stream = tmp / 'block'
        with stream.open('wb') as out:
            out.write(b'ASD3')
            walls = ('AS_Residential_Set', 'AS_Garage_Gate')
            hardware = ('AS_Urn',)
            for mat in walls + hardware:
                pixels = 2048 if mat == walls[0] else 1024
                for suffix, res in (('_A', pixels), ('_N', pixels//2),
                                    ('_AO', pixels//4), ('_MS', pixels//4)):
                    texture(folder, mat + suffix, res, out, tmp)
            info = [export(folder, 'AS_Fire_Hydrant_01', hardware, 0, out)]
            write_int(out, len(ENTRY))
            for key, entry in ENTRY.items():
                out.write(struct.pack('<i5f', key, *entry))
                materials = walls if key % 10 >= 3 else walls[:1]
                info.append(export(folder, f'AS_ExteriorOnly_House_{key % 10:02}', materials, key, out))
            sites = list(lots())
            write_int(out, len(sites))
            for site in sites:
                out.write(struct.pack('<3i5f', *site))
        print('SUBURB', json.dumps(info))
        if target.exists():
            raise FileExistsError(target)
        stream.rename(target)


if __name__ == '__main__':
    main()
