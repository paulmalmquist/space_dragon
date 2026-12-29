"""Fit the five text-authored Tripo V1 figures to the Hum's existing motion rigs.

Run python tools/story/tripo_cast.py from a checkout with the Tripo glTF and
StoryData files. The original SDMs supply only the bind skeleton. Geometry, UVs,
skin weights and head proportions come from the corresponding Tripo model.
"""
import argparse
import json
import struct
from pathlib import Path

import numpy as np

import sdm
import tripo_collar
import tripo_expressions

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'assets/game/characters/tripo-v1'
DATA = ROOT / 'unity/SpaceDragon/StoryData'
CAST = ('paul', 'maria', 'luke', 'luna', 'lyla')
REFLECT = np.array([-1., 1., 1.])  # glTF and the game both face +Z
FINGERS = ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')


def source(name):
    """Read the tightly packed single-skin exports from tools/tripo/characters.py."""
    gltf = json.loads((SOURCE / f'{name}.gltf').read_text(encoding='utf-8'))
    raw = (SOURCE / f'{name}.bin').read_bytes()

    def array(i):
        a = gltf['accessors'][i]
        view = gltf['bufferViews'][a['bufferView']]
        dtype = {5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[a['componentType']]
        width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]
        assert 'byteStride' not in view and view['buffer'] == 0 and 'sparse' not in a
        offset = view.get('byteOffset', 0) + a.get('byteOffset', 0)
        return np.frombuffer(raw, dtype, a['count'] * width, offset).reshape(-1, width)

    primitive, = gltf['meshes'][0]['primitives']
    skin, = gltf['skins']
    attr = primitive['attributes']
    names = [gltf['nodes'][j]['name'].removeprefix('mixamorig:') for j in skin['joints']]
    inverse = array(skin['inverseBindMatrices']).reshape(-1, 4, 4).transpose(0, 2, 1)
    binds = np.linalg.inv(inverse.astype(float))[:, :3, 3] * REFLECT
    points = dict(zip(names, binds))
    v = array(attr['POSITION']).astype(float)
    uv = array(attr['TEXCOORD_0']).copy()
    uv[:, 1] = 1 - uv[:, 1]
    faces = array(primitive['indices']).reshape(-1, 3)[:, [0, 2, 1]].astype(int)
    weights = np.zeros((len(v), len(names)))
    np.add.at(weights, (np.arange(len(v))[:, None], array(attr['JOINTS_0'])), array(attr['WEIGHTS_0']))
    assert np.allclose(weights.sum(axis=1), 1, atol=.0001)
    return dict(source_v=v, v=v * REFLECT, uv=uv, faces=faces, weights=weights), points


def dot(a, b):
    return np.sum(a * b, axis=-1, keepdims=True)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def frame(along, across):
    x = unit(along)
    z = unit(np.cross(x, across))
    return np.stack([x, np.cross(z, x), z], axis=1)


def segment(v, a, b, start, end, reference=np.array([0., 0., 1.])):
    """Fit length and direction without also stretching the limb diameter."""
    p, q = b - a, end - start
    local = (v - a) @ frame(p, reference)
    local[:, 0] *= np.linalg.norm(q) / np.linalg.norm(p)
    return start + local @ frame(q, reference).T


def remap_weights(skeleton, positions, weights):
    mapping = dict(Hips='Pelvis', Spine='Spine', Spine1='Spine1', Spine2='Spine2',
                   Head='Head', HeadTop_End='Head', Neck='Neck')
    for side in ('Left', 'Right'):
        pairs = dict(Shoulder='Clavicle', Arm='UpperArm', ForeArm='Forearm', Hand='Hand',
                     UpLeg='Thigh', Leg='Calf', Foot='Foot', ToeBase='Toe0', Toe_End='Toe0')
        for i, finger in enumerate(FINGERS):
            for phalanx, suffix in enumerate(('', '1', '2', '2'), 1):
                pairs[f'Hand{finger}{phalanx}'] = f'Finger{i}{suffix}'
        mapping.update({side + k: side[0] + ' ' + target for k, target in pairs.items()})
    result = np.zeros((len(weights), len(skeleton['name'])))
    for j, name in enumerate(positions):
        result[:, skeleton['name'].index(mapping[name])] += weights[:, j]
    return result


