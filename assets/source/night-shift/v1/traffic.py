"""Stock traffic SUV, metres, grounded, nose towards Blender -Y.

The comparison reconstructs the near template in src/game/drive/traffic-visuals.ts
(d51f877) from its equations. Rounded lenses, mirror tessellation and tube end
caps are approximations. Both use the same stock TownDriveFleet enamel and
alloy. No passenger, insignia, characters or plate content. The new exterior
has closed panels. Bind the dedicated stop lights and retain the vehicle’s
existing rack, pose and collision logic when connecting the visual slot.
"""
from math import sin, cos, pi, sqrt
import bpy
import bmesh
from mathutils import Vector

W = .965
HALF = 2.325
AXLE = 1.38
R = .395


def material(name, tint, metal, rough, coat=0, glow=None):
    m = bpy.data.materials.new('drive.traffic.' + name)
    m.use_nodes = True
    color = tuple(((i/255+.055)/1.055)**2.4 for i in bytes.fromhex(tint)) + (1,)
    m.diffuse_color = color
    b = m.node_tree.nodes.get('Principled BSDF').inputs
    b['Base Color'].default_value = color
    b['Roughness'].default_value = m.roughness = rough
    b['Metallic'].default_value = m.metallic = metal
    if coat:
        b['Coat Weight'].default_value = 1
        b['Coat Roughness'].default_value = coat
    if glow:
        b['Emission Color'].default_value = (*glow, 1)
        b['Emission Strength'].default_value = 1
    return m


def mesh(name, mat, verts, faces, smooth=True, closed=True):
    data = bpy.data.meshes.new(name)
    data.from_pydata(verts, [], faces)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    if closed:
        if not all(e.is_manifold for e in bm.edges):
            raise ValueError('Open seam on ' + name)
        if bm.calc_volume(signed=True) < 0:
            bmesh.ops.reverse_faces(bm, faces=list(bm.faces))
    for f in bm.faces:
        f.smooth = smooth
    for e in bm.edges:
        e.smooth = e.calc_face_angle(0) < .93
    bm.to_mesh(data)
    bm.free()
    data.update()
    data.materials.append(mat)
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    return obj


def loft(name, mat, rings, smooth=True, loop=False):
    """Sweep closed cross sections. First and last rings cap the sweep."""
    n, m = len(rings[0]), len(rings)
    faces = []
    for j in range(m if loop else m-1):
        for i in range(n):
            k, q = (i+1) % n, (j+1) % m
            faces.append((j*n+i, j*n+k, q*n+k, q*n+i))
    if not loop:
        faces.extend([tuple(reversed(range(n))), tuple(range((m-1)*n, m*n))])
    return mesh(name, mat, [p for ring in rings for p in ring], faces, smooth)


def bar(name, mat, center, size, yaw=0):
    x, y, z = center
    a, b, c = (v/2 for v in size)
    return loft(name, mat, [[(x+u*cos(yaw)-v*sin(yaw), y+v*cos(yaw)+u*sin(yaw), z+h)
                            for u, v in ((a,b), (-a,b), (-a,-b), (a,-b))]
                           for h in (-c, c)], False)


def tube(name, mat, path, radius, sides=6):
    path = [Vector(p) for p in path]
    rings = []
    axis = path[1]-path[0]
    normal = axis.orthogonal()
    for i, p in enumerate(path):
        axis = (path[min(i+1, len(path)-1)]-path[max(i-1, 0)]).normalized()
        normal = (normal-axis*normal.dot(axis)).normalized()
        tangent = axis.cross(normal)
        rings.append([p+radius*(cos(a)*normal+sin(a)*tangent)
                      for a in (2*pi*j/sides for j in range(sides))])
    return loft(name, mat, rings)


def turn(name, mat, s, y, profile, n, loop=False):
    """Turn a wheel section, profile pairs are distance from centre and radius."""
    return loft(name, mat, [[(s*x, y+r*sin(2*pi*i/n), R+r*cos(2*pi*i/n))
                            for i in range(n)] for x, r in profile], loop=loop)


