"""Static optical comparison with locked skin, studio lights and framing."""
from pathlib import Path
import bpy
import sys
sys.path.insert(0, str(Path(__file__).resolve().parent))
from tutorial_skin import Graph
from mathutils import Matrix, Vector
from math import atan2


import numpy as np

# Matching rings at the lid margin. The right side uses identical winding.
LID = np.array([3239,5160,3228,3456,3227,3226,3222,3220,4528,3221,3223,
                3224,3225,3243,4678,4518,4520,4682,3246,3229,3230,3234,
                3236,4529,3237,3235,3231,3232,3457,3233,5163,3238])
WET = np.array([38,59,27,45,26,25,21,19,51,20,22,23,24,40,55,47,
                49,57,42,28,29,33,35,52,36,34,30,31,46,32,60,37])


def points(ob):
    # x, height and forward depth in millimetres in the fitted Ty-Smile.
    return np.array([(ob.matrix_world @ v.co)[:] for v in ob.data.vertices])[:,[0,2,1]]*[1000,1000,-1000]


def correction(ob, xyz, name):
    if not ob.data.shape_keys:
        ob.shape_key_add(name='Basis')
    key = ob.shape_key_add(name=name, from_mix=False)
    inv = ob.matrix_world.inverted()
    for v,p in zip(key.data, xyz[:,[0,2,1]]*[.001,-.001,.001]):
        v.co = inv @ Vector(p)
    key.value = 1.


def smooth(x):
    t = np.clip(x,0,1)
    return t*t*(3.-2.*t)


def fit(scene):
    # Recover attachment offsets omitted on the fitted Studio followers.
    head, eyes, tear, lashes = [scene.objects[n+' Mesh'] for n in
        ('Ty for Genesis 9','Genesis 9 Eyes','Genesis 9 Tear','Genesis 9 Eyelashes')]
    b,e,t,l = map(points, (head,eyes,tear,lashes))
    assert tuple(map(len,(b,e,t,l))) == (25182,2120,280,2028)
    upper = np.zeros(len(l), dtype=bool)
    shade = np.ones((len(e),4), dtype='f')
    for p in lashes.data.polygons:
        upper[list(p.vertices)] = p.material_index == 1
    for side,offset,shift in ((1,0,0),(-1,11865,140)):
        rim, wet = LID + offset, WET + shift
        assert 2. < (b[rim]-t[wet])[:,1].mean() < 4.3
        # Shape the existing skin into a slightly more relaxed aperture.
        x,z,d = b.T
        w = smooth((side*x-15.7)/12.)*smooth((44.5-side*x)/12.)*smooth((d-78.)/8.)
        border = 1546.9 + .053*(x*side-16.)
        top = w*smooth((z-border)/5.)*smooth((1564.-z)/8.)
        bottom = w*smooth((border-z)/3.)*smooth((z-1537.)/7.)
        b[:,1] += .47*bottom - (2.04 if side==1 else 1.88)*top
        b[:,2] += .28*bottom + .43*top
        # Rotate both optical layers together, then fit the centre to the socket.
        use = side*e[:,0]>0
        centre = np.array([side*30.596,1547.479,77.166])
        target = centre + [-side*.705,2.631,.048]
        view = scene.camera.location*1000
        angle = atan2(view.x-target[0], -view.y-target[2])
        pitch = atan2(target[1]-view.z,-view.y-target[2])
        rotation = np.array(Matrix.Rotation(angle,3,'Y') @ Matrix.Rotation(pitch,3,'X'))
        e[use] = (e[use]-centre) @ rotation.T + target
        # The static study has a fixed gaze. Fall off at the tissue boundary
        # without painting shadow or studio reflections into an iris texture.
        u = e[use,0]*side
        z = e[use,1]
        hi,lo = b[rim[:16]],b[rim[31:15:-1]]
        under = np.interp(u,side*hi[:,0],hi[:,1])-z
        over = z-np.interp(u,side*lo[:,0],lo[:,1])
        corner = smooth((np.abs(u-30.)-5.)/8.)
        shade[use,:3] = (1.-.54*np.exp(-np.maximum(0,under)/2.4)
                         -.20*np.exp(-np.maximum(0,over)/1.6))[:,None]
        shade[use,:3] *= 1.-corner[:,None]*np.array([.12,.265,.29])
        # Fit each attachment using its own rail. Snap tear boundary exactly.
        rail = t[wet].copy()
        delta = b[rim]-rail
        for high, which in ((True,np.arange(16)),(False,np.r_[0,31:15:-1])):
            src = rail[which]
            ids = (l[:,0]*side>0)&(upper==high)
            u = side*l[ids,0]
            def sample(v):
                return np.interp(u,side*src[:,0],v)
            extension = np.maximum(0,l[ids,2]-sample(src[:,2]))
            l[ids] += np.column_stack([sample(v) for v in delta[which].T])
            l[ids,1] += (.58 + .11*extension) if high else (-.10+.08*extension)
            l[ids,2] -= (.34 if high else .25)*extension
        ids = t[:,0]*side>0
        dist = np.linalg.norm(t[ids,None,:]-rail[None,:,:],axis=2)
        weights = (dist+.00001)**-3
        t[ids] += (weights/weights.sum(1,keepdims=True)) @ delta
        assert np.max(np.linalg.norm(t[wet]-b[rim], axis=1)) < .001
    eyes.data.attributes.new('Lid falloff','FLOAT_COLOR','POINT').data.foreach_set('color',shade.ravel())
    for ob,xyz in zip((head,eyes,tear,lashes),(b,e,t,l)):
        correction(ob,xyz,'Relaxed lids' if ob==head else 'Socket fit')
    bpy.context.view_layer.update()