def fit_hand(v, side, src, dst):
    """Match the wrist, the middle knuckle and the direction across the palm."""
    a, b = side + 'Hand', side[0] + ' '
    wrist, target = src[a], dst[b + 'Hand']
    middle = src[a + 'Middle1'] - wrist
    across = src[a + 'Index1'] - src[a + 'Pinky1']
    to = dst[b + 'Finger2'] - target
    span = dst[b + 'Finger1'] - dst[b + 'Finger4']
    # The rigged hand can include part of the sleeve. Use a separate length
    # scale beyond the knuckles to leave the fingers long enough to grip.
    length = np.linalg.norm(middle)
    finger_length = np.linalg.norm(src[a + 'Middle4'] - src[a + 'Middle1'])
    tip = dst[b + 'Finger22'] - dst[b + 'Finger2']

    def align(points):
        local = (points - wrist) @ frame(middle, across)
        distal = np.maximum(0, local[:, 0] - length)
        local[:, 0] = (local[:, 0] - distal) * np.linalg.norm(to) / length
        local[:, 0] += distal * np.linalg.norm(tip) * 1.30 / finger_length
        local[:, 1:] *= np.clip(np.linalg.norm(span) / np.linalg.norm(across), .78, 1.12)
        return target + local @ frame(to, span).T

    fitted = align(v)
    # Each knuckle and bend should fall close to the animated pivot. Distribute
    # the residuals smoothly across the hand instead of scaling separate fingers.
    source_joints = [src[a + finger + str(j)] for finger in FINGERS for j in (1, 2, 3)]
    joints = np.array([dst[b + f'Finger{i}' + suffix] for i in range(5) for suffix in ('', '1', '2')])
    knots = align(np.array(source_joints))
    scale = .42 * np.linalg.norm(to)

    def basis(points):
        return np.exp(-.5 * np.square((points[:, None] - knots) / scale).sum(axis=2))

    near = np.linalg.norm(fitted - target, axis=1) < 3 * np.linalg.norm(to)
    offsets = np.linalg.solve(basis(knots) + .08 * np.eye(len(knots)), joints - knots)
    fitted[near] += basis(fitted[near]) @ offsets
    return fitted


def fit_forearm(v, elbow, wrist, knuckles, e, h, span, hand):
    """Turn the sleeve along its length, avoiding a twist at the elbow joint."""
    reference = np.array([0., 0., 1.])
    rest = frame(wrist - elbow, reference)
    target = frame(h - e, reference)
    _, y, z = knuckles @ rest
    _, ty, tz = span @ target
    roll = np.arctan2(tz * y - ty * z, ty * y + tz * z)
    local = (v - elbow) @ rest
    t = local[:, 0] / np.linalg.norm(wrist - elbow)
    angle = roll * smooth((t - .05) / .83)
    c, s = np.cos(angle), np.sin(angle)
    x, y, z = local.T
    offset = np.stack([t * np.linalg.norm(h - e), y * c - z * s, y * s + z * c], axis=1)
    forearm = e + offset @ target.T
    return forearm + smooth((t[:, None] - .68) / .32) * (hand - forearm)