def baseline(paint, trim, tire, metal, glass, lamp, tail):
    def patch(name, mat, nu, nv, fn):
        verts = [fn(i/nu, j/nv) for j in range(nv+1) for i in range(nu+1)]
        faces = [(k, k+1, k+nu+2, k+nu+1)
                 for j in range(nv) for k in range(j*(nu+1), j*(nu+1)+nu)]
        return mesh(name, mat, verts, faces, closed=False)

    def width(y):
        return W*(1-.095*(y/HALF)**4)

    def top(y):
        return 1.12-.11*(y/HALF)**2

    def flank(u, v):
        y = HALF*(1-2*u)
        d = abs(abs(y)-AXLE)
        z = R+sqrt(.44**2-d*d) if d < .44 else .30
        return s*width(y)*(.976+.024*sin(v*pi)), y, z+v*(top(y)-.09-z)

    def hood(u, v):
        y = HALF*(1-2*v)
        return (2*u-1)*width(y), y, top(y)-.09*abs(2*u-1)**3

    patch('Deck', paint, 12, 44, hood)
    cabin = W*.81
    patch('Roof', paint, 10, 12, lambda u,v:
          ((2*u-1)*cabin*(.985+.015*v), 1.52-1.87*v, 1.78+.035*sin(u*pi)+.018*sin(v*pi)))
    for df, db in ((-.35, -1.02), (1.52, 2.09)):
        patch('Screen', glass, 12, 6, lambda u,v:
              ((2*u-1)*(W*.93*(1-v)+cabin*v), db+(df-db)*v-.018*sin(u*pi), 1.12+.64*v+.012*sin(u*pi)))
    for s in (-1, 1):
        patch('Flank', paint, 72, 7, flank)
        tube('Sill', trim, [(s*W*.98, y, .31) for y in (-.93, .93)], .045)
        lf, lr = Vector((s*W*.93,-1.02,1.12)), Vector((s*W*.93,2.09,1.12))
        hf, hr = Vector((s*cabin,-.35,1.76)), Vector((s*cabin*.985,1.52,1.75))
        patch('Side window', glass, 10, 4, lambda u,v:
              lr.lerp(lf,u).lerp(hr.lerp(hf,u), v)+Vector((s*.016*sin(u*pi)*sin(v*pi),0,0)))
        tube('A post', paint, [lf,hf], .036)
        tube('B post', trim, [lr.lerp(lf,.56),hr.lerp(hf,.56)], .035)
        tube('C post', paint, [lr,hr], .055)
        tube('Belt', metal, [lr,lf], .018)
        tube('Roof edge', paint, [hr,hf], .032)
        tube('Door', trim, [(s*(width(.2)+.005),.2,.34),(s*(width(.2)+.006),.2,1.1)],.005)
        for y in (-.05, .96):
            bar('Handle', metal, (s*(width(y)+.015),y,1.),(.025,.16,.024))
        tube('Crease', paint, [(s*W*.98,2.005,.92),(s*W*1.003,-.1,.97),(s*W*.98,-2.025,.92)],.007)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=10, location=(s*1.065,-.78,1.22))
        mirror = bpy.context.object
        mirror.scale = (.105,.12,.065)
        mirror.data.materials.append(paint)
        bpy.ops.object.shade_smooth()
        bar('Mirror glass', glass, (s*1.065,-.67,1.22),(.16,.015,.085))
        tube('Rail',metal,[(s*cabin*.85,y,1.845) for y in (1.38,-.25)], .017)
        patch('Fascia', paint, 18, 5, lambda u,v:
              ((2*u-1)*W*(.87+.04*sin(pi*v)),s*(HALF+.035*sin(pi*v)-.16*abs(2*u-1)**3),.32+.70*v))
        bar('Valance',trim,(0,s*2.343,.36),(1.4475,.03,.09))
        bar('Blank insert',trim if s < 0 else metal,(0,s*2.35,.57),(.38,.018,.11))
        bar('Lens',lamp,(s*W*.67,-2.309,.96),(.4439,.045,.105),s*.14)
        bar('Brow',trim,(s*W*.67,-2.305,1.027),(.4632,.045,.018))
        bar('Tail light',tail,(s*W*.67,2.32,.96),(.4632,.045,.22))
        for y in (-AXLE, AXLE):
            angles = [i*pi/18 for i in range(19)]
            tube('Wheel arch', trim, [(s*(width(y+.44*cos(t))+.004),y+.44*cos(t),R+.44*sin(t)) for t in angles], .025)
            x = W*.94
            patch('Tire',tire,28,8,lambda u,v:
                  (s*x+(2*v-1)*.115,y+(R-.04*(2*v-1)**4)*sin(u*2*pi),R+(R-.04*(2*v-1)**4)*cos(u*2*pi)))
            turn('Wheel face',trim,s,y,[(x+.107,R*.675),(x+.133,R*.675)],24)
            turn('Rim',metal,s,y,[(x+.143+.011*cos(a*pi/14), R*.675+.011*sin(a*pi/14)) for a in range(28)],28,True)
            for i in range(5):
                a = i*2*pi/5
                tube('Spoke',metal,[(s*(x+.145),y+r*sin(t),R+r*cos(t)) for r,t in ((.04,a),(R*.64,a+.1))],.02)
    bar('Grille',trim,(0,-2.355,.82),(.8106,.023,.18))
    for i in range(3):
        bar('Grille blade',metal,(0,-2.371,.77+.05*i),(.7334,.012,.009))


