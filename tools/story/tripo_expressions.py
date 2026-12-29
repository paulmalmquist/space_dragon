"""Story expressions for the five Tripo v1 skins.

The source heads have a continuous surface and painted eyes. Cut the lip line
before skin export and add two rows of vertices at each eyelid. This keeps the
painted skin attached to the corresponding lip or lid as the rig moves it.
Lengths below are millimetres in the original +Z-facing glTF rest pose.
"""

import numpy as np


# Two iris centres, lid half-height, mouth (centre, half-width, slope), then
# an unobtrusive dark texel patch in the character's 2048 square colour map.
# Points measured on frontal renders of the game's five generic models.
FEATURES = {
    'paul':  ((-32, 1671, 96), (37, 1670, 93), 6, (2, 1598.6, 114, 29, 0), (872, 45)),
    'maria': ((-26, 1568, 73), (42, 1568, 66), 8, (7, 1500.1, 86, 24, -.015), (379, 1190)),
    'luke':  ((-28, 1098, 61), (28, 1098, 60), 6, (1, 1041, 73, 22, .015), (2023, 846)),
    'luna':  ((-27, 775, 125), (29, 775, 124), 6, (0, 723.45, 131, 21, 0), (488, 91)),
    'lyla':  ((-24, 846, 70), (24, 847, 69), 5, (1, 799.7, 79, 19, .04), (1745, 54)),
}

# Small regions of the same atlas for the two softly lit edges of the mouth.
# Each pair gives the upper teeth and the reflected light on the lower lip.
RIM = {
    'paul': ((405, 751), (1736, 599)),
    'maria': ((1065, 1042), (1600, 1908)),
    'luke': ((459, 261), (1474, 134)),
    'luna': ((1766, 1477), (1018, 1594)),
    'lyla': ((963, 1416), (85, 382)),
}

# Lip separation, width change at each corner and protrusion at full weight.
# Labels and units follow the existing SDM3 and StoryVoice animation contract.
VISEMES = {
    'PP': (0, -1.2, 2), 'FF': (2, 1, -1), 'TH': (4, 1, 1),
    'DD': (5, 1, 0), 'KK': (7, 0, 0), 'CH': (4, -3, 3),
    'SS': (2, 2, 0), 'NN': (3, 1, 0), 'RR': (4, -2, 2),
    'aa': (14, 1, 0), 'E': (7, 3, 0), 'I': (4, 3, 0),
    'O': (10, -5, 4), 'U': (4, -6, 5),
    'jaw': (12, 0, 0), 'funnel': (4, -5, 4),
}


def prepare(name, mesh):
    """Interpolate all four bone/geometry streams at each new edge crossing."""
    left, right, lid, mouth, swatch = FEATURES[name]
    keys = ('source_v', 'v', 'uv', 'weights')
    mesh['face_params'] = {'seams': []}
    for eye in (left, right):
        for y in (-lid, lid):
            _cut(mesh, keys, eye[0], eye[1] + y, eye[2], 22, 0, None)
    teeth, lip = RIM[name]
    _cut(mesh, keys, *mouth, (teeth, swatch, lip))
    mesh['face_params']['faces'] = mesh['faces']


