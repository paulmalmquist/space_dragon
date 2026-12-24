"""Blender worker. Operates only on a new staging directory, never in a scene."""
import json
import sys
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SOURCE = ROOT / 'assets/source/night-shift/v1'
SURFACES = ROOT / 'public/assets/drive/materials'
sys.path[:0] = [str(HERE), str(SOURCE)]
from exam import strip_comments


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.use_denoising = False
    scene.cycles.max_bounces = 4
    scene.cycles.sample_clamp_indirect = 3
    scene.cycles.use_adaptive_sampling = False
    return scene


def meshes():
    return [o for o in bpy.context.scene.objects if o.type == 'MESH']


def author(key, old, work):
    if key == 'sofa':
        import sofa
        sofa.build(old, SURFACES, work)
    elif key == 'traffic':
        import traffic
        traffic.build(old)
    else:
        import furniture
        furniture.build(key, old)
    bpy.context.view_layer.update()


def texture(material, name, amount=1):
    # Tint a shared scan. Bake the colour into an ordinary sRGB image so
    # the result survives glTF export without a Blender node dependency.
    nt = material.node_tree
    b = nt.nodes.get('Principled BSDF')
    img = bpy.data.images.load(str(SURFACES / f'{name}-albedo.webp'))
    img.name = f'{name}-grain'
    img.scale(768, 768)
    pixels = np.empty(768 * 768 * 4, np.float32)
    img.pixels.foreach_get(pixels)
    rgb = pixels.reshape(-1, 4)[:, :3]
    tint = np.array(b.inputs['Base Color'].default_value[:3])
    rgb[:] = tint * (1 + amount * (rgb / rgb.mean(axis=0) - 1))
    img.pixels.foreach_set(np.clip(pixels, 0, 1))
    img.update()
    img.pack()
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image = img
    nt.links.new(tex.outputs['Color'], b.inputs['Base Color'])


def wood(key, old):
    finished = set()
    for obj in meshes():
        m = obj.active_material
        if not m or not (m.name.startswith('wood ') or
                         key == 'shelves' and m.name == 'linen' and not old):
            continue
        if m not in finished:
            texture(m, 'wood', .19 if key == 'shelves' else .76)
            finished.add(m)
        mesh = obj.data
        uv = mesh.uv_layers.active or mesh.uv_layers.new()
        for face in mesh.polygons:
            axis = max(range(3), key=lambda i: abs(face.normal[i]))
            u, v = [(1, 2), (0, 2), (0, 1)][axis]
            if obj.dimensions[u] < obj.dimensions[v]:
                u, v = v, u
            for loop in face.loop_indices:
                p = obj.matrix_world @ mesh.vertices[mesh.loops[loop].vertex_index].co
                uv.data[loop].uv = (p[v] / 1.83, p[u] / 1.83)


def align(parts, size, tolerance=.045):
    # Locations and transforms become mesh coordinates. No movable
    # subobjects, extra scale or offset left for the runtime to apply.
    points = np.array([tuple(o.matrix_world @ v.co) for o in parts for v in o.data.vertices])
    low, high = points.min(axis=0), points.max(axis=0)
    delta = high - low
    if not np.isfinite(delta).all() or max(abs(delta / size - 1)) > tolerance:
        raise ValueError(f'wrong size before alignment: {delta}, brief {size}')
    offset = (low + high) / 2
    offset[2] = low[2]
    transform = Matrix.Diagonal((*list(np.array(size)/delta), 1)) @ Matrix.Translation(-Vector(offset))
    for obj in parts:
        if obj.data.users > 1:
            obj.data = obj.data.copy()
        obj.data.transform(transform @ obj.matrix_world)
        obj.parent = None
        obj.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update()