def wheel(s, y, rubber, trim, metal, rotor):
    turn('Radial', rubber, s, y, [(.759,.336),(.785,.391),(.801,R),
         (.956,R),(.978,.391),(.994,.366),(.997,.310),(.986,.265)], 24)
    turn('Barrel', trim, s, y, [(.973,.256),(.992,.260)], 16)
    turn('Machined rim', metal, s, y, [(.984,.269),(.991,.276),(1.,.272),
         (1.,.259),(.984,.251)], 24, True)
    turn('Brake disc', rotor, s, y, [(.988,.200),(.995,.200)], 16)
    turn('Centre', metal, s, y, [(.991,.077),(1.008,.068),(1.013,.048)], 12)
    turn('Centre cap', trim, s, y, [(1.008,.035),(1.015,.035)], 8)
    for k in range(5):
        a = k*2*pi/5
        for d in (-1, 1):
            rings = []
            for x, r, w, delta in [(1.002,.047,.018,.010), (1.007,.154,.015,.023), (.996,.268,.012,.066)]:
                ring = []
                for i,j in ((-1,-1),(1,-1),(1,1),(-1,1)):
                    t = d*delta+i*w
                    ring.append((s*(x+.009*j), y+r*sin(a)+t*cos(a), R+r*cos(a)-t*sin(a)))
                rings.append(ring)
            loft('Fork spoke', metal, rings, False)


def width(y):
    return .966-.045*(y/2.18)**4-.154*max(0, (abs(y)-2.11)/.23)**2


def lower_body(paint, trim):
    # Integrate wheel cutouts into the sill to avoid tyres showing through panels.
    stations = [(-2.33,.345),(-2.31,.30),(-2.25,.285),(-2.125,.27)]
    for y in (-AXLE, AXLE):
        stations.append((y-.45,.26))
        for j in range(13):
            a = j*pi/12
            stations.append((y-.444*cos(a),R+.444*sin(a)))
        stations.append((y+.45,.26))
        if y < 0:
            stations.append((0,.26))
    stations += [(2.125,.285),(2.25,.30),(2.31,.31),(2.33,.345)]
    rings = []
    for y, base in stations:
        w = width(y)
        z = 1.148+.013*y-.098*max(0,(-y-1.08)/1.24)**1.55-.035*max(0,(y-1.6)/.73)**2
        xz = [(.645,.288),(.645,base+.042),(w-.076,base+.022),(w-.031,base),
              (w-.014,base+(.926-base)*.30),(w-.016,base+(.926-base)*.62),
              (w-.002,.923),(w,.951),(w-.009,z-.063),(w-.029,z-.046),(w-.093,z-.03),
              (w-.212,z-.046),(w-.254,z-.026),(w-.307,z-.012),(.27,z)]
        rings.append([(x,y,h) for x,h in xz]+[(-x,y,h) for x,h in reversed(xz)])
    body = loft('Pressed body',paint,rings)
    for face in body.data.polygons:
        if len(face.vertices) > 4:
            face.use_smooth = False
    for s in (-1,1):
        for y in (-AXLE,AXLE):
            arc = [(-.449,.25)]+[(-.443*cos(j*pi/14),R+.443*sin(j*pi/14)) for j in range(15)]+[(.449,.25)]
            rings = []
            for d,h in arc:
                a = max(0,h-R)
                rings.append([(s*(width(y+d)+dx), y+d*(1+dr), h+a*dr)
                              for dx,dr in [(-.09,-.069),(.018,-.069),(.023,-.046),(.015,.051),(-.05,.064)]])
            loft('Flared arch',trim,rings)
        for y0,y1 in [(-2.28,-1.8),(-.967,.967),(1.8,2.28)]:
            ys = [y0,(y0+y1)/2,y1]
            loft('Rocker',trim,[[(s*(width(y)+x),y,h) for x,h in
                  [(-.1,.315),(-.02,.222),(.012,.243),(.008,.31),(-.012,.363),(-.066,.37)]] for y in ys])


