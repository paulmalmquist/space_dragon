"""Shared by the models built from closed parts: unroll them, pack one sheet, and work out the surface on it."""
from math import cos, pi, sin, sqrt

import bpy
import bmesh
import numpy as np
from mathutils import Vector


class Kit:
    """Closed parts, each unrolled flat, so grain and feather lines follow the part they're on."""

    def __init__(self):
        self.parts = []

    def loft(self, name, kind, rings, across=None, tone=1., ridge=0, closed=False, smooth=.7, room=1., hidden=(), around=False):
        """Sweep a closed outline. `across` gives each outline point its place from edge (-1) to edge (1).
        Parts nobody sees much get less `room` on the sheet, and so do the `hidden` sides of the outline."""
        rings = np.array([[tuple(p) for p in ring] for ring in rings], float)
        m, n = rings.shape[:2]
        here = np.zeros(n) if across is None else np.array(across, float)
        there = np.roll(here, -1)
        if around:                                  # a turned part: once around is 0 to 1
            here, there = np.arange(n)/n, np.arange(1, n+1)/n
        centre = rings.mean(axis=1)
        steps = np.linalg.norm(np.diff(np.concatenate((centre, centre[:1])) if closed else centre, axis=0), axis=1)
        if closed or around or steps.max() < 1e-6:  # measure along the outline instead
            loop = np.concatenate((rings, rings[:1])) if closed else rings
            steps = np.linalg.norm(np.diff(loop, axis=0), axis=2).mean(axis=1)
        v = np.concatenate(([0], np.cumsum(np.maximum(steps, 1e-5))))
        wrap = np.concatenate((rings, rings[:, :1]), axis=1)
        sides = np.linalg.norm(np.diff(wrap, axis=1), axis=2)
        wide = float(sides.sum(axis=1).max()/2)
        sides[:, list(hidden)] *= .16
        u = np.concatenate((np.zeros((m, 1)), np.cumsum(sides, axis=1)), axis=1)
        u -= u[:, ridge:ridge+1]
        faces, flat, local = [], [], []
        top = v[-1] or 1
        for j in range(m if closed else m-1):
            q = (j+1) % m
            for i in range(n):
                k = (i+1) % n
                faces.append((j*n+i, j*n+k, q*n+k, q*n+i))
                flat.append([(room*a, room*b) for a, b in ((u[j, i], v[j]), (u[j, i+1], v[j]), (u[q, i+1], v[j+1]), (u[q, i], v[j+1]))])
                local.append([(here[i], v[j]/top), (there[i], v[j]/top), (there[i], v[j+1]/top), (here[i], v[j+1]/top)])
        islands = [len(faces)]
        if not closed:
            for ring, order in ((0, range(n-1, -1, -1)), (m-1, range(n))):
                pts = rings[ring]
                e1 = pts[n//4]-pts[0] if np.linalg.norm(pts[n//4]-pts[0]) > 1e-9 else np.array([1., 0, 0])
                e1 = e1/np.linalg.norm(e1)
                e2 = pts[n//2]-pts[0]
                e2 = e2-e1*(e2@e1)
                e2 = e2/max(np.linalg.norm(e2), 1e-9)
                faces.append(tuple(ring*n+i for i in order))
                flat.append([(room*(pts[i]-pts[0])@e1, room*(pts[i]-pts[0])@e2) for i in order])
                local.append([(here[i], 0. if ring == 0 else 1.) for i in order])
                islands.append(1)
        self.parts.append(dict(name=name, kind=kind, tone=tone, verts=rings.reshape(-1, 3), faces=faces, flat=flat,
                               local=local, islands=islands, long=float(top), smooth=smooth, room=room, wide=wide))

    def mirror(self, first):
        """Copy every part from `first` on to the other side. The pair share one place on the sheet."""
        for i in range(first, len(self.parts)):
            p = self.parts[i]
            back = lambda rows: [tuple(reversed(r)) for r in rows]
            self.parts.append(dict(p, verts=p['verts']*(-1, 1, 1), faces=back(p['faces']), flat=back(p['flat']), local=back(p['local']), twin=i))

    def tube(self, name, kind, path, radii, sides=8, squash=1., tone=1., room=1.):
        path = [Vector(p) for p in path]
        rings = []
        for i, p in enumerate(path):
            along = (path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized()
            side = along.cross(Vector((0, 0, 1)))
            side = side.normalized() if side.length > .05 else Vector((1, 0, 0))
            up = side.cross(along).normalized()
            rings.append([p+radii[i]*(cos(a)*side+squash*sin(a)*up) for a in (2*pi*j/sides for j in range(sides))])
        self.loft(name, kind, rings, tone=tone, room=room)

    def turned(self, name, kind, at, axis, profile, sides=20, closed=False, tone=1., start=0., room=1., around=False, smooth=.7):
        """Turn an outline of (distance along the axis, radius) around an axis."""
        at, axis = Vector(at), Vector(axis).normalized()
        side = axis.orthogonal().normalized()
        up = axis.cross(side)
        self.loft(name, kind, [[at+axis*d+r*(cos(a)*side+sin(a)*up) for a in (start+2*pi*j/sides for j in range(sides))]
                               for d, r in profile], tone=tone, closed=closed, room=room, around=around, smooth=smooth)


def curve(points, t):
    """A smooth path through the points, t from 0 to 1."""
    t = min(max(t, 0), 1)*(len(points)-1)
    i = min(int(t), len(points)-2)
    t -= i
    p = [Vector(points[min(max(k, 0), len(points)-1)]) for k in range(i-1, i+3)]
    return .5*(2*p[1]+(p[2]-p[0])*t+(2*p[0]-5*p[1]+4*p[2]-p[3])*t*t+(3*p[1]-p[0]-3*p[2]+p[3])*t**3)


def pack(boxes, size, gap):
    """Place boxes on a square sheet, tallest first, each as low as it fits. Returns the scale and corners."""
    order = sorted(range(len(boxes)), key=lambda i: (-boxes[i][1], -boxes[i][0], i))

    def attempt(scale):
        line = [(gap, gap, size-2*gap)]                     # x, height already used, width
        spots = {}
        for i in order:
            w, h = boxes[i][0]*scale+gap, boxes[i][1]*scale+gap
            best = None
            for a in range(len(line)):
                x, y, room, b = line[a][0], line[a][1], line[a][2], a
                while room < w and b+1 < len(line):
                    b += 1
                    room += line[b][2]
                    y = max(y, line[b][1])
                if room >= w and y+h <= size and (best is None or (y, x) < best[:2]):
                    best = (y, x, a, b)
            if best is None:
                return None
            y, x, a, b = best
            spots[i] = (x, y)
            end = x+w
            rest = [(end, line[b][1], line[b][0]+line[b][2]-end)] if line[b][0]+line[b][2]-end > 1e-9 else []
            line[a:b+1] = [(x, y+h, w)]+rest
        return spots
    low, high = 0., size/max(max(b) for b in boxes)
    for _ in range(22):
        mid = (low+high)/2
        if attempt(mid):
            low = mid
        else:
            high = mid
    return low, attempt(low)


def join(kit, size, name):
    """One mesh with every part, flat coordinates packed on one sheet, and each corner's place on its part."""
    boxes, owner = [], []
    for p, part in enumerate(kit.parts):
        start = 0
        if 'twin' in part:
            continue
        for count in part['islands']:
            uv = np.array([c for f in part['flat'][start:start+count] for c in f])
            part.setdefault('corner', []).append(uv.min(0))
            boxes.append(tuple(np.maximum(np.ptp(uv, axis=0), 1e-4)))
            owner.append((p, start, count))
            start += count
    scale, spots = pack(boxes, size, 7)
    placed = {}
    for i, (p, start, count) in enumerate(owner):
        placed.setdefault(p, []).append((start, count, np.array(spots[i])-kit.parts[p]['corner'].pop(0)*scale))
    verts, faces, flat, local, which = [], [], [], [], []
    for p, part in enumerate(kit.parts):
        base = len(verts)
        verts += [tuple(v) for v in part['verts']]
        for start, count, shift in placed[part.get('twin', p)]:
            for f, uv, at in zip(part['faces'][start:start+count], part['flat'][start:start+count], part['local'][start:start+count]):
                faces.append(tuple(base+k for k in f))
                flat.append([(np.array(c)*scale+shift)/size for c in uv])
                local.append(at)
                which.append(p)
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    layer = data.uv_layers.new(name='UVMap')
    place = data.uv_layers.new(name='Local')
    flats, places = [c for f in flat for c in f], [c for f in local for c in f]
    layer.data.foreach_set('uv', np.array(flats, np.float32).ravel())
    place.data.foreach_set('uv', np.array(places, np.float32).ravel())
    data.attributes.new('part', 'INT', 'FACE').data.foreach_set('value', np.array(which, np.int32))
    bm = bmesh.new()
    bm.from_mesh(data)
    if not all(e.is_manifold for e in bm.edges):
        raise ValueError('Open seam')
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    sharp = [part['smooth'] for part in kit.parts]
    mark = bm.faces.layers.int['part']
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        e.smooth = e.calc_face_angle(0) < sharp[e.link_faces[0][mark]]
    bm.to_mesh(data)
    bm.free()
    o = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(o)
    return o, scale


def rasterise(data, size):
    """For every pixel of the sheet: which part it belongs to, its place on that part, and its place in space."""
    data.calc_loop_triangles()
    n = len(data.loops)
    uv, loc = (np.empty(n*2, np.float32) for _ in range(2))
    data.uv_layers['UVMap'].data.foreach_get('uv', uv)
    data.uv_layers['Local'].data.foreach_get('uv', loc)
    uv, loc = uv.reshape(-1, 2)*size-.5, loc.reshape(-1, 2)
    co = np.empty(len(data.vertices)*3, np.float32)
    data.vertices.foreach_get('co', co)
    vi = np.empty(n, np.int32)
    data.loops.foreach_get('vertex_index', vi)
    space = co.reshape(-1, 3)[vi]
    part = np.empty(len(data.polygons), np.int32)
    data.attributes['part'].data.foreach_get('value', part)
    tris = np.empty(len(data.loop_triangles)*3, np.int32)
    data.loop_triangles.foreach_get('loops', tris)
    owner = np.empty(len(data.loop_triangles), np.int32)
    data.loop_triangles.foreach_get('polygon_index', owner)
    ids = np.full((size, size), -1, np.int32)
    values = np.zeros((size, size, 5), np.float32)
    attr = np.concatenate((loc, space), axis=1)
    for (a, b, c), f in zip(tris.reshape(-1, 3), owner):
        p, q, r = uv[a], uv[b], uv[c]
        area = (q[0]-p[0])*(r[1]-p[1])-(q[1]-p[1])*(r[0]-p[0])
        if abs(area) < 1e-9:
            continue
        x0, x1 = max(int(min(p[0], q[0], r[0]))-1, 0), min(int(max(p[0], q[0], r[0]))+3, size)
        y0, y1 = max(int(min(p[1], q[1], r[1]))-1, 0), min(int(max(p[1], q[1], r[1]))+3, size)
        X, Y = np.meshgrid(np.arange(x0, x1), np.arange(y0, y1))
        w1 = ((X-p[0])*(r[1]-p[1])-(Y-p[1])*(r[0]-p[0]))/area
        w2 = ((q[0]-p[0])*(Y-p[1])-(q[1]-p[1])*(X-p[0]))/area
        w0 = 1-w1-w2
        slack = -1.2/max(sqrt(abs(area)), 1)
        inside = (w0 >= slack) & (w1 >= slack) & (w2 >= slack)
        here = ids[y0:y1, x0:x1]
        core = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        inside &= core | (here < 0)
        here[inside] = part[f]
        values[y0:y1, x0:x1][inside] = (w0[..., None]*attr[a]+w1[..., None]*attr[b]+w2[..., None]*attr[c])[inside]
    return ids, values[..., 0], values[..., 1], values[..., 2:]


def noise(p, seed):
    """Smooth noise at points in space, so a mark carries on across a seam."""
    cell = np.floor(p).astype(np.int64)
    f = p-cell
    f = f*f*(3-2*f)
    out = np.zeros(p.shape[:-1], np.float32)
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = (cell[..., 0]+dx)*374761393+(cell[..., 1]+dy)*668265263+(cell[..., 2]+dz)*2147483647+seed*1274126177
                h = (h ^ (h >> 13))*1274126177 & 0x7fffffff
                h = (h ^ (h >> 16)) & 0xffff
                out += (h/65535)*(f[..., 0] if dx else 1-f[..., 0])*(f[..., 1] if dy else 1-f[..., 1])*(f[..., 2] if dz else 1-f[..., 2])
    return out


def step(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3-2*t)


def bake(o, size, reach=.16, corner=.0065, floor=None):
    """How open each spot is to the light, and how its edges would catch it if they were very slightly rounded."""
    scene = bpy.context.scene
    m = bpy.data.materials.new('bake')
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    round_ = nodes.new('ShaderNodeBevel')
    round_.samples = 6
    round_.inputs['Radius'].default_value = corner
    links.new(round_.outputs[0], nodes['Principled BSDF'].inputs['Normal'])
    target = nodes.new('ShaderNodeTexImage')
    nodes.active = target
    o.data.materials.clear()
    o.data.materials.append(m)
    o.data.uv_layers.active = o.data.uv_layers['UVMap']
    ground = None
    if floor is not None:
        bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, floor))
        ground = bpy.context.object
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    if not scene.world:
        scene.world = bpy.data.worlds.new('bake')
    scene.world.light_settings.distance = reach
    out = []
    for kind, samples in (('AO', 20), ('NORMAL', 10)):
        image = bpy.data.images.new('bake-'+kind, size, size, alpha=False, float_buffer=True, is_data=True)
        target.image = image
        scene.cycles.samples = samples
        bpy.ops.object.bake(type=kind, margin=6)
        a = np.empty(size*size*4, np.float32)
        image.pixels.foreach_get(a)
        out.append(a.reshape(size, size, 4)[..., :3])
        bpy.data.images.remove(image)
    if ground:
        bpy.data.objects.remove(ground, do_unlink=True)
    bpy.data.materials.remove(m)
    return out[0][..., 0], out[1]*2-1


def relief(height, ids, pixel, edge):
    """Turn a height for every pixel into a normal map, on top of the rounded edges."""
    def slope(axis):
        a, b = np.roll(height, -1, axis), np.roll(height, 1, axis)
        same = (np.roll(ids, -1, axis) == ids) & (np.roll(ids, 1, axis) == ids)
        return np.where(same, (a-b)/(2*pixel), 0)
    normal = np.stack((edge[..., 0]-slope(1), edge[..., 1]-slope(0), np.maximum(edge[..., 2], .2)), -1)
    return normal/np.linalg.norm(normal, axis=-1, keepdims=True)


def sheets(name, colour, parts, normal, known, work):
    """Save the three pictures: colour, surface (roughness in green, metal in blue) and normal."""
    size = colour.shape[0]
    images, free = [colour, parts, normal*.5+.5], known.copy()
    for _ in range(9):                                      # carry colour a few pixels past every edge
        for axis, by in ((0, 1), (0, -1), (1, 1), (1, -1)):
            near = np.roll(free, by, axis) & ~free
            for image in images:
                image[near] = np.roll(image, by, axis)[near]
            free |= near
    images[0] = np.where(images[0] <= .0031308, images[0]*12.92, 1.055*np.maximum(images[0], 1e-9)**(1/2.4)-.055)
    saved = []
    for suffix, pixels, data in zip(('color', 'surface', 'normal'), images, (False, True, True)):
        i = bpy.data.images.new(f'{name}-{suffix}', size, size, alpha=False, float_buffer=False, is_data=data)
        i.pixels.foreach_set(np.concatenate((np.clip(pixels, 0, 1), np.ones((size, size, 1))), -1).astype(np.float32).ravel())
        i.filepath_raw = str(work/(i.name+'.png'))
        i.file_format = 'PNG'
        i.save()
        saved.append(i)
    return saved


def dress(m, images, tint=None):
    """Hook the three pictures to a material. `tint` is the plain colour the game may change."""
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shader = nodes['Principled BSDF']

    def picture(image):
        t = nodes.new('ShaderNodeTexImage')
        t.image = image
        return t.outputs['Color']
    colour = picture(images[0])
    if tint is not None:
        mix = nodes.new('ShaderNodeMix')
        mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'
        mix.inputs['Factor'].default_value = 1
        links.new(colour, mix.inputs[6])
        mix.inputs[7].default_value = (*tint, 1)
        colour = mix.outputs[2]
    links.new(colour, shader.inputs['Base Color'])
    split = nodes.new('ShaderNodeSeparateColor')
    links.new(picture(images[1]), split.inputs[0])
    links.new(split.outputs['Green'], shader.inputs['Roughness'])
    links.new(split.outputs['Blue'], shader.inputs['Metallic'])
    lean = nodes.new('ShaderNodeNormalMap')
    links.new(picture(images[2]), lean.inputs['Color'])
    links.new(lean.outputs[0], shader.inputs['Normal'])


def scatter(o):
    """Hand the finisher separate closed parts, so none can vanish inside another when it makes lighter copies."""
    o.data.uv_layers.remove(o.data.uv_layers['Local'])
    o.data.attributes.remove(o.data.attributes['part'])
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.separate(type='LOOSE')
    bpy.ops.object.mode_set(mode='OBJECT')
