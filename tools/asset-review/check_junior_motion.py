"""Compare the two private 36 fps walks in a fresh offline Blender process."""
import sys
from pathlib import Path

import bpy
import numpy as np


def points(hair):
    p = np.empty((len(hair.data.points), 3), 'f')
    hair.data.attributes['position'].data.foreach_get('vector', p.ravel())
    return p


def sample(file, revised):
    bpy.ops.wm.open_mainfile(filepath=str(file), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    assert scene['review'].startswith('Junior courtyard study')
    assert ('second_walk' in scene) == revised
    assert scene.render.fps == 36 and scene.frame_end == 186
    rig = scene.objects['Ty for Genesis 9']
    bones = rig.pose.bones
    hair = scene.objects['Junior | Honey blonde']
    if revised:
        keys = [scene.objects[n+' Mesh'].data.shape_keys.key_blocks for n in
                ('Ty for Genesis 9', 'Genesis 9 Tear', 'Genesis 9 Eyelashes')]
        # The loose ends are the only splines with 22 control points.
        lengths = np.array([len(c.points) for c in hair.data.curves])
        tips = lengths.cumsum()[lengths == 22] - 1
        assert len(tips) == 9750
        roots = tips - 21
        base = points(hair)

    route, wrists, gestures, blinks, shifts = [], [], [], [], []
    for f in range(1, 187):
        scene.frame_set(f)
        route.append([np.array(m) for m in (
            scene.camera.matrix_world, rig.matrix_world, bones['hip'].matrix,
            bones['l_foot'].matrix, bones['r_foot'].matrix)])
        wrists.append([tuple((bones[s+'_hand'].head-bones['hip'].head)*rig.scale.x*1000)
                       for s in ('l', 'r')])
        gestures.append([tuple(bones[b].rotation_quaternion) for b in
                         ('head', 'neck1', 'neck2', 'l_eye', 'r_eye')])
        if revised:
            blink = [k['Soft blink'].value for k in keys]
            assert max(blink) == min(blink)
            assert all(abs(k['Lid arc'].value - 4*x*(1-x)) < 1e-5 for k,x in zip(keys,blink))
            if min(blink) > .999:
                blinks.append(f)
            deps = bpy.context.evaluated_depsgraph_get()
            p = points(hair.evaluated_get(deps))
            assert np.max(abs(p[roots]-base[roots])) < 1e-7
            delta = np.mean(p[tips]-base[tips], axis=0)
            shifts.append(delta*1000*hair.matrix_world.to_scale().x)
    if revised:
        assert blinks == [40,41,107,108]
        print('Closed lids at frames', blinks)
        print('Mean tail tip travel, mm in head axes', np.ptp(shifts, axis=0))
        assert np.ptp(shifts, axis=0).min() > 5.
    wrists = np.array(wrists)
    assert np.allclose(wrists[:-62], wrists[62:], atol=.002)
    jerk = np.diff(wrists[:65], n=3, axis=0)
    rms = np.sqrt(np.sum(jerk**2, axis=2).mean(axis=0))
    travel = np.ptp(wrists[:,:,1], axis=0)
    print('Wrist third difference RMS (mm/frame^3), fore-aft travel (mm)', rms, travel)
    return np.array(route), np.array(gestures), rms, travel


def compare(original, revised):
    route, poses, rms, travel = sample(original, False)
    path, turns, softened, swing = sample(revised, True)
    assert np.allclose(path, route, atol=1e-6, rtol=0)
    assert (softened < .75*rms).all() and (swing > .9*travel).all()
    changed = np.linalg.norm(turns-poses, axis=2) > 1e-4
    for start, end in ((10,55), (62,103), (105,163)):
        window = changed[start:end]
        assert window.any(axis=0).all()
        assert window[0,3:].all() and not window[0,:3].any()
        assert not window[-1].any()
    print('PASS. Same camera, hip and feet. Eyes lead three head turns.')


if __name__ == '__main__':
    assert bpy.app.background and not bpy.app.online_access and not bpy.data.filepath
    compare(*(Path(s).resolve() for s in sys.argv[sys.argv.index('--')+1:]))
