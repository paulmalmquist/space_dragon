"""Stock traffic sedan and van. Metres, on the ground, nose towards Blender -Y.

The comparison rebuilds the near models in src/game/drive/traffic-visuals.ts (d51f877) from their equations.
Lens corners, mirror facets and tube ends are approximations. Both versions wear the same paint.

The new bodies are swept through cross-sections with the wheel arches cut in. No badges, plates or lettering,
and nobody inside. Paint, brake and lamp materials keep the names the game already looks for. The paint sheet
is neutral, so the game can still give every car its own colour.
"""
from math import cos, pi, radians, sin, sqrt

import bpy
import numpy as np
from mathutils import Vector

import traffic
from forge import Kit, bake, dress, join, noise, rasterise, relief, scatter, sheets, step

SHEET = 2048
PAINT, TRIM, RUBBER, ALLOY, GLASS, LAMP, TAIL, BRAKE, ROTOR, AMBER, MESH = range(11)
NAMES = {PAINT: 'paint', TRIM: 'trim', RUBBER: 'rubber', ALLOY: 'alloy', GLASS: 'glass', LAMP: 'headlamp', TAIL: 'tail',
         BRAKE: 'brake', ROTOR: 'rotor', AMBER: 'indicator', MESH: 'trim'}
COLOUR = {'sedan': '7a2a2e', 'van': '34566b'}


class Line:
    """A smooth curve through a few points that never overshoots them."""

    def __init__(self, *points):
        self.x, self.y = np.array(points, float).T
        h, d = np.diff(self.x), np.diff(self.y)/np.diff(self.x)
        m = np.zeros(len(self.x))
        for i in range(1, len(m)-1):
            if d[i-1]*d[i] > 0:
                a, b = 2*h[i]+h[i-1], h[i]+2*h[i-1]
                m[i] = (a+b)/(a/d[i-1]+b/d[i])
        m[0], m[-1] = d[0], d[-1]
        self.m = m

    def __call__(self, x):
        x = min(max(x, self.x[0]), self.x[-1])
        i = min(max(int(np.searchsorted(self.x, x))-1, 0), len(self.x)-2)
        h = self.x[i+1]-self.x[i]
        t = (x-self.x[i])/h
        return float((2*t**3-3*t*t+1)*self.y[i]+(t**3-2*t*t+t)*h*self.m[i]+(3*t*t-2*t**3)*self.y[i+1]+(t**3-t*t)*h*self.m[i+1])


SEDAN = dict(
    ends=(-2.385, 2.385), radius=.350, axles=(-1.405, 1.400), track=.918, sill=.205,
    width=Line((-2.385, .60), (-2.36, .69), (-2.29, .785), (-2.16, .855), (-1.95, .898), (-1.5, .920), (-.8, .925), (.6, .925), (1.5, .918), (1.95, .892), (2.18, .842), (2.31, .765), (2.365, .685), (2.385, .60)),
    base=Line((-2.385, .300), (-2.34, .235), (-2.2, .205), (0, .200), (2.1, .225), (2.32, .275), (2.385, .345)),
    crease=Line((-2.385, .570), (-2.30, .660), (-1.95, .785), (-1.4, .828), (-.8, .826), (0, .832), (.9, .846), (1.35, .846), (1.8, .826), (2.1, .808), (2.33, .785), (2.385, .725)),
    edge=Line((-2.385, .625), (-2.35, .690), (-2.25, .745), (-2.0, .810), (-1.5, .872), (-1.05, .918), (-.5, .944), (.2, .960), (1.0, .972), (1.35, .966), (1.7, .944), (2.0, .928), (2.22, .916), (2.33, .902), (2.385, .866)),
    crown=Line((-2.385, .012), (-2.1, .040), (-1.2, .058), (-.9, .040), (1.6, .024), (2.0, .034), (2.385, .012)),
    roof=Line((-1.130, .905), (-1.02, .962), (-.80, 1.088), (-.55, 1.228), (-.34, 1.334), (-.16, 1.402), (.08, 1.448), (.40, 1.470), (.72, 1.466), (1.02, 1.428), (1.30, 1.338), (1.55, 1.205), (1.78, 1.062), (1.93, .915)),
    lean=Line((.90, .845), (1.00, .824), (1.15, .762), (1.30, .690), (1.42, .624), (1.50, .570)),
    plan=Line((-1.2, .955), (-.6, .990), (.2, 1.), (1.0, .985), (1.99, .905)),
    corner=.055, dome=Line((-1.13, .050), (-.6, .062), (-.1, .040), (.8, .036), (1.3, .048), (1.99, .040)), top=1.533,
    windows=((-.800, .232), (.318, 1.120), (1.158, 1.520)), belt=.030, screen=(-1.085, -.215), back=(1.085, 1.880),
    doors=((-.905, -.870), (.275, .262), (1.250, 1.110)), handles=(.095, .985), mirror=(-.700, 1.020, 1.130),
    lamp=(.505, .36, .668, .706, .735, .792), tail=(.430, .23, .742, .744, .842, .856), grille=(.405, .560, .640), intake=(.600, .262, .420), rails=False)

VAN = dict(
    ends=(-2.512, 2.512), radius=.385, axles=(-1.560, 1.470), track=.968, sill=.235,
    width=Line((-2.512, .665), (-2.485, .755), (-2.41, .845), (-2.27, .912), (-2.05, .950), (-1.6, .970), (-.8, .975), (1.6, .975), (2.1, .966), (2.33, .938), (2.44, .885), (2.495, .815), (2.512, .745)),
    base=Line((-2.512, .345), (-2.46, .270), (-2.3, .240), (0, .232), (2.2, .255), (2.44, .300), (2.512, .365)),
    crease=Line((-2.512, .690), (-2.42, .790), (-2.05, .905), (-1.5, .945), (-.8, .950), (.2, .960), (1.5, .975), (2.3, .985), (2.512, .930)),
    edge=Line((-2.512, .760), (-2.47, .835), (-2.36, .900), (-2.1, .975), (-1.72, 1.045), (-1.2, 1.090), (-.5, 1.105), (.6, 1.115), (1.8, 1.125), (2.36, 1.120), (2.48, 1.104), (2.512, 1.074)),
    crown=Line((-2.512, .014), (-2.2, .050), (-1.7, .066), (-1.3, .045), (2.0, .020), (2.512, .010)),
    roof=Line((-1.790, 1.025), (-1.66, 1.110), (-1.42, 1.290), (-1.16, 1.488), (-.92, 1.680), (-.70, 1.838), (-.46, 1.942), (-.16, 1.984), (.4, 2.000), (1.2, 1.998), (1.75, 1.968), (2.05, 1.910), (2.22, 1.770), (2.33, 1.520), (2.42, 1.260), (2.470, 1.080)),
    lean=Line((1.05, .912), (1.15, .906), (1.35, .892), (1.60, .870), (1.80, .850), (1.95, .830)),
    plan=Line((-1.8, .945), (-1.0, .985), (0, 1.), (1.5, .992), (2.1, .972), (2.33, .936), (2.42, .893), (2.47, .842)),
    corner=.085, dome=Line((-1.79, .060), (-1.1, .070), (-.4, .046), (1.6, .040), (2.1, .040), (2.47, .030)), top=2.0597,
    windows=((-1.330, -.300), (-.205, .985), (1.080, 2.030)), belt=.034, screen=(-1.735, -.560), back=(2.095, 2.425),
    doors=((-1.235, -1.180), (-.255, -.262), (1.040, 1.000)), handles=(-.420, -.105), mirror=(-1.150, 1.215, 1.180),
    lamp=(.600, .34, .760, .806, .855, .922), tail=(.640, .20, .800, .800, 1.052, 1.066), grille=(.470, .640, .765), intake=(.660, .300, .480), rails=True)


