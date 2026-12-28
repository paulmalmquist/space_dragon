"""Turn, trim, size and cut a far level for the Tripo houses and cars, then write one glTF per family."""
import bpy, bmesh, sys, math, json, pathlib
from mathutils import Vector, Matrix

src, out = pathlib.Path(sys.argv[1]), pathlib.Path(sys.argv[2])
plan = json.loads(pathlib.Path(sys.argv[3]).read_text())

def load(name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(src / f'{name}.glb'))
    obs = [o for o in bpy.data.objects if o not in before and o.type == 'MESH']
    for o in [o for o in bpy.data.objects if o not in before and o.type != 'MESH']:
        for c in o.children: c.parent = None
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in [o for o in bpy.data.objects if o not in before and o != ob]: bpy.data.objects.remove(o)
    return ob

def bounds(ob):
    vs = [v.co for v in ob.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return mn, mx

def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)

report = {}
for fam, items in plan.items():
    for name, spec in items.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        ob = load(name)
        ob.data.transform(Matrix.Rotation(math.radians(spec['turn']), 4, 'Z'))
        mn, mx = bounds(ob)
        removed = 0
        if spec.get('trim'):
            h = mx.z - mn.z
            bm = bmesh.new(); bm.from_mesh(ob.data)
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
            hi = [v.co for v in bm.verts if v.co.z > mn.z + .3 * h]
            bx0, bx1 = min(v.x for v in hi) - .06 * h, max(v.x for v in hi) + .06 * h
            by0, by1 = min(v.y for v in hi) - .06 * h, max(v.y for v in hi) + .06 * h
            def outside(f):
                c = f.calc_center_median()
                return not (bx0 < c.x < bx1 and by0 < c.y < by1)
            low = mn.z + spec['trim'] * h
            dead = [f for f in bm.faces if f.calc_center_median().z < low and outside(f)]
            removed = len(dead)
            bmesh.ops.delete(bm, geom=dead, context='FACES')
            loose = [v for v in bm.verts if not v.link_faces]
            bmesh.ops.delete(bm, geom=loose, context='VERTS')
            # drop small islands left behind by the cut (kerb bits, stray leaves)
            bm.faces.ensure_lookup_table()
            seen, islands = set(), []
            for f in bm.faces:
                if f.index in seen: continue
                stack, isl = [f], []
                seen.add(f.index)
                while stack:
                    g = stack.pop(); isl.append(g)
                    for e in g.edges:
                        for k in e.link_faces:
                            if k.index not in seen: seen.add(k.index); stack.append(k)
                islands.append(isl)
            biggest = max(len(i) for i in islands)
            small = [f for i in islands if len(i) < max(40, biggest * .01) for f in i]
            removed += len(small)
            bmesh.ops.delete(bm, geom=small, context='FACES')
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
            bm.to_mesh(ob.data); bm.free()
        mn, mx = bounds(ob)
        # centre on the footprint, foot on z=0
        c = (mn + mx) / 2
        ob.data.transform(Matrix.Translation((-c.x, -c.y, -mn.z)))
        mn, mx = bounds(ob)
        w, d, h = mx.x - mn.x, mx.y - mn.y, mx.z - mn.z
        sx, sy = spec['width'] / w, spec['depth'] / d
        sz = spec.get('height', h * math.sqrt(sx * sy)) / h
        ob.data.transform(Matrix.Diagonal((sx, sy, sz, 1)))
        mn, mx = bounds(ob)
        key = 'house' if fam == 'houses' else 'car'
        ob.name = ob.data.name = f'{key}.{name}.LOD0'
        mat = ob.data.materials[0]; mat.name = f'tripo.{name}'
        for img in bpy.data.images:
            if img.packed_file or img.filepath: img.name = f'{name}-{img.name}'[:60]
        far = ob.copy(); far.data = ob.data.copy(); bpy.context.scene.collection.objects.link(far)
        far.name = far.data.name = f'{key}.{name}.LOD1'
        n0 = tris(ob)
        m = far.modifiers.new('cut', 'DECIMATE'); m.decimate_type = 'COLLAPSE'; m.ratio = spec['far'] / n0
        m.use_collapse_triangulate = True
        bpy.context.view_layer.objects.active = far; bpy.ops.object.modifier_apply(modifier='cut')
        root = bpy.data.objects.new(f'{key}.{name}', None); bpy.context.scene.collection.objects.link(root)
        ob.parent = root; far.parent = root; far.location.x = 0
        f = out / fam / name; f.mkdir(parents=True, exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=str(f / f'{name}.blend'))
        report[name] = {'family': fam, 'width': round(mx.x - mn.x, 3), 'depth': round(mx.y - mn.y, 3), 'height': round(mx.z - mn.z, 3),
                        'lod0': n0, 'lod1': tris(far), 'trimmedFaces': removed}
        print(name, report[name])
(out / 'report.json').write_text(json.dumps(report, indent=1))
