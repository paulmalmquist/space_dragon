"""Fit a curved, blinking eye surface to each KINSHIP eye socket, in millimetres."""
import numpy as np


def surface(points, faces, u, v):
    """Depth under each sample on the projection of the actual facial triangles."""
    a, b, c = points[faces].transpose(1, 0, 2)
    basis = np.stack([b[:, :2] - a[:, :2], c[:, :2] - a[:, :2]], axis=-1)
    valid = np.abs(np.linalg.det(basis)) > 1e-5
    sample = np.stack([u, v], axis=1)
    offset = sample[:, None] - a[valid, :2]
    bc = np.einsum('tij,ptj->pti', np.linalg.inv(basis[valid]), offset)
    abc = np.concatenate([1 - bc.sum(axis=2, keepdims=True), bc], axis=2)
    depth = (abc * points[faces[valid], 2]).sum(axis=2)
    depth[abc.min(axis=2) < -1.e-5] = -np.inf
    z = depth.max(axis=1)
    if not np.isfinite(z).all():
        raise ValueError("Open eye socket")
    return z


def fit_eyes(name, face, head, shapes):
    # Replace the tiny, flat pupil and glint fans with continuous shaded eyes.
    # The original fans locate each iris and give the scale of this head.
    triangles = head.reshape(-1, 3)
    start = len(face[0]) - 1220
    fan = (np.arange(64) // 16 * 17 + start)
    expected = np.stack([fan, fan + (np.arange(64) + 1) % 16 + 1,
                         fan + np.arange(64) % 16 + 1], axis=1)
    if not np.array_equal(triangles[-2240:-2176], expected):
        raise ValueError(f"Unknown eye topology for {name}")
    body = np.concatenate((triangles[:-2240], triangles[-2176:]))
    # These operators do not speak. In the source the closed mouth exposes
    # single bright teeth texels on a subpixel strip. Keep the seam in the
    # same atlas shadow as the mouth interior until a speech rig is needed.
    rim = {'paul': ((405, 751), (1736, 599)), 'maria': ((1065, 1042), (1600, 1908)),
           'luke': ((459, 261), (1474, 134)), 'luna': ((1766, 1477), (1018, 1594)),
           'lyla': ((963, 1416), (85, 382))}
    texels = face[3][:start] * [2048, -2048] + [0, 2048]
    for sample in rim[name]:
        match = np.flatnonzero((np.abs(texels - sample) <= [4.1, 3.1]).all(axis=1))
        if not len(match) or match.min() < start - 620:
            raise ValueError("Unexpected mouth strip")
        face[3][match] += face[3][start] - np.array([sample[0]/2048, 1-sample[1]/2048])
    eyes = []
    nx, ny = 33, 17
    grid = np.arange(ny * nx).reshape(ny, nx)
    base = grid[:-1, :-1].ravel()
    quads = np.stack([base, base+1, base+nx, base+nx, base+1, base+nx+1], axis=1)
    for side, blink in enumerate(('blinkR', 'blinkL')):
        pupil = start + side * 34
        centre = face[0][pupil].copy()
        sign = np.sign(centre[0])
        scale = abs(face[0][pupil+1, 0]-centre[0]) / 2.7
        local = (face[0].astype(float) - centre) / scale
        nearby = (np.abs(local) < [27, 21, 24]).all(axis=1)
        patch = body[nearby[body].all(axis=1)]
        along, row = (arr.ravel() for arr in np.meshgrid(np.linspace(-.997, .997, nx),
                            np.r_[-1.09, -1.01, np.linspace(-1., 1., ny-4), 1.01, 1.22]))
        # Slightly raised outer corners, longer travel on the upper lid.
        width = 13.2 if name in ('paul', 'maria') else 12.05
        x = along * width
        outer = along * sign
        arch = (1 - along**2)**.78
        half = {'paul': 3.74, 'maria': 4.65}.get(name, 4.05)
        y = 1.02 * outer - .45 + arch * (row * half - .53 - .45 * outer)
        z = surface(local, patch, x, y)
        relief = arch * np.maximum(0, 1 - row**2)
        z += np.where(np.abs(row)>1, .14, 0) * arch
        point = np.stack([x, y, z + .48 + 1.25 * relief], axis=1)
        normal = np.stack([x * .043 + sign * .115, y * .068, np.ones_like(x)], axis=1)
        normal /= np.linalg.norm(normal, axis=1, keepdims=True)
        # 64 by 20 mm texture window. Gaze travels over the cornea, leaving
        # the surrounding skin and lid corners still.
        uv = np.stack([x/64 + .5, y/20 + .5], axis=1)
        # A fine upper lash line and reflected light on the lower lid
        # share the blink deformation and sample the two outer margins.
        uv[row > 1., 0] = .914
        uv[row < -1., 0] = .086
        added = [point * scale + centre, np.c_[np.round(normal * 127), np.zeros(len(x))],
                 np.tile([127, 0, 0, 1], (len(x), 1)), uv,
                 np.tile(face[4][pupil], (len(x), 1)), np.tile(face[5][pupil], (len(x), 1))]
        offset = len(face[0])
        eyes.append(quads + offset)
        for i, data in enumerate(added):
            face[i] = np.concatenate((face[i], data.astype(face[i].dtype)))
        # The closure meets just below centre. Sink the corneal bump into
        # the lid at full closure, so no compressed iris shines through.
        close = np.stack([np.zeros_like(x), -1.95 + .008*x*x + .03*sign*x - y,
                          -2.1 - relief], axis=1)
        for key, movement in [(blink, close), ('wide', [0, 1, 0] * (.33*y[:, None])),
                              ('squint', [0, 1, 0] * (-.31*y[:, None]))]:
            indices, delta = shapes[key]
            shapes[key] = (np.concatenate((indices, np.arange(offset, offset+len(x)))),
                           np.concatenate((delta, (scale*movement).astype('<f4'))))
    return body.ravel(), np.concatenate(eyes).ravel()
