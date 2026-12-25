"""Adapted from docs/reports/2026-12-24-sofa-trial/sofa.py.
The Blender master is procedural. Coarse cloth carries a tangent-space bake
from the sculpt, cavity shading, and the game's own scanned linen.
"""
import bpy
import math
import numpy as np

hexc = lambda h: tuple((((int(h[i:i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) > 10 else int(h[i:i + 2], 16) / 255 / 12.92 for i in (0, 2, 4)))
COL = dict(Granite='827f7c', Mist='b7b0a5', Plum='552642', Orange='e5773c', Cocoa='593728')
PARTS = [('deck', 'Granite', (-4.6, 0.412, -1.82), (1.4, 0.19, 0.55), 0)] + [(f'seat{i}', 'Mist', (-5.412 + 0.812 * i, 0.647, -1.696), (0.406, 0.101, 0.458), 0) for i in range(3)] + [(f'back{i}', 'Mist', (-5.412 + 0.812 * i, 0.931, -2.185), (0.41, 0.326, 0.165), 0) for i in range(3)] + [(f'arm{s}', 'Granite', (-4.6 + s * 1.298, 0.741, -1.81), (0.123, 0.253, 0.535), 0) for s in (-1, 1)] + [('plum', 'Plum', (-3.928, 0.895, -1.89), (0.226, 0.182, 0.137), -12), ('orange', 'Orange', (-4.198, 0.841, -1.675), (0.189, 0.116, 0.172), 8)]
B = lambda p: (p[0], -p[2], p[1])

def obj(name, v, f, smooth=True):
    m = bpy.data.meshes.new(name)
    m.from_pydata([tuple(p) for p in v], [], f)
    m.validate()
    m.update()
    o = bpy.data.objects.new(name, m)
    bpy.context.scene.collection.objects.link(o)
    if smooth:
        m.polygons.foreach_set('use_smooth', [True] * len(m.polygons))
    return o

def flat(name, c, rough=0.74):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*c, 1)
    b.inputs['Roughness'].default_value = rough
    return m

def box(name, c, h, mat):
    x, y, z = B(c)
    a, b_, c_ = (h[0], h[2], h[1])
    v = [(x + sx * a, y + sy * b_, z + sz * c_) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    o = obj(name, v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], False)
    o.data.materials.append(mat)
    return o

def swatch_cushion(name, col, c, r, tilt):
    cu = lambda t: math.copysign(abs(t) ** 0.44, t)
    v = []
    f = []
    ca, sa = (math.cos(math.radians(tilt)), math.sin(math.radians(tilt)))
    for j in range(11):
        lat = (j - 5) * math.pi / 10
        w = cu(math.cos(lat)) if 0 < j < 10 else 0
        for i in range(20):
            a = i * math.pi / 10
            p = (r[0] * w * cu(math.sin(a)), r[1] * (cu(math.sin(lat)) if 0 < j < 10 else -1 if j == 0 else 1), r[2] * w * cu(math.cos(a)))
            p = (p[0] * ca - p[1] * sa, p[0] * sa + p[1] * ca, p[2])
            v.append(B((c[0] + p[0], c[1] + p[1], c[2] + p[2])))
    for j in range(10):
        for i in range(20):
            f.append((j * 20 + i, j * 20 + (i + 1) % 20, (j + 1) * 20 + (i + 1) % 20, (j + 1) * 20 + i))
    o = obj(name, v, f)
    o.data.materials.append(flat(name, hexc(COL[col])))
    return o

def noise(p, scale, seed):
    r = np.random.default_rng(seed)
    n = np.zeros(len(p))
    for _ in range(48):
        k = r.normal(size=3) * scale
        n += np.sin(p @ k + r.uniform(0, 6.28))
    return n / 48 ** 0.5

def grid(n):
    t = np.linspace(-1, 1, n + 1)
    V = []
    F = []
    o = 0
    for ax in range(3):
        for sg in (-1, 1):
            u, w = np.meshgrid(t, t, indexing='ij')
            p = np.zeros((n + 1, n + 1, 3))
            p[..., ax] = sg
            p[..., (ax + 1) % 3] = u
            p[..., (ax + 2) % 3] = w
            V.append(p.reshape(-1, 3))
            i = np.arange((n + 1) ** 2).reshape(n + 1, n + 1) + o
            q = np.stack([i[:-1, :-1], i[1:, :-1], i[1:, 1:], i[:-1, 1:]], -1).reshape(-1, 4)
            F.append(q if sg > 0 else q[:, ::-1])
            o += (n + 1) ** 2
    return (np.concatenate(V), np.concatenate(F))

def cushion(n, h, puff, seed, wr, fine, lean=0, round_=0.045, sit=0):
    c, F = grid(n)
    c = np.sign(c) * np.abs(c) ** 0.92
    h = np.array(h)
    r = min(round_, h.min() * 0.9)
    q = c * h
    inner = np.clip(q, -(h - r), h - r)
    d = q - inner
    L = np.linalg.norm(d, axis=1, keepdims=True)
    p = inner + np.where(L > 1e-09, d / np.maximum(L, 1e-09) * r, 0)
    for ax in range(3):
        a, b = ((ax + 1) % 3, (ax + 2) % 3)
        bulge = (1 - np.abs(p[:, a] / h[a]).clip(0, 1) ** 2.6) * (1 - np.abs(p[:, b] / h[b]).clip(0, 1) ** 2.6)
        p[:, ax] += np.sign(p[:, ax]) * (np.abs(c[:, ax]) > 0.999) * bulge * puff[ax] * h[ax]
    if fine:
        nrm = d / np.maximum(L, 1e-09)
        nrm[L[:, 0] < 1e-09] = np.eye(3)[np.abs(c[L[:, 0] < 1e-09]).argmax(1)] * np.sign(c[L[:, 0] < 1e-09])
        edge = np.sort(1 - np.abs(c), axis=1)[:, 1]
        along = np.argsort(np.abs(c), axis=1)[:, 0]
        t = p[np.arange(len(p)), along]
        g = np.random.default_rng(seed + 50)
        pk = sum((np.sin(t * g.uniform(45, 150) + g.uniform(0, 6.28)) * g.uniform(0.4, 1) for _ in range(9))) / 3
        reach = 0.09 + 0.05 * noise(p, 9, seed + 4)
        p += nrm * ((pk * 0.0026 * np.exp(-np.abs(edge - 0.035) / reach.clip(0.03)) + noise(p, 4.5, seed + 3) * 0.0052 + noise(p, 17, seed) * 0.0011) * wr)[:, None]
        p[:, 2] -= sit * np.exp(-((p[:, 0] / 0.2) ** 2 + ((p[:, 1] + 0.05) / 0.2) ** 2)) * (c[:, 2] > 0.5)
        seam = np.exp(-((edge * h.max() - 0.0) / 0.006) ** 2)
        p += nrm * (seam * 0.0045)[:, None]
    if lean:
        a = math.radians(lean)
        y, z = (p[:, 1].copy(), p[:, 2].copy())
        p[:, 1] = y * math.cos(a) - z * math.sin(a)
        p[:, 2] = y * math.sin(a) + z * math.cos(a)
    return (p, F)

def pillow(n, w, ht, t, seed, fine):
    u = np.linspace(-1, 1, n + 1)
    X, Z = np.meshgrid(u, u, indexing='ij')
    V = []
    F = []
    o = 0
    for sg in (-1, 1):
        th = ((1 - np.abs(X) ** 2.2) * (1 - np.abs(Z) ** 2.2)).clip(0) ** 0.62
        p = np.stack([X * w * (1 - 0.07 * (1 - Z ** 2)), sg * t * th, Z * ht * (1 - 0.07 * (1 - X ** 2))], -1).reshape(-1, 3)
        if fine:
            e = np.minimum(1 - np.abs(X), 1 - np.abs(Z)).reshape(-1)
            p[:, 1] += sg * (noise(p, 22, seed) * 0.002 - np.abs(noise(p * np.array([1.5, 1, 1.5]), 24, seed + 1)) * 0.006 * np.exp(-e / 0.22)) * (e > 0)
        V.append(p)
        i = np.arange((n + 1) ** 2).reshape(n + 1, n + 1) + o
        q = np.stack([i[:-1, :-1], i[1:, :-1], i[1:, 1:], i[:-1, 1:]], -1).reshape(-1, 4)
        F.append(q[:, ::-1] if sg > 0 else q)
        o += (n + 1) ** 2
    return (np.concatenate(V), np.concatenate(F))

def realistic(n, fine):
    out = []

    def add(name, col, pf, at, rz=0, rx=0, ry=0):
        p, F = pf
        p = p.copy()
        for ax, deg in ((0, rx), (1, ry), (2, rz)):
            a = math.radians(deg)
            i, j = ((ax + 1) % 3, (ax + 2) % 3)
            pi, pj = (p[:, i].copy(), p[:, j].copy())
            p[:, i] = pi * math.cos(a) - pj * math.sin(a)
            p[:, j] = pi * math.sin(a) + pj * math.cos(a)
        o = obj(name, p + np.array(at), F.tolist())
        o['col'] = col
        out.append(o)
    x0, y0 = (-4.6, 1.79)
    add('frame', 'Granite', cushion(max(6, n), (1.4, 0.5, 0.135), (0, 0, 0), 1, 0.35, fine, round_=0.02), (x0, y0 + 0.02, 0.235))
    add('rear', 'Granite', cushion(max(6, n), (1.4, 0.085, 0.3), (0, 0.05, 0.01), 2, 0.5, fine, round_=0.04), (x0, y0 + 0.5, 0.56))
    for i, s in enumerate((-1, 1)):
        add(f'arm{i}', 'Granite', cushion(n, (0.115, 0.545, 0.245), (0.1, 0.01, 0.03), 3 + i, 0.7, fine, round_=0.05), (x0 + s * 1.3, y0, 0.42))
    for i in range(3):
        add(f'seat{i}', 'Mist', cushion(n, (0.391, 0.44, 0.088), (0.01, 0.02, 0.24), 10 + i, 1.0, fine, round_=0.05, sit=[0.012, 0.004, 0.009][i]), (x0 + 0.79 * (i - 1), y0 - 0.1, 0.462 + 0.004 * i), rz=[0.6, -0.4, 0.8][i])
        add(f'back{i}', 'Mist', cushion(n, (0.388, 0.095, 0.235), (0.01, 0.55, 0.05), 20 + i, 1.15, fine, round_=0.06), (x0 + 0.79 * (i - 1), y0 + 0.318, 0.745), rx=-11, rz=[-0.8, 0.9, -0.5][i])
    add('plum', 'Plum', pillow(11 if not fine else n, 0.245, 0.235, 0.095, 31, fine), (-3.86, y0 + 0.12, 0.765), rx=-24, ry=9, rz=-14)
    add('orange', 'Orange', pillow(11 if not fine else n, 0.2, 0.19, 0.08, 33, fine), (-4.17, y0 + 0.04, 0.725), rx=-30, ry=-12, rz=9)
    return out

def build(old, surfaces, work):
    S=bpy.context.scene
    if old:
        parts = [box('base', (-4.6, 0.182, -1.83), (1.32, 0.095, 0.48), flat('base', hexc(COL['Cocoa'])))] + [swatch_cushion(*p) for p in PARTS]
    else:
        lo = realistic(9, False)
        hi = realistic(96, True)
        for o in lo:
            a = o.data.color_attributes.new('col', 'FLOAT_COLOR', 'CORNER')
            c = hexc(COL[o['col']])
            a.data.foreach_set('color', [*c, 1] * len(a.data))
        bpy.ops.object.select_all(action='DESELECT')
        [o.select_set(True) for o in lo]
        bpy.context.view_layer.objects.active = lo[0]
        bpy.ops.object.join()
        L = lo[0]
        L.name = 'sofa_LOD0'
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.remove_doubles(threshold=1e-05)
        bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.004)
        bpy.ops.uv.average_islands_scale()
        bpy.ops.uv.pack_islands(margin=0.004)
        bpy.ops.object.mode_set(mode='OBJECT')
        me = L.data
        N = 1536
        M = bpy.data.materials.new('bake')
        M.use_nodes = True
        nt = M.node_tree
        b = nt.nodes['Principled BSDF']
        me.materials.clear()
        me.materials.append(M)
        img = nt.nodes.new('ShaderNodeTexImage')
        nt.nodes.active = img

        def bake(kind, name, sel, samples, **k):
            i = bpy.data.images.new(name, N, N, alpha=False, float_buffer=False, is_data=kind != 'EMIT')
            img.image = i
            S.cycles.samples = samples
            bpy.ops.object.select_all(action='DESELECT')
            [h.select_set(sel) for h in hi]
            L.select_set(True)
            bpy.context.view_layer.objects.active = L
            bpy.ops.object.bake(type=kind, use_selected_to_active=sel, cage_extrusion=0.03 if sel else 0, max_ray_distance=0.07 if sel else 0, margin=12, **k)
            a = np.empty(N * N * 4, np.float32)
            i.pixels.foreach_get(a)
            return (i, a.reshape(N, N, 4))
        nimg, _ = bake('NORMAL', 'normal', True, 4)
        _, ao = bake('AO', 'ao', True, 12)
        [h.hide_set(True) for h in hi]
        at = nt.nodes.new('ShaderNodeAttribute')
        at.attribute_name = 'col'
        em = nt.nodes.new('ShaderNodeEmission')
        nt.links.new(at.outputs['Color'], em.inputs['Color'])
        mo = nt.nodes['Material Output']
        nt.links.new(em.outputs[0], mo.inputs['Surface'])
        cimg, col = bake('EMIT', 'albedo', False, 1)
        occ = ao[..., :1]
        col[..., :3] *= 0.3 + 0.7 * occ ** 0.9
        cimg.pixels.foreach_set(col.ravel())
        cimg.update()

        def swatch(kind):
            src = bpy.data.images.load(str(surfaces / ('fabric-' + kind + '.webp')))
            src.colorspace_settings.name = 'Non-Color'
            src.scale(320, 320)
            a = np.empty(320 * 320 * 4, np.float32)
            src.pixels.foreach_get(a)
            return np.tile(a.reshape(320, 320, 4), (5, 5, 1))[:N, :N, :3]
        weave = swatch('albedo').mean(axis=2)
        col[..., :3] *= np.clip(1 + (weave / weave.mean() - 1) * 0.75, 0.54, 1.5)[..., None]
        cimg.pixels.foreach_set(np.clip(col, 0, 1).ravel())
        cimg.update()
        normal = np.empty(N * N * 4, np.float32)
        nimg.pixels.foreach_get(normal)
        normal = normal.reshape(N, N, 4)
        normal[..., :2] += (swatch('normal')[..., :2] - 0.5) * 0.46
        nimg.pixels.foreach_set(np.clip(normal, 0, 1).ravel())
        nimg.update()
        for img in (cimg, nimg):
            img.filepath_raw = str(work / (img.name + '.png'))
            img.file_format = 'PNG'
            img.save()
        for h in hi:
            bpy.data.objects.remove(h, do_unlink=True)
        nt.nodes.clear()
        mo = nt.nodes.new('ShaderNodeOutputMaterial')
        b = nt.nodes.new('ShaderNodeBsdfPrincipled')
        b.inputs['Roughness'].default_value = 0.81
        nt.links.new(b.outputs[0], mo.inputs[0])
        al = nt.nodes.new('ShaderNodeTexImage')
        al.image = cimg
        nt.links.new(al.outputs[0], b.inputs['Base Color'])
        nor = nt.nodes.new('ShaderNodeTexImage')
        nor.image = nimg
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nt.links.new(nor.outputs[0], nm.inputs['Color'])
        nt.links.new(nm.outputs[0], b.inputs['Normal'])
        me.color_attributes.remove(me.color_attributes['col'])
        legs = flat('walnut', hexc('75462c'), 0.45)
        for i, (sx, sz) in enumerate(((-1, -1), (-1, 1), (1, -1), (1, 1))):
            box(f'leg{i}', (-4.6 + sx * 1.28, 0.045, -1.79 + sz * 0.42), (0.028, 0.056, 0.028), legs)
        # The trial left the cushion tops 14 cm below the proxy. Restore
        # the occupied height before the common scale check, feet included.
        for part in bpy.context.scene.objects:
            part.scale.z = 1.14
