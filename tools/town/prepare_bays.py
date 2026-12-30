"""Adapt the local American Suburb 05 and 07 garage bays before export.

The indices refer to the original FBX loop triangles from Blender 5.2.
Keep the downloaded originals untouched. All construction is in world metres.
"""
from pathlib import Path

import bpy
from mathutils import Matrix


def prepare(obj, folder: Path, index: int):
    if index not in (5, 7) or obj.data.get('street_bay') == index:
        return
    assert bpy.app.background and obj.name == f'AS_ExteriorOnly_House_{index:02d}'
    old = obj.data
    assert tuple(m.name for m in old.materials) == ('AS_Residential_Set', 'AS_Garage_Gate')
    old.calc_loop_triangles()
    assert len(old.loop_triangles) == {5: 3440, 7: 2770}[index]
    vertices, faces, normals, coords, slots = [], [], [], [], []
    to_local = obj.matrix_world.inverted()

    def copy_part(src, selection, change=None, crop=None):
        mesh = src.data
        mesh.calc_loop_triangles()
        transform = to_local @ change @ src.matrix_world if change else Matrix.Identity(4)
        normal = transform.to_3x3().inverted().transposed()
        remap = {}
        uv = mesh.uv_layers[0].data
        for i in selection:
            tri = mesh.loop_triangles[i]
            face = []
            for j in tri.loops:
                vi = mesh.loops[j].vertex_index
                if vi not in remap:
                    remap[vi] = len(vertices)
                    point = transform @ mesh.vertices[vi].co
                    if change:
                        # Snap the moved panels' integer-metre joints. The
                        # original FBX uses centimetres and sub-micron offsets.
                        for axis, value in enumerate(point):
                            joint = round(value / 100) * 100
                            if abs(value - joint) < .001:
                                point[axis] = joint
                    vertices.append(point)
                face.append(remap[vi])
                value = uv[j].uv.copy()
                if crop:
                    crop(value)
                coords.append(value)
                normals.append((normal @ mesh.corner_normals[j].vector).normalized())
            faces.append(face)
            slots.append(tri.material_index)

    if index == 5:
        # Preserve both small windows, exchanging the two 2 m panels
        # with the 4 m side gate and its own full-depth jambs.
        copy_part(obj, [i for i in range(3440) if not (1486 <= i < 1572 or 3138 <= i < 3184)])
        for first, offset in ((1486, 1), (1528, -1)):
            copy_part(obj, range(first, first + 42), Matrix((
                (0, -1, 0, offset), (1, 0, 0, -7), (0, 0, 1, 0), (0, 0, 0, 1))))
        copy_part(obj, range(3138, 3184), Matrix((
            (0, 1, 0, 7), (-1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1))))
        # Divide the blank panel between the two reveals at the same texel scale.
        for offset, edge in ((1, .8741), (-4, .99632)):
            def half(uv):
                uv.x = edge + (uv.x - edge) * .5
            copy_part(obj, (1570, 1571), Matrix((
                (1, 0, 0, 0), (0, .5, 0, offset), (0, 0, 1, 0), (0, 0, 0, 1))), half)
    else:
        # The white house has a 4 m wing with 50 cm more headroom.
        # Remove the window and plinth, retain the siding above the gate.
        copy_part(obj, [i for i in range(2770)
                        if not (706 <= i < 748 or 1432 <= i < 1434 or 1742 <= i < 1744)])

        def lintel(uv):
            uv.y = .18536 + (uv.y - .18536) / 6
        copy_part(obj, (706, 707, 1432, 1433), Matrix((
            (1, 0, 0, 0), (0, 1, 0, 0), (0, 0, 1 / 6, 35 / 12), (0, 0, 0, 1))), lintel)
        previous = set(bpy.context.scene.objects)
        try:
            path, = folder.rglob('AS_ExteriorOnly_House_06.fbx')
            bpy.ops.wm.fbx_import(filepath=str(path))
            donor = bpy.context.scene.objects[path.stem]
            donor.data.calc_loop_triangles()
            assert len(donor.data.loop_triangles) == 3179
            assert [m.name.split('.')[0] for m in donor.data.materials] == [m.name for m in old.materials]
            copy_part(donor, range(2493, 2539), Matrix.Translation((0, 1, 0)))
        finally:
            for added in set(bpy.context.scene.objects) - previous:
                bpy.data.objects.remove(added, do_unlink=True)
            bpy.context.view_layer.objects.active = obj
            obj.select_set(True)

    # Both leaves must face the street (-X) and span the right bay.
    points = [obj.matrix_world @ v for v in vertices]
    leaves = []
    for face, slot in zip(faces, slots):
        if slot == 1:
            a, b, c = [points[j] for j in face]
            cross = (b - a).cross(c - a)
            if cross.length > 9:
                assert cross.normalized().x < -.999
                leaves.extend((a, b, c))
    assert len(leaves) == 6
    assert all(1.03 < v.x < 1.033 for v in leaves)
    assert abs(sum(v.y for v in leaves) / 6 + (3 if index == 5 else 2)) < .02
    result = bpy.data.meshes.new(old.name + '.StreetBay')
    result.from_pydata(vertices, [], faces)
    for material in old.materials:
        result.materials.append(material)
    result.polygons.foreach_set('material_index', slots)
    layer = result.uv_layers.new(name=old.uv_layers[0].name)
    layer.data.foreach_set('uv', [n for uv in coords for n in uv])
    result.normals_split_custom_set(normals)
    result.update()
    result['street_bay'] = index
    obj.data = result