def solid(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    ok = (bool(bm.faces) and all(e.is_manifold and e.is_contiguous for e in bm.edges)
          and all(v.link_faces for v in bm.verts) and bm.calc_volume(signed=True) > 0
          and all(t.area > 1e-13 for t in mesh.loop_triangles))
    bm.free()
    return ok


def simplify(parts, ratio):
    # Reduce each solid independently so that a cap, a foot or a key
    # cannot disappear inside a larger component. Fall back per solid.
    scene = bpy.context.scene
    copies = []
    for obj in parts:
        copy = obj.copy()
        scene.collection.objects.link(copy)
        copies.append(copy)
        tris = len(obj.data.loop_triangles)
        if tris > 16 and not obj.name.startswith(('Tail fitment', 'Rear marker')):
            mod = copy.modifiers.new('Distance', 'DECIMATE')
            mod.ratio = max(ratio, 12 / tris)
            mod.use_collapse_triangulate = True
    graph = bpy.context.evaluated_depsgraph_get()
    reduced = [bpy.data.meshes.new_from_object(o.evaluated_get(graph)) for o in copies]
    for obj, copy, mesh in zip(parts, copies, reduced):
        copy.modifiers.clear()
        if solid(mesh):
            copy.data = mesh
        else:
            copy.data = obj.data.copy()
    return copies


def export(parts, path):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in parts:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.export_scene.gltf(filepath=str(path), export_format='GLTF_SEPARATE',
                              use_selection=True, export_cameras=False, export_lights=False,
                              export_animations=False, export_skins=False, export_morph=False,
                              export_yup=True, export_image_format='JPEG', export_jpeg_quality=95,
                              export_extras=False, export_attributes=False, export_vertex_color='NONE')
    # Strip timestamps and unreferenced scene metadata from the portable files.
    doc = json.loads(path.read_text())
    for image in doc.get('images', []):
        if image['uri'].lower().endswith(('.jpeg', '.jpg')):
            strip_comments(path.parent / image['uri'])
    path.write_text(json.dumps(doc, separators=(',', ':')) + '\n', encoding='utf-8', newline='\n')


def readback(path):
    reset()
    if bpy.ops.import_scene.gltf(filepath=str(path)) != {'FINISHED'} or not meshes():
        raise ValueError('cannot open ' + str(path))
    for material in bpy.data.materials:
        if material.use_nodes:
            for node in material.node_tree.nodes:
                if node.type == 'TEX_IMAGE' and (not node.image or not node.image.size[0]):
                    raise ValueError('missing texture')
    bpy.context.view_layer.update()


def finish(brief, out, work, scan=None):
    key = brief['id']
    reset()
    if scan:
        readback(scan)
        if any(o.type not in ('MESH', 'EMPTY') or o.animation_data for o in bpy.context.scene.objects):
            raise ValueError('non-static input')
        for o in meshes():
            bm = bmesh.new()
            bm.from_mesh(o.data)
            bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.000001)
            bm.to_mesh(o.data)
            bm.free()
    else:
        author(key, False, work)
        wood(key, False)
    # Drop sculpt datablocks no longer referenced after a bake. Otherwise a
    # fresh run and a reopened master allocate different LOD mesh suffixes.
    for unused in list(bpy.data.meshes):
        if unused.users == 0:
            bpy.data.meshes.remove(unused)
    parts = meshes()
    # A knife-edge pillow seam ends at two coincident quad corners. Force
    # each corner diagonal through the interior before glTF triangulation
    # or simplification can peel a pair of identical triangles away.
    for obj in parts:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        corners = [v for v in bm.verts if len(v.link_edges) == 2]
        for corner in corners:
            for f in list(corner.link_faces):
                if len(f.verts) == 4:
                    opposite = next(v for v in f.verts if v != corner and not bm.edges.get((v,corner)))
                    bmesh.utils.face_split(f, corner, opposite)
        if corners:
            bm.to_mesh(obj.data)
        bm.free()
    align(parts, brief['size'])
    bad = [o.name for o in parts if not solid(o.data)]
    if bad:
        raise ValueError('open, loose or inverted: ' + str(bad))
    for i, ratio in enumerate((1, .48, .19)):
        level = simplify(parts, ratio) if i else parts
        if i:
            align(level, brief['size'], .08)
        export(level, out / f'lod{i}.gltf')
        if i:
            for o in level:
                bpy.data.objects.remove(o, do_unlink=True)
    for i in (2, 1, 0):
        readback(out / f'lod{i}.gltf')
        print('REOPENED', key, i, sum(len(o.data.loop_triangles) for o in meshes()))


if __name__ == '__main__':
    slot, output, working, *options = sys.argv[sys.argv.index('--')+1:]
    brief = json.loads((HERE/'briefs.json').read_text())[slot]
    out, work = Path(output).resolve(), Path(working).resolve()
    out.mkdir(parents=True, exist_ok=True)
    work.mkdir(parents=True, exist_ok=True)
    if 'picture' not in options:
        finish(brief, out, work, Path(options[0]) if options and options[0] != 'models' else None)
    if 'models' not in options:
        from studio import preview
        preview(brief, out, work)
