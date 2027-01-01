"""Private walk study. Pattern pieces in Stride rest space, fitted to the Junior rig."""
from math import sin, cos, tau

import bpy
import numpy as np
from mathutils import Matrix

from junior_knit import _Pattern, _blend, _ease, _leggings, _mat, _rows, _spine
from junior_study import transform_data


def _fabric(name, rgb):
    m = _mat(name, rgb)
    m.name = 'Luke | ' + name
    nodes = m.node_tree.nodes
    nodes['Principled BSDF'].inputs['Sheen Weight'].default_value = .065
    nodes['Bump'].inputs['Strength'].default_value = .14
    return m


def _plaid():
    """Twin woven lines on each grain. UVs wrap whole repeats around every piece."""
    navy = (.009, .018, .047)
    m = _fabric('Navy check', navy)
    tree = m.node_tree
    def node(kind, x, y):
        n = tree.nodes.new('ShaderNode' + kind)
        n.location = (x, y)
        return n
    uv = node('TexCoord', -1580, 660)
    split = node('SeparateXYZ', -1340, 660)
    tree.links.new(uv.outputs['UV'], split.inputs[0])
    plain = (*navy, 1.)
    holly = (.015, .112, .079, 1.)
    red = (.450, .012, .015, 1.)
    stops = [(.006, plain), (.013, red), (.035, red), (.042, plain),
             (.381, plain), (.390, holly), (.455, holly), (.465, plain)]
    cross = node('MixRGB', -420, 520)
    cross.blend_type = 'MIX'
    cross.inputs[0].default_value = .5
    for i, y in enumerate((880, 540)):
        repeat = node('Math', -1110, y)
        repeat.operation = 'PINGPONG'
        repeat.inputs[1].default_value = .5
        tree.links.new(split.outputs[i], repeat.inputs[0])
        stripes = node('ValToRGB', -856, y)
        elements = stripes.color_ramp.elements
        elements.remove(elements[-1])
        for j, (pos, color) in enumerate(stops):
            stop = elements.new(pos) if j else elements[0]
            stop.position, stop.color = pos, color
        tree.links.new(repeat.outputs[0], stripes.inputs[0])
        tree.links.new(stripes.outputs[0], cross.inputs[1+i])
    tree.links.new(cross.outputs[0], tree.nodes['Principled BSDF'].inputs['Base Color'])
    return m


def _shirt():
    p, uv, prev = _Pattern(), [], None
    # A turn-under at both edges, a straight cut hem and a ribbed crew neckline.
    stations = [(807,194,142,151),(807,201,151,158),(812,202,151,158),
                (822,202,151,158),(827,201,150,158),(859,200,148,157),
                (889,202,150,162),(935,195,146,161),(972,191,146,154),
                (1010,188,145,153),(1052,185,143,153),(1110,183,142,154),
                (1190,189,136,163),(1252,199,129,168),(1308,215,112,161),
                (1363,219,88,147),(1398,210,80,139),(1418,189,72,130),
                (1434,136,65,120),(1439,103,61,114),(1446,98,61,114),
                (1460,86,55,107),(1462,80,53,103),(1455,73,45,95),
                (1430,54,21,77)]
    for h, width, front, back in _rows(stations, 6):
        ring = []
        collar = width <= 103
        for j in range(160):
            a = tau*j/160
            u, v = sin(a), cos(a)
            z = h - (15+17*v)*_ease((h-1335)/109)
            z += (4.3*sin(3*a+.4)+2*sin(6*a+1.3))*_ease((940-h)/130)
            r = 1.9*sin(12*a+h*.014)+1.3*sin(7*a+h*.022)+1.1*sin(18*a-h*.008)
            r += 4.3*sin(h*.091+4*a)*_ease(1-abs(h-898)/86)
            r *= _ease((h-827)/32)*_ease((1417-h)/100)
            r += 1.16*cos(34*a) if collar else .8*_ease(1-abs(h-822)/6)
            x = u*(width+r)
            y = (back-front)/2-v*((back+front)/2+r)
            ring.append(((x, y, z), _spine(h)))
            uv.append((8*j/160, (h-845)/129))
        prev = p.row(ring, prev, int(collar))
    return p, uv


