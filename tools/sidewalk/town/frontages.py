"""Build noninteractive, local-only render meshes for the six Sidewalk lots.
Run with the original source folder, private suburb.bin, CC0 cache and a new output path.
All calculations in metres. Here +Z faces out onto the street, negate for Unity on write.
"""
from collections import defaultdict
from pathlib import Path
from math import pi, cos, sin
import argparse
import json
import struct
import numpy as np

SITES = (10, 2, 4, 7, 6, 10)
FLORIDA = (0, 1, 2, 5)
X, Y, Z = np.eye(3)


def normalize(a):
    return a / np.linalg.norm(a, axis=-1, keepdims=True).clip(min=1e-9)


def i32(stream, value):
    stream.write(struct.pack('<i', value))


def label(stream, name):
    b = name.encode('ascii')
    i32(stream, len(b))
    stream.write(b)


class Gltf:
    def __init__(self, path):
        g = self.g = json.loads(path.read_bytes())
        self.data = (path.parent / Path(g['buffers'][0]['uri']).name).read_bytes()
        assert len(self.data) == g['buffers'][0]['byteLength']

    def array(self, idx):
        a = self.g['accessors'][idx]
        v = self.g['bufferViews'][a['bufferView']]
        n = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4)[a['type']]
        dtype = {5125: '<u4', 5123: '<u2', 5126: '<f4'}[a['componentType']]
        result = np.frombuffer(self.data, dtype=dtype, count=a['count']*n,
                               offset=v.get('byteOffset', 0) + a.get('byteOffset', 0))
        return result.reshape(-1, n)

    def pieces(self, name):
        node, = (n for n in self.g['nodes'] if n['name'] == name)
        for part in self.g['meshes'][node['mesh']]['primitives']:
            v = self.array(part['attributes']['POSITION'])
            i = self.array(part['indices']).reshape(-1, 3)
            yield part, v, i


def suburb(path):
    """Read the matching VERANDA LOD0 geometry to locate the windows and eaves."""
    with path.open('rb') as f:
        def u():
            return struct.unpack('<I', f.read(4))[0]

        def levels():
            slots = u()
            for lod in range(2):
                v = np.frombuffer(f.read(u()*32), '<f4').reshape(-1, 8)
                indices = [np.frombuffer(f.read(u()*2), '<u2').reshape(-1, 3) for _ in range(slots)]
                if lod == 0:
                    near = v, indices
            return near

        assert f.read(4) == b'ASD3'
        for _ in range(12):
            f.seek(u(), 1)
        levels()
        result = {}
        for _ in range(u()):
            k = u()
            settings = struct.unpack('<5f', f.read(20))
            result[k] = settings, *levels()
        return result