class Car:
    """The surface of one car, as places to put things on."""

    def __init__(self, spec):
        self.__dict__.update(spec)
        self.arch = self.radius+.046
        self.corners = {}
        # Where to cut the cabin: closer together where the roof line turns. Glass uses the same cuts, so it lies flat.
        y = np.linspace(self.roof.x[0], self.roof.x[-1], 600)
        z = np.array([self.roof(v) for v in y])
        cost = np.hypot(np.diff(y), np.diff(z))
        cost[1:] += .35*np.abs(np.diff(np.arctan2(np.diff(z), np.diff(y))))
        run = np.concatenate(([0], np.cumsum(cost)))
        self.ribs = [round(float(np.interp(run[-1]*k/30, run, y)), 5) for k in range(31)]

    def between(self, a, b):
        return [a]+[y for y in self.ribs if a+.012 < y < b-.012]+[b]

    def low(self, y):
        b = self.base(y)
        for a in self.axles:
            d = abs(y-a)
            if d < self.arch:
                b = max(b, self.radius+sqrt(self.arch**2-d*d))
        return b

    def side(self, y):
        """Half the outline from sill to shoulder, as (x, z). An arch cuts into the shape and doesn't bend it."""
        w, whole, b, s, e = self.width(y), self.base(y), self.low(y), self.crease(y), self.edge(y)
        s = max(s, b+.045)
        e = max(e, s+.02)
        marks = (0, .045, .15, .40, .68, .91, 1)
        tuck = (-.036, -.016, -.005, -.003, -.017, -.007, 0)
        rows = []
        for k, f in enumerate(marks):
            z = b+f*(s-b)
            dx = float(np.interp((z-whole)/(s-whole), marks, tuck))
            if b > whole+.01:
                dx -= (.010, .002, 0, 0, 0, 0, 0)[k]
            rows.append((w+dx, z))
        return rows+[(w+dx, s+f*(e-s)) for f, dx in ((.22, -.006), (.60, -.019), (.88, -.036), (1, -.060))]

    def deck(self, y, x):
        """Height of the bonnet or boot lid."""
        w, e, c = self.width(y), self.edge(y), self.crown(y)
        return float(np.interp(abs(x), (0, .32*w, .60*w, .655*w, .82*w, w-.060), (e+c, e+.93*c, e+.72*c, e+.74*c, e+.40*c, e)))

    def outline(self, y):
        w, b = self.width(y), self.low(y)
        half = [(.45*w, b+.022), (w-.12, b+.012)]+self.side(y)+[(k*w, self.deck(y, k*w)) for k in (.82, .655, .60, .32, 0)]
        return [Vector((x, y, z)) for x, z in half]+[Vector((-x, y, z)) for x, z in half[-2::-1]]

    def flank(self, y, z):
        """Half width of the body at this height."""
        rows = self.side(y)
        return float(np.interp(z, [r[1] for r in rows], [r[0] for r in rows]))

    def girth(self, y, z):
        """Half width of the metal at this height, following the bonnet or boot lid above the shoulder."""
        e, c, w = self.edge(y), self.crown(y), self.width(y)
        if z <= e:
            return self.flank(y, z)
        return float(np.interp(z, (e, e+.40*c, e+.74*c, e+.93*c, e+c, e+c+.002), (w-.060, .82*w, .655*w, .32*w, .02, -1)))

    def nose(self, x, z, end):
        """Where the body's front (-1) or back (1) is, straight ahead of this spot."""
        tip = self.ends[0 if end < 0 else 1]
        if self.girth(tip, z) >= abs(x):
            return tip
        a, b = tip, tip-end*1.1
        for _ in range(26):
            m = (a+b)/2
            if self.girth(m, z) >= abs(x):
                b = m
            else:
                a = m
        return b

    def lift(self, x, z, end, out=0.):
        """A spot on the nose or tail, moved straight off the surface. Round a corner that's mostly sideways."""
        d = .004
        across = (self.nose(x+d, z, end)-self.nose(x-d, z, end))/(2*d)
        up = (self.nose(x, z+d, end)-self.nose(x, z-d, end))/(2*d)
        n = Vector((-end*min(max(across, -7), 7), end, -end*min(max(up, -3), 3))).normalized()
        return Vector((x, self.nose(x, z, end), z))+n*out, n

    def round_(self, a, b, z, end, n):
        """Places from a to b, evenly spaced along the bodywork, so a corner gets as many as it needs."""
        x = np.linspace(a, b, 160)
        y = np.array([self.nose(v, z, end) for v in x])
        run = np.concatenate(([0], np.cumsum(np.hypot(np.diff(x), np.diff(y)))))
        return [float(v) for v in np.interp(np.linspace(0, run[-1], n), run, x)]

    def corner_(self, z, x, reach, end):
        """The bodywork seen from above at one height: from x on the end, round the corner, then `reach` along the side."""
        key = (round(z, 4), x, reach, end)
        if key not in self.corners:
            tip = self.ends[0 if end < 0 else 1]
            ys = tip-end*np.concatenate((np.linspace(0, .03, 10), np.linspace(.035, reach, 48)))
            side = [(w, y) for w, y in ((self.girth(y, z), y) for y in ys) if w > x]
            p = np.array([(x, self.nose(x, z, end))]+side)
            self.corners[key] = np.concatenate(([0], np.cumsum(np.hypot(*np.diff(p, axis=0).T)))), p
        run, p = self.corners[key]
        return lambda t: Vector((float(np.interp(t*run[-1], run, p[:, 0])), float(np.interp(t*run[-1], run, p[:, 1])), z))

    # The cabin: side glass leans in at one angle everywhere, and the roof line cuts it off.
    def pane(self, y, z):
        return self.lean(z)*self.plan(y)

    def head(self, y):
        """Half width of the roof at this point along the car."""
        return self.pane(y, self.roof(y)-self.corner)-self.corner*.55

    def cover(self, y, x):
        """Height of windscreen, roof or back window."""
        return self.roof(y)+self.dome(y)*(1-min(abs(x)/self.head(y), 1)**2)-self.dome(y)*.35

    def shell(self, y):
        foot, eave = self.edge(y)-.07, max(self.roof(y)-self.corner, self.edge(y)-.045)
        half = [(self.pane(y, max(foot, .9))-.006, foot)]
        half += [(self.pane(y, foot+(eave-foot)*f)+.004*sin(pi*f), foot+(eave-foot)*f) for f in (.25, .5, .75, 1)]
        x0, x1, top = self.pane(y, eave), self.head(y), self.cover(y, self.head(y))
        half += [(x0+(x1-x0)*(1-cos(a))**.9, eave+(top-eave)*sin(a)) for a in (radians(24), radians(48), radians(70))]
        half += [(x1*k, self.cover(y, x1*k)) for k in (1, .72, .40, 0)]
        return [Vector((x, y, z)) for x, z in half]+[Vector((-x, y, z)) for x, z in half[-2::-1]]


