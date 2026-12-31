"""Offline Junior study. Work in mm in the fitted crop's coordinate system."""
import bpy
import numpy as np
from portrait_fit import groom as strands, smooth

CENTRE = np.array([0., -2., 1565.])
RADII = np.array([78., 96., 98.])
HIGH = np.array([0., 72., 1653.])
LOW = np.array([0., 104., 1481.])
X = np.array([1., 0., 0.])
UP = np.array([0., .64, .7684])
BACK = np.array([0., .932, -.3625])
PREFIX = 'Junior | '


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-6)


def spline(points, steps):
    # Catmull-Rom with extrapolated end tangents.
    points = np.asarray(points)
    part = np.linspace(0., len(points)-1., steps)
    k = np.minimum(part.astype(int), len(points)-2)
    t = (part-k).reshape((-1,)+(1,)*(points.ndim-1))
    p = np.concatenate([2*points[:1]-points[1:2], points, 2*points[-1:]-points[-2:-1]])
    a, b, c, d = [p[k+j] for j in range(4)]
    return b+.5*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)))


def cap(roots):
    # Sample the actual fitted roots on a spherical grid. Diffuse empty cells
    # into the hairline, retaining the forehead slope and occipital contour.
    def uv(d):
        return (np.arctan2(d[..., 0], -d[..., 1])*32/np.pi+32,
                np.arccos(np.clip(d[..., 2], -1, 1))*32/np.pi)
    p = (roots-CENTRE)/RADII
    i, j = uv(unit(p))
    ij = (np.rint(i).astype(int)%64, np.rint(j).astype(int))
    r = np.zeros((64,33))
    n = np.zeros_like(r)
    np.add.at(r, ij, np.linalg.norm(p,axis=1))
    np.add.at(n, ij, 1.)
    for _ in range(12):
        for m in (r,n):
            m[:] = 2*m+np.roll(m,1,0)+np.roll(m,-1,0)
            m[:,1:-1] = 2*m[:,1:-1]+m[:,:-2]+m[:,2:]
            m[:,0] = m[:,1].mean()
    radii = r/np.maximum(n,.001)

    def project(d):
        a, b = uv(d)
        i, j = a.astype(int)%64, np.minimum(b.astype(int),31)
        f, g = a%1, b%1
        def row(k):
            return radii[i,k]*(1-f)+radii[(i+1)%64,k]*f
        return CENTRE+d*RADII*(row(j)*(1-g)+row(j+1)*g)[...,None]
    return project


def part(x,y):
    return x-23.+.155*(y+85.)+1.1*np.sin(y*.19)


def sweep(rng, p, project, high, under=False):
    n = len(p)
    def rand():
        return rng.random((n,1))
    x,y,z = p.T
    side = np.sign(x)
    d = unit((p-CENTRE)/RADII)
    u = np.linspace(0.,1.,27)[None,:]
    arc = np.sin(np.pi*u)
    if high:
        # Part moves towards centre as it approaches the crown.
        split = part(x,y)+rng.normal(0.,2.65,n)
        side = np.sign(split)
        phi = np.arcsin(d[:,0])[:,None]
        theta = np.arctan2(d[:,1],d[:,2])[:,None]
        sweep = smooth((-y+20.)/94.) * (1.-.84*abs(d[:,0]))
        theta = theta*(1-u)+.64*u
        if under:
            # Fine forward fibres lie along the exposed part, then join the sweep.
            sweep *= .34
            side = np.where(abs(split)<4., -1., side)
        phi = phi*(1-u**1.33) + (.47*side*sweep)[:,None]*np.sin(np.pi*u**.76)
        phi += (.034*np.sin(x*.31+y*.08)[:,None]+.012*(rand()-.5))*arc
        path = np.stack([np.sin(phi), np.cos(phi)*np.sin(theta), np.cos(phi)*np.cos(theta)],-1)
        end, axis, radius = HIGH, UP, 10.
        section = x*.77 + y*.28
        fullness = 13.+5.*sweep+2.6*np.cos(section*.33)
    else:
        # Follow the turn around the temporal ridge before folding inwards.
        a = np.arctan2(d[:,0],d[:,1])[:,None]
        h = np.arcsin(d[:,2])[:,None]
        a = a*(1-u**1.17)
        h = h*(1-u**1.44)-.78*u**1.44
        h += (.058*np.sin(z*.137+x*.05)+.116*smooth((-y+26.)/62.))[:,None]*arc
        path = np.stack([np.cos(h)*np.sin(a),np.cos(h)*np.cos(a),np.sin(h)],-1)
        end, axis, radius = LOW, BACK, 14.
        section = z+.13*y
        fullness = 12.+2.4*np.cos(section*.27)+2.*np.sin(section*.12)
    fly = rand()<.017
    phase = rand()*6.28
    depth = np.maximum(3.,fullness[:,None])*(.43+.66*rand()) + fly*rand()*14.
    if under:
        depth *= .48
    lift = (depth*(1.-(1.-u)**8)+1.5*arc*np.sin(11*u+phase)-.5)
    q = project(path)+unit(path/RADII)*lift[...,None]
    q += (p-q[:,0])[:,None,:]*(1.-u[...,None])**9
    # All fibres funnel into the inside of the elastic, in natural sections.
    angle = np.arctan2((p-end)@np.cross(axis,X),x)[:,None]+.75*(rand()-.5)
    dist = radius*np.sqrt(rand())
    delta = dist*np.cos(angle)
    offset = delta*X + dist*np.sin(angle)*np.cross(axis,X)
    tip = end+offset
    blend = smooth((u-.56)/.44)[...,None]
    q = q*(1-blend)+(tip[:,None,:]-(1-u[...,None])*axis*54.)*blend
    r = rng.uniform(.037,.061,(n,1))*(1.-.17*u**2)*np.where(fly,.64,1.)
    return q, r


