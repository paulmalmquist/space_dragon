"""Private walking study. Fit to the original Stride rest pose before resizing."""
from math import cos, sin, pi, tau

import bpy


def _ease(t):
    t = max(0., min(1., t))
    return t*t*(3-2*t)


def _rows(stations, step):
    for a,b in zip(stations, stations[1:]):
        steps = max(1, round((b[0]-a[0])/step))
        for j in range(steps):
            yield tuple(v+(w-v)*j/steps for v,w in zip(a,b))
    yield stations[-1]


def _blend(at, bones):
    for (lo,a),(hi,b) in zip(bones,bones[1:]):
        if at <= hi:
            w = _ease((at-lo)/(hi-lo))
            return ((a,1-w),(b,w))
    return ((bones[-1][1],1.),)


def _mat(name, rgb, yarn=True):
    m = bpy.data.materials.new('Junior | '+name)
    m.diffuse_color = (*rgb,1.)
    n = m.node_tree.nodes
    shader = n['Principled BSDF']
    shader.inputs['Base Color'].default_value = m.diffuse_color
    shader.inputs['Roughness'].default_value = .83 if yarn else .39
    if name == 'Pearl':
        shader.inputs['Roughness'].default_value = .24
        shader.inputs['Coat Weight'].default_value = .38
        shader.inputs['Coat Roughness'].default_value = .17
        shader.inputs['Thin Film Thickness'].default_value = 385
        shader.inputs['Thin Film IOR'].default_value = 1.34
    if yarn:
        shader.inputs['Sheen Weight'].default_value = .16
        # Short fibres. The large rib and cable relief is actual geometry.
        noise = n.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = 375
        noise.inputs['Detail'].default_value = 2.
        noise.location = (-650,0)
        bump = n.new('ShaderNodeBump')
        bump.location = (-370,0)
        bump.inputs['Strength'].default_value = .29
        bump.inputs['Distance'].default_value = .0009
        m.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height'])
        m.node_tree.links.new(bump.outputs['Normal'],shader.inputs['Normal'])
    return m


class _Pattern:
    def __init__(self):
        self.xyz, self.weights, self.faces, self.colors = [], [], [], []

    def row(self, points, prev, mat=0, flip=False, closed=True):
        start = len(self.xyz)
        for p,w in points:
            self.xyz.append(tuple(x*.001 for x in p))
            self.weights.append(w)
        line = list(range(start,len(self.xyz)))
        if prev:
            for j in range(0 if closed else 1,len(line)):
                face = (prev[j-1], prev[j], line[j], line[j-1])
                self.faces.append(face[::-1] if flip else face)
                self.colors.append(mat(j) if callable(mat) else mat)
        return line

    def bind(self, name, rig, mats, weld=False):
        mesh = bpy.data.meshes.new('Junior | '+name)
        mesh.from_pydata(self.xyz, [], self.faces)
        ob = bpy.data.objects.new(mesh.name,mesh)
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = rig
        for m in mats:
            mesh.materials.append(m)
        mesh.polygons.foreach_set('material_index', self.colors)
        mesh.polygons.foreach_set('use_smooth', [True]*len(self.faces))
        groups = {}
        for i,weights in enumerate(self.weights):
            for bone,w in weights:
                if w <= 0:
                    continue
                if bone not in groups:
                    assert rig.data.bones[bone].use_deform
                    groups[bone] = ob.vertex_groups.new(name=bone)
                groups[bone].add([i],w,'REPLACE')
        if weld:
            ob.modifiers.new('Join inseams','WELD').merge_threshold = .00001
        arm = ob.modifiers.new('Follow stride','ARMATURE')
        arm.object = rig
        arm.use_deform_preserve_volume = True
        return ob


def _cable(offset, z):
    """Pair of twisting cords, with one strand rising above each crossing."""
    phase = z*tau/91
    return max((6+3.7*cos(phase)*s)*_ease(1-abs(offset-s*9*sin(phase))/10)
               for s in (-1,1))


