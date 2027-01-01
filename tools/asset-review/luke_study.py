"""Build the private Luke take from the saved third Junior walk, offline.

Hand-authored geometry and shader changes only. All distances in the fit
are millimetres in the figure's rest space, before the child rig scale.
"""
from pathlib import Path
import sys

import bpy
import numpy as np

sys.path.insert(0,str(Path(__file__).resolve().parent))
from junior_smile import ease


def coords(points):
    q = np.empty((len(points),3), dtype='f')
    points.foreach_get('co', q.ravel())
    return q.astype(float)*1000.


def put(points, q):
    points.foreach_set('co', np.ascontiguousarray(.001*q,dtype='f').ravel())


def fit(p):
    x,y,z = p.T
    u = abs(x)
    side = np.tanh(x/23)
    front = ease((-y-16)/68)*ease((z-1384)/62)*ease((1572-z)/28)
    def bell(cx,cz,w,h):
        return np.exp(-((u-cx)/w)**2-((z-cz)/h)**2)*front
    jaw = bell(73,1495,35,61)
    cheek = bell(63,1540,39,35)
    nose = bell(0,1546,19,29)
    chin = bell(0,1469,43,34)
    lip = bell(0,1504,35,14)
    ear = ease((u-95)/22)*ease((y+69)/38)*ease((28-y)/24)*np.exp(-((z-1551)/44)**2)
    dx = side*(-5.3*jaw-3.6*cheek-1.9*chin+6.4*ear) + .071*x*nose
    dy = 4.6*cheek-4.5*nose-3.2*chin+1.55*lip-3.5*ear
    dz = (-10.5*ease((1572-z)/85)*front-2.55*nose
          - .24*(z-1503)*lip+1.7*ear)
    return np.stack((dx,dy,dz),axis=1)


def group(mesh, part):
    ids = {g.index for g in mesh.vertex_groups if part in g.name}
    return np.array([sum(j.weight for j in v.groups if j.group in ids)
                     for v in mesh.data.vertices])


def smile(scene):
    body = scene.objects['Ty for Genesis 9 Mesh']
    keys = body.data.shape_keys.key_blocks
    p = coords(keys['Relaxed lids'].data)
    delta = fit(p)
    for k in keys:
        put(k.data,coords(k.data)+delta)
    put(body.data.vertices,coords(keys['Basis'].data))
    x,y,z = p.T
    u = abs(x)
    face = ease((-y-52)/44)*ease((z-1394)/66)*ease((1575-z)/19)
    def patch(cx,cz,w,h):
        return np.exp(-((u-cx)/w)**2-((z-cz)/h)**2)*face
    # Use the lip weights to separate the two folded edges, even along
    # the inner seam where the lower lip comes up behind the upper one.
    upper,lower = group(body,'lipupper'),group(body,'liplower')
    upper = upper/np.maximum(.3,upper+lower)
    opening = ease((32-u)/18)*patch(0,1504,44,27)
    corner = patch(32,1508,20,20)*ease(u/26)
    side = np.tanh(x/17.)
    cheek = patch(52,1542,31,28)
    nose = patch(13,1539,18,16)
    dx = (13.4*patch(25,1506,30,19)+2.1*nose)*side
    dy = 7.*corner+3.*patch(38,1514,10,14)+1.9*patch(20,1505,38,19)
    dz = (14.7*corner*(1.+.055*side) + (12.1*upper-6.3)*opening
          - 4.3*patch(0,1462,56,32) + 2.9*nose)
    neutral = coords(keys['Neutral mouth'].data)
    put(keys['Small smile'].data, neutral+np.stack((dx,dy,dz),axis=1))
    put(keys['Cheek lift'].data, neutral+np.stack((1.4*side*cheek,-4.*cheek,7.9*cheek),axis=1))
    body.data.update()

    mouth = scene.objects['Genesis 9 Mouth Mesh']
    q = coords(mouth.data.vertices)
    fixed = group(mouth,'upperteeth')
    q[:,2] += 2.6*fixed-9.
    q[:,1] -= 1.1*fixed
    put(mouth.data.vertices,q)
    mouth.data.update()
    mouth.shape_key_add(name='Basis',from_mix=False)
    key = mouth.shape_key_add(name='Jaw follow',from_mix=False)
    q[:,2] -= 7.*(1.-fixed)
    put(key.data,q)
    for frame in range(1,71):
        scene.frame_set(frame)
        key.value = keys['Small smile'].value
        key.keyframe_insert('value',frame=frame)