def fall(rng, high, count):
    if high:
        spine = [HIGH, (1,84,1662), (4,96,1658), (8,103,1642), (9,107,1620),
                 (6,111,1580), (-2,109,1542), (-1,108,1504), LOW]
        width = [10,15,20,24,29,30,27,22,12]
    else:
        spine = [LOW, (0,124,1472), (-3,137,1452), (-5,136,1427),
                 (1,134,1397), (8,150,1373)]
        width = [14,19,27,34,44,52]
    length = 31 if high else 22
    track = spline(spine,length)
    u = np.linspace(0.,1.,length)[None,:]
    profile = spline(width, length)[None,:]
    transverse = unit(np.cross(np.gradient(track,axis=0), X))
    # Small correlated waves break up the loose ends into individual locks.
    def rand():
        return rng.random((count,1))
    lock = rng.integers(0,133,(count,1))
    def shared():
        return rng.random(133)[lock]
    depth = np.sqrt(.68*shared()+.32*rand())
    phase = 6.28*shared()
    angle = (phase+.77*(rand()-.5)+.9*u+.38*np.sin(6*u+phase))
    fly = rand()<.019
    spread = profile*depth*(1.+fly*rand()*np.sin(u*2.7))
    ripple = np.sin(11*u+phase)+.3*np.sin(19*u+6.28*rand())
    weight = np.sin(np.pi*u) if high else u
    q = track + X*(np.cos(angle)*spread+6.*ripple*weight)[...,None]
    q += transverse*(np.sin(angle)*spread*(1.-.33*weight)+5.*weight*np.cos(9*u+phase))[...,None]
    if not high:
        q[:,:,2] += u**2*(42.*shared()+26.*rand()-14.)
    thickness = (.037+.023*rand())*(1.-(.09 if high else .97)*u**3)
    return q, thickness


def wisps(rng, side):
    guides = [[(62,-50,1590),(68,-57,1589),(71,-60,1575),(72,-60,1545),
               (73,-57,1512),(70,-66,1487),(63,-62,1466)],
              [(69,-31,1577),(77,-37,1577),(79,-41,1551),(76,-37,1524),
               (75,-29,1495),(72,-32,1478),(66,-43,1471)]]
    groups = []
    for i,guide in enumerate(guides):
        n = [132,68][i]
        u = np.linspace(0,1,23)[None,:]
        q = spline(guide,23)
        if side<0:
            q[:,1] += u[0]*7
            q[:,2] += u[0]*10
        t = rng.normal(0.,1.,(n,1))
        q = q + rng.normal(0,1,(n,1,3))*[1.5,2.4,2.]
        q[:,:,1] += (3.+3.*u)*np.sin(7.*u+t*.92)+1.5*t
        q[:,:,0] += u*3.*np.sin(5.*u+t)
        q[:,:,2] += u**1.6*(rng.normal(0.,10.,(n,1))+8.*t)
        q[:,:,0] *= side
        r = rng.uniform(.023,.039,(n,1))*(1.-.97*u**2)
        groups.append((q,r))
    return groups

def fitting(scene, name, vertices, faces, color, gold=False):
    mesh = bpy.data.meshes.new(PREFIX+name)
    mesh.from_pydata((np.asarray(vertices)*.001).tolist(), [], faces)
    mesh.update()
    obj = bpy.data.objects.new(mesh.name,mesh)
    scene.collection.objects.link(obj)
    mat = bpy.data.materials.new(mesh.name)
    mat.diffuse_color = (*color,1.)
    bsdf = next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = mat.diffuse_color
    bsdf.inputs['Roughness'].default_value = .2 if gold else .56
    bsdf.inputs['Metallic'].default_value = float(gold)
    if not gold:
        bsdf.inputs['Sheen Weight'].default_value = .32
    mesh.materials.append(mat)
    return obj


