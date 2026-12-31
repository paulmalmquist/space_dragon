"""Non-destructive local controls for the Photo 5 study. Positions use mm here."""
import bpy
import numpy as np
import json
import struct


def gauss(t):
    return np.exp(-t*t)


def smooth(t):
    t = np.clip(t, 0., 1.)
    return t*t*(3.-2.*t)


def shaping(points):
    x, d, h = points.T*1000.
    ax = abs(x)
    side = np.tanh(x/15.)
    f = smooth((-d-65)/36.)
    def pad(cx, cy, w, r):
        return gauss((ax-cx)/w)*gauss((h-cy)/r)*f
    # Slightly different cheek recruitment at either side of the smile.
    cheek = pad(37,1000,20,17)*(1.+.146*side)
    temple = pad(54,1015,20,26)
    jaw = pad(43,974,23,21)
    corner = pad(23,968,8,9)
    lower = pad(26,1015,10,4.7)
    top = pad(27,1024,10,4.)
    crease = pad(29,1027,13,1.54)
    nostril = pad(7,987,3.2,2.6)
    nose = pad(0,996,13,15)
    chin = pad(0,943,28,13)
    fold = gauss((ax-20.+(h-987)*.43)/3.47)*gauss((h-982)/13.)*f
    lower_lip = pad(2,959.2,18.,5.4)
    midlip = pad(0,967.,17,3.5)
    dx = side*(1.98*cheek+1.05*temple+1.3*jaw-1.54*corner-.96*nose-.55*chin)
    up = 1.04*cheek + (-.72-.61*side)*corner + .80*lower+.13*top
    up += (.15*pad(34,1016,5,3) - .49*pad(23,1016,6,3) + .19*side*lower)
    up -= .71*pad(18,1019,4.9,3.7)
    up += 1.26*nostril+.87*nose-.82*chin-.83*lower_lip+.32*midlip
    forward = 1.39*cheek+.33*lower-.67*crease-.51*corner-.123*fold
    forward += .51*lower_lip-1.66*nostril-.39*chin+.81*pad(0,993,8,6)
    forward += .46*pad(26,1011,14,3)-.61*pad(28,1008,14,1.97)
    forward += .74*pad(0,967,19,8)
    return np.column_stack([dx,-forward,up])*.001


def morph(obj, delta, name):
    obj.shape_key_add(name='Basis')
    key = obj.shape_key_add(name=name)
    coords = np.empty(len(key.data)*3,'f')
    key.data.foreach_get('co',coords)
    points = coords.reshape(-1,3)+delta
    assert np.isfinite(points).all() and np.abs(delta).max()<.006
    key.data.foreach_set('co',np.ascontiguousarray(points,'f').ravel())
    key.value = 1.


def guides(src):
    # Read guide pairs directly, prior to any importer index remapping.
    buf = src.read_bytes()
    end = 20+struct.unpack_from('<I',buf,12)[0]
    gltf = json.loads(buf[20:end])
    def read(name):
        part = next(m for m in gltf['meshes'] if m['name']==name)['primitives'][0]
        a = gltf['accessors'][part['attributes']['POSITION']]
        view = gltf['bufferViews'][a['bufferView']]
        assert a['componentType']==5126 and a['type']=='VEC3' and 'byteStride' not in view
        offset = end+8+view['byteOffset']+a.get('byteOffset',0)
        p = np.frombuffer(buf,dtype='<f4',offset=offset,count=a['count']*3)
        return p.reshape(-1,3)[:,[0,2,1]]*[1,-1,1]
    return read('Brow fibers'), read('Combed fibers')