def _torso():
    # Height, half width, front, back. Fold the neck opening inward.
    body = _Pattern()
    rows = [(807,195,142,151),(807,201,149,157),(812,202,149,158),
            (852,199,145,155),(858,201,146,156),(867,205,147,159),
            (889,202,150,162),(935,193,144,161),(972,189,145,153),
            (1010,184,144,152),(1052,180,142,151),(1110,178,141,153),
            (1190,187,135,163),(1252,199,129,168),(1308,215,112,161),
            (1363,219,88,147),(1398,210,80,139),(1418,189,72,130),
            (1434,136,65,120),(1439,103,61,114),(1446,98,61,114),
            (1460,86,55,107),(1462,80,53,103),(1455,73,45,95),
            (1430,54,21,77)]
    n = 240
    last = None
    for h,width,front,back in _rows(rows,4.7):
        ring = []
        rib = h<=858 or width<=103
        for j in range(n):
            a = tau*j/n
            u,v = sin(a),cos(a)
            z = h - (15+17*v)*_ease((h-1335)/109)
            z += (4.3*sin(3*a+.4)+2*sin(6*a+1.3))*_ease((940-h)/130)
            # Ease gathers into the welt. Minimise side volume at the hands.
            r = 1.9*sin(12*a+h*.014)+1.3*sin(7*a+h*.022)+1.1*sin(18*a-h*.008)
            r += 4.3*sin(h*.091+4*a)*_ease(1-abs(h-898)/86)
            r *= _ease((h-847)/32)*_ease((1417-h)/100)
            arc = min(j,n-j)*tau/n
            if rib:
                r += 1.8*cos(a*(54 if h<1000 else 32))
            else:
                r += .84*cos(a*52)
                for center in (.36,.82,pi-.34,pi-.8):
                    r += _cable((arc-center)*165,h)*_ease((h-854)/16)*_ease((1435-h)/32)
            placket = arc*width
            if h<1443:
                r += _ease((26-placket)/6)*(8+1.1*cos(placket*.7))
            x = u*(width+r)
            y = (back-front)/2-v*((back+front)/2+r)
            ring.append(((x,y,z),_spine(h)))
        def color(j):
            if rib or min(j-.5,n-j+.5)*tau/n*width<22:
                return 1
            return 0
        last = body.row(ring,last,color)
    # Shallow bevel, rim and two thread holes on each pearl button.
    for h in (842,930,1018,1106,1194,1282,1370):
        x,y,z = min(body.xyz,key=lambda p: abs(p[2]*1000-h)+abs(p[0]*1000)+(300 if p[1]>0 else 0))
        y,z = y*1000,z*1000
        for dx,profile in [(0,[(12,-8),(15,1),(14,5),(12,6),(10,6),(9,3),(0,3)]),
                           (-4,[(2.1,3),(2.1,3.9),(0,3.9)]),(4,[(2.1,3),(2.1,3.9),(0,3.9)])]:
            prev = None
            for radius,depth in profile:
                prev = body.row([((dx+radius*cos(a),y-depth,z+radius*sin(a)),_spine(h))
                                 for a in (i*tau/24 for i in range(24))],prev,3 if dx else 2)
    return body


def _spine(h):
    return _blend(h,((935,'pelvis'),(1012,'spine1'),(1090,'spine2'),
                     (1190,'spine3'),(1328,'spine4')))


def _sleeves():
    sleeves = _Pattern()
    # Distance along shoulder-wrist axis, centre offsets, radii.
    stations = [(157,6,40,29,42),(182,8,41,59,70),(213,7,41,75,78),
                (240,5,41,81,80),(266,4,41,83,80),(303,0,42,78,75),
                (347,-5,42,73,72),(409,-9,41,67,69),(440,-10,38,65,66),
                (465,-13,38,68,67),(488,-13,37,64,65),(524,-13,32,67,64),
                (569,-10,22,63,61),(603,-8,11,58,58),(626,-6,4,58,56),
                (641,-5,0,55,53),(651,-5,-2,44,47),(657,-5,-3,44,46),
                (702,-5,-11,40,44),(707,-5,-12,39,43),(707,-5,-12,33,39),
                (696,-5,-11,20,26)]
    for side,prefix in ((1,'l_'),(-1,'r_')):
        last = None
        for d,rc,yc,rw,yw in _rows(stations,5):
            w = _blend(d,[(162,prefix+'shoulder'),(305,prefix+'upperarmtwist1'),
                          (437,prefix+'upperarmtwist2'),(523,prefix+'forearmtwist1'),
                          (686,prefix+'forearmtwist2')])
            ring = []
            for j in range(112):
                a = tau*j/112
                fold = 2*sin(a*7+.015*d)+1.4*sin(a*13-.01*d)
                fold += 3.8*sin(d*.12+3*a)*max(_ease(1-abs(d-475)/70),_ease(1-abs(d-628)/43))
                fold += _cable(a*69-38,d)*_ease((d-220)/45)
                fold += _cable((tau-a)*69-38,d)*_ease((d-220)/45)
                fold *= _ease((651-d)/17)
                fold += (1.45 if d>=651 else .64)*cos(a*24)
                r = rc+(rw+fold)*cos(a)
                x = side*(.731*d+.6824*r)
                z = 1500-.6824*d+.731*r
                ring.append(((x,yc-(yw+fold)*sin(a),z),w))
            last = sleeves.row(ring,last,int(d>=651),flip=side<0)
    return sleeves


