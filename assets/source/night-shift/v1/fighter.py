"""Morrow's little gold fighter: a machine shaped like a swift. Metres, nose towards Blender +Y.

The comparison rebuilds the current Dogfight drone from its own numbers. Every part of that model is a
32 by 20 sphere, stretched; the two rails are tapered tubes, traced to within a few millimetres.

The new one keeps the old one's length, width, height, nose direction and amber material name. Every part
is a closed solid. Its surface is worked out here, not scanned: plates, feathers, rivets, wear and dirt.
"""
from math import cos, pi, radians, sin, sqrt
import random

import bpy
import bmesh
import numpy as np
from mathutils import Vector

from forge import Kit, bake, curve, dress, join, noise, rasterise, relief, scatter, sheets, step

ATLAS = 2048
PLATE, FEATHER, DARK, GEAR, DOWN = range(5)


# ---- the drone in the game today -----------------------------------------------------------------------

def plain(name, colour, metal, rough, glow=0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get('Principled BSDF').inputs
    b['Base Color'].default_value = (*colour, 1)
    b['Metallic'].default_value = metal
    b['Roughness'].default_value = rough
    if glow:
        b['Emission Color'].default_value = (1, .273684, .047368, 1)
        b['Emission Strength'].default_value = glow
    return m


def amber():
    return plain('Amber reactor', (.95, .26, .045), .1, .2, 2.85)


def lens():
    m = plain('Amber lens', (.42, .085, .006), 0, .07, .62)
    b = m.node_tree.nodes.get('Principled BSDF').inputs
    b['Coat Weight'].default_value = 1
    b['Coat Roughness'].default_value = .03
    return m


def baseline():
    hull = plain('Drone ceramic gunmetal', (.095, .13, .18), .75, .3)
    silver = plain('Machined silver edges', (.3, .36, .43), .8, .24)
    black = plain('Engine black', (.015, .022, .04), .6, .4)
    glow = amber()

    def ball(name, mat, at, half, turn=0):
        # The file is Y up with its nose at -Z. Here that is Z up with the nose at +Y.
        x, y, z = at
        bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=1, location=(x, -z, y), rotation=(0, 0, turn))
        o = bpy.context.object
        o.name = name
        o.scale = (half[0], half[2], half[1])
        o.data.materials.append(mat)
        bpy.ops.object.shade_smooth()

    ball('Hull', hull, (0, 0, 0), (.94, .43, 1.28))
    ball('Eye', glow, (0, .035, -1.17), (.36, .19, .16))
    for z in (.48, 0, -.48):
        ball('Inlay', silver, (0, .41, z), (.29, .035, .17))
    for s in (-1, 1):
        ball('Outrigger', hull, (s*1.14, .05, .22), (.43, .16, .96), -s*.35)
        ball('Nozzle', black, (s*.58, 0, 1.12), (.28, .25, .16))
        ball('Exhaust', glow, (s*.58, 0, 1.27), (.18, .16, .12))
        for z in (.6, .33, .06, -.21):
            ball('Vent', silver, (s*.61, .32, z), (.18, .026, .045))
        path = [((.6344, .1914, -.4883), 0), ((.7135, .1989, -.4243), .066), ((.844, .2076, -.3083), .074),
                ((1.055, .2017, -.065), .067), ((1.2821, .1652, .2805), .055), ((1.4365, .1289, .5474), .049),
                ((1.5325, .1045, .7187), 0)]
        points = [Vector((s*x, -z, y)) for (x, y, z), _ in path]
        verts, faces = [points[0]], []
        for k in range(1, 6):
            along = (points[k+1]-points[k-1]).normalized()
            side = along.cross(Vector((0, 0, 1))).normalized()
            up = side.cross(along)
            verts += [points[k]+path[k][1]*(cos(a)*side+sin(a)*up) for a in (2*pi*i/32 for i in range(32))]
        verts.append(points[-1])
        for i in range(32):
            j = (i+1) % 32
            faces += [(0, 1+j, 1+i), (161, 129+i, 129+j)]
            faces += [(1+32*k+i, 1+32*k+j, 33+32*k+j, 33+32*k+i) for k in range(4)]
        data = bpy.data.meshes.new('Rail')
        data.from_pydata(verts, [], faces)
        bm = bmesh.new()
        bm.from_mesh(data)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        for f in bm.faces:
            f.smooth = True
        bm.to_mesh(data)
        bm.free()
        data.materials.append(silver)
        bpy.context.collection.objects.link(bpy.data.objects.new('Rail', data))


