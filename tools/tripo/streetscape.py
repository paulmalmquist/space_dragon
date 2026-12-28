r"""Build a static PALMETTO prop from a single-texture Tripo GLB in a clean Blender process.

For compressed inputs first run gltf-transform dequantize source.glb input.glb.
blender --background --factory-startup --disable-autoexec --python-exit-code 1 \
  --python tools/tripo/streetscape.py -- input.glb out/mailbox.bytes --height 1.17 \
  --front=+z --near 6500 --far 800 --weld-far .104 --below .335

Other PALMETTO settings after the input and output paths:
    shelter   --height 2.6 --front=+x --near 10000 --far 1850 --texture 1024
    hydrant   --height .83 --front=+x --near 11500 --far 780 --trim .056

--front is the source glTF face pointing toward the road, before Blender's axis conversion.
SDP1 is little endian. Two meshes each store vertex and index counts (u32), xyz, normal
and UV0 per vertex (8 floats), then clockwise u16 triangles. One sRGB JPEG follows (u32
byte length, payload). TownDriveExperience.StreetProps.cs owns the matching loader.
"""
import argparse
import hashlib
import json
import math
import struct
import sys
import tempfile
from pathlib import Path

import bpy
import bmesh
from mathutils import Matrix, Vector


def options():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('source', type=Path)
    p.add_argument('output', type=Path)
    p.add_argument('--height', type=float, required=True)
    p.add_argument('--trim', type=float, default=0, help='Cut off below-ground fixings in metres before final sizing')
    p.add_argument('--front', choices=['+z', '-z', '+x', '-x'], default='+z')
    p.add_argument('--near', type=int, default=12000)
    p.add_argument('--far', type=int, default=300)
    p.add_argument('--weld-far', type=float, default=0, help='Metres to cluster dense foliage before far decimation')
    p.add_argument('--below', type=float, default=0, help='Only cluster foliage below this height in metres')
    p.add_argument('--texture', type=int, default=512)
    p.add_argument('--review', type=Path, help='Directory for orthographic inspection views')
    args = p.parse_args(sys.argv[sys.argv.index('--') + 1:])
    if (not bpy.app.background or args.source.suffix.lower() != '.glb' or args.output.suffix != '.bytes'
            or not 0 < args.height <= 50 or not 4 <= args.far < args.near <= 20000
            or not 0 <= args.trim < args.height or args.texture not in (256, 512, 1024)):
        p.error('Expected a background GLB to .bytes conversion with positive height and bounded LODs.')
    return args


def load(args):
    raw = args.source.read_bytes()
    magic, version, size, count, tag = struct.unpack_from('<4sIII4s', raw)
    if magic != b'glTF' or version != 2 or size != len(raw) or tag != b'JSON':
        raise ValueError('Incomplete GLB')
    doc = json.loads(raw[20:20 + count])
    if any('uri' in item for kind in ('buffers', 'images') for item in doc.get(kind, [])):
        raise ValueError('Expected an embedded GLB with no external paths')
    if doc.get('skins') or doc.get('animations'):
        raise ValueError('Static street props only')
    if 'EXT_meshopt_compression' in doc.get('extensionsRequired', []):
        raise ValueError('Decode to a new input with gltf-transform dequantize first.')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(args.source.resolve()), merge_vertices=True)
    pieces = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    if not pieces:
        raise ValueError('No mesh in GLB')
    bpy.ops.object.select_all(action='DESELECT')
    for o in pieces:
        matrix = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = matrix
        o.select_set(True)
    bpy.context.view_layer.objects.active = pieces[0]
    if len(pieces) > 1:
        bpy.ops.object.join()
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj = bpy.context.object
    mesh = obj.data
    original_triangles = len(mesh.loop_triangles)
    if not mesh.uv_layers.active:
        raise ValueError('No UVs for the colour map')
    images = set()
    for i in {face.material_index for face in mesh.polygons}:
        mat = mesh.materials[i]
        shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        sources = [link.from_node for link in shader.inputs['Base Color'].links]
        if len(sources) != 1 or sources[0].type != 'TEX_IMAGE':
            raise ValueError('Expected a direct base-colour texture')
        images.add(sources[0].image)
    if len(images) != 1:
        raise ValueError('Expected one shared base-colour atlas')
    image = images.pop()
    # glTF +Z is Blender -Y. In Unity the prop faces -Z and stands on +Y.
    yaw = {'+z': 0, '-z': 180, '+x': -90, '-x': 90}[args.front]
    mesh.transform(Matrix.Rotation(math.radians(yaw), 4, 'Z'))
    lo = Vector(min(v.co[i] for v in mesh.vertices) for i in range(3))
    hi = Vector(max(v.co[i] for v in mesh.vertices) for i in range(3))
    if min(hi - lo) <= 0:
        raise ValueError('Degenerate input bounds')
    center = (lo + hi) / 2
    center.z = lo.z
    mesh.transform(Matrix.Scale(args.height / (hi.z - lo.z), 4) @ Matrix.Translation(-center))
    if args.trim > 0:
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces),
                               plane_co=(0, 0, args.trim), plane_no=(0, 0, 1), clear_inner=True)
        bm.to_mesh(mesh)
        bm.free()
        mesh.transform(Matrix.Scale(args.height / (args.height - args.trim), 4)
                       @ Matrix.Translation((0, 0, -args.trim)))
    mesh.update()
    return obj, image, hashlib.sha256(raw).hexdigest(), original_triangles