def cabin(paint, trim, metal, glass):
    # Window sweep. Individual faces share vertices where the painted posts meet the glazing.
    rows = [
        (1.045, .872,-1.134,2.094),
        (1.085, .884,-1.090,2.089),
        (1.114, .889,-1.067,2.077),
        (1.130, .888,-1.052,2.066),
        (1.155, .886,-1.023,2.047),
        (1.415, .843,-.749,1.911),
        (1.653, .786,-.468,1.762),
        (1.700, .772,-.395,1.719),
        (1.732, .759,-.351,1.696),
        (1.767, .728,-.298,1.656),
        (1.787, .672,-.239,1.562),
        (1.805, .530,-.128,1.428)]
    rings = []
    for z, w, front, rear in rows:
        t = (z-1.045)/.76
        # Half a window, three lights, then half of the tailgate.
        side = [(0,front-.101),(.39*w,front-.087),(.78*w,front-.054),(.904*w,front-.024),
                (.949*w,front),(.983*w,front+.073),(w,front+.12),
                (w,.177+.055*t), (w,.303+.055*t),(w,min(1.206-.032*t,rear-.375)),
                (w,min(1.299-.032*t,rear-.28)),(w,rear-.249),(.984*w,rear-.158),
                (.91*w,rear-.020),(.841*w,rear),(.728*w,rear+.015),(.372*w,rear+.043),(0,rear+.049)]
        rings.append([(x,y,z) for x,y in side]+[(-x,y,z) for x,y in side[-2:0:-1]])
    car = loft('Greenhouse',paint,rings)
    for m in (trim,glass,metal):
        car.data.materials.append(m)
    n = len(rings[0])
    for f in car.data.polygons:
        j,i = divmod(f.index,n)
        i = min(i,n-1-i)
        if 4 <= j <= 6:
            if i in (0,1,2,6,8,10,14,15,16):
                f.material_index = 2
            elif i in (3,5,7,9,11,13):
                f.material_index = 1
        if j in (3,7) and i not in (4,12):
            f.material_index = 1
        if j == 2 and 5 <= i <= 11:
            f.material_index = 3
    for s in (-1,1):
        loft('Rail',metal,[[(s*(.633+x),y,z+h) for x,h in
             [(-.021,-.019),(.021,-.019),(.021,.010),(.012,.017),(-.018,.017)]] for y,z in
             [(-.209,1.76),(-.163,1.824),(-.029,1.845),(1.21,1.845),(1.372,1.813),(1.399,1.764)]])
        for y in (-.081,1.292):
            bar('Roof shoe',trim,(s*.633,y,1.795),(.066,.141,.074))


def fascia(paint, trim, metal, glass, lamp, tail, amber):
    def strip(name, mat, path, depth, height):
        return loft(name, mat, [[(x,y+dy*depth,z+dz*height) for dy,dz in
               ((1,1),(-1,1),(-1,-1),(1,-1))] for x,y,z in path],False)

    # Recessed radiator and lower intake, backed by the body panel.
    loft('Intake',trim,[[(x,y,h) for x,h in [(-.51,.539),(-.576,.795),(-.501,.935),
         (.501,.935),(.576,.795),(.51,.539)]] for y in (-2.31,-2.355)])
    for j in range(6):
        a = .45+.062*sin(j*.7)
        bar('Louvre',metal if j==5 else glass,(0,-2.358,.578+j*.061),(2*a,.013,.014))
    bar('Upper surround',metal,(0,-2.356,.936),(1.01,.021,.021))
    bar('Lower grille', trim,(0,-2.333,.418),(1.274,.053,.127))
    bar('Lower lip', metal,(0,-2.352,.315),(1.294,.032,.042))
    bar('Rear diffuser',trim,(0,2.319,.358),(1.511,.068,.171))
    bar('Rear scuff guard',metal,(0,2.336,.342),(1.253,.046,.041))
    bar('Hatch crease',trim,(0,2.328,.653),(1.293,.013,.012))
    bar('Hatch brightwork',metal,(0,2.334,.997),(1.29,.018,.022))
    for s in (-1,1):
        tube('Surround',metal,[(s*x,-2.36,z) for x,z in [(.499,.935),(.575,.795),(.511,.542)]],.011)
        for y in (-1,1):
            strip('Chin',trim,[(s*.614,y*2.314,.342),(s*.795,y*2.277,.347),(s*.87,y*2.18,.334)],.045,.064)
        strip('Corner vent',trim,[(s*.59,-2.32,.586),(s*.76,-2.288,.608),(s*.846,-2.231,.632)],.036,.142)
        strip('Fog lamp',lamp,[(s*.623,-2.355,.578),(s*.749,-2.332,.591)],.009,.013)
        brow = [(s*.484,-2.331,.882),(s*.651,-2.323,.882),(s*.782,-2.279,.899),
                (s*.898,-2.175,.918),(s*.929,-2.059,.934)]
        strip('Black surround',trim,brow,.036,.079)
        strip('Headlight glass',glass,[(x,y-.01,z) for x,y,z in brow],.034,.064)
        strip('Running light',lamp,[(x+s*.006,y-.037,z+.044) for x,y,z in brow],.009,.011)
        for x, y in ((.552,-2.372),(.64,-2.369),(.73,-2.34)):
            bar('Projector',lamp,(s*x,y+.012,.87),(.061,.032,.038),s*(.03 if x<.65 else .35))
        bar('Reflector',amber,(s*.916,-2.113,.923),(.03,.111,.044))
        strip('Tail fitment',tail,[(s*.49,2.321,1.046),(s*.665,2.321,1.046),
              (s*.813,2.285,1.051),(s*.905,2.166,1.054),(s*.946,2.01,1.071)],.035,.069)
        strip('Rear marker',tail,[(s*.653,2.334,.454),(s*.805,2.29,.456)],.023,.022)


