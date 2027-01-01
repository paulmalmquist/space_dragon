"""A small closed-mouth smile in the first camera glance of the private walk."""
from pathlib import Path
import sys
from math import radians

import bpy
import numpy as np
from mathutils import Matrix, Vector


def ease(t):
    t = np.clip(t, 0., 1.)
    return t*t*(3.-2.*t)


def expression(scene):
    body = scene.objects['Ty for Genesis 9 Mesh']
    keys = body.data.shape_keys.key_blocks
    rest = keys['Relaxed lids']
    assert rest.value == 1. and 'Soft blink' in keys
    p = np.array([v.co[:] for v in rest.data])*1000.
    x, y, z = p.T
    u = abs(x)
    # Fall off before the back of the mouth, eyes and lower jaw. Work in
    # fitted rest space so both lips share the same displacement at the seam.
    region = ease((-y-64)/34)*ease((z-1455)/28)*ease((1574-z)/26)
    def patch(cx, cz, w, h):
        return np.exp(-((u-cx)/w)**2-((z-cz)/h)**2)*region
    corner = patch(31,1508,21,20)*ease(u/23)
    lip = patch(16,1506,31,19)*np.tanh(x/22)
    cheek = patch(53,1540,30,26)
    crease = patch(37,1509,9,10)
    sign = np.tanh(x/18)
    # The previous sculpt already has lifted corners. Soften the two dimples
    # and bring the outer lip in slightly to make the resting expression.
    relaxed = np.stack((-2.6*lip, -3.6*corner-1.9*crease,
                        -5.*corner-.65*cheek), axis=1)
    curl = (10.9*corner*(1+.045*sign)-2.3*patch(16,1507,10,13)
            + .8*patch(0,1500,14,13))
    lift = np.stack((5.9*lip, 5.1*corner+2.55*crease, curl), axis=1)
    cheeks = np.stack((1.4*sign*cheek, -2.25*cheek, 3.9*cheek), axis=1)
    def shape(label, delta, relative=rest):
        assert label not in keys
        key = body.shape_key_add(name=label, from_mix=False)
        key.relative_key = relative
        key.data.foreach_set('co', np.ascontiguousarray(.001*(p+delta), dtype='f').ravel())
        return key
    neutral = shape('Neutral mouth', relaxed)
    neutral.value = 1.
    smile = shape('Small smile', relaxed+lift, neutral)
    cheek = shape('Cheek lift', relaxed+cheeks, neutral)
    # Eyes start at 10 and the head follows at 12. Let recognition precede
    # the smile, then let the cheeks soften just after the lips.
    for f in range(1, 71):
        smile.value = ease((f-14)/16)*ease((65-f)/26)
        cheek.value = ease((f-16)/17)*ease((69-f)/29)
        for key in (smile, cheek):
            key.keyframe_insert('value',frame=f)


def eye_contact(scene):
    """Bring the first glance down to the lens, which is below eye level."""
    eyes = [scene.objects['Ty for Genesis 9'].pose.bones[s+'_eye'] for s in ('l','r')]
    old = []
    for f in range(10,44):
        scene.frame_set(f)
        old.append([b.rotation_quaternion.copy() for b in eyes])
    for f,pair in enumerate(old,10):
        t = ease((f-10)/5)*ease((43-f)/5)
        for bone,prior in zip(eyes,pair):
            basis = bone.bone.matrix_local.to_3x3()
            aim = Matrix.Rotation(radians(-3.*t),3,'Z') @ Matrix.Rotation(radians(9.*t),3,'X')
            bone.rotation_quaternion = prior @ (basis.transposed() @ aim @ basis).to_quaternion()
            bone.keyframe_insert('rotation_quaternion',frame=f,group=bone.name)


def frame_expression(scene):
    # The same camera transform and path. Pull back along the existing
    # composition, maintaining the headroom as the lens widens.
    lens = scene.camera.data
    assert lens.sensor_fit == 'VERTICAL' and not lens.animation_data
    focal = lens.lens
    for frame in range(1, 114):
        t = np.clip((frame-48.)/64., 0., 1.)
        zoom = 2.05*(1.-t**3*(10.+t*(-15.+6.*t)))
        lens.lens = focal*(1.+zoom)
        lens.shift_y = .428*zoom
        for field in ('lens','shift_y'):
            lens.keyframe_insert(field, frame=frame)


def apply(scene):
    assert scene.get('second_walk') and 'third_walk' not in scene
    assert scene.render.fps == 36 and (scene.frame_start,scene.frame_end) == (1,186)
    scene.frame_set(1)
    expression(scene)
    eye_contact(scene)
    # At the tighter angle the large catchlight can obscure the pupils.
    window = scene.objects['Small window']
    window.data.energy = 5.
    window.location = (-.78, -.91, 1.62)
    window.rotation_euler = (Vector((0.,0.,1.))-window.location).to_track_quat('-Z','Y').to_euler()
    frame_expression(scene)
    scene['third_walk'] = 'Neutral, first-glance smile, then release. Same walking motion.'
    scene.frame_set(1)


if __name__ == '__main__':
    src, dest = (Path(a).resolve() for a in sys.argv[sys.argv.index('--')+1:])
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    assert src.is_file() and src.name == dest.name == 'Junior.blend' and not dest.exists()
    bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
    apply(bpy.context.scene)
    dest.parent.mkdir(exist_ok=True, parents=True)
    bpy.context.preferences.filepaths.save_version = 0
    assert not dest.exists()
    bpy.ops.wm.save_as_mainfile(filepath=str(dest), compress=True, relative_remap=True)
