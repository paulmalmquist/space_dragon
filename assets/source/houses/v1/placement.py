"""Which house goes on which mapped lot. Plain Python, the same rules as TownDriveHouses.Pick in Unity (SD-169).

Deterministic from the lot's seed and its order in town-drive-v001.json, so a rebuilt scene keeps every house.
A lot never repeats the plan or the colour of a house within 35 m that came before it.
"""
import math

NEAR = 35.0


def lot_random(seed):
    """TownDriveResidentialArt.ResidentialRandom, in double precision like Math.Sin."""
    v = math.sin(seed * 63.17 + 341.8) * 9758.543
    return v - math.floor(v)


def lot_size(lot):
    compact = lot['compact']
    width = (14.8 if compact else 17) + lot_random(lot['seed']) * (1.7 if compact else 3)
    depth = (11.5 if compact else 13) + lot_random(lot['seed'] + 4) * (1.5 if compact else 2)
    return width, depth


def _mix(seed, salt):
    h = (seed * 2654435761 + salt * 40503) & 0xFFFFFFFF
    h ^= h >> 15
    h = (h * 2246822519) & 0xFFFFFFFF
    h ^= h >> 13
    return h


def pick(lot, facts, index, lots, _memo={}):
    key = id(lots)
    memo = _memo.setdefault(key, {})
    if index in memo:
        return memo[index]
    size = 'compact' if lot['compact'] else 'standard'
    names = [v['name'] for v in facts['variants'] if v['size'] == size]
    palettes = len(facts['palettes'])
    near = [memo[j] for j in range(index) if j in memo and math.hypot(lots[j]['x'] - lot['x'], lots[j]['z'] - lot['z']) < NEAR]
    v = _mix(lot['seed'], 1) % len(names)
    for _ in range(len(names)):
        if all(p['variant'] != names[v] for p in near):
            break
        v = (v + 1) % len(names)
    p = _mix(lot['seed'], 2) % palettes
    for _ in range(palettes):
        if all(q['palette'] != p for q in near):
            break
        p = (p + 1) % palettes
    roof = next(x['roof'] for x in facts['variants'] if x['name'] == names[v])
    tints = len(next(r['colours'] for r in facts['roofTints'] if r['roof'] == roof)) // 3
    t = _mix(lot['seed'], 3) % tints
    size_row = next(r for r in facts['sizes'] if r['name'] == size)
    W, D = size_row['width'], size_row['depth']
    w, d = lot_size(lot)
    result = dict(index=index, seed=lot['seed'], variant=names[v], palette=p, roofTint=t,
                  scaleX=round(w / W, 4), scaleZ=round(d / D, 4))
    memo[index] = result
    return result