# ---- parts ---------------------------------------------------------------------------------------------

class Bird(Kit):
    """The parts only a mechanical bird needs."""

    def blade(self, name, kind, root, along, up, long, wide, shape, thick=.011, arch=.12, sweep=0., droop=0., roll=0., tone=1., room=1.):
        """A feather or a scale: a raised spine, thin sides and a rounded tip."""
        along = Vector(along).normalized()
        side = along.cross(Vector(up)).normalized()
        up = side.cross(along).normalized()
        root = Vector(root)
        c, s = cos(roll), sin(roll)
        side, up = side*c+up*s, up*c-side*s
        lat = [-1, -.52, 0, .52, 1, 1, 0, -1]
        lift = [0, .72, 1, .72, 0, 0, .45, 0]
        under = [0, 0, 0, 0, 0, 1, 1, 1]
        rings = []
        for t, w in shape:
            at = root+along*long*t+side*long*sweep*t*t-up*long*droop*t*t
            w *= wide/2
            rings.append([at+side*w*a+up*(arch*w*h-thick*b*(.35+.65*min(1, w/(wide/2)*1.2))) for a, h, b in zip(lat, lift, under)])
        self.loft(name, kind, rings, lat, tone, ridge=2, room=room, hidden=(5, 6))

    def gear(self, name, at, axis, radius, thick, teeth, tone=1.):
        at, axis = Vector(at), Vector(axis).normalized()
        side = axis.orthogonal().normalized()
        up = axis.cross(side)
        spots = []
        for k in range(teeth):
            for a, r in ((-.30, .86), (-.17, 1), (.17, 1), (.30, .86)):
                spots.append((2*pi*(k+a)/teeth, r*radius))
        rings = [[at+axis*d+(r*f)*(cos(a)*side+sin(a)*up) for a, r in spots]
                 for d, f in ((-thick/2, .955), (-thick*.36, 1), (thick*.36, 1), (thick/2, .955))]
        self.loft(name, GEAR, rings, tone=tone)


# Back to front: y, half width, height above and depth below the middle line, middle line.
BODY = [(-1.02, .052, .042, .046, .050), (-.86, .098, .076, .084, .040), (-.62, .168, .128, .142, .024), (-.34, .238, .180, .206, .004),
        (-.06, .292, .216, .258, -.010), (.20, .312, .230, .280, -.012), (.42, .294, .220, .256, .0), (.60, .240, .194, .206, .028),
        (.74, .208, .184, .174, .054), (.88, .222, .194, .178, .066), (1.00, .204, .178, .164, .062), (1.09, .160, .138, .130, .052),
        (1.16, .106, .090, .090, .040), (1.21, .058, .048, .050, .030)]


def body(y):
    rows = np.array(BODY)
    return [float(np.interp(y, rows[:, 0], rows[:, k])) for k in range(1, 5)]


def skin(y, angle, out=0.):
    """A point on the body, `out` metres off its surface."""
    w, high, deep, mid = body(y)
    c, s = cos(angle), sin(angle)
    p = Vector((w*math_sign(c)*abs(c)**.9, y, mid+(high if s > 0 else deep)*math_sign(s)*abs(s)**.9))
    n = Vector((c/w, 0, s/(high if s > 0 else deep))).normalized()
    return p+n*out


def math_sign(x):
    return -1 if x < 0 else 1