def doors(s, paint, trim, metal, glass, lamp):
    # Door gaps follow the side crease and the rear arch.
    for points in [[(-.81,1.10),(-.896,.945),(-.901,.655),(-.83,.353)],
                   [(.242,1.105),(.23,.94),(.209,.648),(.205,.35)],
                   [(1.25,1.117),(1.197,.948),(1.105,.799)],
                   [(-1.998,.997),(-1.56,1.018),(-.41,1.05),(1.22,1.081),(1.94,1.096)]]:
        ring = []
        for y,z in points:
            x = width(y) - (.024 if z>1.07 else .006 if z>.98 else .001 if z>.90 else .015)
            ring.append((s*x,y,z))
        tube('Shut line',trim,ring,.005,4)
    for y in (.067,1.024):
        x = width(y)
        bar('Handle recess', trim, (s*(x-.002),y,.983),(.022,.197,.037))
        bar('Handle', metal, (s*(x+.009),y,.985),(.031,.176,.028))
    tube('Mirror foot',trim,[(s*.86,-.746,1.123),(s*1.045,-.731,1.187)],.043)
    for mat, rows in ((trim,[(1.134,.056,.039),(1.169,.098,.084),(1.195,.115,.094)]),
                      (paint,[(1.188,.114,.094),(1.252,.115,.096),(1.277,.09,.069),(1.285,.047,.04)])):
        loft('Mirror cover',mat,[[(s*(1.055+dx*cos(a*pi/6)),-.741+dy*sin(a*pi/6),z)
                   for a in range(12)] for z,dx,dy in rows])
    bar('Mirror face',glass,(s*1.055,-.661,1.217),(.163,.022,.076))
    bar('Repeater',lamp,(s*1.076,-.826,1.198),(.149,.019,.012))


def build(old=False):
    p = material('paint','44707c',.68,.26 if old else .239,.14 if old else .112)
    t = material('trim','151b20',.12,.47)
    r = material('rubber','141619',.02,.84)
    a = material('alloy','b2b9bc',.92,.23)
    g = material('glass','172a36',.34,.08,.035)
    h = material('headlamp','dce9ed',.42,.17,glow=(.13,.17,.19))
    l = material('tail','9d1019',.21,.21,glow=(.10,.001,.002))
    if old:
        baseline(p,t,r,a,g,h,l)
        return
    # Single-material marker renderers are toggled separately by TownDriveExperience.
    brake = material('brake','fa1822',.05,.23,glow=(1.8,.015,.025))
    bar('Centre stop',brake,(0,1.762,1.705),(.38,.036,.025))
    for s in (-1,1):
        bar('Brake strip',brake,(s*.584,2.354,.997),(.184,.01,.016))
    disc = material('rotor','55595e',.7,.4)
    amber = material('indicator','df8128',.26,.24)
    lower_body(p,t)
    cabin(p,t,a,g)
    fascia(p,t,a,g,h,l,amber)
    for y in (-AXLE,AXLE):
        bar('Axle',t,(0,y,R),(1.60,.10,.095))
    for s in (-1,1):
        doors(s,p,t,a,g,h)
        for y in (-AXLE,AXLE):
            wheel(s,y,r,t,a,disc)
