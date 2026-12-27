"""Street props: a mailbox, a wheeled bin, a street light, a bay of white fence and a bay of steel fence.

Metres, on the ground, front towards Blender -Y, which is Unity's +Z. The comparison repeats the boxes and tubes in
TownDriveStreetscape.cs, TownDriveStorefront.cs and neighborhood-world.ts (3924b86), number for number.

A fence bay runs from post to post, and the next bay starts on the same post. The white bay is a few millimetres
bigger than today's all round, because today's is part of the street's one big model and stays inside it.

No lettering, numbers or badges. The mailbox and the bin keep their colour in a material of their own, on a neutral
sheet, so the game can still paint each one differently. So does the mailbox's flag, so the game can lower it.
"""
from math import cos, pi, radians, sin

import bpy
import numpy as np
from mathutils import Vector

import traffic
from forge import Kit, bake, curve, dress, join, noise, rasterise, relief, scatter, sheets, step

SHEET = 1024
ENAMEL, RED, ZINC, TIMBER, CONCRETE, RUBBER, POLY, LID, BLACK, ALLOY, LENS, STEEL, LABEL = range(13)
WORN = {ENAMEL: 'street.paint', POLY: 'street.paint', LID: 'street.lid', RED: 'street.flag'}      # the rest are 'street.plain'
COLOUR = {'mailbox': {'street.paint': '2a5462'}, 'bin': {'street.paint': '205745', 'street.lid': '317347'}}
KINDS = ('mailbox', 'bin', 'pole', 'fence', 'pickets')
BAY = {'fence': 3.0, 'pickets': 2.12}