def groom(scene, name, groups, radii, color, roughness):
    curves = bpy.data.hair_curves.new(name)
    obj = bpy.data.objects.new(name, curves)
    scene.collection.objects.link(obj)
    curves.add_curves([p.shape[1] for p in groups for _ in range(len(p))])
    pos = np.concatenate([p.reshape(-1,3) for p in groups]).astype('f')
    radius = np.concatenate([r.ravel() for r in radii]).astype('f')
    assert np.isfinite(pos).all() and 0 < radius.min() <= radius.max() < .00016
    curves.attributes['position'].data.foreach_set('vector',pos.ravel())
    curves.attributes.new('radius','FLOAT','POINT').data.foreach_set('value',radius)
    # Blender uses the native curves tangent for the hair scattering lobe.
    mat = bpy.data.materials.new(name)
    t = mat.node_tree
    t.nodes.clear()
    b = t.nodes.new('ShaderNodeBsdfHairPrincipled')
    b.location = -295, 130
    b.inputs['Color'].default_value = (*color,1.)
    b.inputs['Roughness'].default_value = roughness
    b.inputs['Radial Roughness'].default_value = .51
    b.inputs['Random Roughness'].default_value = .14
    out = t.nodes.new('ShaderNodeOutputMaterial')
    t.links.new(b.outputs[0],out.inputs[0])
    curves.materials.append(mat)
    return obj