def fit(mesh, src, skeleton, name):
    dst = {name: world[:3, 3] for name, world in zip(skeleton['name'], skeleton['world'])}
    w = remap_weights(skeleton, src, mesh['weights'])
    mesh['weights'] = w
    v = mesh['v']

    def influence(*groups):
        return w[:, [skeleton['name'].index(k) for k in groups]].sum(axis=1, keepdims=True)

    # Keep the natural torso silhouette between paired shoulder and hip anchors.
    def center(left, right):
        return (left + right) / 2

    hip = center(src['LeftUpLeg'], src['RightUpLeg'])
    shoulder = center(src['LeftArm'], src['RightArm'])
    to = center(dst['L UpperArm'], dst['R UpperArm'])
    t = (v[:, 1:2] - hip[1]) / (shoulder[1] - hip[1])
    body = v + (1 - t) * (dst['Pelvis'] - hip) + t * (to - shoulder)
    # Fit the face as a rigid unit, including hair. Align the iris midpoint
    # without stretching the distances between the mouth and the eyes.
    eyes = np.array(tripo_expressions.FEATURES[name][:2]) * REFLECT / 1000
    target = center(dst['LEye'], dst['REye'])
    scale = np.clip(np.linalg.norm(dst['LEye'] - dst['REye']) / np.linalg.norm(eyes[0] - eyes[1]), .85, 1)
    head = target + scale * (v - eyes.mean(axis=0))
    neck = smooth((v[:, 1:2] - shoulder[1]) / (src['Head'][1] - shoulder[1]))
    head_weight = np.maximum(influence('Head'), neck)
    body += head_weight * (head - body)
    result = body.copy()

    for side in ('Left', 'Right'):
        b = side[0] + ' '
        arm, elbow, wrist = (src[side + key] for key in ('Arm', 'ForeArm', 'Hand'))
        a, e, h = (dst[b + key] for key in ('UpperArm', 'Forearm', 'Hand'))
        upper = segment(v, arm, elbow, a, e)
        knuckles = src[side + 'HandIndex1'] - src[side + 'HandPinky1']
        span = dst[b + 'Finger1'] - dst[b + 'Finger4']
        hand = fit_hand(v, side, src, dst)
        forearm = fit_forearm(v, elbow, wrist, knuckles, e, h, span, hand)
        result += influence(b + 'UpperArm') * (upper - body)
        result += influence(b + 'Forearm') * (forearm - body)
        fingers = [n for n in skeleton['name'] if n.startswith(b + 'Finger')]
        result += influence(b + 'Hand', *fingers) * (hand - body)

        thigh, knee, ankle = (src[side + key] for key in ('UpLeg', 'Leg', 'Foot'))
        u, k, f = (dst[b + key] for key in ('Thigh', 'Calf', 'Foot'))
        leg = segment(v, thigh, knee, u, k)
        shin = segment(v, knee, ankle, k, f)
        # A yaw-only correction keeps the shoe sole flat.
        toe = src[side + 'ToeBase'] - ankle
        target = dst[b + 'Toe0'] - f
        up = np.array([0., 1., 0.])
        shoe = f + (v - ankle) @ frame(up, toe) @ frame(up, target).T
        shoe[:, 1] = v[:, 1] * f[1] / ankle[1]
        result += influence(b + 'Thigh') * (leg - body)
        result += influence(b + 'Calf') * (shin - body)
        result += influence(b + 'Foot', b + 'Toe0') * (shoe - body)

    for sign in (-1, 1):
        below = (sign * result[:, 0] > 0) & (result[:, 1] < dst['R Foot'][1])
        result[below, 1] -= result[below, 1].min() * (1 - smooth(result[below, 1] / dst['R Foot'][1]))
    mesh['v'] = result


def surface(mesh):
    """Area-weighted normals across UV seams and tangents on each UV island."""
    v, uv, faces = mesh['v'], mesh['uv'], mesh['faces']
    i, j, k = faces.T
    a, b = v[j] - v[i], v[k] - v[i]
    du, dv = uv[j] - uv[i], uv[k] - uv[i]
    det = du[:, 0] * dv[:, 1] - du[:, 1] * dv[:, 0]
    sign = np.where(det >= 0, 1, -1)[:, None]
    x = (a * dv[:, 1:] - b * du[:, 1:]) * sign
    y = (b * du[:, :1] - a * dv[:, :1]) * sign
    normal = np.cross(a, b)
    n, t, b = (np.zeros_like(v) for _ in range(3))
    for column in faces.T:
        np.add.at(n, column, normal)
        np.add.at(t, column, x)
        np.add.at(b, column, y)
    _, weld = np.unique(np.round(v, 6), axis=0, return_inverse=True)
    weld = weld.ravel()
    combined = np.zeros_like(n)
    np.add.at(combined, weld, n)
    n = unit(combined[weld])
    t = unit(t - n * dot(t, n))
    sign = np.where(dot(np.cross(n, t), b) < 0, -1, 1)
    return np.c_[n, np.zeros(len(v))], np.c_[t, sign]