def plate(kit, name, front, back, low, high, point=.05, thick=.013, lift=(.008, .034), across=13, down=5, tone=1., kind=PLATE):
    """One overlapping body plate. Its back edge stands proud and dips to a point, like a scale."""
    outer, inner = [], []
    for j in range(down):
        t = j/(down-1)
        a, b = [], []
        for i in range(across):
            f = 2*i/(across-1)-1
            y = front+(back-front-point*(1-abs(f)**1.6))*t
            angle = radians(low+(high-low)*(f+1)/2)
            up = lift[0]+(lift[1]-lift[0])*t**1.4
            edge = 1-.45*abs(f)**8
            a.append(skin(y, angle, (up+thick)*edge))
            b.append(skin(y, angle, up*edge-.004))
        outer.append(a)
        inner.append(b)
    # Outline of each ring: along the outside, back along the inside.
    lat = [2*i/(across-1)-1 for i in range(across)]
    kit.loft(name, kind, [a+b[::-1] for a, b in zip(outer, inner)], lat+lat[::-1], tone, ridge=across//2, hidden=range(across, 2*across-1))


LONG = [(0, .45), (.14, .76), (.45, 1), (.76, .88), (.91, .58), (1, .12)]
SCALE = [(0, .66), (.38, 1), (.74, .88), (.93, .50), (1, .16)]
SOFT = [(0, .40), (.36, 1), (.74, .72), (1, .06)]


def wing(kit, s, rng):
    edge = [(s*x, y, z) for x, y, z in ((.17, .40, .10), (.43, .555, .285), (.74, .500, .385), (1.05, .190, .350), (1.315, -.255, .235), (1.500, -.760, .085))]

    def frame(t):
        at = curve(edge, t)
        span = (curve(edge, min(t+.02, 1))-curve(edge, max(t-.02, 0))).normalized()
        up = span.cross(Vector((0, -1, 0)))
        return at, span, (up if up.z > 0 else -up).normalized()

    def heading(t):
        """Which way a feather lies: straight back at the body, along the wing at the tip."""
        _, span, _ = frame(t)
        f = min(max((t-.30)/.62, 0), 1)**1.25
        d = Vector((s*(.02+.10*min(t/.3, 1)), -1, -.07))*(1-f)+span*f*1.05
        return d.normalized()

    # Flight feathers, from the body out. The inner ones lie on top, as on a real wing.
    n = 17
    for k in range(n):
        f = k/(n-1)
        t = .055+.865*f**.93
        at, span, up = frame(t)
        d = heading(t)
        inner = f < .42
        long = (.47+.04*sin(f*7)) if inner else .47+.27*((f-.42)/.58)**.9
        kit.blade('Flight feather', FEATHER, at-Vector((0, .035, .010))-up*(.010+.0022*k), d, up, long*(1+rng.uniform(-.012, .012)),
                  .128-.030*f, LONG, .012, .13, sweep=-s*.05*f, droop=.035+.02*f, roll=s*radians(5.5), tone=rng.uniform(.93, 1.03))
    # Two rows of covers over their roots.
    for row, (n, reach, wide, up_by, a, b) in enumerate(((14, .225, .126, .012, .05, .90), (12, .130, .118, .025, .06, .84))):
        for k in range(n):
            f = k/(n-1)
            at, span, up = frame(a+(b-a)*f)
            kit.blade('Cover', PLATE, at-Vector((0, .012, 0))+up*(up_by-.0012*k), heading(a+(b-a)*f), up, reach*(1-.28*f), wide*(1-.26*f), SCALE,
                      .012, .20, droop=.05, roll=s*radians(4), tone=rng.uniform(.9, 1.04))
    # The leading edge: a dark spar in gold sleeves.
    ts = [i/15 for i in range(16)]
    kit.tube('Spar', DARK, [curve(edge, t) for t in ts], [.040*(1-.76*t)+.004 for t in ts], 8, .72, room=.4)
    for i, (a, b, big) in enumerate(((.02, .215, 1.55), (.205, .385, 1.50), (.375, .545, 1.45), (.535, .72, 1.42), (.71, .955, 1.36))):
        rows = [(0, .90), (.06, 1.05), (.45, 1.0), (.90, 1.08), (.96, 1.05), (1, .90)]
        kit.tube('Sleeve', PLATE, [curve(edge, a+(b-a)*t) for t, _ in rows],
                 [(.040*(1-.76*(a+(b-a)*t))+.004)*big*g for t, g in rows], 12, .66, tone=(1, .94, 1.02, .95, 1)[i])
    # Shoulder: a gear under a gold cap, and the two rods that work the wing.
    kit.gear('Shoulder gear', (s*.292, .300, .235), (s*.46, -.12, .88), .124, .036, 14)
    kit.turned('Gear hub', DARK, (s*.292, .300, .235), (s*.46, -.12, .88), ((-.03, .050), (.022, .050), (.032, .040), (.034, .016)), 14)
    kit.turned('Gear pin', GEAR, (s*.292, .300, .235), (s*.46, -.12, .88), ((.030, .022), (.046, .021), (.050, .012)), 8)
    for a, b, r in (((s*.20, .14, .03), (s*.62, .400, .300), .017), ((s*.19, .04, -.02), (s*.70, .32, .305), .013)):
        a, b = Vector(a), Vector(b)
        kit.tube('Rod sleeve', DARK, [a, a+(b-a)*.56], [r*1.6, r*1.6], 10)
        kit.tube('Rod', GEAR, [a+(b-a)*.5, b], [r, r], 8, tone=1.1)


def eye(s):
    """Where an eye sits, and its own outward, upward and forward directions."""
    angle = radians(24) if s > 0 else pi-radians(24)
    spot, off = skin(1.005, angle, .020), skin(1.005, angle, .120)
    axis = ((off-spot).normalized()*.62+Vector((0, .55, .02))).normalized()
    up = (Vector((0, 0, 1))-axis*axis.z).normalized()
    return spot+axis*.004, axis, up, up.cross(axis)*s


def head(kit, s):
    # Round eyes that look forward and out: a dark well, a gold ring, and a lid that's never in a hurry.
    at, axis, up, front = eye(s)
    kit.turned('Eye well', DARK, at, axis, ((-.070, .070), (.010, .086), (.022, .084), (.020, .066)), 18, room=.7)
    kit.turned('Eye ring', PLATE, at, axis, [(.018+.014*cos(a), .084+.014*sin(a)) for a in (2*pi*j/8 for j in range(8))], 22, True, 1.03)
    lid = []
    for k in range(9):
        x = -1+k/4
        wide = .0765*x
        top, low = .0765*sqrt(max(1-x*x, .002)), .030+.004*x
        low = min(low, top-.0015)
        outer = []
        for t in (0, .33, .67, 1):
            z = top+(low-top)*t
            deep = .010+.061*sqrt(max(1-(wide*wide+z*z)/.0061, .015))
            outer.append((z, deep))
        lid.append([at+front*wide+up*z+axis*d for z, d in outer]+[at+front*wide*.97+up*(z*.97)+axis*(d-.009) for z, d in outer[::-1]])
    kit.loft('Lid', PLATE, lid, (-1, -.33, .33, 1, 1, .33, -.33, -1), tone=.93, hidden=(4, 5, 6))


def lamps(s):
    """The amber parts: two eyes and two engines. The game already knows the engines' material by name."""
    def dome(name, mat, at, axis, up, front, rows):
        rings = [[at+axis*h+r*(cos(a)*front+sin(a)*up) for a in (2*pi*j/16 for j in range(16))] for r, h in rows]
        solid(name, [p for ring in rings for p in ring],
              [(j*16+i, j*16+(i+1) % 16, j*16+16+(i+1) % 16, j*16+16+i) for j in range(len(rows)-1) for i in range(16)]
              + [tuple(range(15, -1, -1)), tuple(range(16*len(rows)-16, 16*len(rows)))], bpy.data.materials[mat])
    dome('Eye', 'Amber lens', *eye(s), ((.072, .012), (.068, .027), (.055, .043), (.034, .054), (.012, .059)))
    dome('Exhaust', 'Amber reactor', Vector((s*.350, -.17, -.290)), Vector((0, -1, 0)), Vector((0, 0, 1)), Vector((1, 0, 0)),
         ((.070, .438), (.066, .470), (.050, .498), (.026, .514), (.008, .520)))


def solid(name, verts, faces, mat, smooth=.9):
    data = bpy.data.meshes.new(name)
    data.from_pydata([tuple(v) for v in verts], [], faces)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if bm.calc_volume(signed=True) < 0:
        bmesh.ops.reverse_faces(bm, faces=list(bm.faces))
    if not all(e.is_manifold for e in bm.edges):
        raise ValueError('Open seam on '+name)
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        e.smooth = e.calc_face_angle(0) < smooth
    bm.to_mesh(data)
    bm.free()
    data.materials.append(mat)
    o = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(o)
    return o


def assemble():
    rng = random.Random(11)
    kit = Bird()
    amber()
    lens()
    # The frame, seen only in the gaps.
    kit.loft('Frame', DARK, [[skin(y, 2*pi*i/18, -.016) for i in range(18)] for y in [r[0] for r in BODY]], [cos(2*pi*i/18) for i in range(18)], room=.3)
    # Back and belly, laid from the tail forwards so that each plate covers the front of the one behind it.
    for i, (a, b) in enumerate(((-.70, -.97), (-.49, -.79), (-.27, -.58), (-.04, -.36), (.19, -.13), (.40, .10), (.56, .33))):
        plate(kit, 'Back plate', a+.045, b, -14, 194, tone=(.94, 1.02, .96, 1.03, .95, 1.02, .98)[i])
    for i, (a, b) in enumerate(((-.55, -.93), (-.25, -.66), (.06, -.36), (.34, -.03), (.57, .27))):
        plate(kit, 'Belly plate', a+.045, b, 202, 338, point=.035, lift=(.006, .024), across=9, down=4, tone=(1, .93, 1, .94, 1)[i])
    # Mask, crown and beak.
    plate(kit, 'Mask', 1.185, .745, -62, 242, point=.03, lift=(.002, .020), across=17, down=8, tone=1.03)
    plate(kit, 'Chin', 1.170, .790, 246, 294, point=.02, lift=(.004, .022), across=5, down=5, tone=.96)
    plate(kit, 'Crown', 1.160, .690, 66, 114, point=.10, lift=(.014, .040), across=7, down=7, tone=.95)
    beak = []
    for y, w, top, low, z in ((1.13, .080, .062, .030, .040), (1.20, .066, .050, .022, .034), (1.255, .046, .036, .018, .020), (1.300, .026, .022, .018, .000), (1.326, .010, .010, .014, -.022), (1.330, .003, .004, .006, -.036)):
        beak.append([Vector((w*cos(a), y, z+(top if sin(a) > 0 else low)*sin(a))) for a in (2*pi*i/10 for i in range(10))])
    kit.loft('Beak', DARK, beak, tone=1.6)
    kit.loft('Lower beak', DARK, [[Vector((w*cos(a), y, z+h*sin(a))) for a in (2*pi*i/8 for i in range(8))]
                                 for y, w, h, z in ((1.12, .066, .022, -.004), (1.19, .050, .016, -.004), (1.255, .014, .007, -.010))], tone=1.2)
    # One living thing left showing: a ruff of silver feathers, pushing out from under the mask and over the first plate.
    for row, (y, n, out, long, rise) in enumerate(((.700, 19, .010, .215, .20), (.735, 18, .018, .175, .30), (.762, 17, .024, .125, .42))):
        for k in range(n):
            a = 2*pi*(k+.5*(row % 2))/n+rng.uniform(-.07, .07)
            at = skin(y, a, out)
            up = (at-Vector((0, y, body(y)[3]))).normalized()
            sway = up.cross(Vector((0, 1, 0)))*rng.uniform(-.16, .16)
            kit.blade('Down', DOWN, at, Vector((0, -1, 0))+up*(rise+rng.uniform(-.05, .08))+sway, up, long*rng.uniform(.84, 1.14), .074*rng.uniform(.88, 1.1), SOFT,
                      .006, .22, sweep=rng.uniform(-.08, .08), droop=rise*.62, roll=rng.uniform(-.22, .22), tone=rng.uniform(.84, 1.10), room=1.25)
    for s in (-1, 1):
        lamps(s)
    s, first = 1, len(kit.parts)                            # one side, then its mirror image
    head(kit, s)
    wing(kit, s, rng)
    # Tail: a short fork.
    for k, (x, turn, long, wide) in enumerate(((.022, .05, .335, .105), (.045, .20, .400, .105), (.066, .36, .505, .098))):
        kit.blade('Tail feather', FEATHER, (s*x, -.895, .052-.011*k), (s*sin(turn), -cos(turn), -.02), (0, 0, 1), long, wide, LONG, .012, .13,
                  sweep=s*.05, droop=-.02, roll=-s*radians(4), tone=1-.03*k)
    # Engines: gold cowls slung under the wing roots, with dark nozzles.
    at = Vector((s*.350, -.17, -.290))
    kit.turned('Engine', DARK, at, (0, -1, 0), ((-.36, .084), (-.30, .106), (.0, .118), (.30, .106), (.44, .086)), 20)
    kit.turned('Intake lip', PLATE, at, (0, -1, 0), [(-.355+.024*cos(a), .100+.020*sin(a)) for a in (2*pi*j/8 for j in range(8))], 24, True)
    kit.turned('Cowl', PLATE, at, (0, -1, 0), ((-.235, .108), (-.240, .124), (-.215, .131), (-.02, .137), (.020, .132), (.022, .110)), 24, tone=.97)
    kit.turned('Cowl', PLATE, at, (0, -1, 0), ((.050, .110), (.048, .128), (.070, .132), (.235, .122), (.262, .115), (.260, .098)), 24)
    kit.turned('Nozzle', DARK, at, (0, -1, 0), ((.420, .078), (.425, .100), (.445, .104), (.560, .088), (.566, .079), (.545, .074), (.470, .072), (.440, .070)), 20, True, 1.3)
    kit.loft('Pylon', DARK, [[Vector((s*(x+dx*w), y, z)) for dx, y in ((-1, -.34), (0, -.42), (1, -.34), (1, .06), (0, .13), (-1, .06))]
                             for x, z, w in ((.350, -.180, .028), (.285, -.070, .034), (.215, .03, .036))], tone=1.2, room=.6)
    kit.mirror(first)
    return kit


# ---- surface -------------------------------------------------------------------------------------------

def paint(kit, o, scale, work):
    size = ATLAS
    ids, across, along, space = rasterise(o.data, size)
    known = ids >= 0
    open_, edge = bake(o, size)
    table = lambda key: np.array([p[key] for p in kit.parts], np.float32)[np.maximum(ids, 0)]
    kind, tone, long, wide, room = (table(k) for k in ('kind', 'tone', 'long', 'wide', 'room'))
    side = np.abs(across)
    # Metres from the free edges: the two sides and the tip.
    tip = (1-along)*long
    rim = np.minimum((1-side)*wide*.5, tip)
    fine = 1/(scale*room)                                  # metres per pixel
    space[..., 0] = np.abs(space[..., 0])                  # both sides share these pixels
    big, mid, small, grit = (noise(space*k, n) for n, k in enumerate((5., 17., 60., 210.), 3))
    cloud = .5*big+.32*mid+.18*small
    is_ = lambda k: kind == k
    gold = is_(PLATE) | is_(FEATHER)

    height = np.zeros((size, size), np.float32)
    # Feathers: a raised quill and slanted barbs, with two splits so that no two look the same.
    phase = (along*long-side*wide*.42)/.0165
    barb = np.abs((phase % 1)-.5)*2
    pick = np.random.default_rng(5).random((len(kit.parts), 4)).astype(np.float32)[np.array([p.get('twin', i) for i, p in enumerate(kit.parts)])[np.maximum(ids, 0)]]
    split = np.minimum(np.abs(along-(.42+.30*pick[..., 0])-side*wide*.42/np.maximum(long, .01)), np.abs(along-(.70+.20*pick[..., 1])-side*wide*.42/np.maximum(long, .01)))*long
    f = is_(FEATHER)
    height += f*(.0015*(1-step(.03, .10, side))-.0011*step(.35, .95, barb)*step(.08, .16, side))
    height -= f*.0032*(1-step(.0012, .0036, split))*step(.14, .3, side)*(across*(pick[..., 2]-.5) > 0)
    d = is_(DOWN)
    soft = np.abs((((along*long-side*wide*.60)/.0085+.35*small) % 1)-.5)*2
    height += d*(.0016*(1-step(.03, .12, side))-.0017*step(.2, 1, soft)*step(.05, .14, side))
    # Plates: a groove just inside the rim, and rivets along it.
    p = is_(PLATE) & (wide > .03)
    groove = np.minimum(np.abs(rim-.017), 1)
    height -= p*.0022*(1-step(.0014, .0040, groove))
    row = np.where(tip < (1-side)*wide*.5, across*wide*.5, along*long)
    pitch = .052
    dot = np.hypot((row/pitch % 1-.5)*pitch, rim-.0305)
    rivet = p & (long > .16)
    height += rivet*.0036*np.sqrt(np.clip(1-(dot/.0062)**2, 0, 1))
    height -= rivet*.0014*np.exp(-((dot-.0082)/.0018)**2)
    # Hammered by hand once, long ago.
    height += p*.0011*(noise(space*26., 9)-.5)+gold*.0003*(small-.5)
    # Dark metal and gears: machined lines, and panel joints on the bigger pieces.
    k = is_(DARK)
    joint = np.abs((along*long/.085 % 1)-.5)*.085
    height -= k*(long > .2)*.0016*(1-step(.0012, .0034, joint))
    g = is_(GEAR)
    height += (g | k)*.00022*(noise(np.stack((along*long*900, across*2, pick[..., 3]*50), -1), 4)-.5)
    height += .00014*(grit-.5)*known

    normal = relief(height, ids, fine, edge)

    # Wear: bare and bright where an edge sticks out, brown and dull where nothing ever rubs.
    round_ = np.hypot(edge[..., 0], edge[..., 1])
    worn = step(.10, .42, round_)*step(.55, .85, open_)*(.45+.55*step(.35, .62, mid))
    worn = np.maximum(worn, .8*gold*(1-step(.002, .0065, rim))*step(.30, .60, small))
    low = np.clip(-height/.0022, 0, 1)
    grime = np.clip(1.15*(1-step(.20, .78, open_))+.62*low+.26*step(.52, .78, cloud), 0, 1)*(.72+.28*small)

    rgb = lambda r, g_, b: np.array((r, g_, b), np.float32)
    base = np.zeros((size, size, 3), np.float32)
    base += gold[..., None]*(rgb(.86, .545, .175)*(1-cloud[..., None]*.30)+rgb(.10, .035, .0)*(big[..., None]-.5))
    base += g[..., None]*rgb(.62, .37, .13)
    base += k[..., None]*rgb(.075, .078, .088)*(.8+.4*cloud[..., None])
    # Feathers are slate at the root and silver at the tip, with a pale quill.
    pale = np.clip(step(.18, .92, along)*.85+.35*(1-step(.02, .09, side)), 0, 1)[..., None]
    base += d[..., None]*(rgb(.105, .122, .160)*(1-pale)+rgb(.565, .605, .670)*pale)*(.84+.28*small[..., None])
    base *= tone[..., None]
    base += worn[..., None]*(gold | g)[..., None]*(rgb(1., .76, .38)-base)*.75+worn[..., None]*k[..., None]*(rgb(.36, .36, .37)-base)*.6
    dirt = (rgb(.050, .029, .014)*(~d)[..., None]+rgb(.045, .055, .085)*d[..., None])
    base += grime[..., None]*(dirt-base)*np.where(d, .75, .86)[..., None]
    rough = gold*(.235+.20*cloud+.08*(small-.5))+g*(.30+.16*cloud)+k*(.42+.18*cloud)+d*.46
    rough = rough-worn*.07*(~d)+grime*(.80-rough)*.85
    # Fine scratches, mostly along each part.
    lines = noise(np.stack((across*wide*420, along*long*9, pick[..., 3]*90), -1), 8)
    rough += (gold | g)*.13*step(.80, .93, lines)
    metal = np.where(d, .22, 1.)*(1-.55*grime)
    parts = np.stack((np.ones_like(rough), np.clip(rough, .08, 1), np.clip(metal, 0, 1)), -1)
    m = bpy.data.materials.new('fighter.gold')
    m.use_nodes = True
    dress(m, sheets('fighter', np.clip(base, 0, 1), parts, normal, known, work))
    o.data.materials.clear()
    o.data.materials.append(m)
    return known.mean()


def build(old=False, work=None):
    if old:
        baseline()
        return
    kit = assemble()
    o, scale = join(kit, ATLAS, 'Fighter')
    fill = paint(kit, o, scale, work)
    scatter(o)
    print('FIGHTER', len(kit.parts), 'parts,', round(scale), 'pixels per metre, sheet', round(float(fill)*100), '% used')
