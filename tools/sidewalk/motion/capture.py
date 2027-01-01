"""Build runtime motion curves for SIDEWALK from local BVH files.

The data used in this project was obtained from mocap.cs.cmu.edu.
The database was created with funding from NSF EIA-0196217.
Use the MotionBuilder conversion from github.com/una-dinosauria/cmu-mocap,
data/<3-digit-subject>/<take>.bvh. No download or Unity needed here.
"""
import hashlib
from pathlib import Path
import sys

import numpy as np
from scipy.ndimage import gaussian_filter1d
from scipy.spatial.transform import Rotation

DIGEST = {
    '09_01': '90641ccca814b9d8d59f63576a548bb5612477364462d142a9f741268fbe3b78',
    '16_35': 'd20d54a9ccebd7aaf4aa6c4d7662c4905d47009401895de216a914edecf287be',
    '111_28': 'b44410be23d5895756b97960e0e40e78365f71a00ca4400edec6ea806d1a085d',
    '104_06': 'a3f17ca859b857d97772485c36e3d9d101f8da83b1a63c6daa2c469b45e96034',
    '16_08': '63cf40ddd89cbe348d8a155d40ed4c1a8b77947a6e57b12bc07dcf556a3b2ed0',
    '16_43': 'dd4efb8fe3df03f5a8b76a4d7b78e1f6ddc017dabe63c18d879032450b171fae',
    '113_19': 'b9905657508c47d62242e7736024e274a80ced75be680304c220c4d0b0eb7764'
}


def skeleton(path):
    # Same channel conventions as the earlier walk_capture.py. Discard bind pose.
    raw = path.read_bytes()
    if hashlib.sha256(raw).hexdigest() != DIGEST[path.stem]:
        raise ValueError('Unexpected source ' + path.name)
    head, body = raw.decode('ascii').split('MOTION')
    frames = np.loadtxt(body.strip().splitlines()[2:])[1:]
    i = 3
    stack, points, rotation = [], {}, {}
    for line in head.splitlines():
        part = line.split()
        if not part:
            continue
        if part[0] in ('ROOT', 'JOINT', 'End'):
            name = part[1] if part[0] != 'End' else stack[-1] + 'Tip'
        elif part[0] == '{':
            stack.append(name)
        elif part[0] == '}':
            stack.pop()
        elif part[0] == 'OFFSET':
            if len(stack) == 1:
                points[name] = frames[:, :3]
            else:
                parent = stack[-2]
                points[name] = points[parent] + rotation[parent] @ np.array(part[1:], float)
        elif part[0] == 'CHANNELS':
            assert part[-3:] == ['Zrotation', 'Yrotation', 'Xrotation']
            parent = rotation[stack[-2]] if len(stack) > 1 else np.eye(3)
            rotation[name] = parent @ Rotation.from_euler(
                'ZYX', frames[:, i:i+3], degrees=True).as_matrix()
            i += 3
    assert i == frames.shape[1]
    return {k: gaussian_filter1d(v * .05644444, 2.1, axis=0) for k, v in points.items()}


def signals(d, start, end, heading=0., loop=False):
    # Sample in a travel-aligned reference frame (+X right, +Y up, +Z forward).
    t = np.arange(start, end+1)
    h = np.radians(heading)
    s, c = np.sin(h), np.cos(h)

    def project(raw):
        x, y, z = raw[t].T
        return np.stack((-x*c+z*s, y, x*s+z*c), axis=1)

    hips = project(d['Hips'])
    torso = project(d['Neck1']-d['Hips'])
    shoulders = project(d['RightArm']-d['LeftArm'])
    sway = hips[:, 0] - np.linspace(hips[0, 0], hips[-1, 0], len(t))
    if np.ndim(h):  # Remove the turn's curved travel from the lateral channel.
        sway = hips[:, 0] - gaussian_filter1d(hips[:, 0], 8.)
    out = [sway-sway.mean(), hips[:, 1]-hips[:, 1].mean(),
           np.arctan2(torso[:, 2], torso[:, 1]),
           np.arctan2(torso[:, 0], torso[:, 1]),
           np.arctan2(-shoulders[:, 2], shoulders[:, 0])]
    for side in ('Left', 'Right'):
        for a, b in (('Arm', 'ForeArm'), ('ForeArm', 'Hand')):
            vec = project(d[side+b]-d[side+a])
            out.extend([np.arctan2(vec[:, 2], -vec[:, 1]),
                        vec[:, 0]/np.linalg.norm(vec, axis=1)])
    for side in ('Left', 'Right'):
        ankle = project(d[side+'Foot'])
        foot = project(d[side+'ToeBase']-d[side+'Foot'])
        out.extend([ankle[:, 1], ankle[:, 2]-hips[:, 2],
                    np.arctan2(-foot[:, 1], foot[:, 2])])
    values = np.array(out)
    # Reconcile the take's last few millimetres of tracking drift at the seam.
    if loop:
        x = np.linspace(-1., 1., len(t))
        values -= .5 * (values[:, -1:]-values[:, :1]) * x**5
        values = gaussian_filter1d(values[:, :-1], 1.3, mode='wrap', axis=1)
        values = np.c_[values, values[:, 0]]
    return values


def sample(rows, phase):
    return np.array([np.interp(phase, np.linspace(0, 1, len(r)), r) for r in rows]).T


def build(source):
    take = {key: skeleton(source / (key+'.bvh')) for key in DIGEST}
    u = np.linspace(0., 1., 97)
    # Heel contact of the left foot is phase zero. Run starts at right contact.
    jog = sample(signals(take['16_35'], 3, 99, loop=True), u)
    run = sample(signals(take['09_01'], 40, 128, loop=True), (u+.5) % 1.)
    for clip in (jog, run):
        for y in (13, 16):
            clip[:, y] -= clip[:, y].min()
            clip[:, y+2] -= np.median(clip[clip[:, y] < .013, y+2])
        clip[:, 4] -= clip[:, 4].mean()
    idle = sample(signals(take['111_28'], 145, 1370, -90., True), u)
    start = sample(signals(take['104_06'], 21, 152, 90.), u)
    stop = sample(signals(take['16_08'], 66, 232), u)
    heading = np.interp(np.arange(43, 181), [43, 73, 94, 124, 154, 180],
                        [0., -16., -42., -64., -72., -90.])
    turn = sample(signals(take['16_43'], 43, 180, heading), u)
    ascend = sample(signals(take['113_19'], 56, 144, 180.), u)
    descend = sample(signals(take['113_19'], 423, 512), u)
    for step in (ascend, descend):
        # Vertical trajectory from toe release to settled foot, in step heights.
        step[:, 13] = (step[:, 13]-step[0, 13])/abs(step[-1, 13]-step[0, 13])
    data = np.stack([jog, run, idle, start, stop, turn, ascend, descend])
    assert data.shape == (8, 97, 19) and np.all(np.isfinite(data))
    return b'SDG1' + data.astype('<f4').tobytes()


if __name__ == '__main__':
    source, output = map(Path, sys.argv[1:])
    data = build(source)
    output.write_bytes(data)
    print(len(data), hashlib.sha256(data).hexdigest())