def lids(scene):
    # Mirror the blink displacement on the wet line and lash cards. The
    # lower lids rise with the smile. A full blink takes over at closure.
    channels = []
    for base in ('Ty for Genesis 9','Genesis 9 Tear','Genesis 9 Eyelashes'):
        ob = scene.objects[base+' Mesh']
        keys = ob.data.shape_keys.key_blocks
        rest = keys['Soft blink'].relative_key
        p = coords(rest.data)
        blink = coords(keys['Soft blink'].data)-p
        arc = coords(keys['Lid arc'].data)-p
        weight = np.where(blink[:,2:3]>0,.76,.092)
        key = ob.shape_key_add(name='Smile lids',from_mix=False)
        key.relative_key = rest
        put(key.data,p+weight*blink+4.*weight*(1.-weight)*arc)
        channels.append(key)
    main = scene.objects['Ty for Genesis 9 Mesh'].data.shape_keys.key_blocks
    for f in range(1,71):
        scene.frame_set(f)
        for key in channels:
            key.value = main['Cheek lift'].value*(1.-main['Soft blink'].value)
            key.keyframe_insert('value',frame=f)


def bounce(scene):
    # Restrict the soft fill to the teeth, deep inside the mouth.
    teeth = bpy.data.materials['Teeth'].node_tree
    add = teeth.nodes.new('ShaderNodeAddShader')
    fill = teeth.nodes.new('ShaderNodeEmission')
    fill.inputs['Color'].default_value = (1.,.82,.65,1.)
    fill.inputs['Strength'].default_value = .205
    surface = teeth.nodes['Material Output'].inputs['Surface']
    teeth.links.new(surface.links[0].from_socket,add.inputs[0])
    teeth.links.new(fill.outputs[0],add.inputs[1])
    teeth.links.new(add.outputs[0],surface)
    window = scene.objects['Small window']
    window.data.energy = 6.


def colour(scene):
    eyes = scene.objects['Genesis 9 Eyes Mesh']
    eyes['iris_color'] = [.046,.018,.007]
    seen = set()
    for side in ['Left','Right']:
        tree = bpy.data.materials['Eye '+side].node_tree
        for node in tree.nodes:
            if not node.name.startswith(('LIE Eye Color','LIE Eye Translucency')):
                continue
            sub = node.node_tree
            if sub in seen:
                continue
            seen.add(sub)
            iris = sub.nodes['Genesis9_Eyes_Iris_10']
            color = iris.outputs['Color']
            targets = [l.to_socket for l in color.links]
            tint = sub.nodes.new('ShaderNodeMixRGB')
            tint.name = 'Brown iris'
            tint.blend_type = 'MULTIPLY'
            tint.inputs[0].default_value = 1.
            tint.inputs[2].default_value = (.59,.32,.17,1.)
            sub.links.new(color,tint.inputs[1])
            for target in targets:
                sub.links.new(tint.outputs[0],target)
    br = scene.objects['Fitted brow strands'].data
    br.materials[0].node_tree.nodes['Principled Hair BSDF'].inputs['Color'].default_value = (.017,.006,.002,1.)
    pos = br.attributes['position'].data
    q = np.empty((len(pos),3),dtype='f')
    pos.foreach_get('vector',q.ravel())
    offset = .001-.0077*np.exp(-((abs(q[:,0])-.05)/.024)**2)
    q[:,2] += offset
    q[:,1] += .18*offset-.0005
    pos.foreach_set('vector',q.ravel())
    br.update_tag()
    body = scene.objects['Ty for Genesis 9 Mesh']
    warmth = body.data.attributes['Skin warmth'].data
    c = np.empty((len(warmth),4),dtype='f')
    warmth.foreach_get('color',c.ravel())
    warmth.foreach_set('color',(1.+.46*(c-1.)).ravel())


def apply(scene):
    from luke_hair import hair
    from luke_clothes import dress
    assert scene.get('third_walk') and not scene.get('luke_walk')
    assert (scene.frame_start,scene.frame_end,scene.render.fps)==(1,186,36)
    scene.frame_set(1)
    hair(scene)
    dress(scene)
    colour(scene)
    smile(scene)
    lids(scene)
    bounce(scene)
    scene['review'] = 'Luke courtyard study | camera smile'
    scene['luke_walk'] = True
    scene.frame_set(1)


if __name__ == '__main__':
    src,dest = (Path(a).resolve() for a in sys.argv[sys.argv.index('--')+1:])
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    assert src.is_file() and src.name=='Junior.blend' and dest.name=='Luke.blend'
    assert not dest.exists()
    bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
    apply(bpy.context.scene)
    dest.parent.mkdir(exist_ok=True,parents=True)
    bpy.context.preferences.filepaths.save_version = 0
    assert not dest.exists()
    bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,relative_remap=True)
