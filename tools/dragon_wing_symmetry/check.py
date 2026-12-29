"""SD-185: are the dragon's two wings, and the burners hung from their tips, mirror images?

Paul, December 28: "the left burner on the dragon is asymmetrical with the one on the right."
Reads the game's Oscar GLB (git LFS) with numpy only. Checks:
  1. Every .l/.r bone pair is a mirror image at rest (the condition WingMirror relies on).
  2. For each clip, how far the right wingtip socket sits from the mirror of the left as authored (the bug),
     and after the game's fix (the wing chain on one side takes the other's pose, mirrored).
Exit 1 if a rest pair isn't mirrored, or if any clip's fixed gap is 2 mm or more.
  python3 tools/dragon_wing_symmetry/check.py [model.glb] [--master right|left]
"""
import json, struct, sys
import numpy as np

DEFAULT = 'unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/dragon-oscar-v001.glb'
LIMIT_M = .002
WING_WORDS = ('arm', 'hand', 'shoulder', 'feather', 'wing')


def is_wing_bone(name):
    n = (name or '').lower()
    return not n.startswith('socket_') and (n.endswith('.l') or n.endswith('.r')) and any(w in n for w in WING_WORDS)


def load(path):
    b = open(path, 'rb').read()
    if b[:4] != b'glTF':
        raise SystemExit(f'{path} is not a GLB (a git LFS pointer? run: git lfs pull --include="{path}")')
    jl = struct.unpack('<I', b[12:16])[0]
    g = json.loads(b[20:20 + jl])
    off = 20 + jl
    bl = struct.unpack('<I', b[off:off + 4])[0]
    return g, b[off + 8:off + 8 + bl]


def main(argv):
    path = next((a for a in argv if a.endswith('.glb')), DEFAULT)
    master = 'left' if '--master' in argv and argv[argv.index('--master') + 1] == 'left' else 'right'
    g, blob = load(path)
    nodes = g['nodes']
    par = {c: i for i, n in enumerate(nodes) for c in n.get('children', [])}
    names = {n.get('name'): i for i, n in enumerate(nodes)}
    types = {5126: ('f', 4), 5123: ('H', 2), 5121: ('B', 1), 5122: ('h', 2), 5120: ('b', 1)}
    width = {'SCALAR': 1, 'VEC3': 3, 'VEC4': 4}

    def acc(i):
        a = g['accessors'][i]; bv = g['bufferViews'][a['bufferView']]; f, _ = types[a['componentType']]; n = width[a['type']]
        o = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        arr = np.frombuffer(blob, dtype='<' + f, count=a['count'] * n, offset=o).reshape(a['count'], n).astype(float)
        if a.get('normalized') and f != 'f':
            arr = arr / {'H': 65535, 'h': 32767, 'B': 255, 'b': 127}[f]
        return arr

    def q2m(q):
        x, y, z, w = q / np.linalg.norm(q)
        return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                         [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                         [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

    mirror_q = lambda q: np.array([q[0], -q[1], -q[2], q[3]])
    mirror_t = lambda t: np.array([-t[0], t[1], t[2]])

    def trs(i, loc):
        n, d = nodes[i], loc.get(i, {})
        return (np.array(d.get('translation', n.get('translation', [0, 0, 0])), float),
                np.array(d.get('rotation', n.get('rotation', [0, 0, 0, 1])), float),
                np.array(d.get('scale', n.get('scale', [1, 1, 1])), float))

    def world(i, loc):
        def m(j):
            t, r, s = trs(j, loc); M = np.eye(4); M[:3, :3] = q2m(r) @ np.diag(s); M[:3, 3] = t; return M
        M = m(i)
        while i in par:
            i = par[i]; M = m(i) @ M
        return M

    # 1. Rest symmetry.
    pairs, broken = [], []
    for i, n in enumerate(nodes):
        name = n.get('name', '')
        if name.endswith('.l') and name[:-2] + '.r' in names:
            j = names[name[:-2] + '.r']
            tl, rl, _ = trs(i, {}); tr, rr, _ = trs(j, {})
            dq = min(np.linalg.norm(rr - mirror_q(rl)), np.linalg.norm(rr + mirror_q(rl)))
            if np.linalg.norm(tr - mirror_t(tl)) > 1e-3 or dq > 1e-3:
                broken.append(name[:-2])
            elif is_wing_bone(name):
                pairs.append((j, i) if master == 'right' else (i, j))  # (master, follower)
    print(f'rest: {len(broken)} of {sum(1 for n in nodes if n.get("name", "").endswith(".l"))} .l/.r pairs not mirrored; {len(pairs)} wing pairs, master {master}')

    # 2. Each clip, as authored and fixed.
    wl, wr = names['socket_wing_l'], names['socket_wing_r']
    failed = bool(broken)
    for an in g.get('animations', []):
        times = sorted(set(np.concatenate([acc(s['input'])[:, 0] for s in an['samplers']]).round(4)))
        raw = fixed = 0
        for t in times:
            loc = {}
            for ch in an['channels']:
                s = an['samplers'][ch['sampler']]; ti = acc(s['input'])[:, 0]; v = acc(s['output'])
                k = int(np.clip(np.searchsorted(ti, t), 0, len(ti) - 1))
                loc.setdefault(ch['target']['node'], {})[ch['target']['path']] = v[k]
            gap = lambda: np.linalg.norm(world(wl, loc)[:3, 3] - mirror_t(world(wr, loc)[:3, 3]))
            raw = max(raw, gap())
            for m, f in pairs:
                tm, rm, sm = trs(m, loc)
                loc[f] = {'translation': mirror_t(tm), 'rotation': mirror_q(rm), 'scale': sm}
            fixed = max(fixed, gap())
        ok = fixed < LIMIT_M
        failed |= not ok
        print(f'{an["name"]}: wingtip mirror gap as authored {raw * 1000:.0f} mm, fixed {fixed * 1000:.2f} mm ({"ok" if ok else "FAIL"})')
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