def optics(scene, variant):
    eye = scene.objects['Genesis 9 Eyes Mesh']
    for mod in eye.modifiers:
        if mod.type=='SUBSURF':
            mod.render_levels=2
    for side in ['Left','Right']:
        inner = eye.material_slots['Eye '+side].material
        g = Graph(inner.node_tree)
        tissue = g.make('Attribute','Lid falloff',-909,597)
        tissue.attribute_name = 'Lid falloff'
        for shader in ('DAZ Diffuse','DAZ Subsurface Burley'):
            n = g.t.nodes[shader]
            x,y = n.location
            color = n.inputs['Color'].links[0].from_socket
            tint = g.multiply(color,(.626,.591,.57,1.),'Warm sclera',x-494,y-255)
            g.put(n,'Color',g.multiply(tint,tissue.outputs['Color'],'Lid shading',x-233,y-255))
        for n in list(g.t.nodes):
            if n.type == 'NORMAL_MAP':
                g.put(n, 'Strength', .34)
            if n.type != 'GROUP':
                continue
            if n.name.startswith('DAZ Subsurface'):
                g.put(n, 'Fac', .27)
                g.put(n, 'Scale', .0011)
            if n.name.startswith('DAZ Dual Lobe'):
                g.put(n, 'Fac', .054)
                g.put(n, 'Roughness 2', .48)
        top = eye.material_slots['EyeMoisture '+side+'-1'].material
        g = Graph(top.node_tree)
        wall = next(n for n in g.t.nodes if n.type=='GROUP' and 'Thin Wall' in n.name)
        for n in g.t.nodes:
            if n.type=='NORMAL_MAP':
                g.put(n,'Strength',.018)
        g.put(wall,'Glossy Roughness',.028)
        g.put(wall,'Glossy Color',(.74,.76,.78,1.))
        g.put(wall,'IOR',1.336)
        if variant == 'refract':
            # A separate bulging corneal mesh. Keep its shadow path transparent.
            glass=g.make('BsdfGlass','Cornea',-330,-564)
            g.put(glass,'IOR',1.336)
            g.put(glass,'Roughness',.029)
            clear=g.make('BsdfTransparent','Moisture',-330,-750)
            layer=g.make('MixShader','Tear film',-64,-517)
            g.put(layer,0,.52)
            g.put(layer,1,clear.outputs[0])
            g.put(layer,2,glass.outputs[0])
            path=g.make('LightPath','Light transport',-332,-955)
            out=g.make('MixShader','Transmit light',252,-482)
            g.put(out,0,path.outputs['Is Shadow Ray'])
            g.put(out,1,layer.outputs[0])
            g.put(out,2,clear.outputs[0])
            for n in g.t.nodes:
                if n.type=='OUTPUT_MATERIAL':
                    g.put(n,'Surface',out.outputs[0])
    for mat in scene.objects['Genesis 9 Eyelashes Mesh'].data.materials:
        g = Graph(mat.node_tree)
        c = .153 if 'Lower' in mat.name else .315
        g.t.nodes['Soft lash edge'].color_ramp.elements[-1].color = (c,c,c,1.)
        for n in g.t.nodes:
            if n.type!='GROUP':
                continue
            if n.name=='DAZ Diffuse':
                g.put(n, 'Color', (.018,.009,.005,1.))
            if n.name=='DAZ Glossy':
                g.put(n, 'Fac', .105)
                g.put(n, 'Roughness', .48)


def main():
    root, out, which, mode = sys.argv[sys.argv.index('--')+1:]
    root = Path(root).resolve()
    out = Path(out).resolve()
    assert which in ('base','thin','refract') and mode in ('test','full')
    assert not out.exists() and not out.with_suffix('.blend').exists()
    assert out.suffix=='.png'
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    bpy.ops.wm.open_mainfile(filepath=str(root/'Soft.blend'),load_ui=False,use_scripts=False)
    scene=bpy.context.scene
    assert scene.get('review','').startswith('Genesis 9 stock')
    for key in ('G9 Base Shirt Mesh','G9 Base Shorts Mesh'):
        assert not scene.objects[key].hide_render
    if which!='base':
        optics(scene, which)
        fit(scene)
    scene.render.filepath=str(out)
    if mode=='test':
        r=scene.render
        r.resolution_percentage=156
        r.use_border = r.use_crop_to_border = True
        r.border_min_x, r.border_max_x=.275,.693
        r.border_min_y, r.border_max_y=.545,.684
        scene.cycles.samples=26
    else:
        bpy.ops.wm.save_as_mainfile(filepath=str(out.with_suffix('.blend')),compress=True)
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