def elastic(scene, high):
    centre, axis, radius = (HIGH,UP,12.1) if high else (LOW,BACK,16.4)
    pts, faces = [],[]
    n = 96
    for i in range(n):
        a = i*2*np.pi/n
        radial = np.cos(a)*X+np.sin(a)*np.cross(axis,X)
        for layer in range(3):
            offset = (layer-1)*3.45+np.sin(2*a+.5*layer)*.71
            for j in range(12):
                b = np.pi*j/6
                thickness = 2.29+.085*np.sin(44*a)
                pts.append(centre+radial*(radius+thickness*np.cos(b))+axis*(offset+thickness*np.sin(b)))
                p,q = i*36+layer*12, ((i+1)%n)*36+layer*12
                k = (j+1)%12
                faces.append((p+j,q+j,q+k,p+k))
    obj = fitting(scene,'Blue tie' if high else 'Violet tie', pts,faces,
                  (.016,.28,.84) if high else (.36,.035,.62))
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return obj


def stars(scene):
    pts, faces = [], []
    for s in (-1,1):
        base = len(pts)
        normal = unit(np.array([s*.707,-.707,0.]))
        origin = np.array([s*77.9, -.42, 1505.9])
        up = np.array([0.,0.,1.])
        for z in (-1.55,.65):
            for j in range(10):
                a = np.pi*j/5
                r = 3.72 if j%2==0 else 1.79
                pts.append(origin+z*normal+r*(np.cos(a)*up+np.sin(a)*np.cross(normal,up)))
        pts.append(origin+1.48*normal)
        for j in range(10):
            a, b = base+j, base+(j+1)%10
            faces += [(a,b,b+10,a+10),(a+10,b+10,base+20)]
        faces.append(tuple(range(base+9,base-1,-1)))
    obj = fitting(scene,'Star studs',pts,faces,(1.,.64,.175),True)
    bevel = obj.modifiers.new('Polished edge','BEVEL')
    bevel.width, bevel.segments = .00016,3
    return obj


def groom(rig):
    assert bpy.app.background and not bpy.app.online_access
    assert rig.data.pose_position=='REST'
    scene = bpy.context.scene
    old = scene.objects.get('Short chestnut crop')
    if not old:
        names = ['Honey blonde','Blue tie','Violet tie','Star studs']
        fitted = [scene.objects[PREFIX+n] for n in names if PREFIX+n in scene.objects]
        assert len(fitted)==4, 'Missing source scalp or incomplete Junior groom'
        return fitted
    world = old.matrix_world.copy()
    roots = np.empty((len(old.data.points),3),'f')
    old.data.attributes['position'].data.foreach_get('vector',roots.ravel())
    assert len(roots)==10*len(old.data.curves)
    # The fitted source has ten control points per strand. Reuse only the roots.
    roots = roots[::10].astype(float)*1000.
    rng = np.random.default_rng(507)
    project = cap(roots)
    x,y,z = roots.T
    use = rng.random(len(x))<.48
    top = z>1592.+.34*y+2.8*np.sin(y*.17)+rng.normal(0,4.75,len(x))
    groups = [sweep(rng,roots[use & (top==high)],project,high) for high in (True,False)]
    under = top & ~use & (abs(part(x,y))<18.) & (y<12.)
    groups.append(sweep(rng,roots[under],project,True,under=True))
    groups += [fall(rng,True,6700),fall(rng,False,9750)]
    for side in (-1,1):
        groups.extend(wisps(rng,side))
    obj = strands(scene,PREFIX+'Honey blonde',[q*.001 for q,r in groups],
                  [r*.001 for q,r in groups],(.16,.085,.038),.364)
    mat = obj.data.materials[0]
    mat.diffuse_color = (.16,.084,.033,1.)
    tree = mat.node_tree
    shader = next(n for n in tree.nodes if n.type=='BSDF_HAIR_PRINCIPLED')
    hair = tree.nodes.new('ShaderNodeHairInfo')
    ramp = tree.nodes.new('ShaderNodeValToRGB')
    hair.location, ramp.location = (-990,140),(-720,130)
    ramp.color_ramp.elements[0].color = (.022,.009,.003,1)
    ramp.color_ramp.elements[1].color = (.42,.258,.102,1)
    ramp.color_ramp.elements.new(.7).color = (.103,.051,.018,1)
    tree.links.new(hair.outputs['Random'],ramp.inputs['Fac'])
    tree.links.new(ramp.outputs[0],shader.inputs['Color'])
    result = [obj,elastic(scene,True),elastic(scene,False),stars(scene)]
    for o in result:
        o.parent,o.parent_type,o.parent_bone = rig,'BONE','head'
    bpy.context.view_layer.update()
    for o in result:
        o.matrix_world = world
    bpy.context.view_layer.update()
    bpy.data.objects.remove(old,do_unlink=True)
    print('Junior hair',len(obj.data.curves),'curves',len(obj.data.points),'knots',flush=True)
    return result
