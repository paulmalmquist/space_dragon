"""Florida street houses for Town Drive (SD-169). Original procedural geometry, CC0 scans already in the repo.

    blender -b --factory-startup --python-exit-code 1 -P assets/source/houses/v1/houses.py -- OUT
    python3 assets/source/houses/v1/houses.py OUT          # the same, with the bpy module from pip

Writes OUT/houses.gltf (+ .bin and textures) holding twelve houses, each with LOD0 and LOD1, plus
OUT/houses.json (sizes, triangle counts, the palettes Unity may swap in). Nothing here touches the family's house,
the minivan, the route or any game state: these replace only the 83 code-made boxes along the street.

House-local axes, the way Unity sees them after import: +X towards the garage, -Z towards the street, +Y up,
origin at the centre of the footprint on the ground. The garage door is centred at x = 0.27 W and the entry walk
at x = -0.29 W, the same places the mapped driveways and garden beds already use.
"""
import json
import math
import os
import pathlib
import random
import sys

import numpy as np

try:
    import bpy
except ImportError:  # pragma: no cover
    raise SystemExit('Needs Blender or the bpy module.')
from mathutils import Vector

HERE = pathlib.Path(__file__).resolve().parent
REPO = HERE.parents[3]
SCANS = REPO / 'unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Art/v002'

# Nominal footprints: the importer scales x and z to each lot (at most about 8 %), never height.
SIZES = {'compact': (15.65, 12.25), 'standard': (18.5, 14.0)}

# Twelve compact houses, the size of every one of the 83 mapped lots, then six standard ones. plan: garage-forward L, flush with an entry alcove, U with a bedroom wing, two storeys.
VARIANTS = [
    # name, size, plan, roof, pitch(deg), windows, extras
    ('c0', 'compact', 'L', 'barrel', 22.6, 'colonial', {'porch': 'square', 'gutter': True, 'shutters': 'louver'}),
    ('c1', 'compact', 'flush', 'flat', 26.6, 'plain', {'porch': 'alcove', 'band': True, 'garage': 'carriage'}),
    ('c2', 'compact', 'L', 'metal', 22.6, 'plain', {'porch': 'round', 'shutters': 'bahama', 'gutter': True}),
    ('c3', 'compact', 'flush', 'barrel', 22.6, 'colonial', {'porch': 'alcove', 'band': True, 'keystone': True}),
    ('c4', 'compact', 'gable', 'flat', 26.6, 'colonial', {'porch': 'square', 'shutters': 'louver', 'garage': 'carriage'}),
    ('c5', 'compact', 'L', 'barrel', 24.0, 'plain', {'porch': 'arch', 'band': True}),
    ('c6', 'compact', 'U', 'barrel', 22.6, 'colonial', {'porch': 'arch', 'band': True, 'keystone': True}),
    ('c7', 'compact', 'L', 'flat', 26.6, 'colonial', {'porch': 'square', 'shutters': 'louver', 'gutter': True}),
    ('c8', 'compact', 'two', 'barrel', 22.6, 'plain', {'porch': 'round', 'band': True}),
    ('c9', 'compact', 'gable', 'metal', 24.0, 'plain', {'porch': 'square', 'shutters': 'bahama', 'garage': 'carriage'}),
    ('c10', 'compact', 'flush', 'flat', 26.6, 'colonial', {'porch': 'alcove', 'band': True, 'gutter': True}),
    ('c11', 'compact', 'two', 'flat', 26.6, 'colonial', {'porch': 'square', 'shutters': 'louver', 'garage': 'carriage'}),
    # Six bigger ones for the mapped buildings along the rest of the drive, most of which are 18 to 22 m by 13 to 16 m.
    ('s0', 'standard', 'U', 'barrel', 22.6, 'colonial', {'porch': 'arch', 'band': True, 'keystone': True, 'gutter': True}),
    ('s1', 'standard', 'L', 'flat', 26.6, 'colonial', {'porch': 'square', 'shutters': 'louver', 'gutter': True}),
    ('s2', 'standard', 'two', 'barrel', 22.6, 'plain', {'porch': 'round', 'band': True}),
    ('s3', 'standard', 'gable', 'metal', 24.0, 'plain', {'porch': 'square', 'shutters': 'bahama', 'garage': 'carriage'}),
    ('s4', 'standard', 'flush', 'flat', 26.6, 'colonial', {'porch': 'alcove', 'band': True, 'gutter': True}),
    ('s5', 'standard', 'L', 'barrel', 24.0, 'plain', {'porch': 'arch', 'shutters': 'bahama'}),
]

# Florida palettes (linear-ish sRGB 0-1). Unity swaps these per lot; the export uses the variant's own index.
PALETTES = [
    {'name': 'ivory', 'stucco': (.86, .83, .76), 'band': (.95, .93, .88), 'trim': (.95, .95, .93), 'door': (.20, .14, .10), 'shutter': (.30, .36, .33)},
    {'name': 'sand', 'stucco': (.80, .72, .60), 'band': (.92, .88, .80), 'trim': (.96, .95, .92), 'door': (.33, .19, .11), 'shutter': (.42, .30, .22)},
    {'name': 'sage', 'stucco': (.67, .71, .62), 'band': (.90, .90, .85), 'trim': (.96, .96, .94), 'door': (.14, .20, .25), 'shutter': (.22, .30, .30)},
    {'name': 'butter', 'stucco': (.90, .84, .64), 'band': (.97, .95, .88), 'trim': (.97, .97, .95), 'door': (.12, .24, .34), 'shutter': (.16, .30, .40)},
    {'name': 'grey', 'stucco': (.70, .70, .68), 'band': (.88, .88, .86), 'trim': (.96, .96, .96), 'door': (.10, .10, .11), 'shutter': (.12, .13, .15)},
    {'name': 'coral', 'stucco': (.88, .72, .62), 'band': (.96, .92, .86), 'trim': (.97, .96, .94), 'door': (.12, .28, .30), 'shutter': (.16, .36, .38)},
    {'name': 'white', 'stucco': (.90, .90, .88), 'band': (.96, .96, .95), 'trim': (.97, .97, .97), 'door': (.30, .10, .08), 'shutter': (.15, .19, .26)},
    {'name': 'taupe', 'stucco': (.66, .60, .53), 'band': (.88, .84, .76), 'trim': (.95, .94, .90), 'door': (.25, .16, .10), 'shutter': (.28, .22, .16)},
]
# Real paint reflects at most about 0.8 of the light; the first night's values were brighter than that and washed the
# street out (the screenshot judge's light range fell on two street views). Keep the paint inside a real range.
PALETTES = [dict(p, stucco=tuple(round(c * .85, 3) for c in p['stucco']), band=tuple(round(c * .9, 3) for c in p['band']),
                 trim=tuple(round(c * .86, 3) for c in p['trim'])) for p in PALETTES]
ROOF_TINTS = {'barrel': [(1.0, .92, .86), (1.0, .80, .70), (.95, .95, .92)], 'flat': [(.62, .62, .62), (.48, .40, .34), (.80, .76, .70)],
              'metal': [(.60, .62, .64), (.70, .70, .68)]}

WALL = 2.85        # plate height of one storey above the slab
SLAB = .20
TILE_U, TILE_V = 6.4, 9.0      # metres per repeat of the clay scan across and up the slope
BARREL_PERIOD = TILE_U / 23    # the scan has 23 cap-and-pan pairs across
BARREL_PHASE = 2.342           # measured from the scan's normal map (normal-x Fourier phase)


def rnd(seed):
    return random.Random(seed)


# ---------------------------------------------------------------- geometry accumulator
class Geo:
    def __init__(self):
        self.parts = {}   # material -> (verts, faces, uvs, normals or None)

    def _p(self, mat):
        if mat not in self.parts:
            self.parts[mat] = ([], [], [], [])
        return self.parts[mat]

    def poly(self, pts, mat, uv=None, scale=2.5, normals=None, facing=None):
        verts, faces, uvs, nrm = self._p(mat)
        pts = [Vector(p) for p in pts]
        if facing is not None:
            # Unity culls back faces: turn the polygon so its front faces `facing`.
            n0 = Vector((0, 0, 0))
            for i in range(len(pts)):
                n0 += pts[i].cross(pts[(i + 1) % len(pts)])
            if n0.dot(Vector(facing)) < 0:
                pts = pts[::-1]
                if uv is not None: uv = uv[::-1]
                if normals is not None: normals = normals[::-1]
        if uv is None:
            n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
            if n.length < 1e-9 and len(pts) > 3:
                n = (pts[2] - pts[0]).cross(pts[3] - pts[0])
            n = n.normalized() if n.length > 1e-9 else Vector((0, 0, 1))
            if abs(n.z) > .7:
                uv = [(p.x / scale, p.y / scale) for p in pts]
            else:
                t = Vector((0, 0, 1)).cross(n).normalized()
                uv = [(p.dot(t) / scale, p.z / scale) for p in pts]
        start = len(verts)
        verts.extend(pts)
        uvs.extend(uv)
        nrm.extend(normals if normals is not None else [None] * len(pts))
        faces.append(tuple(range(start, start + len(pts))))

    def quad(self, a, b, c, d, mat, **kw):
        self.poly([a, b, c, d], mat, **kw)

    def box(self, c, size, mat, yaw=0., scale=2.5, skip=()):
        """Axis box at centre c (x, y, z) with size (sx, sy, sz), turned yaw about z. skip: faces to leave out."""
        sx, sy, sz = (s / 2 for s in size)
        cs, sn = math.cos(yaw), math.sin(yaw)
        def P(x, y, z):
            return Vector((c[0] + cs * x - sn * y, c[1] + sn * x + cs * y, c[2] + z))
        v = [P(x, y, z) for z in (-sz, sz) for y in (-sy, sy) for x in (-sx, sx)]
        faces = {'-z': (0, 2, 3, 1), '+z': (4, 5, 7, 6), '-y': (0, 1, 5, 4), '+y': (2, 6, 7, 3), '-x': (0, 4, 6, 2), '+x': (1, 3, 7, 5)}
        for k, f in faces.items():
            if k not in skip:
                self.poly([v[i] for i in f], mat, scale=scale)

    def tube(self, path, radius, mat, sides=8, cap=True, half=False, up=Vector((0, 0, 1)), uvlen=1.):
        path = [Vector(p) for p in path]
        rings = []
        for i, p in enumerate(path):
            along = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
            side = along.cross(up)
            side = side.normalized() if side.length > .05 else Vector((1, 0, 0))
            u2 = side.cross(along).normalized()
            r = radius[i] if isinstance(radius, (list, tuple)) else radius
            span = math.pi if half else 2 * math.pi
            n = sides + (1 if half else 0)
            rings.append([p + r * (math.cos(span * j / sides) * side + math.sin(span * j / sides) * u2) for j in range(n)])
        n = len(rings[0])
        acc = 0.
        for i in range(len(rings) - 1):
            seg = (path[i + 1] - path[i]).length
            for j in range(n if not half else n - 1):
                k = (j + 1) % n
                # Outward: the ring runs clockwise about the path, so go up the path first.
                self.quad(rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k], mat,
                          uv=[(j / sides, acc / uvlen), (j / sides, (acc + seg) / uvlen), (k / sides, (acc + seg) / uvlen), (k / sides, acc / uvlen)])
            acc += seg
        if cap and not half:
            back = (path[0] - path[1]).normalized() if len(path) > 1 else Vector((0, 0, -1))
            self.poly(rings[0], mat, facing=back)
            self.poly(rings[-1], mat, facing=-back)

    def triangles(self):
        return sum(len(f) - 2 for _, f, _, _ in self.parts.values() for f in f)