class Mesh:
    def __init__(self, name):
        self.name = name
        self.parts = defaultdict(list)
        self.v = []
        self.scale = np.ones(3)
        self.offset = np.zeros(3)

    def face(self, mat, points, normal, coords=None):
        """One flat polygon, named material or an RGB trim swatch."""
        a = np.array(points)
        n = normalize(np.cross(a[1] - a[0], a[2] - a[0]))
        if not np.any(n):
            return
        flip = n.dot(normal) < 0
        if flip:
            n = -n
        if isinstance(mat, int):
            slot = PALETTE.setdefault(mat, len(PALETTE))
            u, v = (slot%16 + .5)/16, (slot//16 + .5)/16
            coords = [(u,v)] * len(a)
            mat = 'trim'
        elif coords is None:
            coords = [(0,0), (1,0), (1,1), (0,1)]
        j = len(self.v)
        a = a*self.scale + self.offset
        n = normalize(n/self.scale)
        self.v.extend((*p, *n, *uv) for p, uv in zip(a, coords))
        for i in range(1, len(a)-1):
            self.parts[mat].append((j, j+i+1, j+i) if flip else (j, j+i, j+i+1))

    def box(self, material, center, sizes, axes=(X,Y,Z)):
        c = np.asarray(center)
        v = [axis * (d*.5) for axis,d in zip(axes,sizes)]
        for n in range(3):
            t, b, h = v[n], v[(n+1)%3], v[(n+2)%3]
            for s in (-1,1):
                p = c + s*t
                self.face(material, [p-b-h, p+b-h, p+b+h, p-b+h], s*t)

    def tube(self, material, a, b, radius, segments=7, r1=None):
        a,b = np.asarray(a),np.asarray(b)
        n = normalize(b-a)
        u = normalize(np.cross(n, Y if abs(n[1])<.97 else Z))
        v = np.cross(n,u)
        if r1 is None:
            r1 = radius
        edge = [u*cos(i*2*pi/segments)+v*sin(i*2*pi/segments) for i in range(segments+1)]
        for t,k in zip(edge,edge[1:]):
            self.face(material,[a+t*radius, a+k*radius, b+k*r1, b+t*r1],t+k)

    def write(self, out):
        vertices = np.asarray(self.v, '<f4')
        ix = list(self.parts.items())
        assert 0 < len(vertices) < 150000 and np.all(np.isfinite(vertices))
        assert np.max(np.abs(np.linalg.norm(vertices[:,3:6], axis=1)-1)) < .005
        label(out, self.name)
        i32(out, len(vertices))
        vertices[:, [2,5]] *= -1
        out.write(vertices.tobytes())
        i32(out, len(ix))
        for key, faces in ix:
            label(out, key)
            index = np.asarray(faces, '<i4').reshape(-1, 3)
            assert 0 <= index.min() and index.max() < len(vertices)
            i32(out, index.size)
            out.write(index[:,::-1].copy().tobytes())
        print(self.name, len(vertices), sum(len(x) for _,x in ix), list(self.parts))


PALETTE = {}


def eave(m, x0, x1, y, f, drip=False):
    """Deep fascia, shadow reveal, stepped lip and rolled aluminum edge."""
    w = x1-x0
    for dy,dz,depth,h,c in [(-.126,.012,.072,.14,0xb8ae9e),(-.06,.046,.024,.017,0x716451),
                             (-.031,.05,.039,.047,0xe4dccc),(-.18,.045,.03,.018,0xd3cebd)]:
        m.box(c, ((x0+x1)/2, y+dy, f+dz), (w,h,depth))
    m.tube(0xd8d4c4,(x0,y-.04,f+.06),(x1,y-.04,f+.06),.023)
    if drip:
        x = x1-.13
        tip = (x,y-.19,f-.02)
        end = (x,y-.58,f-.49)
        base = (x,.24,f-.49)
        m.tube(0xd1c5af,tip,end,.049,8)
        m.tube(0xc6baa4,end,base,.049,8)
        m.tube(0xaaa18c,base,(x,.095,f-.24),.05,8)
        for ypos in np.arange(.52,y-.6,1.43):
            m.box(0xb2ac9e,(x,ypos,f-.49),(.12,.042,.13))


def courses(m, points, tint):
    """Fit rows of weathered clay tile to the existing hip or gable silhouette."""
    # Triangle has either one point or a pair at the eave. Cut parallel to the eave.
    p = points[np.argsort(points[:,1])]
    if p[-1,1]-p[0,1]<.55:
        return
    if p[1,1]-p[0,1]<.001:
        a,b,c = p
    elif p[2,1]-p[1,1]<.001:
        c,a,b = p
    else:
        return
    n = normalize(np.cross(a-c, b-c))
    n *= np.sign(n[1])
    if n[1]<.65:
        return
    side = normalize(b-a)
    upslope = normalize(np.cross(side,n))
    upslope *= np.sign(upslope[1])
    height = abs((a-c).dot(upslope))
    rows = max(2,int(round(height/.35)))
    # Shared texture projection and overlap at each riser keep adjacent roof planes aligned.
    for k in range(rows):
        t,u = k/rows,(k+1)/rows
        a0,b0 = a*(1-t)+c*t,b*(1-t)+c*t
        a1,b1 = a*(1-u)+c*u,b*(1-u)+c*u
        if a[1]>c[1]:
            a0,b0,a1,b1 = a1,b1,a0,b0
        lo,hi = .046*n, .021*n
        q = [a0+lo,b0+lo,b1+hi,a1+hi]
        if np.linalg.norm(a0-b0)<.001:
            q.pop(0)
        elif np.linalg.norm(a1-b1)<.001:
            q.pop()
        uv = [(v.dot(side)*.44,v.dot(upslope)*.44) for v in q]
        m.face(tint,q,n,uv)
        if np.linalg.norm(a0-b0)>.001:
            m.face(0x683e31,[a0+lo,b0+lo,b0+.002*n,a0+.002*n],-upslope)


def garage(m, left, right, bottom, top, front, style):
    """Replace the painted panel highlight with mitred, recessed doors and top glass."""
    base = [0xd5c9b8,0xd5ccb8,0xe4ded1,0xad9382,0xd3c4ac,0xe2ddd4][style]
    inset = [0xb7a894,0xb8b09b,0xcfc8b8,0x8d7769,0xb3a38c,0xc4bdb4][style]
    width = right-left
    h = top-bottom
    count = 6 if width>4 else 4
    dy = h/4
    dx = width/count
    m.box(base, ((left+right)/2, (bottom+top)/2, front+.008), (width,h,.012))
    for i in range(4):
        y = bottom + i*dy
        m.box(0x58504a,((left+right)/2,y+.004,front+.017),(width,.008,.005))
        for j in range(count):
            x = left + (j+.5)*dx
            center = (x,y+.51*dy,front+.015)
            glass = i==3 and style in [0,2,3,5]
            a,b = dx*.405,dy*.326
            m.box('glass' if glass else inset, center, (2*a,2*b,.012))
            for s in [-1,1]:
                m.box(base, (x+s*a,center[1],front+.032), (.035,2*b+.035,.038))
                m.box(base, (x,center[1]+s*b,front+.032), (2*a,.035,.038))
            if glass:
                m.box(base,(x,center[1],front+.026),(.021,2*b,.02))
                m.box(base,(x,center[1],front+.026),(2*a,.021,.02))
            else:
                m.box(base,(x,center[1],front+.024),(a*1.71,b*1.52,.01))
    for s in (-1,1):
        m.box(0x393632,((left+right)/2+s*.079,bottom+h*.42,front+.066),(.027,.19,.053))
    m.box(0x353331,((left+right)/2,bottom+.023,front+.029),(width,.041,.05))


def panes(m, left, right, bottom, top, f, index):
    width, h = right-left, top-bottom
    x,y = (left+right)/2,(bottom+top)/2
    n = 2 if width>1.16 else 1
    m.box('glass',(x,y,f+.008),(width-.056,h-.04,.014))
    m.box(0xd8d3c0,(x,bottom-.013,f+.057),(width+.19,.078,.16))
    m.box(0xdedacf,(x,top+.015,f+.02),(width+.12,.066,.091))
    for i in range(n+1):
        m.box(0xd1cec2,(left+i*width/n,y,f+.034),(.062,h,.06))
    m.box(0xa9a8a0,(x,y+.06,f+.042),(width,.045,.04))
    for i in range(n):
        cx = left+(i+.5)*width/n
        m.box(0xaea694,(cx,y,f+.029),(.021,h,.018))
        if index%3!=1:
            for j in range(2+index%5):
                m.box(0x928e80,(cx,top-.075-.048*j,f+.023),(width/n-.059,.024,.019))


def trunk(m, vertices):
    # The original kit reverses some tangent frames midway up a palm. Use the
    # original ring centres with a single angular basis to repair the pinches.
    for verts in np.split(vertices,2):
        rings = verts.reshape(10,9,4,3)
        rings = np.vstack([rings[:,:,0,:],rings[-1,:,1,:][None]])
        centers = rings.mean(1)
        radii = np.max(np.linalg.norm(rings-centers[:,None,:],axis=2),axis=1)+.009
        centers[0,1] -= .26
        for j in range(14):
            u = j*2*pi/14
            v = (j+1)*2*pi/14
            d0,d1 = cos(u)*X+sin(u)*Z,cos(v)*X+sin(v)*Z
            for i in range(10):
                p,q = centers[i],centers[i+1]
                coords = [(j/14,p[1]*.54),((j+1)/14,p[1]*.54),((j+1)/14,q[1]*.54),(j/14,q[1]*.54)]
                m.face('trunk',[p+d0*radii[i],p+d1*radii[i],q+d1*radii[i+1],q+d0*radii[i+1]],d0+d1,coords)


def architecture(k, kit, models, sx, sz):
    m = Mesh('house'+str(k))
    style = SITES[k]
    if k in FLORIDA:
        m.scale = np.array([sx,1,sz])
        m.offset = Y*.16
        for part,v,i in kit.pieces(f'house.c{style}.LOD0'):
            name = kit.g['materials'][part['material']]['name']
            v = v*[-1,1,-1]
            if name.startswith('house.concrete.'):
                # The original kit floats 16 cm above the court. Close only the
                # exposed skirts below each existing porch, step and AC plinth.
                for q in v.reshape(-1,4,3):
                    if np.ptp(q[:,1]) < .001 and q[0,1] > .01:
                        a,b=q.min(0),q.max(0)
                        m.box(0xa49883,((a[0]+b[0])/2,-.125,(a[2]+b[2])/2),
                              (b[0]-a[0]-.018,.26,b[2]-a[2]-.018))
            if name.startswith('plant.trunk.'):
                trunk(m,v)
            if name.startswith('house.roof.') and style != 2:
                for q in v[i]:
                    courses(m, q, 'tile' if k==0 else 'sand' if k==2 else 'rose')
            if name.startswith('house.glass.'):
                for q in v.reshape(-1,4,3):
                    a,b = q.min(0), q.max(0)
                    if a[2]>4 and b[0]-a[0]>.45 and b[1]-a[1]>1:
                        panes(m, a[0], b[0], a[1], b[1], a[2], k)
            if name.startswith('house.garage.'):
                a,b = v.min(0),v.max(0)
                garage(m, a[0]+.01,b[0]-.01,a[1],b[1],b[2]+.004,k)
        if style==10:
            eave(m,-8.42,8.42,3.17,6.742)
        elif style==2:
            eave(m,1.08,8.32,3.17,6.64)
            eave(m,-8.32,1.08,3.17,4.74)
        else:
            eave(m,-8.425,.66,3.17,5.34)
        # Strap and elbow detail running down two exposed corners.
        for x, f in [(-7.92,4.31 if style==2 else 4.81 if style==4 else 5.92),(7.92,5.95)]:
            m.box(0xc2bcaf, (x,1.49,f), (.102,2.91,.102))
            m.tube(0x9c988a,(x,.22,f),(x,.06,f+.26),.061,8)
            for y in [.38,1.48,2.72]:
                m.box(0x8a857c,(x,y,f),(.12,.037,.12))
    else:
        (cap,*_),v,ix = models[style]
        m.scale *= min(cap,(sx*15.65-.04)/np.ptp(v[:,0]),(sz*12.25-.8)/np.ptp(v[:,2]))
        m.offset = Y*.01
        # Extract whole rectangles, never individual UV corners.
        seen = set()
        for slot, faces in enumerate(ix):
            for tri in faces:
                q = v[tri]
                if not np.all(q[:,5]<-.999) or q[0,2]>-.5:
                    continue
                x,y,z = q[:,:3].min(0)
                right,top,_ = q[:,:3].max(0)
                uv = q[:,6:].min(0)
                key = tuple(np.round([x,y,right,top,z],3))
                if key in seen:
                    continue
                seen.add(key)
                if slot==1 and 3.65 < right-x < 3.85 and top-y>2.72:
                    garage(m,x,right,y,top,-z,k)
                elif slot==0 and .64<right-x<2.4 and .85<top-y<1.78 and .49<uv[1]<.65 and uv[0]<.73:
                    panes(m,x,right,y,top,-z,len(seen))
        if style==7:
            eave(m,-7.94,4.06,6.5,4.20)
            eave(m,4.06,8.06,3.5,3.20)
        else:
            eave(m,-9.55,3.45,6.5,4.2)
            eave(m,3.45,9.45,3.5,3.2)
    return m


def condenser(m,x,z):
    """Coil fins, louvres and fan in a grounded weatherproof housing."""
    m.box(0x877c6a,(x,.05,z),(1.12,.31,1.08))
    m.box(0x403f3a,(x,.663,z),(.877,.927,.885))
    for side in [-1,1]:
        m.box(0xb1ada1,(x+side*.419,.68,z+.446),(.082,.95,.064))
        m.box(0xb1ada1,(x+side*.419,.68,z-.446),(.082,.95,.064))
    for i in range(19):
        y = .243+.045*i
        for s in [-1,1]:
            m.box(0x96988f,(x+s*.46,y,z),(.036,.017,.839))
        m.box(0x929589,(x,y,z+.46),(.85,.017,.036))
    m.box(0xacaa9d,(x,1.155,z),(.995,.079,.97))
    m.box(0x393b39,(x,1.194,z),(.78,.009,.79))
    for j in range(-6,7):
        m.box(0x918f87,(x,1.21,z+j*.062),(.813,.016,.012))
    m.box(0xb7b1a8,(x+.27,.924,z+.491),(.11,.064,.007))


def hose(m,x,z,side):
    # Standpipe, wall rack, copper stop valve and a coiled hose, the last metre falls free.
    m.box(0x827569,(x,.48,z),(.054,1.16,.106))
    m.box(0x595c52,(x,.719,z+.05),(.204,.068,.48))
    m.tube(0x907b4c,(x,.936,z),(x+.12*side,.936,z),.038)
    m.box(0xb56e4f,(x+.09*side,.982,z),(.104,.034,.054))
    last = None
    for i in range(73):
        d = i*pi/6
        r = .206 + .01*sin(.52*d)
        p = (x+side*(.08+i*.0024),.54+r*cos(d),z+.04+r*sin(d))
        if last:
            m.tube(0x2d6156,last,p,.018,5)
        last = p
    for p in ((x+.29*side,.65,z+.29),(x+.29*side,.42,z+.368),(x+.286*side,.19,z+.356)):
        m.tube(0x286150,last,p,.018,5)
        last = p
    m.tube(0x987b47,last,(last[0],.108,last[2]),.023,6)


def bin_cart(m,x,z,color):
    m.box(color,(x,.543,z),(.558,.859,.603))
    m.box(0x252c28,(x,.932,z),(.56,.043,.626))
    m.box(color,(x,.985,z),(.604,.076,.66))
    for s in [-1,1]:
        m.box(color,(x+.188*s,.529,z+.304),(.044,.787,.026))
        m.tube(0x282826,(x+.219*s,.131,z-.176),(x+.321*s,.131,z-.176),.124,12)
        m.box(color,(x+.188*s,1.023,z),(.042,.028,.522))
    m.box(0xcbcdc4,(x,.781,z+.309),(.122,.063,.015))


def yard(k,sx,sz):
    m = Mesh('yard'+str(k))
    if k in FLORIDA:
        condenser(m,-8.57*sx,-.61*sz)
        hose(m,-7.94*sx,2.06,-1)
    else:
        edge = -7.35 if k==4 else -7.62
        condenser(m,edge,-2.24 if k==3 else .45)
        hose(m,edge,2.3,-1)
    if k in [0,3,5]:
        m.offset = Y*-.065
        bin_cart(m, 8.28, 1.64, 0x26503c)
        bin_cart(m, 9.02, 1.71, 0x325785)
        m.offset = np.zeros(3)
    # A few irregular blooms in each planting bed.
    rng = np.random.default_rng(863+k)
    for side in [-1,1]:
        width,x = (1.07,-.43*sx*15.65) if side==-1 else (1.61,-.02*sx*15.65)
        for i in range(5):
            p = np.array([x+rng.uniform(-width,width),.205,sz*6.125+2.83+rng.uniform(-.14,.21)])
            center = p + Y*rng.uniform(.23,.49)
            m.tube(0x50612a,p,center,.007,3)
            for j in range(4):
                angle = j*1.61+i
                direction = cos(angle)*X+sin(angle)*Z
                a = center+.031*direction
                c = [0xe8b979,0xcd6653,0xe5d0ac][(k+side)%3]
                m.tube(c,center,a+.038*Y,.018,5,.033)
    return m


def windshield(cars):
    """Intersect an arched gasket and wiper paths with the existing high sedan."""
    car = Gltf(cars / 'sedan-v002.gltf')
    (_,v,i), = car.pieces('sedan-v002')
    q = v[i].astype(float)
    q = q[(q[:,:,1].min(1)>.75) & (q[:,:,2].max(1)>.12)]
    a,b,c = q[:,0],q[:,1]-q[:,0],q[:,2]-q[:,0]
    den = b[:,0]*c[:,2] - b[:,2]*c[:,0]
    den[abs(den)<1e-10] = np.nan

    def project(t,u):
        x = (.584+.119*t)*u
        z = .24 + .874*t - (.045+.055*t)*u*u
        dx, dz = x-a[:,0], z-a[:,2]
        l,r = (dx*c[:,2]-dz*c[:,0])/den,(b[:,0]*dz-b[:,2]*dx)/den
        keep = (l>=-1e-5)&(r>=-1e-5)&(l+r<=1.00001)
        y = np.max((a[:,1]+l*b[:,1]+r*c[:,1])[keep])
        # glTFast flips X, keep the existing car forward (+Z) in Unity.
        return np.array([-x,y+.008,-z])

    out = Mesh('sedan')
    grid = np.array([[project(t,u) for u in np.linspace(-1,1,27)] for t in np.linspace(0,1,15)])
    for i in range(len(grid)-1):
        for j in range(len(grid[0])-1):
            out.face('windscreen',[grid[i,j],grid[i,j+1],grid[i+1,j+1],grid[i+1,j]],Y,
                     [(j/26,1-i/14),((j+1)/26,1-i/14),((j+1)/26,1-(i+1)/14),(j/26,1-(i+1)/14)])
    for edge in (grid[0],grid[-1],grid[:,0],grid[:,-1]):
        for a0,b0 in zip(edge,edge[1:]):
            out.tube(0x222a2d,a0,b0,.011,6)
    for shift in (-.47,.41):
        strip = [project(.957-.042*t,shift+.85*(t-.5))+Y*.015 for t in np.linspace(0,1,13)]
        for a0,b0 in zip(strip,strip[1:]):
            out.tube(0x1e2528,a0,b0,.006,6)
        out.tube(0x25292a,strip[6],project(.995,shift-.35)+Y*.02,.008)
    return out


def leaf_spray(m, center, radius, rng):
    normal = normalize(rng.normal(size=3))
    u = normalize(np.cross(normal,Y)) * radius
    v = normalize(np.cross(normal,u)) * radius
    x = .5*rng.integers(2)+.013
    y = .5*rng.integers(2)+.013
    uv = [(x,y),(x+.474,y),(x+.474,y+.474),(x,y+.474)]
    n = normalize(center*.44+Y*.62+normal*.41)
    p = len(m.v)
    for point, st in zip((center-u-v,center+u-v,center+u+v,center-u+v),uv):
        m.v.append((*point,*n,*st))
    m.parts['spray'].extend([(p,p+1,p+2),(p,p+2,p+3)])


def dense_shrub(m, vertices, seed):
    # Preserve the source growth habit and branch directions, then clothe them
    # with denser photo leaves. Thin, twiggy original leaves disappear from the van.
    rng = np.random.default_rng(seed)
    ext = np.max(vertices[:,1])
    radial = np.ptp(vertices[:,[0,2]],axis=0)
    normalized = vertices/[radial[0],ext,radial[1]]
    for i in range(89):
        t = i/89
        r = rng.uniform(.25,.49) * np.sqrt(1-(t-.5)**2*3.3)
        a = i*2.39996
        target = np.array([r*cos(a),.16+.62*t,r*sin(a)])
        point = normalized[np.argmin(np.sum((normalized-target)**2, axis=1))]
        center = .35*point+.65*target
        leaf_spray(m,center,rng.uniform(.12,.231),rng)
    # Curled, larger highlights around the foliage have their own scanned atlas.
    for i in range(82):
        a = i*2.39996
        h = rng.uniform(.19,.80)
        radial = X*cos(a)+Z*sin(a)
        p = radial*rng.uniform(.34,.48) + Y*h
        u = np.cross(Y,radial)*.037
        v = (radial + Y*rng.uniform(-.52,1.6))*.113
        x = (.09,.251,.415,.589,.755)[rng.integers(5)]
        uv = [(x-.075,.565),(x+.075,.565),(x+.075,.963),(x-.075,.963)]
        m.face('highlight',[p-u-v,p+u-v,p+u+v,p-u+v],Y,uv)


def sample_plants(cc0):
    for name,mat in [('shrub_02','leaf'),('periwinkle_plant','flower')]:
        asset = Gltf(cc0 / (name+'_1k.gltf'))
        for n in asset.g['nodes']:
            if mat=='flower' and not any(x in n['name'] for x in ['06_', '04_', '05_']):
                continue
            (part,v,i), = asset.pieces(n['name'])
            normal = asset.array(part['attributes']['NORMAL'])
            uv = asset.array(part['attributes']['TEXCOORD_0']).copy()
            if 'rotation' in n:
                x,y,z,w = n['rotation']
                r = np.array([[1-2*y*y-2*z*z,2*x*y-2*z*w,2*x*z+2*y*w],
                              [2*x*y+2*z*w,1-2*x*x-2*z*z,2*y*z-2*x*w],
                              [2*x*z-2*y*w,2*y*z+2*x*w,1-2*x*x-2*y*y]])
                v = v @ r.T
                normal = normal @ r.T
            uv[:,1] = 1-uv[:,1]
            obj = Mesh(n['name'])
            if mat=='leaf':
                dense_shrub(obj,v,ord(n['name'][-1]))
            else:
                obj.v = np.column_stack((v,normalize(normal+Y*.21),uv))
                obj.parts[mat] = i
            yield obj


def coastal_tree(cc0):
    """Downsample the trunk and derive a pair of crown densities from the actual leaf clusters."""
    g = Gltf(cc0/'island_tree_01_1k.gltf')
    (trunk,verts,i),(_,leaves,_),_ = g.pieces('island_tree_01_LOD0')
    for far in [False,True]:
        m = Mesh('treeFar' if far else 'tree')
        uv = g.array(trunk['attributes']['TEXCOORD_0']).copy()
        uv[:,1] = 1-uv[:,1]
        normal = g.array(trunk['attributes']['NORMAL'])
        # Keep a seam boundary when collapsing adjacent rings on the bark.
        size = .135 if far else .070
        keys = np.column_stack((np.round(verts/size), np.floor(uv*(2 if far else 4)))).astype(np.int32)
        _,src,inverse = np.unique(keys,axis=0,return_index=True,return_inverse=True)
        faces = inverse.reshape(-1)[i]
        faces = faces[(faces[:,0]!=faces[:,1]) & (faces[:,1]!=faces[:,2]) & (faces[:,0]!=faces[:,2])]
        m.v = list(np.column_stack((verts[src],normal[src],uv[src])))
        m.parts['bark'] = faces
        # The same six-metre tree otherwise has over a million leaf triangles.
        # Each cluster samples the existing Florida kit's four leaf sprays.
        cell = .32 if far else .213
        samples = leaves[::5]
        _,ids = np.unique(np.rint(samples/cell).astype(np.int16), axis=0,return_index=True)
        rng = np.random.default_rng(8911)
        for j,center in enumerate(samples[ids]):
            normal = normalize(rng.normal(size=3))
            u = normalize(np.cross(normal,Y)) * cell * 1.55
            v = normalize(np.cross(normal,u)) * cell * 1.55
            x0 = (j%2)*.5+.01
            y0 = ((j//2)%2)*.5+.01
            uv = [(x0,y0),(x0+.48,y0),(x0+.48,y0+.48),(x0,y0+.48)]
            color_n = normalize((center-[0,2.7,0])*.35+Y*.82+normal*.33)
            p = len(m.v)
            for point, st in zip((center-u-v,center+u-v,center+u+v,center-u+v),uv):
                m.v.append((*point,*color_n,*st))
            m.parts['spray'].extend([(p,p+1,p+2),(p,p+2,p+3)])
        yield m


def border(index):
    """Low beds outside the original lawn panels, in the unbuilt side yards."""
    m = Mesh('border'+str(index))
    rng = np.random.default_rng(4906+index)
    def random(a,b):
        return rng.uniform(a,b)
    def edge(t):
        radius = 1+.075*sin(3*t+index)+.055*cos(5*t)
        return radius*(X*(3.49*cos(t)) + Z*(1.37*sin(t)))
    center = np.array([0,.106,0])
    for j in range(49):
        a,b = edge(2*pi*j/49),edge(2*pi*(j+1)/49)
        corners = [a+Y*.035,b+Y*.035,center]
        m.face('mulch',corners,Y,[(p[0],p[2]) for p in corners])
        m.face(0x4a372a,[a+Y*.04,b+Y*.04,b-Y*.065,a-Y*.065],a+b)
        # A few sun-bleached chips. Keep the silhouette uneven.
        for _ in range(3):
            radius=random(.27,.97)
            p=(a+b)*.5*radius+Y*(.124-.071*radius)
            v=random(.022,.067)*normalize(X*random(-1,1)+Z*random(-1,1))
            u=np.cross(Y,v)*.39
            m.face(int(rng.choice([0x916348,0xa78258,0x694530,0x594330,0x735341])),
                   [p-v,p+u,p+v,p-u],Y)
    for j in range(14):
        x = -2.85 + j*.445
        z = random(.37,.76)*(-1 if j%4==0 else 1)
        foot = np.array([x,.053,z])
        height = random(.31,.67)
        if abs(x)<.5:
            height+=.25
        # Arched bromeliads with folded blades. Richer leaf colour at the tips.
        for i in range(13):
            t=i*2.4+j*1.7
            direction = cos(t)*X+sin(t)*Z
            u = np.cross(Y,direction)
            r = .13+.61*i/13
            middle = foot + height*(Y*(.50-.29*r)+direction*r*.53)
            tip = foot + height*(Y*(1-.98*r)+direction*r)
            lifted = middle+Y*height*.069
            width = height*random(.065,.115)
            palette = (0x536723,0x6c7d34,0x95a742) if j%4 else (0x526932,0x834326,0x9b5624)
            for side in [-1,1]:
                knee = middle+u*side*width
                m.face(0x364626,[foot,knee,lifted],Y)
                m.face(palette[(j+i+side)%3],[knee,lifted,tip],Y)
        if j%3==0 or j%4==1:
            for stem in range(2):
                point=foot+Y*height*.88+X*random(-.18,.18)+Z*random(-.1,.1)
                m.tube(0x50612a,foot,point,.008,4)
                for k in range(7):
                    angle=k*2.4
                    d=cos(angle)*X+sin(angle)*Z
                    tip=point+d*.043+Y*random(.019,.048)
                    warm=[0xd66232,0xb92f24,0xf59b39] if not index else [0xf4d9b3,0xce694e,0xcc4c31]
                    m.tube(warm[k%3],point,tip,.012,4,.033)
    return m


def main():
    args = argparse.ArgumentParser()
    for arg in ['assets','suburb','cc0','output']:
        args.add_argument(arg,type=Path)
    p = args.parse_args()
    houses = p.assets/'houses/v1'
    kit = Gltf(houses/'houses.gltf')
    models = suburb(p.suburb)
    source = Path(__file__).resolve().parents[3]/'unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Data/town-drive-v001.json'
    lots = json.loads(source.read_bytes())['context']['lots']
    meshes = []
    for k,site in enumerate(lots[:6]):
        sample = lambda n: sin((site['seed']+n)*63.17+341.8)*9758.543 % 1
        sx = round((14.8+1.7*sample(0))/15.65,4)
        sz = round((11.5+1.5*sample(4))/12.25,4)
        meshes.extend((architecture(k,kit,models,sx,sz),yard(k,sx,sz)))
    meshes.extend((border(0),border(1)))
    meshes.extend(sample_plants(p.cc0))
    meshes.extend(coastal_tree(p.cc0))
    meshes.append(windshield(p.assets/'cars/tripo-v1'))
    maps = {
        'tiles': houses/'textures/barrel-color.jpg',
        'normal': houses/'textures/barrel-normal.jpg',
        'highlight': p.cc0/'island_tree_01_leaves.png',
        'flower': p.cc0/'periwinkle_plant.png',
        'bark': p.cc0/'island_tree_01_diff_1k.jpg',
        'spray': houses/'textures/leaf.png',
        'trunk': houses/'textures/trunk.jpg',
    }
    assert len(PALETTE) <= 256
    with p.output.open('xb') as out:
        out.write(b'SWF1')
        i32(out,len(PALETTE))
        for rgb in PALETTE:
            out.write(rgb.to_bytes(3,'big'))
        i32(out,len(maps))
        for name,source in maps.items():
            label(out,name)
            raw = source.read_bytes()
            i32(out,len(raw))
            out.write(raw)
        i32(out,len(meshes))
        for m in meshes:
            m.write(out)


if __name__=='__main__':
    main()
