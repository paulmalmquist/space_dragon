"""Soften the existing Junior capture, leaving the route and lower body intact."""
from math import exp, radians
from mathutils import Quaternion


def _smooth(series, sigma, lag=0.):
    # Align quaternion hemispheres against the centre of each circular window.
    offsets = range(-6, 7)
    weights = [exp(-.5*((i+lag)/sigma)**2) for i in offsets]
    result = []
    for i, centre in enumerate(series):
        total = Quaternion((0., 0., 0., 0.))
        for delta, weight in zip(offsets, weights):
            sample = series[(i+delta)%len(series)]
            total += sample * (weight if centre.dot(sample)>=0 else -weight)
        result.append(total.normalized())
    return result


def smooth_arms(scene):
    """Bake a periodic filter across both strides, including the closing key."""
    rig = scene.objects['Ty for Genesis 9']
    fps, period, _ = scene['walk_cycle']
    assert (fps, period, scene.frame_start, scene.frame_end)==(36, 62, 1, 186)
    action = rig.animation_data.action
    if action.get('junior_arms_smoothed'):
        return
    period = int(period)
    frame, sub = scene.frame_current, scene.frame_subframe
    # Sigma and delay in frames at 36 fps. Allow slight palm follow-through.
    settings = {'shoulder': (1.45, 0.), 'upperarm': (1.55, 0.),
                'forearm': (1.65, 0.), 'hand': (1.9, .55)}
    samples = {side+part: [] for side in ('l_', 'r_') for part in settings}
    bones = rig.pose.bones
    for f in range(1, period+1):
        scene.frame_set(f)
        for name, series in samples.items():
            assert bones[name].rotation_mode=='QUATERNION'
            series.append(bones[name].rotation_quaternion.copy())

    for name, series in samples.items():
        side, part = name.split('_')
        bone = bones[name]
        filtered = _smooth(series, *settings[part])
        # Filtering rounds the clearance at the outside seam. A small amount
        # of abduction restores about 2.5 mm of space at the wrist.
        if part=='upperarm':
            outward = Quaternion((0., 0., 1.), radians(.5 if side=='l' else -.5))
            filtered = [q @ outward for q in filtered]
        for i in range(scene.frame_end+1):
            bone.rotation_quaternion = filtered[i%period]
            bone.keyframe_insert('rotation_quaternion', frame=i+1, group=name)
    action['junior_arms_smoothed'] = True
    scene.frame_set(frame, subframe=sub)