def fit_collar(name, skeleton, mesh):
    """Keep hair and skin above the existing suit's sloping ring on the head."""
    neck, head = [skeleton['name'].index(k) for k in ('Neck', 'Head')]
    base, top = [skeleton['world'][i][:3, 3] for i in (neck, head)]
    # Match the coordinate frame in suit.py. Local measurements are in
    # adult millimetres, converted using each actor's neck length.
    center = .55 * base + .45 * top
    scale = np.linalg.norm(top - base) / 67
    local = (mesh['v'] - center) / scale
    x, y, z = local.T
    height = y + 30 - .22 * z
    radius = np.hypot(x, z)
    faces = mesh['faces']
    keep = mesh['weights'][:, [neck, head]].sum(axis=1)[faces].mean(axis=1) > .45
    # The neck extends higher at the nape. The long hair and pigtails are
    # weighted partly to the shoulders but should survive the suit reveal.
    fx, fy, fz = local[faces].mean(axis=1).T
    above = fy + 30 - .22 * fz > -4 + 69 * smooth((12 - fz) / 64)
    if name == 'maria':
        above |= np.hypot(fx, fz) > 74
    keep &= above
    if name == 'lyla':
        keep |= (fy > -3) & (np.abs(fx) > 135) & (fz < -14)
    # Ease the wider collars into the existing undersuit below the jaw.
    taper = {'paul': .16, 'maria': .08, 'luke': .13}.get(name, 0)
    neck_band = smooth((100 - radius) / 24) * smooth((height + 20) / 40) * smooth((76 - height) / 37)
    mesh['v'][:, [0, 2]] -= local[:, [0, 2]] * (scale * taper * neck_band[:, None])
    return keep


def serialize(name, skeleton, mesh, shapes):
    def text(s):
        b = s.encode('ascii')
        return struct.pack('<B', len(b)) + b

    def packed(vec):
        return np.rint(np.clip(vec, -1, 1) * 127).astype('i1').tobytes()

    keep = fit_collar(name, skeleton, mesh)
    keep = tripo_collar.seal(name, skeleton, mesh, shapes, keep)
    v, weights, faces = mesh['v'], mesh['weights'], mesh['faces']
    assert len(v) < 65536 and np.all(np.isfinite(v))
    assert faces.min() >= 0 and faces.max() < len(v)
    assert np.allclose(weights.sum(axis=1), 1, atol=.001)
    indices = np.argsort(-weights, axis=1, kind='stable')[:, :4]
    amount = np.take_along_axis(weights, indices, axis=1)
    amount = np.rint(255 * amount / amount.sum(axis=1, keepdims=True)).astype(int)
    amount[:, 0] += 255 - amount.sum(axis=1)
    n, t = surface(mesh)
    bones = skeleton['bones']
    out = [b'SDM3', struct.pack('<i', len(bones))]
    for name, parent, at, turn in bones:
        out += [text(name), struct.pack('<h7f', parent, *at, *turn)]
    out += [struct.pack('<ii', len(v), 2), v.astype('<f4').tobytes(), packed(n), packed(t),
            mesh['uv'].astype('<f4').tobytes(), indices.astype('u1').tobytes(), amount.astype('u1').tobytes()]
    for label, subset in [('body', faces[~keep]), ('head', faces[keep])]:
        out += [text(label), struct.pack('<i', subset.size), subset.astype('<u2').tobytes()]
    out.append(struct.pack('<i', len(shapes)))
    for label, offsets in shapes.items():
        assert offsets.shape == v.shape and np.all(np.isfinite(offsets))
        moved = np.flatnonzero(np.linalg.norm(offsets, axis=1) > .00002)
        out += [text(label), struct.pack('<i', len(moved)), moved.astype('<u2').tobytes(),
                offsets[moved].astype('<f4').tobytes()]
    return b''.join(out)


def convert(name, output, expressions):
    base = 'luna' if name == 'lyla' else name
    skeleton = sdm.read(DATA / (base + '.sdm'))
    mesh, src = source(name)
    fit(mesh, src, skeleton, name)
    shapes = {}
    if expressions:
        tripo_expressions.prepare(name, mesh)
        shapes = tripo_expressions.shapes(name, mesh['v'], mesh['source_v'], **mesh.get('face_params', {}))
    target = output / f'tripo_{name}.sdm'
    content = serialize(name, skeleton, mesh, shapes)
    target.write_bytes(content)
    print(f"{name}: {len(mesh['v'])} vertices, {len(mesh['faces'])} triangles, "
          f"{len(shapes)} shapes, {len(content)} bytes")


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, default=DATA)
    parser.add_argument('--no-expressions', action='store_true')
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for character in CAST:
        convert(character, args.output, not args.no_expressions)