class Props(Kit):
    def loft(self, name, kind, rings, axis=None, cut=1, top=None, **more):
        """`axis` is the way the grain or the brushing runs. `cut` makes a long part out of several, end to end:
        in one piece it sets the scale of the whole sheet, and its lighter copies smear across the seams.
        From ring `top` on, the part faces up: draw it from above, or a flat lid is squeezed into a thin strip."""
        if axis is None:
            axis = np.array(rings[-1][0], float)-np.array(rings[0][0], float)
        if cut > 1:
            marks = [round((len(rings)-1)*k/cut) for k in range(cut+1)]
            for a, b in zip(marks, marks[1:]):
                piece = [list(ring) for ring in rings[a:b+1]]
                if a:
                    # Reach a millimeter into the piece before, a hair thinner. Sharing its last ring would read as a hole.
                    middle = sum(piece[0], Vector())/len(piece[0])
                    back = (middle-sum(piece[1], Vector())/len(piece[1])).normalized()*.001
                    piece[0] = [p+back+(middle-p).normalized()*.0001 for p in piece[0]]
                self.loft(name, kind, piece, axis, **more)
            return
        super().loft(name, kind, rings, **dict(more, around=True))
        part = self.parts[-1]
        part['axis'] = np.array(axis, float)/max(np.linalg.norm(axis), 1e-9)
        if top is not None:
            around, room = len(rings[0]), part['room']
            strip, first = (len(rings)-1)*around, 1+top*around
            for key in ('faces', 'flat', 'local'):          # the underside first, then the strip, then the top with its cap
                part[key] = part[key][strip:strip+1]+part[key][:strip]+part[key][strip+1:]
            part['flat'][first:] = [[(room*part['verts'][i][0], room*part['verts'][i][1]) for i in f] for f in part['faces'][first:]]
            part['islands'] = [1, top*around, len(part['faces'])-first]

    def beam(self, name, kind, a, b, wide, high, plane=.006, up=(0, 0, 1), rows=1, tip=None, **more):
        """A squared bar from a to b with its edges planed off. `tip` leaves the far end pointed."""
        a, b = Vector(a), Vector(b)
        along = (b-a).normalized()
        side = along.cross(Vector(up)).normalized()
        rise = side.cross(along).normalized()
        w, h = wide/2, high/2

        def ring(at, less):
            x, y, c = w-less, h-less, min(plane, (w-less)*.6, (h-less)*.6)
            return [at+side*p+rise*q for p, q in ((x, y-c), (x-c, y), (c-x, y), (-x, y-c), (-x, c-y), (c-x, -y), (x-c, -y), (x, c-y))]
        long = (b-a).length
        rings = [ring(a, plane), ring(a+along*plane, 0)]+[ring(a+along*(plane+(long-2*plane)*k/rows), 0) for k in range(1, rows)]
        rings += [ring(b-along*(tip or plane), 0)]+([ring(b-along*(tip-.005), .004), ring(b, w-.010)] if tip else [ring(b, plane)])
        self.loft(name, kind, rings, axis=along, **more)

    def strip(self, name, kind, path, wide, thick, **more):
        """Bent sheet metal, following a path in the y-z plane."""
        path, rings = [Vector((0, y, z)) for y, z in path], []
        for i, p in enumerate(path):
            along = (path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized()
            out = Vector((0, -along.z, along.y))*thick/2
            rings.append([p+Vector((s*wide/2, 0, 0))+out*t for s, t in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        self.loft(name, kind, rings, axis=(1, 0, 0), smooth=.9, **more)

    def again(self, first, by, times=1):
        """Copy every part from `first` on to the next spots. Copies share one place on the sheet."""
        parts = list(enumerate(self.parts))[first:]
        for k in range(1, times+1):
            self.parts += [dict(p, verts=p['verts']+k*np.array(by, float), twin=p.get('twin', i)) for i, p in parts]


def corners(w, front, back, r, z, n=3, bow=0.):
    """A rounded rectangle at one height, with a little bow in the front."""
    ring = []
    for x, y, start in ((w-r, back-r, 0), (r-w, back-r, 90), (r-w, r-front, 180), (w-r, r-front, 270)):
        ring += [Vector((x+r*cos(radians(start+90*k/n)), y+r*sin(radians(start+90*k/n)), z)) for k in range(n+1)]
        if start == 180:
            ring += [Vector(((r-w)*(1-2*t), -front-bow*sin(pi*t), z)) for t in (.2, .5, .8)]
    return ring


# The mailbox

def mailbox(kit):
    W, LOW, WALL, FRONT, BACK = .124, 1.100, 1.258, -.300, .212

    def arch(y, less):
        w, z, c = W-less, LOW+less, .012
        ring = [(c-w, z), (.3*c-w, z+.3*c), (-w, z+c)]+[(-w*cos(pi*k/24), WALL+w*sin(pi*k/24)) for k in range(25)]+[(w, z+c), (w-.3*c, z+.3*c), (w-c, z)]
        return [Vector((x, y, h)) for x, h in ring]
    skin = [(.2005, .021), (.2000, .012), (.2115, .0095), (.2120, .0045), (.2100, -.0012), (.2010, -.0014), (.1985, 0), (.1580, 0),
            (.1545, -.0024), (.1460, -.0024), (.1425, 0), (.05, 0), (-.08, 0), (-.2225, 0), (-.2260, -.0024), (-.2345, -.0024), (-.2380, 0), (-.2960, 0)]
    kit.loft('Body', ENAMEL, [arch(y, less) for y, less in skin], axis=(0, 1, 0), ridge=15, hidden=(30,), smooth=.62)
    lid = [(-.2900, .003), (-.2915, -.0036), (-.3110, -.0040), (-.3158, -.0010), (-.3172, .0060), (-.3166, .0125), (-.3126, .0165),
           (-.3126, .0270), (-.3176, .0320), (-.3190, .0450)]
    kit.loft('Door', ENAMEL, [arch(y, less) for y, less in lid], axis=(0, 0, 1), ridge=15, smooth=.62)
    top = WALL+W
    pull = [curve([(0, -.3085, top+.0045), (0, -.3200, top+.0062), (0, -.3335, top+.0005), (0, -.3420, top-.0110), (0, -.3435, top-.0245)], k/9) for k in range(10)]
    kit.strip('Pull', ZINC, [(p.y, p.z) for p in pull], .046, .0026)
    kit.strip('Catch', ZINC, [(-.2470, top+.0010), (-.2560, top+.0030), (-.2860, top+.0042), (-.3020, top+.0105), (-.3105, top+.0098)], .030, .0024)
    for x in (-1, 1):
        for y, z in ((-.281, 1.121), (-.281, 1.150)):
            rivet(kit, (x*(W-.001), y, z), (x, 0, 0), .0062)
        rivet(kit, (.011*x, -.2515, top+.0020), (0, 0, 1), .0040)
    # The flag is up. It turns on a rivet on the right, as you face the door.
    y, z, a, b, r = -.120, 1.222, -.1335, -.0385, .009
    blade = [(y-.0145, z), (y-.0110, z-.0115), (y, z-.0160), (y+.0110, z-.0115), (y+.0145, z), (y+.0115, 1.34), (y+.0110, 1.4535)]
    blade += [(b-r, 1.4535), (b, 1.4535+r), (b, 1.5265-r), (b-r, 1.5265), (a+r, 1.5265), (a, 1.5265-r), (a, 1.45)]
    kit.loft('Flag', RED, [[Vector((x, p, q)) for p, q in blade] for x in (.1290, .1325)], axis=(0, 0, 1), smooth=.5)
    kit.turned('Pivot', ZINC, (W-.002, y, z), (1, 0, 0), ((0, .0125), (.0060, .0125), (.0068, .0085), (.0112, .0085), (.0138, .0055)), 12)
    kit.beam('Flag stop', ZINC, (W-.002, -.099, 1.2035), (W+.0095, -.099, 1.2035), .005, .013, .001)
    # Timber: a post, an arm and a brace, all painted.
    kit.beam('Post', TIMBER, (0, .10, .035), (0, .10, 1.0185), .112, .112, .0075, (0, 1, 0), 5)
    kit.beam('Arm', TIMBER, (0, .225, 1.0600), (0, -.305, 1.0600), .136, .085, .0085, rows=3)
    rings = []
    for t in (0, .25, .5, .75, 1):
        a = Vector((0, .0445, .735)).lerp(Vector((0, -.2320, 1.0185)), t)+Vector((0, .022, .020))*sin(pi*t)
        b = Vector((0, .0445, .828)).lerp(Vector((0, -.1390, 1.0185)), t)+Vector((0, .016, .015))*sin(pi*t)
        rings.append([p+Vector((x, 0, 0))+(q-p)*f for p, q, x, f in ((a, b, -.034, .07), (a, b, -.028, 0), (a, b, .028, 0), (a, b, .034, .07),
                                                                      (a, b, .034, .93), (a, b, .028, 1), (a, b, -.028, 1), (a, b, -.034, .93))])
    kit.loft('Brace', TIMBER, rings)
    for x in (-1, 1):
        for y, z in ((.10, .985), (.07, 1.042), (.128, 1.042)):
            kit.turned('Bolt', ZINC, (x*(.055 if z < 1 else .067), y, z), (x, 0, 0), ((0, .0125), (.0022, .0125), (.0024, .0082), (.0072, .0080), (.0080, .0062)), 6)
    kit.loft('Pad', CONCRETE, [corners(.155-less, .160-less, .160-less, .028, z) for z, less in ((0, .002), (.012, 0), (.046, .001), (.056, .006), (.060, .017))], smooth=.8, top=3)


def rivet(kit, at, axis, r):
    kit.turned('Rivet', ZINC, at, axis, ((0, r), (.18*r, r), (.55*r, .72*r), (.72*r, .30*r)), 8, room=1.3)


# The bin

def bin_(kit):
    def ring(z, more=0.):
        t = min(max((z-.060)/.825, 0), 1)
        return corners(.222+.050*t+more, .230+.046*t+more, .200+.062*t+more, .052+.006*t, z, 7, .006+.004*t)
    skirt = [corners(.182, .190, .162, .045, .050, 7), corners(.204, .212, .182, .048, .044, 7), ring(.060)]
    side = [ring(z) for z in (.16, .30, .45, .60, .72, .798)]
    rim = [ring(.806, .004), ring(.868, .005), ring(.876, .010), ring(.900, .012), ring(.908, .008)]
    kit.loft('Tub', POLY, skirt+side+rim, axis=(0, 0, 1), smooth=.6, cut=1)
    lid = [(.905, .250, .250, .236, .05), (.905, .286, .280, .270, .060), (.911, .3005, .290, .283, .064), (.940, .3010, .290, .284, .064), (.949, .2985, .2875, .2815, .064),
           (.957, .293, .281, .276, .064), (.976, .270, .257, .253, .064), (.990, .240, .226, .224, .060), (1.004, .192, .178, .177, .054), (1.0135, .132, .120, .119, .042),
           (1.0205, .070, .062, .062, .026), (1.0245, .024, .021, .021, .010)]
    kit.loft('Lid', LID, [corners(w, f, b, r, z, 7, .006) for z, w, f, b, r in lid], axis=(1, 0, 0), smooth=.6, top=6)
    kit.loft('Lid lip', LID, [[Vector((x, -.291+dy*g, .926+dz)) for dy, dz in ((0, -.013), (-.011, -.010), (-.0125, .004), (-.008, .012), (0, .014))]
                              for x, g in ((-.125, .15), (-.105, 1), (.105, 1), (.125, .15))], axis=(1, 0, 0), room=1.4)
    # Hinge, handle and the bar a truck lifts it by.
    kit.tube('Handle', BLACK, [(x, .3635, .921) for x in (-.218, -.1, 0, .1, .218)], [.0155]*5, 12)
    for x in (-.205, -.072, .072, .205):
        w = .017
        kit.loft('Bracket', POLY, [[Vector((x+s*w, y, z)) for s, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))] for y, z0, z1 in ((.255, .845, .905), (.305, .884, .915), (.350, .900, .919), (.366, .908, .919))],
                 axis=(0, 1, 0), room=.8)
    for x in (-.139, .139):
        kit.loft('Lug', LID, [[Vector((x+s*.021, y, z)) for s, z in ((-1, z0), (1, z0), (1, z1), (-1, z1))] for y, z0, z1 in ((.262, .925, .962), (.300, .932, .955), (.345, .932, .9445), (.371, .926, .9395), (.380, .915, .927))],
                 axis=(0, 1, 0), room=.9)
    front = -(.230+.046*.867)
    kit.tube('Catch bar', ZINC, [(x, front-.0125, .771) for x in (-.158, 0, .158)], [.0088]*3, 10)
    for x in (-.160, .160):
        kit.loft('Catch lug', POLY, [[Vector((x+s*w, y, .771+h)) for s, h in ((-1, -d), (1, -d), (1, u), (-1, u))]
                                     for y, w, d, u in ((front+.020, .0125, .046, .026), (front-.004, .0120, .034, .021), (front-.0190, .0105, .0165, .0155), (front-.0235, .0085, .0115, .0115))], axis=(0, 1, 0), room=.9)
    kit.loft('Label', LABEL, [[Vector((x, -(.230+.046*(z-.06)/.825)-.0098-.0016*d+.0005*abs(x)/.07, z)) for z, d in ((.612, 0), (.612, 1), (.668, 1), (.668, 0))] for x in (-.076, -.03, .03, .076)], axis=(1, 0, 0), room=1.6)
    # Wheels, on a steel axle.
    first = len(kit.parts)
    at = (.2935, .197, .113)
    kit.turned('Tyre', RUBBER, at, (1, 0, 0), ((-.0315, .080), (-.0315, .100), (-.0250, .1095), (-.0090, .113), (.0090, .113), (.0250, .1095), (.0315, .100), (.0315, .080)), 24, True, around=True)
    kit.turned('Hub', BLACK, at, (1, 0, 0), ((-.0270, .0805), (.0255, .0815), (.0290, .0780), (.0265, .0700), (.0170, .0640), (.0170, .0360), (.0290, .0300), (.0310, .0240), (.0310, .0100)), 20, around=True, smooth=.6)
    kit.mirror(first)
    kit.tube('Axle', ZINC, [(-.300, .197, .113), (.300, .197, .113)], [.0095]*2, 8, room=.6)
    kit.loft('Axle housing', POLY, [[Vector((x, .197+dy, .113+dz)) for dy, dz in ((-.045, .020), (-.036, -.024), (.024, -.024), (.030, .020))] for x in (-.236, .236)], axis=(1, 0, 0), room=.5)


# The street light

def pole(kit):
    foot = ((0, .2385), (.215, .240), (.240, .236), (.2550, .224), (.2600, .206))
    kit.turned('Footing', CONCRETE, (0, 0, 0), (0, 0, 1), foot, 28, smooth=.5)
    kit.loft('Flange', ALLOY, [corners(.150-less, .150-less, .150-less, .026, z, 3) for z, less in ((.2760, .002), (.2780, 0), (.2965, 0), (.2985, .002))], axis=(1, 0, 0))
    kit.loft('Grout', CONCRETE, [corners(w, w, w, .02, z, 2) for z, w in ((.2580, .134), (.2770, .124))], room=.6)
    shoe = ((.2975, .1370), (.3050, .1365), (.3200, .1260), (.3550, .1185), (.3850, .1165), (.3950, .1130), (.3960, .1040))
    kit.turned('Shoe', ALLOY, (0, 0, 0), (0, 0, 1), shoe, 24, smooth=.5)
    first = len(kit.parts)
    for a in range(4):
        x, y = .118*(1, -1, -1, 1)[a], .118*(1, 1, -1, -1)[a]
        if a:
            kit.parts += [dict(p, verts=p['verts']+np.array((x-.118, y-.118, 0)), twin=first+k) for k, p in enumerate(kit.parts[first:first+3])]
            continue
        kit.turned('Washer', ZINC, (x, y, .2980), (0, 0, 1), ((0, .0235), (.0040, .0235)), 12)
        kit.turned('Nut', ZINC, (x, y, .3015), (0, 0, 1), ((0, .0190), (.0010, .0205), (.0180, .0205), (.0200, .0180)), 6, smooth=.4)
        kit.turned('Rod', ZINC, (x, y, .3200), (0, 0, 1), ((0, .0110), (.0300, .0110), (.0320, .0090)), 8)
    # A tapered shaft with a door for the wiring and a curved arm.
    LOW, HIGH = .330, 7.215
    r = lambda z: .1045+(.0580-.1045)*(z-LOW)/(HIGH-LOW)
    marks = [LOW+(HIGH-LOW)*k/12 for k in range(13)]
    kit.loft('Shaft', ALLOY, [[Vector((r(z)*cos(2*pi*k/24+.13), r(z)*sin(2*pi*k/24+.13), z)) for k in range(24)] for z in marks], axis=(0, 0, 1), cut=4)
    kit.turned('Finial', ALLOY, (0, 0, HIGH-.012), (0, 0, 1), ((0, .0620), (.0160, .0620), (.0300, .0520), (.0380, .0300), (.0400, .0100)), 20)
    for grow, deep, name, kind in ((.0145, .0060, 'Door frame', ALLOY), (0, .0088, 'Door', ALLOY)):
        rings = []
        for z, less in ((.780-grow, .010), (.788-grow, 0), (.982+grow, 0), (.990+grow, .010)):
            wide = .50+grow*9-less*6
            out = [Vector((sin(a)*(r(z)+deep), -cos(a)*(r(z)+deep), z)) for a in (wide*(k/4-1) for k in range(9))]
            rings.append(out+[Vector((p.x*.93, p.y*.93, z)) for p in reversed(out)])
        kit.loft(name, kind, rings, axis=(0, 0, 1), smooth=.5, hidden=range(9, 18))
    for z in (.803, .967):
        kit.turned('Screw', ZINC, (0, -r(z)-.0082, z), (0, -1, 0), ((0, .0070), (.0022, .0066), (.0030, .0040)), 8)
    spine = [(0, -.020, 6.955), (0, -.072, 7.040), (0, -.150, 7.170), (0, -.262, 7.300), (0, -.385, 7.385), (0, -.510, 7.415)]
    path = [curve(spine, k/9) for k in range(10)]
    kit.tube('Arm', ALLOY, path, [.0440-.0165*k/9 for k in range(10)], 14)
    kit.loft('Arm plate', ALLOY, [[Vector((s*w, -r(7.0)-out, z)) for s, w, out in ((-1, .046, -.028), (-1, .040, .010), (-1, .030, .015), (1, .030, .015), (1, .040, .010), (1, .046, -.028))]
                                  for z in (6.885, 6.895, 7.115, 7.125)], axis=(0, 0, 1), smooth=.5)
    for z in (6.915, 7.095):
        kit.turned('Arm bolt', ZINC, (0, -r(z)-.0135, z), (0, -1, 0), ((0, .0125), (.0075, .0125), (.0090, .0105)), 6, smooth=.4)
    head(kit)


def head(kit):
    """A flat LED street light, seen from below by every driver."""
    rows = ((-.442, .036, 7.3820, 7.4480), (-.470, .044, 7.3790, 7.4540), (-.520, .066, 7.3745, 7.4600), (-.572, .132, 7.3720, 7.4620), (-.620, .180, 7.3705, 7.4615), (-.680, .198, 7.3700, 7.4580),
            (-.860, .202, 7.3700, 7.4470), (-1.020, .200, 7.3700, 7.4330), (-1.090, .188, 7.3710, 7.4230), (-1.122, .160, 7.3740, 7.4130), (-1.135, .118, 7.3790, 7.4030))
    rings = []
    for y, w, low, high in rows:
        c = min(.022, w*.45, (high-low)*.4)
        rings.append([Vector((x, y, z)) for x, z in ((c-w, low), (0, low), (w-c, low), (w-.004, low+c*.6), (w, low+c*1.2), (w*.93, high-c*.75), (w*.72, high-c*.18),
                                                     (0, high), (-w*.72, high-c*.18), (-w*.93, high-c*.75), (-w, low+c*1.2), (.004-w, low+c*.6))])
    kit.loft('Housing', ALLOY, rings, axis=(0, 1, 0), smooth=.55)
    first = len(kit.parts)
    kit.loft('Fin', ALLOY, [[Vector((x, y, z)) for x, z in ((-.0022, low), (.0022, low), (.0014, high), (-.0014, high))]
                            for y, low, high in ((-.655, 7.446, 7.4550), (-.690, 7.444, 7.4720), (-.980, 7.424, 7.4540), (-1.030, 7.418, 7.4290))], axis=(0, 1, 0), room=.8)
    for k in (-4, -3, -2, -1, 1, 2, 3, 4):
        kit.parts.append(dict(kit.parts[first], verts=kit.parts[first]['verts']+np.array((k*.0345, 0, -.0006*k*k)), twin=first))
    kit.loft('Lens', LENS, [corners(.158-less, 1.052-less, -.640-less, .018, z, 2) for z, less in ((7.3745, 0), (7.3670, 0), (7.3650, .004))], axis=(0, 1, 0), room=1.5, smooth=.5)
    kit.loft('Lens rim', BLACK, [corners(.168-less, 1.062-less, -.630-less, .024, z, 2) for z, less in ((7.3800, 0), (7.3685, 0), (7.3680, .002))], axis=(0, 1, 0), room=.6)
    kit.turned('Light sensor', BLACK, (0, -.575, 7.4560), (0, 0, 1), ((0, .0440), (.0060, .0440), (.0070, .0390), (.0420, .0365), (.0490, .0300), (.0510, .0140)), 16, smooth=.5)
    kit.loft('Latch', ZINC, [[Vector((x, y, z)) for y, z in ((-1.112, 7.3745), (-1.070, 7.3660), (-1.064, 7.3705), (-1.108, 7.3790))] for x in (-.030, .030)], axis=(1, 0, 0), room=.7)


# The white fence at the neighbourhood gate, and the garden center's steel one

def fence(kit):
    half = BAY['fence']/2
    for z in (.48, 1.04):
        kit.beam('Rail', TIMBER, (-half, 0, z), (half, 0, z), .112, .142, .0075, rows=12, cut=2)
    first = len(kit.parts)
    kit.beam('Post', TIMBER, (-half, 0, 0), (-half, 0, 1.500), .172, .172, .0080, (0, 1, 0), 6, tip=.050)
    kit.again(first, (2*half, 0, 0))


def pickets(kit):
    half = BAY['pickets']/2
    for z, high in ((.165, .044), (2.560, .044), (2.735, .044), (5.120, .044)):
        kit.beam('Rail', STEEL, (-half, 0, z), (half, 0, z), .046, high, .0035, rows=2)
    n, first = 17, len(kit.parts)
    kit.beam('Picket', STEEL, (-half+2*half/n, 0, .110), (-half+2*half/n, 0, 5.270), .0254, .0254, .0028, (0, 1, 0), 4, tip=.030, cut=4)
    kit.again(first, (2*half/n, 0, 0), n-2)
    first = len(kit.parts)
    kit.beam('Post', STEEL, (-half, 0, .010), (-half, 0, 5.325), .102, .102, .0055, (0, 1, 0), 4, cut=4)
    kit.loft('Cap', STEEL, [corners(.056-less, .056-less, .056-less, .006, z, 2) for z, less in ((5.318, .001), (5.321, 0), (5.332, 0), (5.340, .012))], room=1.2)
    kit.parts[-1]['verts'] = np.array(kit.parts[-1]['verts'])+np.array((-half, 0, 0))
    kit.loft('Foot plate', STEEL, [corners(.115-less, .115-less, .115-less, .010, z, 2) for z, less in ((0, 0), (.0125, 0), (.0145, .002))], room=1.2)
    kit.parts[-1]['verts'] = np.array(kit.parts[-1]['verts'])+np.array((-half, 0, 0))
    for x, y in ((-.085, -.085), (.085, -.085), (.085, .085), (-.085, .085)):
        kit.turned('Anchor', ZINC, (x-half, y, .0135), (0, 0, 1), ((0, .0150), (.0025, .0150), (.0027, .0115), (.0125, .0115), (.0130, .0065), (.0260, .0065), (.0270, .0050)), 6, smooth=.4)
    kit.again(first, (2*half, 0, 0))


BUILD = {'mailbox': mailbox, 'bin': bin_, 'pole': pole, 'fence': fence, 'pickets': pickets}


def assemble(kind):
    kit = Props()
    BUILD[kind](kit)
    for part in kit.parts:
        part.setdefault('axis', np.array((0., 0., 1.)))
    return kit


def linear(tint):
    return tuple(((i/255+.055)/1.055)**2.4 if i > 10 else i/255/12.92 for i in bytes.fromhex(tint))


def paint(kit, o, scale, work, kind, quick=False):
    size = SHEET
    ids, across, along, space = rasterise(o.data, size)
    known = ids >= 0
    if quick:
        open_, edge = np.ones((size, size), np.float32), np.stack([np.zeros((size, size), np.float32)]*2+[np.ones((size, size), np.float32)], -1)
    else:
        open_, edge = bake(o, size, .14 if kind in ('mailbox', 'bin') else .20, .0028 if kind in ('mailbox', 'bin', 'pole') else .0040, 0.)
        for _ in range(3):
            total, count = np.zeros_like(open_), np.zeros_like(open_)
            for by in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                same = np.roll(ids, by, (0, 1)) == ids
                total += np.where(same, np.roll(open_, by, (0, 1)), 0)
                count += same
            open_ = total/np.maximum(count, 1)
    table = lambda key: np.array([p[key] for p in kit.parts], np.float32)[np.maximum(ids, 0)]
    what, room = table('kind'), table('room')
    axis = np.array([p['axis'] for p in kit.parts], np.float32)[np.maximum(ids, 0)]
    x, y, z = space[..., 0], space[..., 1], space[..., 2]
    big, mid, small, grit = (noise(space*k, n) for n, k in enumerate((3.1, 11., 46., 210.), 41))
    # Stretched along each part: grain in timber, brushing in metal, scratches in plastic.
    run = (space*axis).sum(-1, keepdims=True)
    off = space-run*axis
    fibre = noise(off*300+axis*run*5, 51)
    broad = noise(off*70+axis*run*1.7, 52)
    crack = noise(off*120+axis*run*2.6, 53)
    streak = noise(np.stack((x*70, y*70, z*2.2), -1), 54)
    is_ = lambda *k: np.isin(what, k)
    near = 1-step(0, 1, open_)                               # shaded by something close by
    shut = 1-step(.14, .82, open_)
    height = np.zeros((size, size), np.float32)

    timber = is_(TIMBER)
    split = timber*step(.84, .93, crack)*step(.62, .82, big+.35*mid)
    low = 1-step(.00, .30, z+.16*(mid-.5))
    flake = timber*step(.745, .80, .50*mid+.32*crack+.18*small+.05*low+.08*shut)
    height += timber*(.00024*(broad-.5)+.00011*(fibre-.5))-split*.00075-flake*.00028+timber*.00005*(grit-.5)
    concrete = is_(CONCRETE)
    pits = concrete*step(.82, .92, noise(space*135, 57))*step(.35, .60, mid)
    height += concrete*(.0009*(small-.5)+.00050*(grit-.5))-pits*.0009
    if kind == 'pole':                                       # a cardboard tube leaves a spiral on the footing
        turn = np.arctan2(y, x)/(2*pi)
        height += concrete*(z < .22)*.0011*(1-step(0, .06, np.abs((z/.11+turn) % 1-.5)))
    enamel = is_(ENAMEL, RED)
    height += enamel*.000045*(noise(space*260, 58)-.5)+enamel*.00016*(big-.5)
    metal_ = is_(ALLOY, ZINC, STEEL)
    height += is_(ALLOY)*(.00005*(fibre-.5)+.00010*(small-.5))+is_(STEEL)*.00010*(noise(space*150, 59)-.5)+is_(ZINC)*.00006*(small-.5)
    poly = is_(POLY, LID)
    height += poly*.00016*(noise(space*170, 60)-.5)+is_(BLACK, RUBBER)*.00009*(grit-.5)
    seam = np.zeros((size, size), np.float32)
    if kind == 'mailbox':
        # A shallow pressed frame on the door, and a folded edge round the flag.
        door = is_(ENAMEL) & (y < -.316)
        w, tall = np.abs(x), z-1.258
        inside = np.where(tall > 0, np.hypot(w, tall), w)
        height += door*.0011*(1-step(.0025, .0055, np.abs(inside-.050)))*(z > 1.165)
        height += door*.0011*(1-step(.0025, .0055, np.abs(z-1.170)))*(w < .050)
        blade = is_(RED) & (z > 1.4535)
        height += blade*.0009*(1-step(.0018, .0045, np.minimum(np.minimum(np.abs(y+.1335), np.abs(y+.0385)), np.minimum(np.abs(z-1.4535), np.abs(z-1.5265)))-.006))
    if kind == 'bin':
        face = lambda at, half, soft=.006: 1-step(half-soft, half, np.abs(at))
        t = np.clip((z-.06)/.825, 0, 1)
        front, flank = is_(POLY) & (y < -(.215+.046*t)) & (z < .80), is_(POLY) & (np.abs(x) > .205+.050*t) & (z < .80)
        rear = is_(POLY) & (y > .185+.062*t) & (z < .80)
        height -= front*.0034*face(x, .150)*face(z-.355, .215)
        height -= (flank*.0034*face(y-.005, .135)+rear*.0034*face(x, .150))*face(z-.455, .270)
        height += front*.0030*(1-step(.004, .009, np.abs(np.abs(x)-.185)))*face(z-.42, .33, .02)
        height -= front*.0050*face(x, .148, .009)*face(z-.762, .030, .011)
        top = is_(LID) & (z > .955)
        ring = np.maximum(np.abs(x)/.205, np.abs(y)/.190)
        height += top*.0022*(1-step(.018, .040, np.abs(ring-1)))
        # A raised arrow says which side faces the road.
        shaft = np.maximum(np.abs(x)-.014, np.abs(y-.0325)-.0525)
        tip = np.maximum(y+.020, (np.abs(x)-.6*(y+.100))*.857)
        height += top*.0018*(1-step(-.002, .003, np.minimum(shaft, tip)))
        scratch = poly*step(.86, .93, noise(np.stack((x*28+z*9, y*28, z*240+x*60), -1), 61))*step(.45, .62, mid)
        height -= scratch*.00012
        hub = is_(BLACK) & (np.abs(x) > .285)
        turn = np.arctan2(y-.197, z-.113)/(2*pi)
        out = np.hypot(y-.197, z-.113)
        slot = hub*face(out-.050, .0135, .003)*step(.10, .16, np.abs((turn*6) % 1-.5))
        height -= slot*.004
        seam += slot
        tread = is_(RUBBER) & (out > .108)
        height -= tread*.0016*(1-step(.05, .10, np.abs((np.abs(x)/.0126) % 1-.5)))
    if kind == 'pole':
        body = is_(ALLOY) & (y < -.44)                      # the head's two halves meet here
        height -= body*.0014*(1-step(.0006, .0020, np.abs(z-7.3935)))
        weld = is_(ALLOY)*(1-step(.004, .010, np.abs(z-.3925)))*(np.hypot(x, y) < .125)
        height += weld*.0012*np.sin(np.arctan2(y, x)*70)
    normal = relief(height, ids, 1/(scale*room), edge)
    worn = np.clip(1-np.abs(edge[..., 2]), 0, 1)*3.4        # corners, where paint goes first

    base = np.zeros((size, size, 3), np.float32)
    rgb = lambda r_, g, b: np.array((r_, g, b), np.float32)
    mix = lambda a, b, k: a+(b-a)*np.clip(k, 0, 1)[..., None]
    fill = lambda k, c: k[..., None]*c
    flat = {ZINC: rgb(.50, .515, .53), RUBBER: rgb(.020, .0205, .021), BLACK: rgb(.0155, .0160, .0170), LABEL: rgb(.62, .61, .55), RED: rgb(.46, .026, .018)}
    for k, c in flat.items():
        base += fill(is_(k), c)
    base += fill(is_(RED), rgb(.05, .03, .02))*(big[..., None]-.4)
    # Tinted parts: near white, so the game's colour comes through. Sun fades the top.
    neutral = np.ones((size, size), np.float32)*(1-.10*(big-.5)-.05*(small-.5))
    base += fill(is_(ENAMEL, POLY, LID), rgb(1, 1, 1))*neutral[..., None]
    if kind == 'bin':
        base = np.where(poly[..., None], base*(1+.10*scratch[..., None]), base)
    chalk = rgb(.735, .725, .685)*(1-.10*(broad-.5)-.13*(big-.5))[..., None]
    wood = rgb(.300, .255, .200)*(.62+.75*fibre)[..., None]
    chalk = mix(chalk, wood, flake)
    chalk = mix(chalk, rgb(.115, .096, .075), split*.80)
    base += timber[..., None]*chalk
    grey = rgb(.405, .385, .350)*(.80+.24*mid+.20*(small-.5)+.10*(grit-.5))[..., None]
    base += concrete[..., None]*mix(grey, rgb(.150, .141, .126), .42*step(.45, .85, big)+pits*.45)
    bloom = step(.40, .74, .6*mid+.4*small)
    base += is_(ALLOY)[..., None]*mix(rgb(.500, .510, .520), rgb(.425, .430, .435), bloom)*(1-.10*(fibre-.5))[..., None]
    base += is_(STEEL)[..., None]*mix(rgb(.0300, .0325, .0340), rgb(.052, .055, .056), .60*step(.35, .8, big)+.25*step(.5, .9, z/5.4))
    if kind == 'pole':
        lens = is_(LENS)
        chip = lens*step(.30, .38, np.abs((x/.034) % 1-.5)*-1+.5)*step(.30, .38, np.abs((y/.036) % 1-.5)*-1+.5)
        base += lens[..., None]*mix(rgb(.33, .345, .36), rgb(.72, .56, .18), chip)
    if kind == 'bin':
        label = is_(LABEL)
        band = label*(z > .650)
        base = mix(base, rgb(.045, .23, .105)*(.85+.3*mid)[..., None], band)
        base = mix(base, rgb(.33, .31, .27), label*step(.62, .80, .6*small+.4*grit)*.6)

    # Weather. Rain washes dirt down, soil splashes up from the ground, and sprinklers leave an orange tide line.
    mud, moss = rgb(.105, .084, .058), rgb(.060, .078, .026)
    tinted = is_(ENAMEL, POLY, LID)
    dull = lambda k: np.where(tinted[..., None], base*(1-.52*np.clip(k, 0, 1))[..., None], mix(base, mud, k))
    splash = (1-step(.00, .24, z+.16*(mid-.5)))*(.30+.55*small)
    drip = step(.52, .86, streak)*(.25+.75*step(.2, .7, mid))
    top = kind in ('pole', 'pickets') and z > 1.2
    base = dull(.50*splash*np.where(is_(CONCRETE), .45, 1)+np.where(timber, .13, .24)*drip*np.where(is_(ALLOY), .25, np.where(metal_, .55, 1))*np.where(top, .7, 1))
    base = mix(base, moss, (1-step(.0, .11, z+.05*(mid-.5)))*.55*step(.35, .65, big)*~tinted)
    rust = rgb(.265, .098, .030)
    tide = {'pole': .70, 'fence': .62, 'pickets': .55, 'mailbox': .40, 'bin': 0}[kind]
    fan = (1-step(tide*.35, tide, z+.34*(big-.5)+.10*(small-.5)))*step(.36, .66, noise(space*(5., 5., 1.4), 62)) if tide else 0*z
    base = mix(base, rust, fan*np.where(is_(STEEL), .10, np.where(metal_, .15, .13))*np.where(tinted, 0, 1))
    if kind == 'pickets':
        eaten = is_(STEEL)*step(.735, .82, .5*mid+.5*small+.09*(1-step(.0, .22, z))+.07*shut+.05*worn)
        base = mix(base, rust*.55, eaten*.75)
    if kind in ('mailbox', 'pole', 'bin'):
        eaten = is_(ZINC)*step(.55, .75, .5*mid+.5*small+.15*shut)
        base = mix(base, rust*.8, eaten*.45)
    grime = np.clip(shut*(.55+.6*mid), 0, 1)
    base = np.where(tinted[..., None], base*(1-.50*grime)[..., None], mix(base, mud*.55, .60*grime))
    base *= (1-.34*near)[..., None]
    chip = enamel*step(.80, .96, worn*.55+.30*small+.25*mid)
    base = np.where(is_(ENAMEL)[..., None], base*(1-.62*chip)[..., None], mix(base, rgb(.30, .30, .30), chip*is_(RED)*.8))
    base *= (1-.75*seam)[..., None]

    rough = (is_(ENAMEL)*(.27+.10*big)+is_(RED)*(.34+.12*big)+is_(ZINC)*(.42+.18*small)+timber*(.52+.12*broad+.24*flake)+concrete*.90+is_(RUBBER)*.84
             + is_(POLY)*(.50+.08*small)+is_(LID)*(.46+.10*mid)+is_(BLACK)*.52+is_(ALLOY)*(.44+.17*bloom)+is_(LENS)*.10+is_(STEEL)*(.44+.12*big)+is_(LABEL)*.45)
    dirty = np.clip(.62*splash+.26*drip+.55*grime+.5*fan, 0, 1)
    rough = rough+(.86-rough)*np.where(is_(LENS), .15, .62)*dirty
    metal = is_(ZINC)*.92+is_(ALLOY)*(.90-.34*bloom)
    metal = metal*(1-.80*dirty)
    if kind in ('mailbox', 'pole', 'bin', 'pickets'):
        rough, metal = rough+(.90-rough)*eaten*.8, metal*(1-.8*eaten)
    parts = np.stack((np.ones_like(rough), np.clip(rough, .05, 1), np.clip(metal, 0, 1)), -1)
    images = sheets(kind, np.clip(base, 0, 1), parts, normal, known, work)

    o.data.materials.clear()
    names = [WORN.get(p['kind'], 'street.plain') for p in kit.parts]
    slots = {}
    for name in sorted(set(names)):
        slots[name] = len(o.data.materials)
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        tint = COLOUR.get(kind, {}).get(name)
        dress(mat, images, linear(tint) if tint else None)
        o.data.materials.append(mat)
    which = np.empty(len(o.data.polygons), np.int32)
    o.data.attributes['part'].data.foreach_get('value', which)
    o.data.polygons.foreach_set('material_index', np.array([slots[n] for n in names], np.int32)[which])
    return known.mean()


# Today's props, in the numbers of the C# that draws them: x, y up, z towards the road.

def today(kind):
    paints = {}

    def finish(colour, rough=.71):
        if colour not in paints:
            m = paints[colour] = bpy.data.materials.new(f'today {colour:06x}')
            m.use_nodes = True
            inputs = m.node_tree.nodes['Principled BSDF'].inputs
            inputs['Base Color'].default_value = (*linear(f'{colour:06x}'), 1)
            inputs['Roughness'].default_value = rough
        return paints[colour]
    place = lambda p, q, r: Vector((-p, -r, q))

    def box(colour, p, q, r, w, h, d, rough=.71):
        traffic.loft('Box', finish(colour, rough), [[place(p+a*w/2, y_, r+b*d/2) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))] for y_ in (q-h/2, q+h/2)], False)

    def tube(colour, a, b, r, top=None, sides=8):
        a, b, top = Vector(a), Vector(b), r if top is None else top
        way = (b-a).normalized()
        u = way.cross(Vector((0, 0, 1)) if abs(way.y) > .8 else Vector((0, 1, 0))).normalized()
        v = way.cross(u)
        o = traffic.loft('Tube', finish(colour), [[place(*(p+(u*cos(2*pi*k/sides)+v*sin(2*pi*k/sides))*q)) for k in range(sides)] for p, q in ((a, r), (b, top))], False)
        return o
    post = lambda colour, p, r, y0, y1, q: tube(colour, (p, y0, r), (p, y1, r), q)
    iron, charcoal, alloy, chalk, sand, red, pine = 0x384546, 0x202d34, 0x98a6a5, 0xebe9db, 0xafa998, 0xb73927, 0x205745
    if kind == 'mailbox':
        enamel = 0x2a5462
        box(sand, 0, .03, 0, .31, .06, .32)
        box(chalk, 0, .58, -.10, .115, 1.10, .115)
        box(chalk, 0, 1.06, .04, .14, .085, .53)
        tube(chalk, (0, .80, -.10), (0, 1.06, .22), .045, sides=4)
        box(enamel, 0, 1.18, .043, .248, .16, .51)
        tube(enamel, (0, 1.258, -.21), (0, 1.258, .30), .126, sides=12)
        tube(charcoal, (0, 1.258, .30), (0, 1.258, .3197), .124, sides=12)
        box(charcoal, 0, 1.183, .31, .248, .155, .02)
        box(alloy, 0, 1.37, .323, .052, .027, .045)
        box(chalk, 0, 1.207, .322, .124, .037, .006)
        box(red, .135, 1.36, .12, .019, .305, .03)
        box(red, .135, 1.49, .086, .023, .073, .095)
    elif kind == 'bin':
        lid = 0x317347
        box(pine, 0, .52, 0, .55, .81, .54)
        box(charcoal, 0, .93, 0, .57, .042, .56)
        box(lid, 0, .984, 0, .602, .081, .59)
        box(chalk, 0, .73, .273, .20, .072, .01)
        box(iron, 0, .92, -.337, .53, .053, .086)
        for j in (-1, 1):
            tube(charcoal, (j*.24, .113, -.197), (j*.325, .113, -.197), .113, sides=10)
            box(pine, j*.185, .44, .275, .031, .53, .029)
            box(pine, j*.217, .87, -.29, .045, .161, .116)
    elif kind == 'pole':
        post(sand, 0, 0, 0, .26, .24)
        post(iron, 0, 0, .26, .59, .162)
        tube(alloy, (0, .59, 0), (0, 7.25, 0), .112, .064)
        tube(alloy, (0, 7.12, 0), (0, 7.43, .51), .053, .039)
        box(iron, 0, 7.455, .79, .42, .104, .69)
        box(chalk, 0, 7.384, .81, .35, .04, .58)
        box(iron, 0, .89, .104, .083, .225, .016)
    elif kind == 'fence':                                    # neighborhood-world.ts, 'gate-fence-post' and '-rail'
        white = 0xf0eee6
        for p in (-1.5, 1.5):
            box(white, p, .72, 0, .16, 1.44, .16, .8)
        for q in (.48, 1.04):
            box(white, 0, q, 0, 3.0, .13, .10, .8)
    else:                                                    # TownDriveStorefront.cs, the east end
        steel = 0x454b4c
        for j in range(5):
            box(steel, -1.06+.53*j, 2.67, 0, .13 if j % 4 == 0 else .052, 5.34, .13, .73)
        for q in (1, 3, 5):
            box(steel, 0, q, 0, 2.25, .076, .23, .73)


def build(kind, old=False, work=None, quick=False):
    if old:
        today(kind)
        return
    kit = assemble(kind)
    o, scale = join(kit, SHEET, kind)
    fill = paint(kit, o, scale, work, kind, quick)
    scatter(o)
    print(kind.upper(), len(kit.parts), 'parts,', round(scale), 'pixels per metre, sheet', round(float(fill)*100), '% used')