def _cut(mesh, keys, cx, cy, cz, radius, slope, swatch):
    v = mesh['source_v'] * 1000
    x = v[:, 0] - cx
    h = v[:, 1] - cy - x * slope
    faces = mesh['faces']
    # Only the front of the face. Keep the source winding in both halves.
    active = ((h[faces].min(1) < 0) & (h[faces].max(1) >= 0) &
              (x[faces].min(1) < radius) & (x[faces].max(1) > -radius) &
              (v[faces, 2].min(1) > cz - 32))
    new = {key: [] for key in keys}
    cut = {}
    tris = []

    def vertex(a, b, side):
        if a > b:
            a, b = b, a
        edge = (a, b, side if swatch else 0)
        if edge not in cut:
            cut[edge] = len(v) + len(cut)
            t = h[a] / (h[a] - h[b])
            for key in keys:
                arr = mesh[key]
                value = arr[a] + t * (arr[b] - arr[a])
                new[key].append(value)
            dx = x[a] + t * (x[b] - x[a])
            if abs(dx) >= radius:
                mesh['face_params']['seams'].append((cut[edge], a, b, t))
            if swatch:
                # Separate upper and lower control rows by a hair at rest.
                gap = side * .00013 * max(0, 1 - (dx / radius)**2)
                new['source_v'][-1][1] += gap
                new['v'][-1][1] += gap
        return cut[edge]

    # Position and deform the inside of the mouth from its exact rim, even
    # at UV seams. Keep the narrow light bands away from the corners.
    inside = []

    def strip(edge, row):
        upper, lower = vertex(*edge, 1), vertex(*edge, -1)
        iu, il = upper - len(v), lower - len(v)
        r = (new['source_v'][iu][0] * 1000 - cx) / radius
        if abs(r) >= 1:
            row = row // 2 * 2
        key = (upper, row)
        if key not in cut:
            cut[key] = len(v) + len(cut)
            middle = _fade(abs(r), .35, .98) * .7 + .3
            fraction = (0, .18 * middle, .18 * middle, 1 - .2 * middle, 1 - .2 * middle, 1)[row]
            for k in keys:
                new[k].append(new[k][iu] * (1 - fraction) + new[k][il] * fraction)
            u, w = swatch[row // 2]
            new['uv'][-1] = ((u + r * 4) / 2048, 1 - (w + (row % 2) * 6 - 3) / 2048)
            inside.append((cut[key], upper, lower, fraction))
        return cut[key]

    for tri in faces[active]:
        crossings = []
        for side in (1, -1):
            ring = []
            for i, a in enumerate(tri):
                b = tri[(i + 1) % 3]
                keep = (h[a] >= 0) == (side > 0)
                if keep:
                    ring.append(a)
                if keep != ((h[b] >= 0) == (side > 0)):
                    ring.append(vertex(a, b, side))
                    if side == 1:
                        crossings.append((a, b))
            for i in range(1, len(ring) - 1):
                tris.append((ring[0], ring[i], ring[i + 1]))
        if swatch:
            # The inside strip has its own UVs and normals. Its position and
            # skinning coincide with the rim so the opening never tears.
            a, b = crossings
            if h[a[0]] < 0:
                a, b = b, a
            if all(abs(new['source_v'][vertex(*edge, 1) - len(v)][0] * 1000 - cx) >= radius
                   for edge in crossings):
                continue
            for row in (0, 2, 4):
                u, v1 = strip(a, row), strip(b, row)
                l, v2 = strip(a, row + 1), strip(b, row + 1)
                if u != l:
                    tris.append((v1, u, l))
                if v1 != v2:
                    tris.append((v1, l, v2))
    for key in keys:
        mesh[key] = np.concatenate((mesh[key], np.asarray(new[key], dtype=mesh[key].dtype)))
    mesh['faces'] = np.concatenate((faces[~active], np.asarray(tris, dtype=faces.dtype)))
    if inside:
        mesh['face_params']['inside'] = inside


def _fade(d, inner, outer):
    t = np.clip((d - inner) / (outer - inner), 0., 1.)
    return 1 - t * t * (3 - 2 * t)


def shapes(name, v, source_v, seams, inside, faces):
    """Return named vertex deltas in Unity metres, after retargeting."""
    left, right, lid, mouth, _ = FEATURES[name]
    cx, cy, cz, width, slope = mouth
    # Fit the conversion of the head alone. This includes the change of
    # handedness, any anatomical scale adjustment and the new rest angle.
    mm = np.asarray(source_v, dtype=float) * 1000
    mask = ((abs(mm[:, 0] - cx) < 68) & (mm[:, 1] > cy - 68) &
            (mm[:, 1] < left[1] + 44) & (mm[:, 2] > cz - 62))
    local = mm[mask]
    transform = np.linalg.lstsq(np.c_[local, np.ones(len(local))], v[mask], rcond=None)[0][:3]
    result = {}
    # The original triangulation is irregular. Where an eyelid closes or a
    # cheek lifts, retain a small positive projected area for every triangle.
    # Apply the same correction to both sides of a split texture seam.
    patch = faces[mask[faces].all(1)]
    points, inverse = np.unique(np.round(v[mask], 8), axis=0, return_inverse=True)
    _, first = np.unique(inverse, return_index=True)
    index = np.zeros(len(v), dtype=int)
    index[mask] = inverse.ravel()
    patch = index[patch]
    a, b, c = points[patch].transpose(1, 0, 2)
    normal = np.cross(b - a, c - a)
    area = np.linalg.norm(normal, axis=1)
    normal /= np.maximum(area[:, None], 1e-15)

    def control(delta):
        position = points + delta[mask][first]
        for _ in range(12):
            a, b, c = position[patch].transpose(1, 0, 2)
            lost = area * .04 - (np.cross(b - a, c - a) * normal).sum(axis=1)
            bad = lost > 1e-12
            if not bad.any():
                break
            edges = np.stack([b[bad] - c[bad], c[bad] - a[bad], a[bad] - b[bad]], axis=1)
            grad = np.cross(edges, normal[bad, None])
            gain = lost[bad] / np.maximum((grad**2).sum(axis=(1, 2)), 1e-15)
            np.add.at(position, patch[bad], grad * gain[:, None, None])
        delta[mask] = (position - points)[index[mask]]
    interpolation = []
    for links in (seams, inside):
        links = np.asarray(links)
        interpolation.append((*links[:, :3].astype(int).T, links[:, 3:]))

    def add(label, dx=0., dy=0., dz=0.):
        delta = np.zeros_like(v)
        delta[mask] = np.stack(np.broadcast_arrays(dx, dy, dz), axis=1) @ transform
        for dest, up, low, t in interpolation:
            delta[dest] = delta[up] * (1 - t) + delta[low] * t
        control(delta)
        result[label] = delta

    x, y, z = local.T
    wide = np.zeros(len(x))
    brow = np.zeros(len(x))
    inner_brow = np.zeros(len(x))
    for eye, label in ((left, 'blinkR'), (right, 'blinkL')):
        ex, ey, ez = eye
        a, b = x - ex, y - ey
        front = _fade(abs(z - ez), 16, 28)
        across = _fade(abs(a), 12, 26) * front
        # The upper lid travels further. Compress the iris to a thin crease
        # without turning its triangles inside out.
        closure = np.clip(b, -lid, lid) + .24 * lid - .002 * a**2
        add(label, dy=-.89 * closure * across * _fade(abs(b), lid, lid + 7))
        wide += .22 * np.clip(b, -lid, lid) * across * _fade(abs(b), lid, lid + 12)
        arch = _fade(abs(a), 13, 27) * _fade(abs(b - 16), 3, 12) * front
        brow += arch
        inner_brow += arch * _fade(abs(x - cx), 14, 45)
    add('wide', dy=wide + 1.4 * brow)
    add('squint', dy=-.53 * wide - 1.1 * brow)
    add('browUp', dy=4 * brow)
    add('browDown', dy=-3 * brow)
    add('browSad', dy=4 * inner_brow - brow)

    dx = x - cx
    h = y - cy - slope * dx
    front = _fade(abs(z - cz), 20, 45)
    lips = _fade(abs(dx), 0, 1.65 * width) * _fade(abs(h), 4, 20) * front
    corners = _fade(abs(abs(dx) - .9 * width), 2, width) * _fade(abs(h), 4, 22) * front
    add('smile', 2 * np.sign(dx) * corners, 4.7 * corners, -1.2 * corners)
    add('frown', dy=-3.5 * corners)
    # Taper the opening to zero at the corners. Move the chin with the lower
    # lip while the upper lip is anchored near the nose.
    aperture = np.maximum(0, 1 - (dx / width)**2)**1.35
    jaw = _fade(abs(dx), .45 * width, width * 2) * _fade(-h, width, 2.3 * width)
    lower = .84 * aperture * _fade(-h, 2, 22) + .54 * jaw * (1 - _fade(-h, 2, 22))
    opening = np.where(h < 0, -lower, .16 * aperture * _fade(h, 1, 14)) * front
    for label, (gap, spread, forward) in VISEMES.items():
        amount = min(1., width / 26)
        add(label, spread * amount * dx / width * lips * 1.85, gap * amount * opening,
            forward * amount * lips + gap * amount * np.minimum(0, opening) * .2)
    return result