def _leggings():
    legs = _Pattern()
    # Relaxed ankle, calf, knee and upper leg. Each half opens into a
    # half-ellipse above the inseam. Weld before posing.
    profile = [(109,141,79,5,94,0),(110,151,69,11,100,0),
               (118,152,68,11,100,0),(142,152,68,10,100,0),
               (180,158,69,-3,102,0),(240,166,63,-4,105,0),
               (310,174,45,13,115,0),(350,176,44,17,116,0),
               (398,169,48,25,108,0),(440,162,43,40,96,0),
               (475,159,35,56,82,0),(514,161,30,61,79,0),
               (570,169,26,75,81,0),(640,184,15,91,87,0),
               (686,191,7,97,90,0),(721,193,0,100,94,0),
               (739,193,0,101,102,.36),(762,190,0,102,117,.77),
               (800,184,0,102,126,1),(849,176,0,105,128,1),
               (928,167,0,118,120,1)]
    for side,prefix in ((1,'l_'),(-1,'r_')):
        last = None
        for h,width,gap,front,back,rise in _rows(profile,12):
            ring = []
            for j in range(65):
                t = pi*(j/32-1)
                limit = pi*(1-.5*rise)
                a = limit*t/pi
                x = gap+(width-gap)*(cos(a)-cos(limit))/(1-cos(limit))
                y = (back-front)/2+(back+front)*.5*sin(a)
                z = h+1.5*cos(3*t)*_ease((690-h)/120)
                fold = 1.65*sin(4*t+.16*h)*max(_ease(1-abs(h-165)/44),_ease(1-abs(h-463)/52))
                x += fold*cos(a)
                y += fold*sin(a)
                w = _blend(h,[(410,prefix+'shin'),(540,prefix+'thightwist2'),
                              (685,prefix+'thightwist1')])
                free = _ease((882-h)/237)*_ease(x/58+max(0,(721-h)/60))
                weights = tuple((b,v*free) for b,v in w)+(('pelvis',1-free),)
                ring.append(((side*x,y,z),weights))
            last = legs.row(ring,last,int(h<145),flip=side<0,closed=False)
    return legs


def dress(rig):
    """Dress a fresh local Stride copy in REST. Keep the old outfits hidden."""
    assert rig.data.pose_position == 'REST'
    names = ('Junior | Cardigan', 'Junior | Sleeves', 'Junior | Leggings')
    existing = tuple(rig.children[k] for k in names if k in rig.children)
    if existing:
        assert len(existing)==3
        return existing
    skin = bpy.context.scene.objects['Ty for Genesis 9 Mesh']
    assert skin.parent==rig
    yarn = [_mat('Ivory',(.83,.757,.617)), _mat('Welt',(.745,.654,.504)),
            _mat('Pearl',(.612,.523,.402),False), _mat('Eyelet',(.141,.105,.076),False)]
    dark = [_mat('Black jersey',(.012,.013,.018)),_mat('Cuff',(.019,.020,.026))]
    clothes = (_torso().bind('Cardigan',rig,yarn),_sleeves().bind('Sleeves',rig,yarn[:2]),
               _leggings().bind('Leggings',rig,dark,weld=True))
    covered = []
    for v in skin.data.vertices:
        x,y,z = v.co*1000
        arm = abs(x)>420 and abs(x)*.731-(z-1500)*.6824>665
        if z<1385+60*_ease((y+58)/131)+44*_ease((abs(x)-70)/31) and not arm:
            covered.append(v.index)
    skin.vertex_groups['Under clothing'].add(covered,1.,'REPLACE')
    for name in ('G9 Base Shirt Mesh','Track shorts'):
        ob = bpy.context.scene.objects[name]
        assert ob.parent==rig
        ob.hide_viewport = ob.hide_render = True
    return clothes