def spread_(a, b, n):
    return [a+(b-a)*i/(n-1) for i in range(n)]


def fascia(kit, car, name, kind, end, xs, low, high, out=.004, deep=.03, rows=3, **more):
    """A piece set into the nose or tail, following its curve. `low` and `high` give its edges at each x."""
    rings = []
    for x in xs:
        face = [car.lift(x, z, end, out) for z in spread_(low(x), high(x), rows+1)]
        rings.append([p for p, n in face]+[p-n*(out+deep) for p, n in reversed(face)])
    kit.loft(name, kind, rings, hidden=range(rows+1, 2*rows+1), **more)


def wrap(kit, car, name, kind, end, start, reach, ts, low, high, out=.004, deep=.03, rows=3, **more):
    """A piece that turns the corner. `ts` runs from 0 on the end to 1 on the side, and so do the edges `low` and `high`."""
    at = lambda t, z: car.corner_(z, start, reach, end)(t)
    rings = []
    for t in ts:
        face = []
        for z in spread_(low(t), high(t), rows+1):
            along, up = at(min(t+.03, 1), z)-at(max(t-.03, 0), z), at(t, z+.006)-at(t, z-.006)
            n = (up.cross(along) if end > 0 else along.cross(up)).normalized()
            face.append((at(t, z)+n*out, n))
        rings.append([p for p, n in face]+[p-n*(out+deep) for p, n in reversed(face)])
    kit.loft(name, kind, rings, hidden=range(rows+1, 2*rows+1), **more)


def seam_(kit, car, name, end, spots, before=(), after=()):
    """A fine dark gap across the nose or tail, through these (x, z) spots."""
    path = []
    for (x0, z0), (x1, z1) in zip(spots, spots[1:]):
        n = max(2, int(np.ceil(np.hypot(x1-x0, z1-z0)/.055)))
        path += [car.lift(x0+(x1-x0)*k/n, z0+(z1-z0)*k/n, end, .0016)[0] for k in range(n)]
    path = list(before)+path+[car.lift(*spots[-1], end, .0016)[0]]+list(after)
    kit.tube(name, TRIM, path, [.0042]*len(path), 5, tone=.35, room=.4)


def beside(kit, name, kind, ys, low, high, face, out=.004, deep=.014, rows=4, **more):
    """A piece set into the side: a window, a lamp's return, a vent."""
    rings = []
    for y in ys:
        zs = spread_(low(y), max(high(y), low(y)+.004), rows+1)
        front = [Vector((face(y, z)+out, y, z)) for z in zs]
        rings.append(front+[p-Vector((out+deep, 0, 0)) for p in reversed(front)])
    kit.loft(name, kind, rings, hidden=range(rows+1, 2*rows+1), **more)


def above(kit, car, name, kind, ys, wide, out=.004, deep=.014, cols=8, **more):
    """A piece set into the windscreen or back window."""
    rings = []
    for y in ys:
        slope = (car.roof(y+.01)-car.roof(y-.01))/.02
        n = Vector((0, -slope, 1)).normalized()
        front = [Vector((x, y, car.cover(y, x)))+n*out for x in spread_(-wide(y), wide(y), cols+1)]
        rings.append(front+[p-n*(out+deep) for p in reversed(front)])
    kit.loft(name, kind, rings, hidden=range(cols+1, 2*cols+1), **more)


def wheel(kit, car, y):
    r, face = car.radius, car.track
    at, axis = Vector((face, y, r)), (1, 0, 0)
    f = r/.35
    kit.turned('Tyre', RUBBER, at, axis, ((-.196, .640*r), (-.205, .74*r), (-.200, .90*r), (-.186, .965*r), (-.160, .996*r), (-.105, r), (-.050, .996*r),
               (-.024, .965*r), (-.006, .90*r), (.002, .80*r), (-.004, .715*r), (-.018, .672*r)), 24, True, around=True, smooth=.8)
    kit.turned('Barrel', TRIM, at, axis, ((-.155, .600*r), (-.040, .655*r), (-.014, .668*r), (-.010, .650*r), (-.150, .575*r)), 18, True, 1.4, room=.6)
    kit.turned('Rim', ALLOY, at, axis, ((-.030, .650*r), (-.010, .690*r), (-.001, .700*r), (.004, .688*r), (-.004, .645*r)), 24, True, around=True)
    kit.turned('Disc', ROTOR, at, axis, ((-.115, .47*r), (-.095, .475*r), (-.093, .465*r)), 18, around=True, room=.7)
    kit.turned('Hub', ALLOY, at, axis, ((-.105, .15*r), (-.040, .185*r), (-.022, .180*r), (-.016, .150*r)), 10, tone=.9)
    kit.turned('Cap', TRIM, at, axis, ((-.030, .115*r), (-.012, .112*r), (-.008, .090*r)), 10, tone=1.6)
    kit.loft('Caliper', TRIM, [[at+Vector((d, .40*r*g*cos(a), .40*r*g*sin(a))) for d, g in ((-.085, .84), (-.062, .88), (-.062, 1.10), (-.085, 1.16))]
                               for a in spread_(radians(-32), radians(32), 4)], tone=2.2, room=.5)
    for k in range(5):
        for half in (-1, 1):
            rings = []
            for rad, off, wide, depth, thick in ((.120, .040, .042, -.030, .030), (.400, .090, .034, -.013, .024), (.665, .150, .036, -.004, .018)):
                a = 2*pi*k/5+pi/2
                out, along = Vector((0, cos(a), sin(a))), Vector((0, -sin(a), cos(a)))
                mid = at+out*rad*r+along*half*off*r
                w = wide*r
                rings.append([mid+along*s*w*g+Vector((depth-d*thick, 0, 0)) for s, g, d in ((-1, .72, 1), (-1, 1, .25), (-.55, 1, 0), (.55, 1, 0), (1, 1, .25), (1, .72, 1))])
            kit.loft('Spoke', ALLOY, rings, smooth=.55)