# ---------------------------------------------------------------- plan outline from rectangles
def _inside(pt, loop):
    x, y = pt
    hit = False
    for i in range(len(loop)):
        (x0, y0), (x1, y1) = loop[i], loop[(i + 1) % len(loop)]
        if (y0 > y) != (y1 > y) and x < x0 + (y - y0) * (x1 - x0) / (y1 - y0):
            hit = not hit
    return hit


def _edge_dist(pt, loop):
    x, y = pt
    best = 1e9
    for i in range(len(loop)):
        (x0, y0), (x1, y1) = loop[i], loop[(i + 1) % len(loop)]
        dx, dy = x1 - x0, y1 - y0
        t = max(0, min(1, ((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy)))
        best = min(best, ((x - x0 - t * dx) ** 2 + (y - y0 - t * dy) ** 2) ** .5)
    return best


def outline(rects):
    """Union of axis rectangles (u0, v0, u1, v1) -> list of CCW loops of (u, v)."""
    xs = sorted({r[0] for r in rects} | {r[2] for r in rects})
    ys = sorted({r[1] for r in rects} | {r[3] for r in rects})
    def inside(i, j):
        cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
        return any(r[0] < cx < r[2] and r[1] < cy < r[3] for r in rects)
    occ = {(i, j) for i in range(len(xs) - 1) for j in range(len(ys) - 1) if inside(i, j)}
    edges = {}
    for (i, j) in occ:
        # CCW: interior on the left
        if (i, j - 1) not in occ: edges[(xs[i], ys[j])] = (xs[i + 1], ys[j])
        if (i + 1, j) not in occ: edges[(xs[i + 1], ys[j])] = (xs[i + 1], ys[j + 1])
        if (i, j + 1) not in occ: edges[(xs[i + 1], ys[j + 1])] = (xs[i], ys[j + 1])
        if (i - 1, j) not in occ: edges[(xs[i], ys[j + 1])] = (xs[i], ys[j])
    loops = []
    while edges:
        start = next(iter(edges))
        loop, p = [start], edges.pop(start)
        while p != start:
            loop.append(p)
            p = edges.pop(p)
        # merge collinear
        out = []
        for k, q in enumerate(loop):
            a, b = loop[k - 1], loop[(k + 1) % len(loop)]
            if (a[0] == q[0] == b[0]) or (a[1] == q[1] == b[1]):
                continue
            out.append(q)
        loops.append(out)
    return loops


# ---------------------------------------------------------------- walls with openings
def wall(g, p0, p1, z0, z1, openings, mat, base_mat=None, base_h=.32):
    """p0->p1 is a CCW outline edge (outside on the right). openings: dicts with a0,a1,z0,z1,depth."""
    p0, p1 = Vector((p0[0], p0[1], 0)), Vector((p1[0], p1[1], 0))
    e = (p1 - p0)
    L = e.length
    e.normalize()
    out = Vector((e.y, -e.x, 0))
    def P(a, z, d=0.):
        return p0 + e * a - out * d + Vector((0, 0, z))
    cuts = sorted({0., L} | {o['a0'] for o in openings} | {o['a1'] for o in openings})
    for x0, x1 in zip(cuts, cuts[1:]):
        if x1 - x0 < 1e-6:
            continue
        holes = sorted((o['z0'], o['z1']) for o in openings if o['a0'] <= x0 + 1e-6 and o['a1'] >= x1 - 1e-6)
        bands, z = [], z0
        for h0, h1 in holes:
            if h0 > z: bands.append((z, h0))
            z = max(z, h1)
        if z < z1: bands.append((z, z1))
        for b0, b1 in bands:
            if base_mat and b0 < base_h < b1 and z0 < base_h:
                g.quad(P(x0, b0), P(x1, b0), P(x1, base_h), P(x0, base_h), base_mat)
                g.quad(P(x0, base_h), P(x1, base_h), P(x1, b1), P(x0, b1), mat)
            elif base_mat and b1 <= base_h:
                g.quad(P(x0, b0), P(x1, b0), P(x1, b1), P(x0, b1), base_mat)
            else:
                g.quad(P(x0, b0), P(x1, b0), P(x1, b1), P(x0, b1), mat)
    for o in openings:
        d = o['depth']
        a0, a1, h0, h1 = o['a0'], o['a1'], o['z0'], o['z1']
        rm = o.get('reveal', mat)
        down, up = Vector((0, 0, -1)), Vector((0, 0, 1))
        g.quad(P(a0, h1), P(a1, h1), P(a1, h1, d), P(a0, h1, d), rm, facing=down)          # head
        if h0 > z0 + 1e-3:
            g.quad(P(a0, h0, d), P(a1, h0, d), P(a1, h0), P(a0, h0), rm, facing=up)        # sill
        g.quad(P(a0, h0, d), P(a0, h0), P(a0, h1), P(a0, h1, d), rm, facing=e)            # jambs face into the opening
        g.quad(P(a1, h0), P(a1, h0, d), P(a1, h1, d), P(a1, h1), rm, facing=-e)
    return P, e, out


# ---------------------------------------------------------------- roofs
def roof_plane(g, E0, e, s, A, B, r0, r1, kind, mat, lod):
    """One sloped plane: eave from E0 along e for A metres; the top edge runs r0..r1 at slope distance B."""
    n = e.cross(s).normalized()
    def top(a):
        t = 1.
        if r0 > 1e-6: t = min(t, a / r0)
        if A - r1 > 1e-6: t = min(t, (A - a) / (A - r1))
        return B * max(0., min(1., t))
    if kind == 'barrel' and lod == 0:
        step = BARREL_PERIOD / 6
        amp = .045
        h = lambda a: -amp * math.sin(2 * math.pi * a / BARREL_PERIOD + BARREL_PHASE)
    elif kind == 'metal' and lod == 0:
        step, h = None, None
    else:
        step, h = None, None
    if step:
        cols = sorted(set([0., A, r0, r1] + [k * step for k in range(int(A / step) + 1)]))
        cols = [c for c in cols if 0 <= c <= A]
        for a0, a1 in zip(cols, cols[1:]):
            if a1 - a0 < 1e-5:
                continue
            t0, t1 = top(a0), top(a1)
            if t0 < 1e-4 and t1 < 1e-4:
                continue
            P = lambda a, b: E0 + e * a + s * b + n * h(a)
            uv = [(a0 / TILE_U, 0), (a1 / TILE_U, 0), (a1 / TILE_U, t1 / TILE_V), (a0 / TILE_U, t0 / TILE_V)]
            if t0 < 1e-4:
                g.poly([P(a0, 0), P(a1, 0), P(a1, t1)], mat, uv=uv[:3])
            elif t1 < 1e-4:
                g.poly([P(a0, 0), P(a1, 0), P(a0, t0)], mat, uv=[uv[0], uv[1], uv[3]])
            else:
                g.quad(P(a0, 0), P(a1, 0), P(a1, t1), P(a0, t0), mat, uv=uv)
    else:
        pts = [(0, 0), (A, 0)]
        if A - r1 > 1e-6: pts.append((r1, B))
        else: pts.append((A, B))
        if r0 > 1e-6: pts.append((r0, B))
        else: pts.append((0, B))
        clean = []
        for p in pts:
            if not clean or (abs(p[0] - clean[-1][0]) + abs(p[1] - clean[-1][1])) > 1e-6:
                clean.append(p)
        if len(clean) > 3 and abs(clean[-1][0] - clean[0][0]) + abs(clean[-1][1] - clean[0][1]) < 1e-6:
            clean.pop()
        su = 1.6 if kind == 'flat' else 4.0
        g.poly([E0 + e * a + s * b for a, b in clean], mat, uv=[(a / su, b / su) for a, b in clean])
        if kind == 'metal' and lod == 0:
            # standing seams every 0.45 m
            k = .45
            a = k
            while a < A - .05:
                t = top(a)
                if t > .05:
                    base = E0 + e * a
                    g.quad(base + n * .002, base + s * t + n * .002, base + s * t + n * .04, base + n * .04, mat,
                           uv=[(0, 0), (0, t), (.02, t), (.02, 0)])
                    g.quad(base + n * .04, base + s * t + n * .04, base + s * t + n * .002, base + n * .002, mat,
                           uv=[(0, 0), (0, t), (.02, t), (.02, 0)])
                a += k
    return n


def hip_roof(g, rect, zw, pitch, over, kind, mats, lod, gutter=False, gable=False, caps=True):
    """Hip (or front-to-back gable) roof over rect (u0, v0, u1, v1) whose walls stop at zw."""
    u0, v0, u1, v1 = rect
    o = over
    zf = zw + .12                 # top of the fascia / eave line of the tiles
    X0, Y0, X1, Y1 = u0 - o, v0 - o, u1 + o, v1 + o
    tp = math.tan(math.radians(pitch))
    cp = math.cos(math.radians(pitch))
    Lx, Ly = X1 - X0, Y1 - Y0
    corners = [Vector((X0, Y0, zf)), Vector((X1, Y0, zf)), Vector((X1, Y1, zf)), Vector((X0, Y1, zf))]
    along_x = Lx >= Ly
    half = (Ly if along_x else Lx) / 2
    rise = half * tp
    B = half / cp
    tile = mats['roof']
    if gable:
        along_x = False  # ridge runs front to back (gable faces the street)
        half = Lx / 2
        rise, B = half * tp, half / cp
    ridge = []
    for i in range(4):
        c0, c1 = corners[i], corners[(i + 1) % 4]
        e = (c1 - c0)
        A = e.length
        e.normalize()
        inward = Vector((-e.y, e.x, 0))
        s = (inward * cp + Vector((0, 0, math.sin(math.radians(pitch))))).normalized()
        runs_x = abs(e.x) > .5
        if gable:
            if runs_x:
                continue  # front and back are gable ends
            roof_plane(g, c0, e, s, A, B, 0., A, kind, tile, lod)
        elif runs_x == along_x:
            roof_plane(g, c0, e, s, A, B, half, A - half, kind, tile, lod)
        else:
            roof_plane(g, c0, e, s, A, B, A / 2, A / 2, kind, tile, lod)
    zr = zf + rise
    cx, cy = (X0 + X1) / 2, (Y0 + Y1) / 2
    if gable:
        r0, r1 = Vector((cx, Y0, zr)), Vector((cx, Y1, zr))
        lines = [(r0, r1)]
        # gable end walls (stucco triangles above the wall line), rakes and a vent
        for y, sgn in ((v0, -1), (v1, 1)):
            a = Vector((u0, y, zw)); b = Vector((u1, y, zw)); c = Vector((cx, y, zw + (cx - u0) * tp + .12 * 0))
            tri = [a, b, c] if sgn < 0 else [b, a, c]
            g.poly(tri, mats['stucco'])
            if lod == 0:
                vc = Vector((cx, y + sgn * .02, zw + (cx - u0) * tp * .45))
                g.box(vc, (.7, .04, .5), mats['trim'])
        for y in (Y0, Y1):
            for side in (-1, 1):
                xa = X0 if side < 0 else X1
                p_a, p_b = Vector((xa, y, zf)), Vector((cx, y, zr))
                d = (p_b - p_a).normalized()
                nrm = Vector((0, 1 if y == Y1 else -1, 0))
                w = .22
                g.quad(p_a, p_b, p_b - Vector((0, 0, w)), p_a - Vector((0, 0, w)), mats['trim'], scale=1., facing=nrm)
        rake_lines = []
    else:
        if along_x:
            r0, r1 = Vector((X0 + half, cy, zr)), Vector((X1 - half, cy, zr))
        else:
            r0, r1 = Vector((cx, Y0 + half, zr)), Vector((cx, Y1 - half, zr))
        lines = [(r0, r1)] if (r1 - r0).length > .05 else []
        ends = [r0, r1] if along_x else [r0, r1]
        # hips: each corner to the nearer ridge end
        for c in corners:
            end = min((r0, r1), key=lambda r: (Vector((r.x, r.y, 0)) - Vector((c.x, c.y, 0))).length)
            lines.append((c, end))
    if caps and kind in ('barrel', 'flat') and lod == 0:
        for a, b in lines:
            L = (b - a).length
            n = max(2, int(L / .42) + 1)
            path = [a.lerp(b, k / (n - 1)) + Vector((0, 0, .025)) for k in range(n)]
            radii = [.135 if k % 2 else .12 for k in range(n)]
            if kind == 'flat':
                radii = [.10] * n
            g.tube(path, radii, mats['cap'], sides=6, half=True, cap=False)
    elif caps and lod == 0 and kind == 'metal':
        for a, b in lines:
            g.tube([a + Vector((0, 0, .02)), b + Vector((0, 0, .02))], .07, mats['roof'], sides=4, half=True, cap=False)
    # fascia, soffit and gutter
    fascia = mats['trim']
    for i in range(4):
        c0, c1 = corners[i], corners[(i + 1) % 4]
        e = (c1 - c0).normalized()
        out = Vector((e.y, -e.x, 0))
        if gable and abs(e.x) > .5:
            # gable ends: soffit returns only
            continue
        a, b = c0, c1
        g.quad(a, b, b - Vector((0, 0, .24)), a - Vector((0, 0, .24)), fascia, scale=1., facing=out)
        # soffit, from the fascia bottom back to the wall
        w0 = Vector((u0, v0, 0)) if i == 0 else Vector((u1, v0, 0)) if i == 1 else Vector((u1, v1, 0)) if i == 2 else Vector((u0, v1, 0))
        w1 = Vector((u1, v0, 0)) if i == 0 else Vector((u1, v1, 0)) if i == 1 else Vector((u0, v1, 0)) if i == 2 else Vector((u0, v0, 0))
        zs = zf - .24
        g.quad(Vector((w1.x, w1.y, zs)), Vector((w0.x, w0.y, zs)), a - Vector((0, 0, .24)), b - Vector((0, 0, .24)), mats['soffit'], scale=1., facing=(0, 0, -1))
        if gutter and lod == 0 and abs(e.x) > .5:
            # K-style gutter on the eaves that run across the house
            gp0, gp1 = a + out * .07 - Vector((0, 0, .1)), b + out * .07 - Vector((0, 0, .1))
            g.quad(gp0 - Vector((0, 0, .1)), gp1 - Vector((0, 0, .1)), gp1 + Vector((0, 0, .05)), gp0 + Vector((0, 0, .05)), mats['gutter'], scale=1.)
            g.quad(gp0 - Vector((0, 0, .1)) - out * .07, gp1 - Vector((0, 0, .1)) - out * .07, gp1 - Vector((0, 0, .1)), gp0 - Vector((0, 0, .1)), mats['gutter'], scale=1.)
    if gable:
        # the soffit under the gable rakes is hidden by the rake boards; close the triangle undersides
        pass
    return zr


# ---------------------------------------------------------------- openings
def window(g, P, mats, a0, a1, z0, z1, style, r, extras, palette_idx, wall_len=None):
    d = .14
    T = mats['trim']
    # frame (outer), set back d
    fw, fd = .06, .05
    def F(a, z, dd):
        return P(a, z, dd)
    for (x0, x1, y0, y1) in ((a0, a1, z1 - fw, z1), (a0, a1, z0, z0 + fw), (a0, a0 + fw, z0, z1), (a1 - fw, a1, z0, z1)):
        _frame(g, F, x0, x1, y0, y1, d - fd, d, T)
    panes = 2 if (a1 - a0) > 1.4 else 1
    mid = (z0 + z1) / 2 + .05
    for k in range(1, panes):
        x = a0 + (a1 - a0) * k / panes
        _frame(g, F, x - .04, x + .04, z0, z1, d - fd, d, T)
    _frame(g, F, a0, a1, mid - .03, mid + .03, d - fd * .8, d, T)     # meeting rail
    if style == 'colonial':
        for k in range(panes):
            xa = a0 + (a1 - a0) * k / panes + fw
            xb = a0 + (a1 - a0) * (k + 1) / panes - fw
            for zz0, zz1 in ((z0 + fw, mid - .03), (mid + .03, z1 - fw)):
                for c in (1, 2):
                    x = xa + (xb - xa) * c / 3
                    _frame(g, F, x - .012, x + .012, zz0, zz1, d - .012, d - .002, T)
                zm = (zz0 + zz1) / 2
                _frame(g, F, xa, xb, zm - .012, zm + .012, d - .012, d - .002, T)
    # glass and what's behind it
    g.quad(F(a0, z0, d - .01), F(a1, z0, d - .01), F(a1, z1, d - .01), F(a0, z1, d - .01), 'glass_clear', uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
    drop = r.choice([1., .75, .55, .9, 1.])
    # The room's own random numbers come from where the window is, so the house's own draws stay exactly as before.
    c0 = F(0, 0, 0)
    q = random.Random(f'{c0.x:.2f},{c0.y:.2f},{a0:.2f},{z0:.2f}')
    if drop == 1. and q.random() < .6:
        drop = .7       # most of the shut blinds open part way, so the room shows (VIS-05)
    zb = z1 - (z1 - z0) * drop
    g.quad(F(a0, zb, .38), F(a1, zb, .38), F(a1, z1, .38), F(a0, z1, .38), mats['blinds'],
           uv=[(0, 0), ((a1 - a0) / 1.0, 0), ((a1 - a0) / 1.0, (z1 - zb) / 1.0), (0, (z1 - zb) / 1.0)])
    room(g, F, mats, a0, a1, z0, z1, zb, wall_len, q)
    # sill
    g.box_on = None
    _frame(g, F, a0 - .06, a1 + .06, z0 - .07, z0, -.05, 0., mats['band'])
    if extras.get('band'):
        for (x0, x1, y0, y1) in ((a0 - .14, a1 + .14, z1, z1 + .14), (a0 - .14, a0, z0 - .07, z1), (a1, a1 + .14, z0 - .07, z1)):
            _frame(g, F, x0, x1, y0, y1, -.028, 0., mats['band'])
        if extras.get('keystone'):
            xm = (a0 + a1) / 2
            _frame(g, F, xm - .11, xm + .11, z1 - .02, z1 + .24, -.05, 0., mats['band'])
    sh = extras.get('shutters')
    if sh == 'louver':
        w = min(.48, (a1 - a0) / 2)
        for x0, x1 in ((a0 - .03 - w, a0 - .03), (a1 + .03, a1 + .03 + w)):
            _frame(g, F, x0, x1, z0, z1, -.035, -.005, mats['shutter'])
            n = max(6, int((z1 - z0) / .12))
            for k in range(1, n):
                z = z0 + (z1 - z0) * k / n
                _frame(g, F, x0 + .04, x1 - .04, z - .025, z + .005, -.05, -.03, mats['shutter'])
    elif sh == 'bahama':
        # top-hinged louvered awning held out at 30 degrees
        ang = math.radians(32)
        top0, top1 = F(a0 - .08, z1 + .05, -.02), F(a1 + .08, z1 + .05, -.02)
        h = (z1 - z0) * .95
        down = Vector((0, 0, -1)) * math.cos(ang)
        outv = (F(0, 0, -1) - F(0, 0, 0)).normalized() * math.sin(ang)
        bot0, bot1 = top0 + (down + outv) * h, top1 + (down + outv) * h
        g.quad(bot0, bot1, top1, top0, mats['shutter'], scale=.4)
        g.quad(top0, top1, bot1, bot0, mats['shutter'], scale=.4)
        n = 9
        for k in range(1, n):
            p0, p1 = top0.lerp(bot0, k / n), top1.lerp(bot1, k / n)
            g.quad(p0, p1, p1 + outv * .06 + Vector((0, 0, .03)), p0 + outv * .06 + Vector((0, 0, .03)), mats['shutter'], scale=.4)
        for side in (top0.lerp(bot0, .9), top1.lerp(bot1, .9)):
            pass


ROOM_SWATCHES = [  # (part, linear colour): one cell each of textures/room-palette.png, a 4 x 6 grid (VIS-05)
    ('room_wall', (.62, .60, .56)),
    ('room_wall_warm', (.64, .55, .44)),
    ('room_ceiling', (.70, .69, .66)),
    ('room_floor', (.36, .25, .16)),
    ('room_trim', (.78, .77, .74)),
    ('room_wood', (.26, .16, .09)),
    ('room_cabinet', (.72, .70, .66)),
    ('room_counter', (.30, .29, .28)),
    ('room_fabric', (.46, .42, .37)),
    ('room_fabric_light', (.66, .62, .55)),
    ('room_fabric_blue', (.16, .24, .34)),
    ('room_fabric_green', (.24, .32, .24)),
    ('room_linen', (.74, .73, .70)),
    ('room_frame', (.08, .07, .06)),
    ('room_art_sea', (.18, .40, .48)),
    ('room_art_warm', (.62, .38, .20)),
    ('room_book_red', (.40, .10, .08)),
    ('room_book_blue', (.10, .16, .30)),
    ('room_book_cream', (.70, .64, .52)),
    ('room_screen', (.02, .02, .025)),
]


ROOM_DEPTH = 2.3    # from the wall's inner face (0.4 m) to the room's back wall
ROOM_SIDE = .75     # how far each side wall stands past the window


def merge_rooms(g):
    """Fold every room_* part into one room_interior part, each face's UVs on its colour's cell of the palette."""
    cols, rows = 4, 6
    cell = {k: i for i, (k, _) in enumerate(ROOM_SWATCHES)}
    names = [k for k in g.parts if k.startswith('room_')]
    if not names:
        return g
    dv, df, duv, dn = [], [], [], []
    for k in names:
        v, f, uv, nr = g.parts.pop(k)
        i = cell[k]
        u = ((i % cols) + .5) / cols
        w = 1 - ((i // cols) + .5) / rows
        off = len(dv)
        dv.extend(v); dn.extend(nr); duv.extend([(u, w)] * len(v))
        df.extend(tuple(j + off for j in face) for face in f)
    g.parts['room_interior'] = (dv, df, duv, dn)
    return g


def room(g, F, mats, a0, a1, z0, z1, zb, wall_len, q):
    """A shallow room behind a window (VIS-05): floor, ceiling, back and side walls, and furniture, as real geometry.

    Before, every window looked into one dark card 1.6 m in. Now the view through the glass moves with the camera the
    way a real room does. Its random numbers (q) come from where the window is, so the rest of the house builds exactly as before.
    Only LOD0 has it; the far level keeps its tinted glass."""
    zf = z0 - (.85 if z0 - SLAB < 1.2 else .75)
    zc = z1 + .4
    d0 = .4
    # Blinds drawn all the way down hide the room, so those windows keep the dark card and save the triangles.
    fits = getattr(g, 'fits', None)
    shell = None
    if zb > z0 + .05:
        for depth, side in ((ROOM_DEPTH, ROOM_SIDE), (1.6, .45), (1.1, .25)):
            # never past the ends of this wall, where the room would come out through the next wall round the corner
            x0, x1 = max(.08, a0 - side), a1 + side
            if wall_len is not None:
                x1 = min(wall_len - .08, x1)
            d1 = d0 + depth
            corners = [F(x, z, d) for x in (x0, x1) for z in (zf, zc) for d in (d0, d1)]
            if fits is None or all(fits(c) for c in corners):
                shell = (x0, x1, d1, depth)
                break
    if shell is None:
        g.quad(F(a0 - .1, z0 - .1, 1.0), F(a1 + .1, z0 - .1, 1.0), F(a1 + .1, z1 + .1, 1.0), F(a0 - .1, z1 + .1, 1.0), 'room')
        return
    x0, x1, d1, depth = shell
    c0 = F(0, 0, 0)
    inward = F(0, 0, 1) - c0
    outward = -inward
    along = F(1, 0, 0) - c0
    up = (0, 0, 1)
    def quad(a, b, c, d, mat, facing, scale=1.):
        g.poly([a, b, c, d], mat, facing=facing, scale=scale)
    wall_m = q.choice(['room_wall', 'room_wall', 'room_wall_warm'])
    # shell
    quad(F(x0, zf, d0), F(x1, zf, d0), F(x1, zf, d1), F(x0, zf, d1), 'room_floor', up, scale=1.2)
    quad(F(x0, zc, d0), F(x1, zc, d0), F(x1, zc, d1), F(x0, zc, d1), 'room_ceiling', (0, 0, -1))
    quad(F(x0, zf, d1), F(x1, zf, d1), F(x1, zc, d1), F(x0, zc, d1), wall_m, outward)
    quad(F(x0, zf, d0), F(x0, zf, d1), F(x0, zc, d1), F(x0, zc, d0), wall_m, along)
    quad(F(x1, zf, d0), F(x1, zf, d1), F(x1, zc, d1), F(x1, zc, d0), wall_m, -along)
    # skirting along the back wall
    _frame(g, F, x0, x1, zf, zf + .09, d1 - .015, d1, 'room_trim')
    def block(xa, xb, za, zb_, da, db, mat):
        # everything stays inside the room it was put in, however narrow or shallow that came out
        xa, xb, da = max(xa, x0 + .03), min(xb, x1 - .03), max(da, d0 + .05)
        if xb - xa > .02 and db - da > .005:
            _frame(g, F, xa, xb, za, zb_, da, db, mat)
    xm = (a0 + a1) / 2
    upstairs = z0 - SLAB > 2.
    if upstairs:
        kind = 'upper'      # seen from the street mostly as ceiling and the top of the back wall: keep it light
    else:
        kind = q.choice(['living', 'living', 'bed', 'dining', 'study', 'kitchen'] if depth > 2.2 else ['study', 'kitchen'])
    fabric = q.choice(['room_fabric', 'room_fabric_blue', 'room_fabric_green'])
    if kind == 'living':
        # a sofa against the back wall, two cushions, a picture over it, a side table and a lamp
        w = min(2.1, (x1 - x0) - .5)
        sa, sb = xm - w / 2, xm + w / 2
        block(sa, sb, zf, zf + .42, d1 - .9, d1 - .02, fabric)
        block(sa, sb, zf + .42, zf + .86, d1 - .22, d1 - .02, fabric)
        for xa, xb in ((sa - .02, sa + .2), (sb - .2, sb + .02)):
            block(xa, xb, zf, zf + .62, d1 - .92, d1 - .02, fabric)
        for k in range(2):
            ca = sa + .25 + k * (w - .5) / 2
            block(ca + .04, ca + (w - .5) / 2 - .04, zf + .44, zf + .6, d1 - .85, d1 - .3, fabric + '_light' if fabric == 'room_fabric' else 'room_fabric')
        pw = q.uniform(.7, 1.1)
        block(xm - pw / 2, xm + pw / 2, zf + 1.3, zf + 1.3 + pw * .7, d1 - .03, d1 - .005, 'room_frame')
        block(xm - pw / 2 + .05, xm + pw / 2 - .05, zf + 1.35, zf + 1.25 + pw * .7, d1 - .035, d1 - .03, q.choice(['room_art_sea', 'room_art_warm']))
        tx = sb + .12 if sb + .6 < x1 else sa - .52
        block(tx, tx + .45, zf, zf + .55, d1 - .5, d1 - .05, 'room_wood')
        if q.random() < .6:
            block(tx + .18, tx + .27, zf + .55, zf + .9, d1 - .32, d1 - .23, 'room_wood')
            block(tx + .08, tx + .37, zf + .9, zf + 1.15, d1 - .42, d1 - .13, 'lamp')
        # a coffee table nearer the window, low enough to sit under the sill
        block(xm - .45, xm + .45, zf, zf + .4, d1 - 1.75, d1 - 1.25, 'room_wood')
    elif kind == 'bed':
        w = min(1.6, (x1 - x0) - .6)
        ba, bb = xm - w / 2, xm + w / 2
        block(ba, bb, zf, zf + .55, d1 - 2.0, d1 - .05, 'room_linen')
        block(ba - .05, bb + .05, zf, zf + 1.1, d1 - .08, d1 - .01, 'room_wood')
        for k in (0, 1):
            pa = ba + .1 + k * (w / 2)
            block(pa, pa + w / 2 - .2, zf + .55, zf + .68, d1 - .5, d1 - .12, 'room_linen')
        block(ba + .02, bb - .02, zf + .5, zf + .58, d1 - 2.02, d1 - .75, fabric)
        for nx in (ba - .5, bb + .05):
            if x0 + .05 < nx and nx + .45 < x1 - .05:
                block(nx, nx + .45, zf, zf + .55, d1 - .45, d1 - .02, 'room_wood')
    elif kind == 'dining':
        block(xm - .7, xm + .7, zf + .72, zf + .76, d1 - 1.7, d1 - .8, 'room_wood')
        for lx in (xm - .65, xm + .6):
            for ld in (d1 - 1.68, d1 - .87):
                block(lx, lx + .05, zf, zf + .72, ld, ld + .05, 'room_wood')
        for cx in (xm - .55, xm + .15):
            for cd, back in ((d1 - .7, d1 - .32), (d1 - 2.15, d1 - 1.8)):
                block(cx, cx + .4, zf + .42, zf + .46, cd - .02, cd + .38, 'room_wood')
                bd = cd + .34 if back > cd else cd - .02
                block(cx, cx + .4, zf + .46, zf + .95, bd, bd + .04, 'room_wood')
        block(xm - .18, xm + .18, zc - .55, zc - .3, d1 - 1.4, d1 - 1.1, 'lamp')
        block(xm - .01, xm + .01, zc - .3, zc, d1 - 1.26, d1 - 1.24, 'room_trim')
        block(xm - .5, xm + .5, zf + 1.4, zf + 2.0, d1 - .03, d1 - .005, 'room_frame')
    elif kind == 'study':
        bw = min(1.8, (x1 - x0) - .4)
        ka = xm - bw / 2
        block(ka, ka + bw, zf, zf + 1.9, d1 - .35, d1 - .01, 'room_wood')
        for k in range(4):
            z = zf + .2 + k * .44
            for j in range(int(bw / .22)):
                if q.random() < .8:
                    bx = ka + .05 + j * .22
                    block(bx, bx + .18, z, z + q.uniform(.22, .32), d1 - .34, d1 - .1,
                          q.choice(['room_book_red', 'room_book_blue', 'room_book_cream', 'room_fabric_green']))
        block(xm - .6, xm + .6, zf + .72, zf + .76, d1 - 1.55, d1 - .95, 'room_wood')
        block(xm - .2, xm + .2, zf + .76, zf + 1.05, d1 - 1.2, d1 - 1.15, 'room_screen')
    elif kind == 'upper':
        # a wardrobe or a tall headboard against the back wall, and a picture
        w = min(1.4, (x1 - x0) - .5)
        if q.random() < .5:
            block(xm - w / 2, xm + w / 2, zf, zf + 2.0, d1 - .55, d1 - .01, q.choice(['room_wood', 'room_cabinet']))
        else:
            block(xm - w / 2, xm + w / 2, zf, zf + 1.15, d1 - .08, d1 - .01, 'room_wood')
            block(xm - w / 2 + .1, xm + w / 2 - .1, zf, zf + .55, d1 - 1.6, d1 - .08, 'room_linen')
            block(xm - .35, xm + .35, zf + 1.45, zf + 1.95, d1 - .03, d1 - .005, 'room_frame')
    else:  # kitchen: a run of cabinets and a counter along the back wall, upper cabinets above
        ka, kb = x0 + .05, x1 - .05
        block(ka, kb, zf, zf + .88, d1 - .62, d1 - .01, 'room_cabinet')
        block(ka, kb, zf + .88, zf + .92, d1 - .65, d1 - .01, 'room_counter')
        block(ka, kb, zf + 1.45, zf + 2.15, d1 - .35, d1 - .01, 'room_cabinet')
        n = max(2, int((kb - ka) / .6))
        for k in range(1, n):
            x = ka + (kb - ka) * k / n
            for za, zz in ((zf + .1, zf + .84), (zf + 1.48, zf + 2.12)):
                block(x - .005, x + .005, za, zz, d1 - .66 if za < zf + 1 else d1 - .37, d1 - .6 if za < zf + 1 else d1 - .33, 'room_trim')
    # Florida ceilings often carry a fan
    if kind in ('living', 'bed', 'upper') and q.random() < .55:
        hub = (xm, zc - .32, d0 + ROOM_DEPTH * .55)
        block(hub[0] - .1, hub[0] + .1, hub[1] - .12, hub[1], hub[2] - .1, hub[2] + .1, 'room_trim')
        block(hub[0] - .015, hub[0] + .015, hub[1], zc, hub[2] - .015, hub[2] + .015, 'room_trim')
        for x_a, x_b, d_a, d_b in ((hub[0] - .65, hub[0] - .1, hub[2] - .07, hub[2] + .07), (hub[0] + .1, hub[0] + .65, hub[2] - .07, hub[2] + .07),
                                   (hub[0] - .07, hub[0] + .07, hub[2] - .5, hub[2] - .1), (hub[0] - .07, hub[0] + .07, hub[2] + .1, hub[2] + .5)):
            block(x_a, x_b, hub[1] - .08, hub[1] - .06, d_a, d_b, 'room_wood')


def _frame(g, F, x0, x1, y0, y1, d0, d1, mat):
    """A box in wall space: a from x0..x1, height y0..y1, depth d0..d1 (positive = into the wall)."""
    a = [F(x0, y0, d0), F(x1, y0, d0), F(x1, y1, d0), F(x0, y1, d0)]
    b = [F(x0, y0, d1), F(x1, y0, d1), F(x1, y1, d1), F(x0, y1, d1)]
    g.quad(a[0], a[1], a[2], a[3], mat, scale=1.)
    g.quad(b[0], a[0], a[3], b[3], mat, scale=1.)
    g.quad(a[1], b[1], b[2], a[2], mat, scale=1.)
    g.quad(a[3], a[2], b[2], b[3], mat, scale=1.)
    g.quad(b[0], b[1], a[1], a[0], mat, scale=1.)


def garage_door(g, P, mats, a0, a1, z0, z1, style, lod):
    d = .22
    D = mats['garage']
    g.quad(P(a0, z0, d), P(a1, z0, d), P(a1, z1, d), P(a0, z1, d), D, uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
    # trim
    for (x0, x1, y0, y1) in ((a0 - .16, a1 + .16, z1, z1 + .16), (a0 - .16, a0, z0, z1), (a1, a1 + .16, z0, z1)):
        _frame(g, P, x0, x1, y0, y1, -.03, 0., mats['trim'])
    if lod > 0:
        return
    sections = 4
    h = (z1 - z0) / sections
    for k in range(1, sections):
        z = z0 + h * k
        _frame(g, P, a0, a1, z - .012, z + .012, d + .01, d + .02, mats['shadow'])
    if style == 'carriage':
        boards = int((a1 - a0) / .16)
        for k in range(1, boards):
            x = a0 + (a1 - a0) * k / boards
            _frame(g, P, x - .006, x + .006, z0, z1 - h, d + .002, d + .012, mats['shadow'])
        # windows across the top section
        for k in range(4):
            xa = a0 + (a1 - a0) * (k + .5) / 4
            _frame(g, P, xa - .42, xa + .42, z1 - h * .85, z1 - h * .2, d + .004, d + .02, mats['glass'])
            _frame(g, P, xa - .46, xa - .42, z1 - h * .85, z1 - h * .2, d - .015, d, mats['garage'])
            _frame(g, P, xa + .42, xa + .46, z1 - h * .85, z1 - h * .2, d - .015, d, mats['garage'])
        for x in ((a0 + a1) / 2 - .35, (a0 + a1) / 2 + .35):
            _frame(g, P, x - .02, x + .02, z0 + .95, z0 + 1.25, d - .03, d, mats['metal'])
        for x in (a0 + .25, a1 - .25):
            for z in (z0 + .5, z0 + 1.4):
                _frame(g, P, x - .25, x + .25, z - .025, z + .025, d - .012, d, mats['metal'])
    else:
        cols = 8
        w = (a1 - a0) / cols
        for k in range(sections):
            for c in range(cols):
                x0 = a0 + w * c + .05
                x1 = a0 + w * (c + 1) - .05
                y0 = z0 + h * k + .07
                y1 = z0 + h * (k + 1) - .07
                _frame(g, P, x0, x1, y0, y1, d - .014, d, mats['garage'])


def front_door(g, P, mats, a0, a1, z0, z1, r, lod):
    d = .16
    width = a1 - a0
    double = width > 1.5
    side = .35 if (not double and width > 1.25) else 0.
    da0, da1 = a0 + side, a1 - side
    g.quad(P(da0, z0, d), P(da1, z0, d), P(da1, z1, d), P(da0, z1, d), mats['door'], uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
    for (x0, x1, y0, y1) in ((a0 - .12, a1 + .12, z1, z1 + .14), (a0 - .12, a0, z0, z1), (a1, a1 + .12, z0, z1)):
        _frame(g, P, x0, x1, y0, y1, -.03, 0., mats['trim'])
    if side:
        for x0, x1 in ((a0, a0 + side), (a1 - side, a1)):
            g.quad(P(x0, z0 + .3, d - .02), P(x1, z0 + .3, d - .02), P(x1, z1 - .1, d - .02), P(x0, z1 - .1, d - .02), mats['glass'], uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
            _frame(g, P, x0, x1, z0, z0 + .3, d - .05, d, mats['trim'])
            _frame(g, P, x0 - .02, x0 + .04, z0, z1, d - .05, d, mats['trim'])
    if lod > 0:
        return
    leaves = [(da0, (da0 + da1) / 2), ((da0 + da1) / 2, da1)] if double else [(da0, da1)]
    for l0, l1 in leaves:
        w = l1 - l0
        if double:
            # glass doors with a frame, typical in Florida
            g.quad(P(l0 + .1, z0 + .35, d - .005), P(l1 - .1, z0 + .35, d - .005), P(l1 - .1, z1 - .12, d - .005), P(l0 + .1, z1 - .12, d - .005), mats['glass'],
                   uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
            _frame(g, P, l0 + .08, l1 - .08, z0 + .33, z0 + .37, d - .02, d, mats['door'])
        else:
            for row, (y0, y1) in enumerate(((z0 + .15, z0 + .85), (z0 + .95, z0 + 1.5), (z0 + 1.6, z1 - .12))):
                for c in range(2):
                    x0 = l0 + .1 + (w - .2) * c / 2 + .03
                    x1 = l0 + .1 + (w - .2) * (c + 1) / 2 - .03
                    _frame(g, P, x0, x1, y0, y1, d - .015, d, mats['door'])
        hx = l1 - .1 if not double else l1 - .06
        _frame(g, P, hx - .02, hx + .02, z0 + .95, z0 + 1.15, d - .05, d, mats['metal'])


def coach_light(g, at, out, mats):
    c = Vector(at) + out * .1
    g.box(c, (.08, .08, .08), mats['metal'])
    body = c + out * .1
    g.box(body + Vector((0, 0, .02)), (.15, .15, .26), mats['lamp'])
    for dx in (-.085, .085):
        for dy in (-.085, .085):
            g.box(body + Vector((dx, dy, .02)), (.025, .025, .3), mats['metal'])
    g.box(body + Vector((0, 0, .2)), (.26, .26, .05), mats['metal'])
    g.box(body + Vector((0, 0, -.16)), (.16, .16, .04), mats['metal'])


def column(g, at, h, style, mats):
    x, y = at
    if style in ('round',):
        g.tube([Vector((x, y, .0)), Vector((x, y, h))], [.16, .14], mats['band'], sides=14)
    else:
        g.box((x, y, h / 2), (.34, .34, h), mats['band'])
    g.box((x, y, .12), (.46, .46, .24), mats['band'])
    g.box((x, y, h - .1), (.48, .48, .2), mats['band'])


# ---------------------------------------------------------------- plants
def shrub(g, at, rx, ry, rz, r, mat, lod):
    cards = 7 if lod else int(20 + 40 * rx * ry)
    c = Vector(at) + Vector((0, 0, rz * .85))
    for k in range(cards):
        th = r.uniform(0, 2 * math.pi)
        ph = math.acos(r.uniform(-.2, 1))
        d = Vector((math.sin(ph) * math.cos(th) * rx, math.sin(ph) * math.sin(th) * ry, math.cos(ph) * rz)) * r.uniform(.45, .9)
        p = c + d
        s = r.uniform(.28, .44) * (1.6 if lod else 1.)
        nrm = (p - c + Vector((0, 0, rz * .3))).normalized()
        t = Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))).cross(nrm).normalized()
        b = nrm.cross(t)
        q = [p - t * s - b * s, p + t * s - b * s, p + t * s + b * s, p - t * s + b * s]
        cell = r.randrange(4)
        u0 = (cell % 2) * .5; v0 = (cell // 2) * .5
        g.poly(q, mat, uv=[(u0, v0), (u0 + .5, v0), (u0 + .5, v0 + .5), (u0, v0 + .5)],
               normals=[(qq - c).normalized().lerp(nrm, .4).normalized() for qq in q])


def palm(g, at, height, lean, r, mats, lod, kind='queen'):
    base = Vector(at)
    sides = 5 if lod else 9
    rings = 4 if lod else 10
    bend = Vector((math.cos(lean[0]), math.sin(lean[0]), 0)) * lean[1]
    path, radii = [], []
    for k in range(rings + 1):
        t = k / rings
        path.append(base + Vector((0, 0, height * t)) + bend * (t * t) * height)
        if kind == 'royal':
            radii.append(.25 - .07 * t + .03 * math.exp(-((t - .3) / .12) ** 2))
        else:
            radii.append(.17 - .05 * t)
    g.tube(path, radii, mats['trunk'], sides=sides, cap=False, uvlen=1.2)
    top = path[-1]
    if kind == 'royal':
        g.tube([top, top + Vector((0, 0, 1.4))], [.17, .12], mats['shaft'], sides=sides, cap=False)
        top = top + Vector((0, 0, 1.35))
    n = 9 if lod else 18
    for k in range(n):
        az = 2 * math.pi * k / n + r.uniform(-.2, .2)
        el = r.uniform(.15, .75) if k % 3 else r.uniform(-.6, -.1)
        L = r.uniform(2.6, 3.6) if kind == 'queen' else r.uniform(2.8, 3.4)
        frond(g, top, az, el, L, r, mats['frond'], lod)


def frond(g, top, az, el, L, r, mat, lod):
    segs = 3 if lod else 7
    dirh = Vector((math.cos(az), math.sin(az), 0))
    side = Vector((-math.sin(az), math.cos(az), 0))
    pts = []
    droop = r.uniform(.9, 1.5)
    for k in range(segs + 1):
        t = k / segs
        ang = el - droop * t * t
        pts.append(t)
    p = top.copy()
    prev = p
    width = lambda t: .55 * math.sin(math.pi * min(1, t * 1.05)) + .08
    spine = [top.copy()]
    ang = el
    step = L / segs
    for k in range(segs):
        t = (k + .5) / segs
        ang = el - droop * t * t * 1.6
        dvec = dirh * math.cos(ang) + Vector((0, 0, math.sin(ang)))
        spine.append(spine[-1] + dvec * step)
    for k in range(segs):
        t0, t1 = k / segs, (k + 1) / segs
        a, b = spine[k], spine[k + 1]
        w0, w1 = width(t0), width(t1)
        # leaflets angle up a little: a shallow V across the spine
        lift0, lift1 = Vector((0, 0, -.35 * w0)), Vector((0, 0, -.35 * w1))
        for sgn in (-1, 1):
            q = [a, b, b + side * sgn * w1 + lift1, a + side * sgn * w0 + lift0]
            uv = [(.5, t0), (.5, t1), (.5 + .5 * sgn, t1), (.5 + .5 * sgn, t0)]
            if sgn < 0:
                q = [q[1], q[0], q[3], q[2]]
                uv = [uv[1], uv[0], uv[3], uv[2]]
            g.poly(q, mat, uv=uv)


# ---------------------------------------------------------------- one house
def build(spec, lod):
    name, size, plan, roofk, pitch, wstyle, extras = spec
    W, D = SIZES[size]
    seed = sum(ord(c) * 131 ** i for i, c in enumerate(name))
    r = rnd(seed + lod * 0)
    g = Geo()
    mats = {k: k for k in ('stucco', 'stucco_base', 'band', 'trim', 'soffit', 'gutter', 'roof', 'cap', 'glass', 'blinds', 'room',
                           'garage', 'door', 'shutter', 'metal', 'lamp', 'shadow', 'concrete', 'leaf', 'trunk', 'frond', 'shaft', 'ac')}
    vf, vb = -D / 2, D / 2
    gx = .27 * W
    ex = -.29 * W
    g_l, g_r = gx - 3.35, W / 2
    two = plan == 'two'
    H1 = SLAB + WALL
    rects, roofs, porch = [], [], None
    if plan in ('L', 'two', 'U'):
        setback = 1.9 if plan != 'two' else 1.2
        G = (g_l, vf, g_r, vf + 6.9)
        M = (-W / 2, vf + setback, W / 2, vb)
        rects = [G, M]
        if plan == 'U':
            Wg = (-W / 2, vf + .4, -W / 2 + 4.4, vf + setback + 2)
            rects.append(Wg)
        porch = (ex - 1.7, vf + setback - 2.0, ex + 1.7, vf + setback) if plan != 'U' else None
    elif plan == 'gable':
        G = (g_l, vf, g_r, vf + 7.2)
        M = (-W / 2, vf + 1.4, W / 2, vb)
        rects = [G, M]
        porch = (ex - 1.6, vf + 1.4 - 1.8, ex + 1.6, vf + 1.4)
    else:  # flush with an entry alcove
        M = (-W / 2, vf, W / 2, vb)
        rects = [M]
    loops = outline(rects)
    alcove = None
    if plan == 'flush':
        alcove = (ex - 1.35, vf, ex + 1.35, vf + 1.5)
        # cut the alcove out of the outline: rebuild from rectangles that avoid it
        a = alcove
        rects2 = [(-W / 2, vf, a[0], vb), (a[2], vf, W / 2, vb), (a[0], a[3], a[2], vb)]
        loops = outline(rects2)
    # Where a room behind a window may stand: inside this floor's own walls, 2 cm in, and under its ceiling (VIS-05).
    upper_loops = outline([rects[1]]) if two else None
    def fits(p, margin=.02):
        up = upper_loops is not None and p.z > H1 - .05
        lps = upper_loops if up else loops
        if p.z > (H1 + 2.95 if up else H1) - .05:
            return False
        return any(_inside((p.x, p.y), lp) for lp in lps) and min(_edge_dist((p.x, p.y), lp) for lp in lps) >= margin
    g.fits = fits
    # ---- openings per edge
    zw = H1
    all_open = []
    for loop in loops:
        n = len(loop)
        for i in range(n):
            p0, p1 = loop[i], loop[(i + 1) % n]
            e = Vector((p1[0] - p0[0], p1[1] - p0[1], 0))
            L = e.length
            e.normalize()
            out = (e.y, -e.x)
            ops = []
            mid = ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2)
            def at(u):  # distance along this edge for a given u (front/back edges only)
                return (u - p0[0]) / e.x if abs(e.x) > .5 else None
            if out[1] < -.5:   # faces the street
                if abs(mid[1] - vf) < 1e-6 and plan != 'flush' and p0[0] <= gx <= p1[0] + 1e-6 or (plan == 'flush' and abs(mid[1] - vf) < 1e-6 and min(p0[0], p1[0]) <= gx <= max(p0[0], p1[0])):
                    c = at(gx)
                    ops.append(dict(a0=c - 2.45, a1=c + 2.45, z0=0., z1=2.25, depth=.22, kind='garage'))
                    if extras.get('garage') == 'carriage' or True:
                        ops_l = c - 2.45 - .55
                elif plan in ('L', 'two', 'gable') and p0[0] < ex < p1[0] or (plan == 'flush' and alcove and abs(mid[1] - alcove[3]) < 1e-6):
                    c = at(ex)
                    dw = 1.8 if extras.get('porch') in ('arch',) or size == 'standard' else 1.05
                    if extras.get('porch') == 'alcove':
                        dw = 1.75
                    ops.append(dict(a0=c - dw / 2, a1=c + dw / 2, z0=SLAB, z1=SLAB + 2.3, depth=.16, kind='door'))
                    # windows either side of the entry, on the main front
                    for u in (ex - 1.75 - 1.6, ex + 1.75 + 1.4):
                        cu = at(u)
                        if cu is None: continue
                        wdt = 1.8 if r.random() < .55 else 1.0
                        if cu - wdt / 2 > .5 and cu + wdt / 2 < L - .5 and not (g_l - .3 < u + wdt / 2 and u - wdt / 2 < g_r) :
                            ops.append(dict(a0=cu - wdt / 2, a1=cu + wdt / 2, z0=SLAB + .85, z1=SLAB + 2.35, depth=.4, kind='window'))
                else:
                    # a plain front segment: one or two windows
                    wdt = 1.8 if L > 3.2 else 1.0
                    if L > 2.2:
                        ops.append(dict(a0=L / 2 - wdt / 2, a1=L / 2 + wdt / 2, z0=SLAB + .85, z1=SLAB + 2.35, depth=.4, kind='window'))
            else:
                # sides and back: windows spaced along, kept off the garage
                k = int(L // 3.6)
                for j in range(k):
                    a = L * (j + .5) / k
                    u = p0[0] + e.x * a; v = p0[1] + e.y * a
                    if g_l - .2 < u < g_r + .2 and v < vf + 6.9 + .2:
                        continue
                    if r.random() < .25:
                        continue
                    wdt = 1.0 if r.random() < .7 else 1.6
                    ops.append(dict(a0=a - wdt / 2, a1=a + wdt / 2, z0=SLAB + .85, z1=SLAB + 2.35, depth=.4, kind='window'))
            # keep openings inside the edge and apart
            ops = [o for o in ops if o['a0'] > .25 and o['a1'] < L - .25]
            for o in ops:
                o['reveal'] = 'stucco'
            P, ee, oo = wall(g, p0, p1, -.25, zw, [o for o in ops], 'stucco', base_mat='stucco_base')
            all_open.append((P, ee, oo, ops, L))
    # upper storey
    if two:
        Mtop = rects[1]
        H2 = H1 + 2.95
        for loop in outline([Mtop]):
            n = len(loop)
            for i in range(n):
                p0, p1 = loop[i], loop[(i + 1) % n]
                e = Vector((p1[0] - p0[0], p1[1] - p0[1], 0)); L = e.length; e.normalize()
                out = (e.y, -e.x)
                ops = []
                k = int(L // 3.4) if out[1] > -.5 else int(L // 2.9)
                for j in range(k):
                    a = L * (j + .5) / k
                    u = p0[0] + e.x * a
                    if out[1] < -.5 and g_l - .5 < u < g_r and False:
                        continue
                    wdt = 1.0 if out[1] > -.5 else (1.6 if j % 2 == 0 else 1.0)
                    ops.append(dict(a0=a - wdt / 2, a1=a + wdt / 2, z0=H1 + .75, z1=H1 + 2.2, depth=.4, kind='window', reveal='stucco'))
                ops = [o for o in ops if o['a0'] > .3 and o['a1'] < L - .3]
                P, ee, oo = wall(g, p0, p1, H1 - .3, H2, ops, 'stucco')
                all_open.append((P, ee, oo, ops, L))
                # a belt band between the floors
                if lod == 0:
                    _frame(g, P, 0, L, H1 + .02, H1 + .22, -.05, 0., 'band')
    # ---- fill the openings
    for P, ee, oo, ops, L in all_open:
        for o in ops:
            if o['kind'] == 'window':
                if lod == 0:
                    window(g, P, mats, o['a0'], o['a1'], o['z0'], o['z1'], wstyle, r, extras, 0, wall_len=L)
                else:
                    d = .12
                    g.quad(P(o['a0'], o['z0'], d), P(o['a1'], o['z0'], d), P(o['a1'], o['z1'], d), P(o['a0'], o['z1'], d), 'glass', uv=[(0, 0), (1, 0), (1, 1), (0, 1)])
                    _frame(g, P, o['a0'] - .06, o['a1'] + .06, o['z0'] - .07, o['z0'], -.05, 0., 'band')
            elif o['kind'] == 'garage':
                garage_door(g, P, mats, o['a0'], o['a1'], o['z0'], o['z1'], extras.get('garage', 'panel'), lod)
                if lod == 0:
                    for a in (o['a0'] - .45, o['a1'] + .45):
                        coach_light(g, P(a, 1.85), oo, mats)
            elif o['kind'] == 'door':
                front_door(g, P, mats, o['a0'], o['a1'], o['z0'], o['z1'], r, lod)
                if lod == 0:
                    coach_light(g, P(o['a1'] + .45, 1.95), oo, mats)
    # ---- slab edge and entry steps
    for x0, y0, x1, y1 in rects:
        pass
    # ---- roofs
    over = .6 if roofk != 'metal' else .5
    gut = extras.get('gutter', False)
    if plan in ('L', 'two', 'U'):
        main_z = H1 if not two else H1 + 2.95
        hip_roof(g, rects[1], main_z, pitch, over, roofk, mats, lod, gutter=gut)
        hip_roof(g, rects[0], H1, pitch, over, roofk, mats, lod, gutter=gut)
        if plan == 'U':
            hip_roof(g, rects[2], H1, pitch, over, roofk, mats, lod, gutter=gut)
    elif plan == 'gable':
        hip_roof(g, rects[1], H1, pitch, over, roofk, mats, lod, gutter=gut)
        hip_roof(g, rects[0], H1, pitch + 4, over * .6, roofk, mats, lod, gable=True)
    else:
        hip_roof(g, rects[0], H1, pitch, over, roofk, mats, lod, gutter=gut)
    if porch:
        hip_roof(g, porch, H1 - .25, pitch, .25, roofk, mats, lod)
        style = extras.get('porch', 'square')
        for u in (porch[0] + .25, porch[2] - .25):
            column(g, (u, porch[1] + .25), H1 - .25 + .12 - .24, 'round' if style == 'round' else 'square', mats)
        # porch slab
        g.box(((porch[0] + porch[2]) / 2, (porch[1] + porch[3]) / 2, .06), (porch[2] - porch[0] + .2, porch[3] - porch[1] + .2, .12), 'concrete', skip=('-z',))
        if style == 'arch' and lod == 0:
            # a stucco arch spanning the columns
            u0, u1 = porch[0] + .42, porch[2] - .42
            y = porch[1] + .25
            top = H1 - .25 - .24
            n = 10
            pts_o = []
            for k in range(n + 1):
                t = math.pi * k / n
                pts_o.append(((u0 + u1) / 2 - math.cos(t) * (u1 - u0) / 2, top - .55 + math.sin(t) * .45))
            for k in range(n):
                a0, z0 = pts_o[k]; a1, z1 = pts_o[k + 1]
                for yy, flip in ((y - .17, False), (y + .17, True)):
                    q = [Vector((a0, yy, z0)), Vector((a1, yy, z1)), Vector((a1, yy, top)), Vector((a0, yy, top))]
                    g.poly(list(reversed(q)) if flip else q, 'band')
                g.quad(Vector((a1, y - .17, z1)), Vector((a0, y - .17, z0)), Vector((a0, y + .17, z0)), Vector((a1, y + .17, z1)), 'band')
    if alcove:
        # columns at the alcove mouth, the roof already covers it
        style = extras.get('porch')
        g.box(((alcove[0] + alcove[2]) / 2, alcove[1] + .75, .03), (alcove[2] - alcove[0], 1.5, .06), 'concrete', skip=('-z',))
        # soffit over the alcove
        g.quad(Vector((alcove[0], alcove[3], H1)), Vector((alcove[2], alcove[3], H1)), Vector((alcove[2], alcove[1], H1)), Vector((alcove[0], alcove[1], H1)), 'soffit')
    # ---- entry walk pad and the AC unit on the side
    g.box((ex, vf - .8 if not porch else porch[1] - .6, .04), (1.2, 1.2, .08), 'concrete', skip=('-z',))
    if lod == 0:
        acx = -W / 2 - .75
        acy = vf + D * .55
        g.box((acx, acy, .05), (.9, .9, .1), 'concrete', skip=('-z',))
        g.box((acx, acy, .5), (.76, .76, .8), 'ac')
        g.box((acx, acy, .91), (.7, .7, .02), 'shadow')
        g.box((-W / 2 - .04, acy - 1.1, 1.3), (.08, .25, .35), 'metal')
        # downspouts at the front corners where there is a gutter
        if gut:
            for x in (rects[0][0] + .12, rects[0][2] - .12):
                y = rects[0][1] - .05
                g.box((x, y, (H1 - .1) / 2), (.07, .09, H1 - .1), 'gutter')
                g.box((x, y - .3, H1 - .12), (.07, .6, .07), 'gutter')
    # ---- planting: foundation shrubs along the street faces, two palms in the front yard
    pr = rnd(seed + 99)
    leaf = 'leaf'
    for P, ee, oo, ops, L in all_open:
        if oo.y > -.5 or P(0, 0).z > .5:
            continue
        a = .4
        while a < L - .4:
            blocked = any(o['a0'] - .45 < a < o['a1'] + .45 for o in ops if o['kind'] in ('garage', 'door'))
            pos = P(a, 0, -.55)
            if not blocked and not (g_l - .2 < pos.x < g_r + .2 and pos.y < vf + .3) and not (porch and porch[0] - .3 < pos.x < porch[2] + .3 and pos.y > porch[1] - .9):
                s = pr.uniform(.85, 1.15)
                shrub(g, (pos.x, pos.y, 0), .42 * s, .38 * s, .42 * s * pr.uniform(.9, 1.5), pr, leaf, lod)
            a += pr.uniform(.75, .95)
    palms = []
    kinds = ['queen', 'queen', 'royal']
    for k, (pu, pv) in enumerate(((-W / 2 + 1.3 + pr.uniform(0, 1.4), vf - 2.2 - pr.uniform(0, 1.6)), (W / 2 + .9, vf - 1.2 - pr.uniform(0, 2.)))):
        if k == 1 and pr.random() < .5:
            continue
        kind = pr.choice(kinds)
        h = pr.uniform(5.5, 7.5) if kind == 'queen' else pr.uniform(7, 8.5)
        palm(g, (pu, pv, 0), h, (pr.uniform(0, 6.28), pr.uniform(.0, .12)), pr, mats, lod, kind)
        palms.append((round(pu, 2), round(pv, 2), round(h, 2), kind))
    return g, dict(outline=[[tuple(p) for p in lp] for lp in loops], upper=(outline([rects[1]]) if two else None), H1=H1, W=W, D=D, height=round(max(H1, (H1 + 2.95) if two else 0) + 3, 2), palms=palms)


# ---------------------------------------------------------------- textures
def make_textures(out):
    from PIL import Image, ImageDraw, ImageFilter
    tex = out / 'textures'
    tex.mkdir(parents=True, exist_ok=True)
    def jpg(src, dst, q=88, size=1024):
        Image.open(src).convert('RGB').resize((size, size), Image.LANCZOS).save(dst, quality=q)
    def orm(mask, dst, size=1024):
        m = np.asarray(Image.open(mask).convert('RGBA').resize((size, size), Image.LANCZOS)).astype(np.float32)
        ao, smooth = m[..., 1], m[..., 3]
        o = np.stack([ao, 255 - smooth, np.zeros_like(ao)], -1).clip(0, 255).astype(np.uint8)
        Image.fromarray(o).save(dst, quality=90)
    for scan, key in (('white_stucco', 'stucco'), ('clay_roof_tiles_02', 'barrel'), ('grey_roof_tiles_02', 'flat')):
        jpg(SCANS / scan / 'albedo.png', tex / f'{key}-color.jpg')
        jpg(SCANS / scan / 'normal.png', tex / f'{key}-normal.jpg', q=92)
        orm(SCANS / scan / 'mask.png', tex / f'{key}-orm.jpg')
    # the rooms behind the windows: one flat 16 px cell per colour, sRGB-encoded (VIS-05)
    cols, rows, C = 4, 6, 16
    pal = Image.new('RGB', (cols * C, rows * C), (128, 128, 128))
    dr = ImageDraw.Draw(pal)
    for i, (_, c) in enumerate(ROOM_SWATCHES):
        srgb = tuple(int(round(255 * (12.92 * x if x <= .0031308 else 1.055 * x ** (1 / 2.4) - .055))) for x in c)
        x0, y0 = (i % cols) * C, (i // cols) * C
        dr.rectangle((x0, y0, x0 + C - 1, y0 + C - 1), fill=srgb)
    pal.save(tex / 'room-palette.png')
    rng = np.random.default_rng(7)
    # leaves: four clumps of broad Florida shrub leaves (ixora / podocarpus / croton greens) on a transparent sheet
    S = 512
    img = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    dr = ImageDraw.Draw(img)
    greens = [[(46, 74, 30), (62, 96, 38), (80, 112, 46)], [(38, 66, 34), (52, 84, 40), (70, 100, 52)],
              [(58, 86, 36), (90, 112, 44), (120, 128, 52)], [(44, 70, 30), (66, 98, 36), (100, 70, 40)]]
    for cell in range(4):
        ox, oy = (cell % 2) * S // 2, (cell // 2) * S // 2
        cx, cy = ox + S // 4, oy + S // 4
        for k in range(140):
            a = rng.uniform(0, 2 * math.pi); rr = abs(rng.normal(0, S * .11))
            x, y = cx + math.cos(a) * rr, cy + math.sin(a) * rr
            if not (ox + 12 < x < ox + S // 2 - 12 and oy + 12 < y < oy + S // 2 - 12):
                continue
            L, Wd = rng.uniform(14, 26), rng.uniform(5, 9)
            th = rng.uniform(0, math.pi)
            col = greens[cell][rng.integers(0, 3)]
            sh = rng.uniform(.75, 1.15)
            col = tuple(int(min(255, c * sh)) for c in col) + (255,)
            pts = [(x + math.cos(th) * L * t - math.sin(th) * Wd * math.sin(math.pi * (t + 1) / 2) * s, y + math.sin(th) * L * t + math.cos(th) * Wd * math.sin(math.pi * (t + 1) / 2) * s)
                   for s in (1, -1) for t in (np.linspace(-1, 1, 7) if s > 0 else np.linspace(1, -1, 7))]
            dr.polygon(pts, fill=col)
    img.save(tex / 'leaf.png')
    # palm frond: a pinnate leaf, spine down the middle (u = .5), tip at v = 1. Narrow leaflets with air between.
    W2, H2 = 256, 1024
    fr = Image.new('RGBA', (W2, H2), (0, 0, 0, 0))
    d2 = ImageDraw.Draw(fr)
    for k in range(95):
        t = k / 95
        y = t * H2
        half = (math.sin(math.pi * min(1, t * 1.03)) * .92 + .08) * W2 / 2
        for sgn in (-1, 1):
            g0 = 48 + 34 * rng.random()
            col = (int(g0 * .75), int(g0 * 1.35 + 20), int(g0 * .5), 255)
            x0 = W2 / 2
            x1 = W2 / 2 + sgn * half * rng.uniform(.85, 1.0)
            y1 = y + half * .9
            wid = 2.2 + 1.6 * math.sin(math.pi * t)
            d2.polygon([(x0, y - wid), (x0 + (x1 - x0) * .55, (y + y1) / 2 - wid * .6), (x1, y1), (x0 + (x1 - x0) * .55, (y + y1) / 2 + wid * .6), (x0, y + wid)], fill=col)
    d2.rectangle([W2 / 2 - 2, 0, W2 / 2 + 2, H2], fill=(150, 140, 90, 255))
    fr.save(tex / 'frond.png')
    # trunk: grey ringed bark
    T = np.zeros((256, 256, 3), np.float32)
    v = np.linspace(0, 1, 256)[:, None]
    rings = .5 + .5 * np.sin(v * 2 * math.pi * 9) ** 8
    base = np.array([.52, .48, .42])
    noise = rng.normal(0, .05, (256, 256, 1))
    T = (base * (.8 + .25 * (1 - rings)[..., None]) + noise).clip(0, 1)
    Image.fromarray((T * 255).astype(np.uint8)).save(tex / 'trunk.jpg', quality=88)
    # blinds: horizontal slats, a little uneven
    B = np.zeros((256, 256, 3), np.float32)
    rows = np.linspace(0, 1, 256)[:, None]
    slat = .82 + .12 * (np.sin(rows * 2 * math.pi * 28) > .6)
    B[:] = np.array([.93, .90, .84]) * slat[..., None] * (1 + rng.normal(0, .01, (256, 256, 1)))
    Image.fromarray((B.clip(0, 1) * 255).astype(np.uint8)).save(tex / 'blinds.jpg', quality=88)
    return tex


# ---------------------------------------------------------------- Blender scene, materials, export
def material(name, color, tex=None, normal=None, orm=None, rough=.8, metal=0., alpha=None, double=False, emit=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (*color, 1)
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    if tex:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(str(tex))
        if alpha == 'mask':
            mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
            mix.inputs['Factor'].default_value = 1.
            nt.links.new(t.outputs['Color'], mix.inputs['A'])
            mix.inputs['B'].default_value = (*color, 1)
            nt.links.new(mix.outputs['Result'], bsdf.inputs['Base Color'])
            nt.links.new(t.outputs['Alpha'], bsdf.inputs['Alpha'])
            m.blend_method = 'CLIP' if hasattr(m, 'blend_method') else None
        else:
            mix = nt.nodes.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
            mix.inputs['Factor'].default_value = 1.
            nt.links.new(t.outputs['Color'], mix.inputs['A'])
            mix.inputs['B'].default_value = (*color, 1)
            nt.links.new(mix.outputs['Result'], bsdf.inputs['Base Color'])
    if normal:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(str(normal)); t.image.colorspace_settings.name = 'Non-Color'
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nt.links.new(t.outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    if orm:
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(str(orm)); t.image.colorspace_settings.name = 'Non-Color'
        sep = nt.nodes.new('ShaderNodeSeparateColor')
        nt.links.new(t.outputs['Color'], sep.inputs['Color'])
        nt.links.new(sep.outputs['Green'], bsdf.inputs['Roughness'])
    if alpha is not None and alpha != 'mask':
        bsdf.inputs['Alpha'].default_value = alpha
    if emit:
        bsdf.inputs['Emission Color'].default_value = (*emit, 1)
        bsdf.inputs['Emission Strength'].default_value = .6
    m.use_backface_culling = not double
    return m


def make_materials(tex, palette, roofk, roof_tint):
    p = palette
    def shade(c, f):
        return tuple(min(1, x * f) for x in c)
    rk = {'barrel': 'barrel', 'flat': 'flat', 'metal': None}[roofk]
    M = {
        'stucco': material('house.stucco', p['stucco'], tex / 'stucco-color.jpg', tex / 'stucco-normal.jpg', tex / 'stucco-orm.jpg', .9),
        'stucco_base': material('house.stucco-base', shade(p['stucco'], .86), tex / 'stucco-color.jpg', tex / 'stucco-normal.jpg', tex / 'stucco-orm.jpg', .92),
        'band': material('house.band', p['band'], tex / 'stucco-color.jpg', tex / 'stucco-normal.jpg', tex / 'stucco-orm.jpg', .85),
        'trim': material('house.trim', p['trim'], rough=.45),
        'soffit': material('house.soffit', shade(p['trim'], .92), rough=.6),
        'gutter': material('house.gutter', p['trim'], rough=.35, metal=.2),
        'roof': (material('house.roof', roof_tint, tex / f'{rk}-color.jpg', tex / f'{rk}-normal.jpg', tex / f'{rk}-orm.jpg', .8, double=True) if rk else
                 material('house.roof', roof_tint, rough=.42, metal=.7, double=True)),
        'cap': material('house.roof-cap', roof_tint, tex / f'{rk or "barrel"}-color.jpg', None, None, .8),
        'glass': material('house.glass', (.05, .07, .08), rough=.04, metal=.0, alpha=.55),
        # Near windows now have a room behind them (VIS-05): clear float glass lets about two thirds of the light through.
        'glass_clear': material('house.glass-clear', (.06, .08, .085), rough=.03, metal=.0, alpha=.34),
        'blinds': material('house.blinds', (1, 1, 1), tex / 'blinds.jpg', rough=.7),
        'room': material('house.room', (.07, .06, .055), rough=.9),
        # The rooms behind the windows share one material and a small palette texture: one draw call a house (VIS-05).
        'room_interior': material('room.interior', (1, 1, 1), tex / 'room-palette.png', rough=.8),
        'garage': material('house.garage', p['trim'], rough=.4),
        'door': material('house.door', p['door'], rough=.4),
        'shutter': material('house.shutter', p['shutter'], rough=.55, double=True),
        'metal': material('house.metal-dark', (.05, .045, .04), rough=.4, metal=.6),
        'lamp': material('house.lamp', (.9, .85, .7), rough=.1, alpha=.6, emit=(1, .82, .55)),
        'shadow': material('house.shadow-line', (.08, .08, .08), rough=.8),
        'concrete': material('house.concrete', (.72, .71, .68), tex / 'stucco-color.jpg', None, None, .9),
        'ac': material('house.ac-unit', (.74, .74, .72), rough=.5, metal=.3),
        'leaf': material('plant.leaf', (1, 1, 1), tex / 'leaf.png', alpha='mask', rough=.7, double=True),
        'frond': material('plant.frond', (1, 1, 1), tex / 'frond.png', alpha='mask', rough=.7, double=True),
        'trunk': material('plant.trunk', (1, 1, 1), tex / 'trunk.jpg', rough=.9),
        'shaft': material('plant.crownshaft', (.36, .48, .26), rough=.6),
    }
    for k in ('leaf', 'frond'):
        try:
            M[k].blend_method = 'CLIP'
        except Exception:
            pass
        try:
            M[k].surface_render_method = 'DITHERED'
        except Exception:
            pass
    for k in ('glass', 'glass_clear', 'lamp'):
        try:
            M[k].surface_render_method = 'BLENDED'
        except Exception:
            pass
    return M


def to_object(g, name, mats, parent=None):
    verts, faces, uvs, nrms, slots = [], [], [], [], []
    for mi, (mat, (v, f, uv, nr)) in enumerate(g.parts.items()):
        off = len(verts)
        verts.extend(v); uvs.extend(uv); nrms.extend(nr)
        for face in f:
            faces.append(([i + off for i in face], mi))
        slots.append(mat)
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], [f for f, _ in faces])
    me.update()
    uvl = me.uv_layers.new(name='UVMap')
    for poly, (f, mi) in zip(me.polygons, faces):
        poly.material_index = mi
        poly.use_smooth = False
        for li, vi in zip(poly.loop_indices, f):
            uvl.data[li].uv = uvs[vi]
    # custom normals only for foliage cards
    if any(n is not None for n in nrms):
        loop_n = []
        for poly, (f, mi) in zip(me.polygons, faces):
            for vi in f:
                n = nrms[vi]
                loop_n.append(tuple(n) if n is not None else tuple(poly.normal))
        try:
            for poly in me.polygons:
                poly.use_smooth = True
            me.normals_split_custom_set(loop_n)
        except Exception as e:  # pragma: no cover
            print('custom normals skipped:', e)
    for mat in slots:
        me.materials.append(mats[mat])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if parent:
        ob.parent = parent
    return ob


def main(out):
    from mathutils import Matrix
    out = pathlib.Path(out)
    out.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    tex = make_textures(out)
    facts = {'schema': 2, 'axes': 'Unity after glTFast: +X garage, -Z street, +Y up; origin at the footprint centre on the ground',
             'sizes': [dict(name=k, width=w, depth=d) for k, (w, d) in SIZES.items()],
             'palettes': [{k: (list(v) if isinstance(v, tuple) else v) for k, v in p.items()} for p in PALETTES],
             'roofTints': [dict(roof=k, colours=[c for t in v for c in t]) for k, v in ROOF_TINTS.items()],
             'variants': []}
    turn = Matrix.Rotation(math.pi, 4, 'Z')
    roots = []
    for vi, spec in enumerate(VARIANTS):
        name, size, plan, roofk, pitch, wstyle, extras = spec
        pal = PALETTES[vi % len(PALETTES)]
        ti = vi % len(ROOF_TINTS[roofk])
        tint = ROOF_TINTS[roofk][ti]
        mats = make_materials(tex, pal, roofk, tint)
        root = bpy.data.objects.new('house.' + name, None)
        bpy.context.scene.collection.objects.link(root)
        tris = []
        info = None
        for lod in (0, 1):
            g, info = build(spec, lod)
            g = merge_rooms(g)
            ob = to_object(g, f'house.{name}.LOD{lod}', mats, root)
            # house-local (u, v, h) was built as Blender (x, y, z). Turn the mesh itself half a turn, so that after the
            # Y-up export and glTFast's mirror of X the LOD node's own space reads +X garage, -Z street.
            ob.data.transform(turn)
            tris.append(g.triangles())
        roots.append(root)
        facts['variants'].append(dict(name=name, size=size, plan=plan, roof=roofk, pitch=pitch, windows=wstyle,
                                      palette=vi % len(PALETTES), roofTint=ti, lod0=tris[0], lod1=tris[1],
                                      width=info['W'], depth=info['D'], height=info['height'],
                                      palms=[dict(u=p[0], v=p[1], height=p[2], kind=p[3]) for p in info['palms']]))
        print(f'house.{name}: LOD0 {tris[0]} tris, LOD1 {tris[1]} tris')
    # Lay the roots out on a grid for the export; Unity reads each LOD node in its own space and ignores the root.
    for k, root in enumerate(roots):
        root.location = ((k % 6) * 30., (k // 6) * 30., 0)
    bpy.context.view_layer.update()
    gl = out / 'houses.gltf'
    bpy.ops.export_scene.gltf(filepath=str(gl), export_format='GLTF_SEPARATE', export_texture_dir='textures',
                              export_yup=True, export_apply=True, export_normals=True, export_materials='EXPORT',
                              export_image_format='AUTO', use_selection=False)
    (out / 'houses.json').write_text(json.dumps(facts, indent=1))
    bpy.ops.wm.save_as_mainfile(filepath=str(out / 'houses.blend'))
    return facts


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    main(argv[0] if argv else 'artifacts/houses')
