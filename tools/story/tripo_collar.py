"""Tailor a deployable neck seal to the original Story suits, in rig space."""
import numpy as np


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


# Dark, low-frequency texels in the original 2k atlases.
SWATCH = {'paul': (969, 1062), 'maria': (1715, 1403), 'luke': (1877, 1373),
          'luna': (1856, 1473), 'lyla': (681, 2010)}


def seal(name, skeleton, mesh, shapes, keep):
    """Expand an articulated fabric cuff beneath the jaw as the suit powers on.

    Distances are measured in millimetres on the adult bind skeleton. The
    original suits' neck pieces end at +33 to +47 along the neck axis. Turn
    the last lip inward to meet the skin, with a lower front for chin travel.
    """
    bone = skeleton['name'].index
    spine, neck, head = map(bone, ('Spine2', 'Neck', 'Head'))
    base, top = [skeleton['world'][i][:3, 3] for i in (neck, head)]
    center = .55 * base + .45 * top
    scale = np.linalg.norm(top - base) / 67
    local = (mesh['v'] - center) / scale
    x, y, z = local.T
    r = np.hypot(x, z)
    # Keep loose hair outside the rear of the suit as it rises. The tips
    # move independently of the shoulders but remain attached at the roots.
    fitted = local.copy()
    if name == 'maria':
        hair = smooth((-z - 38) / 38) * smooth((115 - y) / 105) * smooth((y + 270) / 160)
        fitted[:, 2] -= 45 * hair
    if name == 'lyla':
        tips = smooth((np.abs(x) - 112) / 45) * smooth((125 - y) / 100) * smooth((y + 48) / 42)
        fitted[:, 0] += 10 * np.sign(x) * tips
        fitted[:, 1] += 22 * tips
    # Pull fabric and neck into the gasket without scaling the chin.
    tuck = smooth((97 - r) / 25) * smooth((y + 104) / 65) * smooth((79 - y) / 40)
    tuck *= 1 - smooth((z - 32) / 43) * smooth((y + 2) / 22)
    fitted[:, [0, 2]] *= 1 - .32 * tuck[:, None]

    # Profile from the shoulder opening to the soft inner lip. A different
    # front height keeps the head free of the seal as the wearer looks down.
    # Each row is radius, height at rear, front drop, spine and head weights.
    swatch = SWATCH[name]
    rows = ((36, -82, 0, .92, 0),
            (53, -49, 2, .75, 0),
            (65, -32, 3, .55, 0),
            (77, -11, 4, .38, 0),
            (80,   4, 8, .25, .02),
            (77,  11, 9, .20, .04),
            (79,  15, 10, .17, .05),
            (79,  18, 11, .15, .06),
            (76,  21, 12, .14, .07),
            (77,  33, 18, .06, .18),
            (74,  38, 20, .04, .20),
            (76,  42, 21, .02, .24),
            (76,  50, 22, 0, .37),
            (74,  54, 22, 0, .40),
            (70,  57, 22, 0, .42),
            (65,  56, 22, 0, .43),
            (40,  39, 18, 0, .45),
            (22,  24, 15, 0, .45))
    n = 64
    a = np.arange(n) * (2 * np.pi / n)
    sin, cos = np.sin(a), np.cos(a)
    front = smooth((cos + .5) / 1.25)
    V, W, U = [], [], []
    for i, (radius, height, drop, torso, skull) in enumerate(rows):
        # The original shoulder ring sits further forward on Paul's suit.
        # Let the sides flare above the shoulder, keeping the front tucked
        # under the ring at its base and clear of the existing weave above.
        upper = smooth((height + 23) / 36)
        depth = 32 if name == 'maria' else 16
        front_cut = min(depth, .72 * radius) * (1 - upper) - (7 if name in ('paul', 'luke') else 0) * upper
        flare = (5 + (11 if name == 'maria' else 0) * (1 - upper))
        flare *= smooth((height + 65) / 35) * smooth((59 - height) / 9)
        V.append(np.stack([(radius + flare) * sin, height - drop * front,
                           radius * cos + 6 - front_cut * front], axis=1))
        weights = np.zeros((n, len(skeleton['bones'])))
        weights[:, [spine, neck, head]] = (torso, 1 - torso - skull, skull)
        W.append(weights)
        # Stay on the original skin atlas. Vary the sample within a texel.
        U.append(np.stack([swatch[0] + .5 + .3 * sin,
                           2048 - swatch[1] - .5 + .3 * cos + i / 32], axis=1) / 2048)
    deployed = np.concatenate(V)
    # The stowed cuff keeps the same normals inside the body's neck.
    rest = deployed * .22
    start = len(local)
    i = np.arange((len(rows) - 1) * n)
    j = np.where(i % n == n - 1, i - n + 1, i + 1)
    triangles = np.vstack([np.stack([i, j, i + n], axis=1),
                           np.stack([j, j + n, i + n], axis=1)]) + start
    mesh['v'] = np.vstack([mesh['v'], center + rest * scale])
    mesh['weights'] = np.vstack([mesh['weights'], *W])
    mesh['uv'] = np.vstack([mesh['uv'], *U])
    mesh['faces'] = np.vstack([mesh['faces'], triangles])
    for key, offsets in shapes.items():
        shapes[key] = np.vstack([offsets, np.zeros_like(rest)])
    shapes['suitFit'] = np.vstack([fitted - local, deployed - rest]) * scale
    return np.r_[keep, np.ones(len(triangles), dtype=bool)]