def body(kit, car):
    # Stations: close together at the ends and round the arches, where the shape turns fastest.
    a, b = car.ends
    ys = {a, b}
    ys |= {a+d for d in (.010, .032, .070, .125, .20, .30, .44)}
    ys |= {b-d for d in (.010, .030, .065, .115, .18, .27, .40)}
    for axle in car.axles:
        ys |= {axle-car.arch*cos(pi*k/12) for k in range(13)} | {axle-car.arch-.004, axle+car.arch+.004}
    ys = sorted(ys)
    full = [ys[0]]
    for y in ys[1:]:
        gap = y-full[-1]
        full += [full[-1]+gap*k/int(np.ceil(gap/.24)) for k in range(1, int(np.ceil(gap/.24)))]+[y]
    half = len(car.outline(0))//2
    kit.loft('Body', PAINT, [car.outline(y) for y in full], ridge=half, hidden=(0, 2*half), smooth=.62)
    kit.loft('Cabin', PAINT, [car.shell(y) for y in car.ribs], ridge=len(car.shell(0))//2, hidden=(len(car.shell(0))-1,), smooth=.62, room=.8)
    for axle in car.axles:
        r, w = car.arch-.004, car.width(axle)-.055
        arc = [radians(k) for k in range(-14, 195, 19)]
        kit.loft('Wheel well', TRIM, [[Vector((x, axle-(r-d)*cos(t), max(car.radius+(r-d)*sin(t), .16))) for x, d in ((-w, 0), (w, 0), (w, .012), (-w, .012))] for t in arc], tone=.5, room=.3)
    kit.loft('Floor', TRIM, [[Vector((x, y, car.sill+z)) for x, z in ((-.72, -.018), (.72, -.018), (.74, .06), (-.74, .06))]
                             for y in (car.axles[0]+car.arch+.03, car.axles[1]-car.arch-.03)], tone=.6, room=.2)


def glazing(kit, car):
    # Dark surrounds first, then each pane sits just proud of them, like bonded glass.
    ring = lambda y, k: car.head(y)-k
    above(kit, car, 'Screen surround', TRIM, car.between(*car.screen), lambda y: ring(y, .002), .006, cols=6, tone=.9)
    above(kit, car, 'Windscreen', GLASS, car.between(car.screen[0]+.045, car.screen[1]-.030), lambda y: ring(y, .034), .010, cols=6)
    above(kit, car, 'Back surround', TRIM, car.between(*car.back), lambda y: ring(y, .004), .007, cols=6, tone=.9)
    above(kit, car, 'Back window', GLASS, car.between(car.back[0]+.032, car.back[1]-.042), lambda y: ring(y, .040), .011, cols=6)
    x0, y0 = car.head(car.screen[0]), car.screen[0]
    for x, long in ((-.42, .60), (.16, .52)):                # wipers, parked
        path = [Vector((x+long*t, y0+.050+.045*t, 0)) for t in (0, .5, 1)]
        kit.tube('Wiper', TRIM, [Vector((p.x, p.y, car.cover(p.y, p.x)+.018)) for p in path], (.007, .006, .005), 5, tone=.8, room=.5)


def flanks(kit, car):
    """One side of the car. The other is its mirror image."""
    belt = lambda y: car.edge(y)+car.belt
    eave = lambda y: car.roof(y)-car.corner-.022
    ends = [y for y in spread_(car.windows[0][0]-.10, car.windows[-1][1]+.10, 90) if eave(y) > belt(y)+.006]
    beside(kit, 'Window surround', TRIM, spread_(ends[0], ends[-1], 18), lambda y: belt(y)-.012, lambda y: eave(y)+.010, car.pane, .0075, rows=3, tone=.9)
    for a, b in car.windows:
        ys = [y for y in spread_(a, b, 14) if eave(y)-.012 > belt(y)+.022]
        if len(ys) > 2:
            beside(kit, 'Side window', GLASS, spread_(ys[0], ys[-1], 9), lambda y: belt(y)+.012, lambda y: eave(y)-.012, car.pane, .0105, rows=3)
    kit.tube('Belt line', ALLOY, [Vector((car.pane(y, belt(y)-.004)+.009, y, belt(y)-.004)) for y in spread_(ends[0]+.03, ends[-1]-.02, 12)], [.0065]*12, 5, tone=.95)
    # Doors: a fine dark gap that follows the skin.
    seam = lambda pts: kit.tube('Gap', TRIM, [Vector((car.flank(y, z)+.0016, y, z)) for y, z in pts], [.0042]*len(pts), 5, tone=.35, room=.4)
    for k, (low, high) in enumerate(car.doors):
        top, foot = car.edge(high)-.035, car.low(low)+.075
        pts = []
        for f in spread_(0, 1, 9):
            z = top+(foot-top)*f
            y = high+(low-high)*f**1.3
            if k == len(car.doors)-1:                        # the last gap goes round the wheel arch
                d = car.axles[1]-car.arch-.035
                y = min(high+(low-high)*.2*f, d+max(0, z-car.radius-.18)*.55)
            pts.append((y, z))
        seam(pts)
    a, b = car.doors[0][0]+.02, car.axles[1]-car.arch-.045
    seam([(y, car.low(0)+.078) for y in spread_(a, b, 9)])
    for y in car.handles:
        z = car.crease(y)-.034
        x = car.flank(y, z)
        kit.loft('Handle well', TRIM, [[Vector((x+dx-.006, y+t*.088, z+h)) for dx, h in ((.0, -.017*g), (.0075, -.014*g), (.0075, .014*g), (0, .017*g))] for t, g in ((-1, .5), (-.8, 1), (.8, 1), (1, .5))], tone=.5, room=.6)
        kit.loft('Handle', ALLOY, [[Vector((x+dx*g, y+t*.092, z+.004+h)) for dx, h in ((.002, -.009), (.022, -.008), (.027, .002), (.022, .010), (.002, .010))] for t, g in ((-1, .4), (-.75, .95), (0, 1), (.75, .95), (1, .4))])
    # Mirror: arm, shell, glass and a repeater.
    y, z, x1 = car.mirror
    x0 = car.pane(y, max(z, belt(y)))
    kit.tube('Mirror arm', TRIM, [Vector((x0-.03, y+.012, z-.062)), Vector((x0+.055, y, z-.048)), Vector((x1-.105, y-.004, z-.030))], (.026, .021, .024), 8, .6)
    rings = []
    for t, g, dz in ((0, .42, .0), (.10, .78, .003), (.35, 1, .004), (.70, .97, .0), (.92, .74, -.006), (1, .42, -.010)):
        x = x1-.205+.205*t
        rings.append([Vector((x, y+(.052*cos(a) if cos(a) > 0 else .078*cos(a))*g, z+dz+.062*sin(a)*g)) for a in (2*pi*k/12 for k in range(12))])
    kit.loft('Mirror', PAINT, rings)
    kit.loft('Mirror glass', GLASS, [[Vector((x, y+.046+d, z+h)) for d, h in ((0, -.040*g), (.012, -.038*g), (.012, .040*g), (0, .042*g))] for x, g in ((x1-.185, .6), (x1-.165, 1), (x1-.045, 1), (x1-.020, .55))])
    kit.loft('Repeater', AMBER, [[Vector((x, y-.070*g+d, z+.012+h)) for d, h in ((0, -.005), (-.008, -.004), (-.008, .004), (0, .005))] for x, g in ((x1-.13, .97), (x1-.08, .98), (x1-.030, .80))], room=.5)
    # Arch lips and sill.
    for axle in car.axles:
        rings = []
        for t in spread_(radians(-8), radians(188), 17):
            yy, zz = axle-(car.arch)*cos(t), car.radius+(car.arch)*sin(t)
            out = Vector((0, -cos(t), sin(t)))
            p = Vector((car.flank(min(max(yy, car.ends[0]), car.ends[1]), max(zz, car.base(yy)+.03)+.022), yy, max(zz, .19)))
            rings.append([p+Vector((dx, 0, 0))+out*d for dx, d in ((-.040, -.010), (.002, -.010), (.007, -.001), (.004, .012), (-.040, .012))])
        kit.loft('Arch lip', PAINT if not car.rails else TRIM, rings, room=.7)
    a, b = car.axles[0]+car.arch+.012, car.axles[1]-car.arch-.012
    kit.loft('Sill', TRIM, [[Vector((car.flank(y, car.sill+.05)+dx, y, car.sill+dz)) for dx, dz in ((-.06, -.022), (-.012, -.024), (.004, -.006), (.006, .040), (-.008, .054), (-.06, .054))] for y in spread_(a, b, 9)], tone=.9)
    if car.rails:                                            # flat and level, so racks can clamp on
        x, top = .755, car.top-.015
        on = lambda y: car.cover(y, x)
        path = [(-.545, on(-.545)-.004), (-.500, on(-.500)+.040), (-.435, top-.026), (-.360, top)]
        path += [(y, top) for y in (.20, .85, 1.45)]+[(1.525, top-.014), (1.595, on(1.595)+.030), (1.640, on(1.640)-.004)]
        kit.tube('Roof rail', ALLOY, [Vector((x, y, z)) for y, z in path], [.015]*len(path), 8, 1.1)
        for y in (.09, .98):
            kit.loft('Rail foot', TRIM, [[Vector((x+dx, y+dy, z)) for dx, dy in ((-.018, -.05), (.018, -.05), (.018, .05), (-.018, .05))] for z in (on(y)-.02, top)], room=.5)


def ends(kit, car):
    """Middle pieces of the nose and tail."""
    w, low, high = car.grille
    slim = lambda x: min(1, max(0, (w-abs(x))/.05))**.5
    xs = spread_(-w, w, 17)
    fascia(kit, car, 'Grille', MESH, -1, xs, lambda x: low+(1-slim(x))*.030, lambda x: high-(1-slim(x))*.018, .002, .03, 2, tone=1.)
    for z in spread_(low+.016, high-.018, 3 if not car.rails else 4):
        fascia(kit, car, 'Grille bar', ALLOY, -1, spread_(-w+.02, w-.02, 11), lambda x: z-.004, lambda x: z+.004, .010, .010, 1, room=.6)
    kit.loft('Grille brow', ALLOY, [[Vector((x, car.nose(x, high, -1)-d, high+h)) for d, h in ((-.01, -.006), (.012, -.007), (.014, .004), (-.01, .010))] for x in spread_(-w-.025, w+.025, 17)])
    w, low, high = car.intake
    cut = lambda x: max(0, (abs(x)-w+.13)/.13)
    fascia(kit, car, 'Intake', MESH, -1, spread_(-w, w, 17), lambda x: low+.030*cut(x), lambda x: high-.110*cut(x), .003, .03, 2)
    for z in (low+.055, low+.105):
        fascia(kit, car, 'Intake blade', TRIM, -1, spread_(-w+.10, w-.10, 9), lambda x: z-.006, lambda x: z+.006, .012, .014, 1, tone=1.3, room=.6)
    foot = car.base(car.ends[0])
    fascia(kit, car, 'Front lip', TRIM, -1, spread_(-w-.015, w+.015, 17), lambda x: foot-.040+.022*cut(x), lambda x: foot-.008+.012*cut(x), .014, .05, 1)
    # Tail: blank plate recess, lower valance, and the boot or tailgate gap.
    mid = (car.tail[2]+car.tail[4])/2
    fascia(kit, car, 'Tail bar', TRIM, 1, spread_(-car.tail[0]-.01, car.tail[0]+.01, 13), lambda x: mid-.020, lambda x: mid+.020, .003, .02, 1, tone=.9)
    fascia(kit, car, 'Tail bar light', TAIL, 1, spread_(-car.tail[0]-.01, car.tail[0]+.01, 13), lambda x: mid-.005, lambda x: mid+.005, .006, .01, 1, room=.6)
    low = car.base(car.ends[1])
    fascia(kit, car, 'Plate recess', TRIM, 1, spread_(-.265, .265, 5), lambda x: mid-.215, lambda x: mid-.085, .0015, .02, 2, tone=1.1)
    reach = car.width(car.ends[1]-.10)-.035
    floor = lambda x: car.base(car.nose(x, .45, 1))
    fascia(kit, car, 'Valance', TRIM, 1, car.round_(-reach, reach, .40, 1, 23), lambda x: floor(x)+.030, lambda x: floor(x)+.128-.022*(abs(x)/reach)**4, .007, .04, 3)
    # Bonnet and boot gaps.
    k = .80
    front, cowl = car.ends[0]+.17, car.screen[0]-.012
    ys = spread_(front, cowl, 12)
    path = [Vector((-k*car.width(y), y, car.deck(y, k*car.width(y))+.0022)) for y in reversed(ys)]
    bow = lambda x: front-.045*(1-(x/(k*car.width(front)))**2)
    nose = [Vector((x, bow(x), 0)) for x in spread_(-k*car.width(front), k*car.width(front), 13)][1:-1]
    path += [Vector((p.x, p.y, car.deck(p.y, p.x)+.0022)) for p in nose]+[Vector((k*car.width(y), y, car.deck(y, k*car.width(y))+.0022)) for y in ys]
    kit.tube('Bonnet gap', TRIM, path, [.0042]*len(path), 5, tone=.35, room=.4)
    if car.rails:
        half = [(.845, mid-.13), (.835, .700), (.790, .625), (.68, .582), (.40, .572)]
        seam_(kit, car, 'Tailgate gap', 1, [(-x, z) for x, z in half]+[(x, z) for x, z in reversed(half)])
    else:
        x, foot = .70, car.tail[2]-.02
        back = next(y for y in np.linspace(car.ends[1], 0, 400) if car.width(y)-.075 >= x)      # where the lid rolls over
        lid = [Vector((x, y, car.deck(y, x)+.0022)) for y in spread_(car.back[1]+.055, back, 5)]
        half = [(x, car.edge(back)-.012), (.695, (car.tail[4]+car.tail[2])/2), (.66, foot), (.56, foot-.075), (.44, foot-.125), (.30, .565)]
        seam_(kit, car, 'Boot gap', 1, [(-a, z) for a, z in half]+[(a, z) for a, z in reversed(half)],
              [Vector((-p.x, p.y, p.z)) for p in lid], reversed(lid))
        fin = car.windows[1][0]+.42
        kit.loft('Aerial', PAINT, [[Vector((dx*g, fin+dy, car.cover(fin, 0)+h)) for dx, dy in ((-.022, 0), (0, -.075+h*.75), (.022, 0), (.012, .060-h*.1), (-.012, .060-h*.1))] for h, g in ((-.012, 1), (.020, .7), (car.top-car.cover(fin, 0), .16))])


def lamps(kit, car):
    x0, reach, a0, a1, b0, b1 = car.lamp
    under = lambda t: a0+(a1-a0)*t+.012*(1-min(1, t/.10))
    over = lambda t: b0+(b1-b0)*t
    put = lambda name, kind, a, b, n, low, high, out, deep, rows, **more: wrap(kit, car, name, kind, -1, x0, reach, spread_(a, b, n), low, high, out, deep, rows, **more)
    put('Lamp unit', TRIM, 0, 1, 14, under, over, .010, .04, 3, tone=1.2)
    put('Day light', LAMP, .04, .95, 12, lambda t: over(t)-.014, lambda t: over(t)-.004, .014, .012, 1)
    across = [car.corner_((a0+b0)/2, x0, reach, -1)(t).x for t in spread_(0, 1, 60)]
    for x in spread_(x0+.070, x0+.250, 3):
        t = float(np.interp(x, across, spread_(0, 1, 60)))
        z = (under(t)+over(t))/2-.006
        spot, n = car.lift(x, z, -1, .010)
        r = .021 if not car.rails else .026
        aim = (n+Vector((0, -.8, 0))).normalized()          # they look ahead, but lie in the slope of the nose
        kit.turned('Lamp ring', ALLOY, spot, aim, [(d, q*r) for d, q in ((-.010, 1.25), (.008, 1.28), (.011, 1.16), (.004, 1.02), (-.010, 1.0))], 10, True)
        kit.turned('Lamp lens', LAMP, spot, aim, [(d*r, q*r) for d, q in ((-.5, 1.02), (.14, .98), (.46, .68), (.60, .20))], 10)
    put('Turn light', AMBER, .60, .95, 5, lambda t: under(t)+.006, lambda t: under(t)+.016, .014, .012, 1, room=.7)
    w = car.intake[0]
    fascia(kit, car, 'Corner vent', TRIM, -1, spread_(w+.045, w+.150, 5), lambda x: car.intake[1]+.045, lambda x: car.intake[2]+.030, .006, .03, 3, tone=.8)
    fascia(kit, car, 'Fog light', LAMP, -1, spread_(w+.060, w+.135, 4), lambda x: car.intake[2]-.010, lambda x: car.intake[2]+.004, .011, .012, 1)
    x0, reach, a0, a1, b0, b1 = car.tail
    under, over = (lambda t: a0+(a1-a0)*t), (lambda t: b0+(b1-b0)*t)
    third = lambda f: lambda t: under(t)+(over(t)-under(t))*f
    put = lambda name, kind, a, b, n, low, high, out, deep, rows, **more: wrap(kit, car, name, kind, 1, x0, reach, spread_(a, b, n), low, high, out, deep, rows, **more)
    put('Tail unit', TRIM, 0, 1, 13, lambda t: under(t)-.006, lambda t: over(t)+.006, .006, .04, 3, tone=.8)
    put('Tail light', TAIL, .012, .972, 13, under, over, .011, .012, 4)
    put('Brake light', BRAKE, .05, .90, 11, third(.62), third(.78), .015, .008, 1)
    put('Reversing light', LAMP, .05, .30, 4, third(.16), third(.34), .015, .008, 1, tone=.8)
    z = car.base(car.ends[1])+.152
    fascia(kit, car, 'Reflector', TAIL, 1, car.round_(.58, .74, z, 1, 7), lambda x: z, lambda x: z+.020, .006, .012, 1, room=.7)
    if not car.rails:
        kit.turned('Exhaust', ALLOY, (.560, car.ends[1]-.050, car.base(2.3)+.052), (0, 1, 0), ((-.03, .036), (.050, .038), (.056, .034), (.050, .030), (-.03, .029)), 12, True)
        kit.turned('Exhaust inside', TRIM, (.560, car.ends[1]-.050, car.base(2.3)+.052), (0, 1, 0), ((-.03, .031), (.012, .031)), 12, tone=.3)


def assemble(kind):
    car, kit = Car(SEDAN if kind == 'sedan' else VAN), Kit()
    body(kit, car)
    glazing(kit, car)
    ends(kit, car)
    y = car.back[0]-.012                                    # the high brake light
    kit.loft('Centre brake light', BRAKE, [[Vector((x, y+dy, car.cover(y, x)+h)) for dy, h in ((-.012, .000), (.018, -.004), (.018, .006), (-.012, .010))] for x in spread_(-.17, .17, 5)], room=.7)
    first = len(kit.parts)
    flanks(kit, car)
    lamps(kit, car)
    for axle in car.axles:
        wheel(kit, car, axle)
    kit.mirror(first)
    return kit


def linear(tint):
    return tuple(((i/255+.055)/1.055)**2.4 for i in bytes.fromhex(tint))


def paint(kit, o, scale, work, kind, quick=False):
    size = SHEET
    ids, across, along, space = rasterise(o.data, size)
    known = ids >= 0
    if quick:
        open_, edge = np.ones((size, size), np.float32), np.stack([np.zeros((size, size), np.float32)]*2+[np.ones((size, size), np.float32)], -1)
    else:
        open_, edge = bake(o, size, .30, .004, 0.)
    table = lambda key: np.array([p[key] for p in kit.parts], np.float32)[np.maximum(ids, 0)]
    what, tone, long, wide, room = (table(k) for k in ('kind', 'tone', 'long', 'wide', 'room'))
    space[..., 0] = np.abs(space[..., 0])
    z = space[..., 2]
    big, mid, small, grit = (noise(space*k, n) for n, k in enumerate((2.6, 9., 34., 150.), 21))
    is_ = lambda *k: np.isin(what, k)
    height = np.zeros((size, size), np.float32)
    # Tyres: grooves round the tread, blocks across it, and fine ribs on the wall. Measured from the outline.
    r = SEDAN['radius'] if kind == 'sedan' else VAN['radius']
    t = is_(RUBBER)
    axle = np.where(space[..., 1] < 0, *(SEDAN if kind == 'sedan' else VAN)['axles'])
    out = np.hypot(space[..., 1]-axle, z-r)/r
    turn = np.arctan2(space[..., 1]-axle, z-r)/(2*pi)
    face = (SEDAN if kind == 'sedan' else VAN)['track']-space[..., 0]
    tread = t & (out > .955)
    height -= tread*.0060*(1-step(.004, .0068, np.minimum(np.abs(face-.075), np.abs(face-.135))))
    height -= tread*.0045*(1-step(.05, .11, np.abs((turn*62+face*9) % 1-.5)))*(np.abs(face-.105) > .036)
    wall = t & (out < .93) & (out > .69)
    height += wall*.0007*np.sin(out*r*2*pi/.0085)*step(.72, .76, out)*(1-step(.86, .90, out))
    # Mesh: small diamonds in the grilles.
    m = is_(MESH)
    x, zz = space[..., 0]/.018, z/.018
    height += m*.0035*np.maximum(1-np.abs((x+zz) % 1-.5)*4.6, 1-np.abs((x-zz) % 1-.5)*4.6).clip(0, 1)
    height += (is_(TRIM)*.00016*(grit-.5)+is_(ALLOY)*.00005*(small-.5))
    # Lamp lenses are fluted inside.
    height += is_(LAMP, TAIL)*.0006*np.abs((space[..., 0]/.012 % 1)-.5)
    edge = np.where(is_(GLASS)[..., None], np.float32((0, 0, 1)), edge)         # a rounded edge under a pixel wide only glints
    normal = relief(height, ids, 1/(scale*room), edge)

    # Road dust: most of it low down and behind the wheels. Dirt also settles where little light reaches.
    behind = sum(np.exp(-((space[..., 1]-a-.52)/.34)**2) for a in (SEDAN if kind == 'sedan' else VAN)['axles'])
    dust = np.clip((1-step(.20, .66, z))*(.40+.75*mid+.35*behind)-.08, 0, 1)*(.55+.45*small)
    shut = 1-step(.12, .80, open_)
    dust = np.clip(dust+.45*shut*step(.3, .7, mid), 0, 1)
    base = np.zeros((size, size, 3), np.float32)
    rgb = lambda r_, g, b: np.array((r_, g, b), np.float32)
    plain_ = {TRIM: rgb(.0135, .0145, .0160), MESH: rgb(.0110, .0118, .0130), RUBBER: rgb(.0165, .0168, .0175), ALLOY: rgb(.52, .535, .55), GLASS: rgb(.0095, .0125, .0150),
              LAMP: rgb(.78, .83, .87), TAIL: rgb(.33, .0042, .0070), BRAKE: rgb(.90, .012, .018), ROTOR: rgb(.27, .275, .285), AMBER: rgb(.80, .235, .020)}
    for k, c in plain_.items():
        base += is_(k)[..., None]*c*np.where(np.isin(k, (TRIM, MESH, RUBBER)), tone, 1.)[..., None]
    p = is_(PAINT)
    base += p[..., None]*(1-.045*(big[..., None]-.5)*2)
    mud = rgb(.150, .128, .100)
    base = np.where(p[..., None], base*(1-.46*dust[..., None]), base+(mud-base)*(dust*np.where(is_(GLASS), .10, .30))[..., None])
    base *= (1-.72*shut*np.where(is_(LAMP, TAIL, BRAKE, AMBER), .3, 1.))[..., None]
    base *= np.where(tread, .72+.55*step(-.004, .0, height), 1.)[..., None]
    brakes = is_(ALLOY) & (out < .72) & (z < 2*r)
    base = np.where(brakes[..., None], base*(1-.34*step(.35, .8, mid)*step(.72, .20, out))[..., None], base)
    rough = p*.24+is_(TRIM)*.46+m*.52+t*.80+is_(ALLOY)*.24+is_(GLASS)*.055+is_(LAMP)*.12+is_(TAIL, BRAKE, AMBER)*.13+is_(ROTOR)*.36
    rough = rough+(.60-rough).clip(0)*dust*np.where(is_(GLASS), .25, .80)+.05*(small-.5)*(p | is_(TRIM, RUBBER))+is_(ROTOR)*.14*(np.sin(out*900) > .2)
    metal = p*.55+is_(ALLOY)*.93+is_(ROTOR)*.88+is_(TRIM, MESH)*.05
    metal = metal*(1-.7*dust)
    parts = np.stack((np.ones_like(rough), np.clip(rough, .045, 1), np.clip(metal, 0, 1)), -1)
    images = sheets(kind, np.clip(base, 0, 1), parts, normal, known, work)

    o.data.materials.clear()
    slots = {}
    for k in sorted(set(NAMES.values())):
        slots[k] = len(o.data.materials)
        mat = bpy.data.materials.new('drive.traffic.'+k)
        mat.use_nodes = True
        shader = mat.node_tree.nodes['Principled BSDF'].inputs
        dress(mat, images, linear(COLOUR[kind]) if k == 'paint' else None)
        if k in ('paint', 'glass'):
            shader['Coat Weight'].default_value = 1
            shader['Coat Roughness'].default_value = .055 if k == 'paint' else .03
        glow = {'headlamp': ((.13, .17, .19), 1), 'tail': ((.10, .001, .002), 1), 'brake': ((1, .00833, .01389), 1.8)}.get(k)
        if glow:
            shader['Emission Color'].default_value = (*glow[0], 1)
            shader['Emission Strength'].default_value = glow[1]
        o.data.materials.append(mat)
    which = np.empty(len(o.data.polygons), np.int32)
    o.data.attributes['part'].data.foreach_get('value', which)
    o.data.polygons.foreach_set('material_index', np.array([slots[NAMES[p['kind']]] for p in kit.parts], np.int32)[which])
    return known.mean()


def baseline(kind):
    """The game's near model, from its own equations, in the frame used here."""
    van = kind == 'van'
    old = {k: getattr(traffic, k) for k in ('W', 'HALF', 'AXLE', 'R')}
    try:
        length, width = (4.95, 1.95) if van else (4.7, 1.85)
        traffic.W, traffic.HALF, traffic.AXLE, traffic.R = width/2, length/2, 1.49 if van else 1.40, .395 if van else .36
        original(kind)
    finally:
        for k, v in old.items():
            setattr(traffic, k, v)


def original(kind):
    van = kind == 'van'
    W, HALF, AXLE, R = traffic.W, traffic.HALF, traffic.AXLE, traffic.R
    mesh, tube, bar, turn = traffic.mesh, traffic.tube, traffic.bar, traffic.turn
    colour = traffic.material
    p, t, r, a, g, h, l = (colour('paint', COLOUR[kind], .68, .26, .14), colour('trim', '151b20', .12, .47), colour('rubber', '141619', .02, .84), colour('alloy', 'b8c0c5', .92, .23),
                           colour('glass', '172a36', .34, .08, .035), colour('headlamp', 'dce9ed', .42, .17, glow=(.13, .17, .19)), colour('tail', '9d1019', .21, .21, glow=(.10, .001, .002)))
    b = colour('brake', 'fa1822', .05, .23, glow=(1.8, .015, .025))
    belt, roof = (1.20, 1.98) if van else (1.02, 1.48)
    top0, low0, top1, low1 = (-.78, -1.48, 1.92, 2.31) if van else (-.35, -1.02, 1.06, 1.90)
    cabin = W*(.91 if van else .76)

    def patch(name, mat, nu, nv, fn):
        verts = [fn(i/nu, j/nv) for j in range(nv+1) for i in range(nu+1)]
        return mesh(name, mat, verts, [(k, k+1, k+nu+2, k+nu+1) for j in range(nv) for k in range(j*(nu+1), j*(nu+1)+nu)], closed=False)
    wide = lambda y: W*(1-.095*(abs(y)/HALF)**4)
    deck = lambda y: belt-.11*(y/HALF)**2

    def arch(y):
        d, q = abs(abs(y)-AXLE), R+.045
        return R+sqrt(q*q-d*d) if d < q else .30
    patch('Deck', p, 12, 44, lambda u, v: ((2*u-1)*wide(HALF*(2*v-1)), HALF*(2*v-1), deck(HALF*(2*v-1))-.09*abs(2*u-1)**3))
    patch('Roof', p, 10, 12, lambda u, v: ((2*u-1)*cabin*(.985+.015*v), top1+(top0-top1)*v, roof+.035*sin(u*pi)+.018*sin(v*pi)))
    for hi, lo in ((top0, low0), (top1, low1)):
        patch('Screen', g, 12, 6, lambda u, v: ((2*u-1)*(W*.93*(1-v)+cabin*v), lo+(hi-lo)*v-.018*sin(u*pi), belt+(roof-.02-belt)*v+.012*sin(u*pi)))
    for s in (-1, 1):
        def flank(u, v):
            y = HALF*(1-2*u)
            q = arch(y)
            return s*wide(y)*(.976+.024*sin(v*pi)), y, q+v*(deck(y)-.09-q)
        patch('Flank', p, 72, 7, flank)
        tube('Sill', t, [(s*W*.98, y, .31) for y in (.45-AXLE, AXLE-.45)], .045 if van else .025)
        lf, lr = Vector((s*W*.93, low0, belt)), Vector((s*W*.93, low1, belt))
        hf, hr = Vector((s*cabin, top0, roof-.02)), Vector((s*cabin*.985, top1, roof-.03))
        patch('Side window', g, 10, 4, lambda u, v: lr.lerp(lf, u).lerp(hr.lerp(hf, u), v)+Vector((s*.016*sin(u*pi)*sin(v*pi), 0, 0)))
        tube('A post', p, [lf, hf], .055 if van else .036)
        tube('B post', t, [lr.lerp(lf, .56), hr.lerp(hf, .56)], .035)
        tube('C post', p, [lr, hr], .085 if van else .055)
        tube('Belt', a, [lr, lf], .018)
        tube('Roof edge', p, [hr, hf], .032)
        seam = -.22 if van else .20
        tube('Door', t, [(s*(wide(seam)+.005), seam, .34), (s*(wide(seam)+.006), seam, belt-.02)], .005)
        for y in (seam-.25, AXLE-.42):
            bar('Handle', a, (s*(wide(y)+.015), y, belt-.12), (.025, .16, .024))
        tube('Crease', p, [(s*W*.98, HALF-.32, belt-.20), (s*W*1.003, -.1, belt-.15), (s*W*.98, .3-HALF, belt-.20)], .007)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=10, location=(s*(W+.1), low0+.24, belt+.1))
        ball = bpy.context.object
        ball.scale = (.105, .12, .065)
        ball.data.materials.append(p)
        bpy.ops.object.shade_smooth()
        bar('Mirror glass', g, (s*(W+.1), low0+.35, belt+.1), (.16, .015, .085))
        if van:
            tube('Rail', a, [(s*cabin*.85, y, roof+.065) for y in (top1-.14, top0+.10)], .017)
        patch('Fascia', p, 18, 5, lambda u, v: ((2*u-1)*W*(.87+.04*sin(pi*v)), s*(HALF+.035*sin(pi*v)-.16*abs(2*u-1)**3), .32+(belt-.42)*v))
        bar('Valance', t, (0, s*(HALF+.018), .36), (W*1.5, .03, .09))
        bar('Blank insert', t if s < 0 else a, (0, s*(HALF+.025), .57), (.38, .018, .11))
        z = belt-.16
        bar('Lens', h, (s*W*.67, .016-HALF, z), (W*.46, .045, .105), s*.14)
        bar('Brow', t, (s*W*.67, .02-HALF, z+.067), (W*.48, .045, .018))
        bar('Tail light', l, (s*W*.67, HALF-.005, z), (W*.48, .045, .22 if van else .13))
        bar('Brake light', b, (s*W*.67, HALF+.021, z+.01), (W*.42, .008, .035))
        for y in (-AXLE, AXLE):
            q = R+.045
            tube('Wheel arch', p, [(s*(wide(y+q*cos(k*pi/18))+.004), y+q*cos(k*pi/18), R+q*sin(k*pi/18)) for k in range(19)], .013)
            x = W*.94
            patch('Tire', r, 28, 8, lambda u, v: (s*x+(2*v-1)*.115, y+(R-.04*(2*v-1)**4)*sin(u*2*pi), R+(R-.04*(2*v-1)**4)*cos(u*2*pi)))
            turn('Wheel face', t, s, y, [(x+.107, R*.675), (x+.133, R*.675)], 24)
            turn('Rim', a, s, y, [(x+.143+.011*cos(k*pi/14), R*.675+.011*sin(k*pi/14)) for k in range(28)], 28, True)
            for i in range(5):
                k = i*2*pi/5
                tube('Spoke', a, [(s*(x+.145), y+q*sin(c), R+q*cos(c)) for q, c in ((.04, k), (R*.64, k+.1))], .02)
    bar('Centre stop', b, (0, top1+.035, roof-.075), (.38, .018, .025))
    bar('Grille', t, (0, -HALF-.03, belt-.30), (W*.84, .023, .18))
    for i in range(3):
        bar('Grille blade', a, (0, -HALF-.046, belt-.35+.05*i), (W*.76, .012, .009))


def build(kind, old=False, work=None, quick=False):
    if old:
        baseline(kind)
        return
    kit = assemble(kind)
    o, scale = join(kit, SHEET, kind)
    fill = paint(kit, o, scale, work, kind, quick)
    scatter(o)
    print(kind.upper(), len(kit.parts), 'parts,', round(scale), 'pixels per metre, sheet', round(float(fill)*100), '% used')