def level(obj, budget):
    mesh = obj.data
    total = len(mesh.loop_triangles)
    if total > budget:
        mod = obj.modifiers.new('Street detail', 'DECIMATE')
        mod.ratio = budget / total
        mod.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    mesh = obj.data
    mesh.calc_loop_triangles()
    uv = mesh.uv_layers.active.data
    normals = mesh.corner_normals
    vertices, indices = {}, []
    for tri in mesh.loop_triangles:
        if tri.area < 1e-10:
            continue
        # Swapping Y and Z changes handedness. Reverse winding to keep faces outward.
        for j in (0, 2, 1):
            i = tri.loops[j]
            p = mesh.vertices[mesh.loops[i].vertex_index].co
            n = normals[i].vector
            # Tight folds and collapsed leaves can inherit an inverted smooth
            # normal. Keep light on the visible side of each affected corner.
            if n.length_squared < .9 or n.dot(tri.normal) < .05:
                n = tri.normal
            values = (p.x, p.z, p.y, n.x, n.z, n.y, *uv[i].uv)
            if not all(map(math.isfinite, values)) or n.length_squared < .9:
                raise ValueError('Invalid mesh attribute')
            indices.append(vertices.setdefault(values, len(vertices)))
    if not 3 <= len(vertices) <= 65535 or not 3 <= len(indices) <= 60000:
        raise ValueError('Mesh outside supported range')
    data = bytearray(struct.pack('<II', len(vertices), len(indices)))
    for values in vertices:
        data.extend(struct.pack('<8f', *values))
    data.extend(struct.pack(f'<{len(indices)}H', *indices))
    bounds = [[round(f(v[i] for v in vertices), 4) for i in range(3)] for f in (min, max)]
    return data, dict(vertices=len(vertices), triangles=len(indices) // 3, bounds=bounds)


def colour(image, side):
    copy = image.copy()
    w, h = image.size
    scale = min(1, side / max(w, h))
    copy.scale(round(w * scale), round(h * scale))
    copy.file_format = 'JPEG'
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / 'base.jpg'
        copy.save(filepath=str(path), quality=90, save_copy=True)
        jpg = path.read_bytes()
        if not jpg.startswith(b'\xff\xd8') or not jpg.endswith(b'\xff\xd9'):
            raise ValueError('Bad JPEG')
    return jpg, list(copy.size)


def review(obj, folder):
    bpy.context.view_layer.update()
    folder.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'
    scene.display.shading.color_type = 'TEXTURE'
    scene.render.resolution_x = scene.render.resolution_y = 480
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    camera = bpy.data.objects.new('Review', bpy.data.cameras.new('Review'))
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = max(obj.dimensions) * 1.36
    target = Vector((0, 0, obj.dimensions.z * .5))
    for name, direction in [('front', (0,-1,0)), ('right', (1,0,0)), ('back', (0,1,0)), ('angle', (.75,-1,.4))]:
        camera.location = target + Vector(direction).normalized() * (max(obj.dimensions) * 2)
        camera.rotation_euler = (target - camera.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = str((folder / (name + '.png')).resolve())
        bpy.ops.render.render(write_still=True)


def main():
    args = options()
    obj, image, source_hash, triangles = load(args)
    near, info0 = level(obj, args.near)
    if args.review:
        review(obj, args.review)
    if args.weld_far > 0:
        # Densely intersecting blades can block collapse and sacrifice the
        # silhouette instead. Collapse those small details before the far cut.
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        verts = [v for v in bm.verts if not args.below or v.co.z < args.below]
        bmesh.ops.remove_doubles(bm, verts=verts, dist=args.weld_far)
        bm.to_mesh(obj.data)
        bm.free()
        obj.data.update()
    far, info1 = level(obj, min(args.far, max(4, info0['triangles'] // 2)))
    if info1['triangles'] >= info0['triangles']:
        raise ValueError('The second level did not simplify the mesh')
    for info in (info0, info1):
        bottom, top = info['bounds'][0][1], info['bounds'][1][1]
        if abs(bottom) > .01 or abs(top - args.height) > args.height * .03:
            raise ValueError('Decimation lost the foot or top. Raise the triangle budget.')
    if args.review:
        review(obj, args.review / 'far')
    jpg, dims = colour(image, args.texture)
    result = b'SDP1' + near + far + struct.pack('<I', len(jpg)) + jpg
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(result)
    if args.output.read_bytes() != result:
        raise OSError('Prop verification failed')
    print(json.dumps(dict(name=args.output.stem, source=source_hash, sourceTriangles=triangles,
                          front=args.front, near=info0, far=info1, colour=dims, bytes=len(result),
                          sha256=hashlib.sha256(result).hexdigest())))


if __name__ == '__main__':
    main()