def comb(scene, src):
    brow,hair = guides(src)
    rng = np.random.default_rng(703)
    a = brow.reshape(-1,6,2,3).mean(axis=2)
    u = np.linspace(0,1,6)[None,:,None]
    a += np.array([0.,-.00085,.00125])
    a[:,:,2] += .00088*u[:,:,0]+.00063*np.cos(125*a[:,:,0])
    a += rng.normal(0,.00044,(len(a),1,3)) * np.array([1.,.1,1.])
    a[:,:,1] -= .00034*np.sin(np.pi*u[:,:,0])
    rr = rng.uniform(.000055,.000081,(len(a),1))*(1.-.94*u[:,:,0]**1.52)
    groom(scene, 'Fine brows', [a],[rr], (.018,.007,.0043), .491)
    # A second fine layer softens the brow without a hard surface.
    brow2 = a + rng.normal(0,.00069,(len(a),1,3))*[.6, .4, 1.3]
    groom(scene, 'Brow tips', [brow2],[rr*.8], (.056,.032,.014), .56)
    # Separate the old locks into finer groups. Follow the actual head surface
    # at the roots and break up the outer contour near the free ends.
    arrays = []
    radii = []
    offset = 0
    for i,(count,n,copies) in enumerate(((842,16,2),(936,15,3),(1092,13,3),
                                            (476,8,3),(1650,13,2))):
        size = count*n*2
        pair = hair[offset:offset+size].reshape(count,n,2,3)
        offset += size
        p = pair.mean(axis=2)
        diff = (pair[:,:,1]-pair[:,:,0])*.5
        u = np.linspace(0.,1.,n)[None,:,None]
        if i==4:
            # Short, uneven fringe. Vary neighbouring locks together.
            j = np.arange(count).reshape(-1,1,1)//66
            p[:,:,2:3] += u**2*(.0061+.0086*np.sin(2.37*j))
            p[:,:,0:1] += u**2*.004*np.sin(2.74*j)
            p[:,:,1:2] -= .0041*np.sin(4.*u+1.78*j)*np.sin(np.pi*u)
        for k in range(copies):
            r = rng.uniform(-1.,1.,(count,1,1))
            q = p+diff*r
            phase = rng.uniform(0.,6.283,(count,1,3))
            fly = rng.random((count,1,1)) < .046
            amount = rng.uniform(.00043,.00191,(count,1,1))
            amount += fly*rng.uniform(.001,.006,(count,1,1))
            q += amount*np.sin(phase+u*5.3)*smooth(u*3.)
            q += rng.normal(0.,.000138,q.shape)
            if i==4:
                q += rng.normal(0.,.0036,(count,1,3))*u**2
                q[:,:,2] -= .0028*np.sin(211.*q[:,:,0])*u[:,:,0]
            radius = rng.uniform(.000028,.000053,(count,1))*(1.-.93*u[:,:,0]**3.8)
            if i==0:
                radius *= 1.26
            if i>=3:
                radius *= .8
            arrays.append(q)
            radii.append(radius)
    assert offset == len(hair)
    groom(scene, 'Short hair', arrays, radii, (.019,.0072,.0042), .415)
    scene.objects['Brow fibers'].hide_render = True
    scene.objects['Brow fibers'].hide_set(True)
    # Combine native curves with the existing ribbon underlayer. Keep some
    # darker depth between the guides, especially against the rim light.
    base = scene.objects['Combed fibers']
    v = np.empty((len(base.data.vertices),3),'f')
    base.data.vertices.foreach_get('co',v.ravel())
    edge = smooth((-v[:,1]-.087)/.042)*smooth((1.10-v[:,2])/.041)
    delta = np.zeros_like(v)
    delta[:,2] = .004*edge + .00194*edge*np.sin(351*v[:,0]+12.*v[:,1])
    delta[:,1] = .003*edge
    morph(base,delta,'Shorter fringe')
    b = next(n for n in base.active_material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    b.inputs['Roughness'].default_value = .545
    b.inputs['Specular IOR Level'].default_value = .18


def incisor_fit(teeth, v):
    # Join split UV seams by position and move each tooth as one unit.
    # Height alone stretches the lower incisors where the two rows overlap.
    _, ids = np.unique(v.round(6), axis=0, return_inverse=True)
    ids = ids.reshape(-1)
    groups = np.arange(ids.max()+1)
    pairs = np.empty(2*len(teeth.data.edges),dtype='i')
    teeth.data.edges.foreach_get('vertices',pairs)
    a,b = ids[pairs].reshape(-1,2).T
    for _ in range(len(groups)):
        last = groups.copy()
        np.minimum.at(groups,a,last[b])
        np.minimum.at(groups,b,last[a])
        groups = groups[groups]
        if np.array_equal(groups,last):
            break
    delta = np.zeros_like(v)
    index = groups[ids]
    assert len(np.unique(index)) == 33
    for k in np.unique(index):
        sel = index == k
        pts = v[sel]
        x,d,h = pts.mean(axis=0)
        if np.ptp(pts[:,2])>.018:
            continue  # gum bed
        front = smooth((-d-.077)/.027)
        lower = h<.963
        dz = -.0042 if lower else .00073+.00029*np.sin(x*592.)
        delta[sel,2] = front*dz
        delta[sel,0] = (-.035*x+np.sign(x)*.00024)*front
        delta[sel,1] = (.00074 if lower else .00013*np.sin(91*x))*front
    return delta


def fit(scene, src, xyz):
    comb(scene,src)
    for name in ('Head','Lash arcs'):
        obj = scene.objects[name]
        morph(obj, shaping(xyz(obj)), 'Cheek lift and smile')
    teeth = scene.objects['Enamel']
    v = xyz(teeth)
    morph(teeth, incisor_fit(teeth,v), 'Incisor fit')
    for name in ('Iris fibers','Corneal lens'):
        obj = scene.objects[name]
        v = xyz(obj)
        delta = np.zeros_like(v)
        if name == 'Iris fibers':
            delta[:,0] -= np.sign(v[:,0])*.00015 + .00054
            delta[:,2] -= .00037
            delta[:,0] += .101*(v[:,0]-.0276*np.sign(v[:,0]))
            delta[:,2] += .092*(v[:,2]-1.01954)
            # Blend the outer ring into the globe without an extra bright rim.
            radius = np.hypot(abs(v[:,0])-.02759, v[:,2]-1.01954)
            indexes = np.empty(len(obj.data.loops),'i')
            obj.data.loops.foreach_get('vertex_index', indexes)
            att = obj.data.color_attributes['Color']
            rgba = np.empty((len(indexes),4),'f')
            att.data.foreach_get('color', rgba.ravel())
            annulus = gauss((radius-.0043)/.0014)[indexes,None]
            rgba[:,:3] *= 1.+annulus*[.42,.26,.115]
            rgba[:,:3] *= 1.-.59*smooth((radius-.0056)/.00046)[indexes,None]
            att.data.foreach_set('color',rgba.ravel())
        if name == 'Corneal lens':
            m = obj.modifiers.new('Cornea smoothing','SUBSURF')
            m.levels = m.render_levels = 2
            b = next(n for n in obj.active_material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
            b.inputs['Roughness'].default_value = .013
        if np.any(delta):
            morph(obj, delta, 'Focus at portrait distance')