def _sleeves():
    p, uv = _Pattern(), []
    stations = [(157,6,40,28,40),(182,8,41,53,67),(213,7,41,65,74),
                (240,5,41,72,76),(266,4,41,72,75),(303,0,42,68,71),
                (347,-5,42,63,66),(409,-9,41,58,62),(440,-10,38,57,60),
                (465,-13,38,60,61),(488,-13,37,56,59),(524,-13,32,58,58),
                (569,-10,22,54,55),(603,-8,11,50,52),(625,-6,4,51,51),
                (635,-5,1,50,49),(641,-5,0,44,47),(648,-5,-2,44,47),
                (702,-5,-11,40,44),(707,-5,-12,39,43),(707,-5,-12,33,39),
                (696,-5,-11,20,26)]
    for side, prefix in ((1, 'l_'), (-1, 'r_')):
        prev = None
        for d, rc, yc, rw, yw in _rows(stations, 6):
            w = _blend(d, [(162,prefix+'shoulder'),(305,prefix+'upperarmtwist1'),
                           (437,prefix+'upperarmtwist2'),(523,prefix+'forearmtwist1'),
                           (686,prefix+'forearmtwist2')])
            ring = []
            for j in range(96):
                a = tau*j/96
                fold = 1.45*sin(a*7+.015*d)+.9*sin(a*13-.01*d)
                fold += 3.4*sin(d*.12+3*a)*max(_ease(1-abs(d-475)/70),_ease(1-abs(d-624)/43))
                fold *= _ease((641-d)/16)
                if d >= 641:
                    fold += .92*cos(a*24)
                r = rc+(rw+fold)*cos(a)
                x = side*(.731*d+.6824*r)
                z = 1500-.6824*d+.731*r
                ring.append(((x, yc-(yw+fold)*sin(a), z), w))
                uv.append((3*j/96+.18, (d-240)/129))
            prev = p.row(ring, prev, int(d>=641), flip=side<0)
    return p, uv


def _trousers():
    p = _leggings()
    for i, (x,y,z) in enumerate(p.xyz):
        # Allow more room around the calves and knees. Leave shoe and hip fit intact.
        h = z*1000
        ease = _ease((h-139)/72)*_ease((748-h)/152)
        centre = (.109-.021*_ease((h-348)/245))*(1 if x>0 else -1)
        p.xyz[i] = (x+(x-centre)*.165*ease, y+(y-.025)*.107*ease, z)
    return p, None


def _fit(rig, name, pattern, materials):
    cut, uv = pattern
    ob = cut.bind(name, rig, materials, weld=uv is None)
    ob.name = ob.data.name = 'Luke | ' + name
    transform_data(ob, Matrix.Identity(4))
    if uv:
        layer = ob.data.uv_layers.new(name='Grain')
        coords = np.asarray(uv, dtype='f')[np.asarray(cut.faces)]
        # The last quad around each ring crosses the cut. Use the nearest repeat.
        coords[:,:,0] -= np.rint(coords[:,:,0] - coords[:,:1,0])
        layer.data.foreach_set('uv', coords.ravel())
    return ob


def dress(scene):
    """Swap only the in-memory duplicate's garments. Existing skin mask remains."""
    rig = scene.objects['Ty for Genesis 9']
    for name in ('Junior | Cardigan', 'Junior | Leggings', 'Junior | Sleeves'):
        old = scene.objects[name]
        assert old.parent == rig
        bpy.data.objects.remove(old, do_unlink=True)
    top = [_plaid(), _fabric('Rib knit', (.007,.012,.032))]
    pants = [_fabric('Indigo twill', (.021,.034,.057)), _fabric('Ankle cuff', (.012,.018,.031))]
    return (_fit(rig, 'Shirt', _shirt(), top), _fit(rig, 'Sleeves', _sleeves(), top),
            _fit(rig, 'Trousers', _trousers(), pants))
