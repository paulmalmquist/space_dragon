"""Checks the rooms behind the street houses' windows (VIS-05) without Unity.

    python3 tools/houses/rooms_check.py            # needs the bpy module (pip install bpy) or Blender

For every house: every vertex of every room stays inside the house's own walls (on the ground floor inside the
ground-floor outline, upstairs inside the upper one) and under its ceiling, so no room shows through another wall
or the roof; every window on the near level has a room or, behind blinds drawn right down, the old dark card, and at least half show a room; and the near level stays within its triangle
budget. Exits 1 on any failure.
"""
import importlib.util
import pathlib
import sys

HERE = pathlib.Path(__file__).resolve().parent
SRC = HERE.parents[1] / 'assets/source/houses/v1/houses.py'
BUDGET = 17000          # near-level triangles per house, yard planting included
MARGIN = .02


def load():
    spec = importlib.util.spec_from_file_location('houses_src', SRC)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def inside(pt, loop):
    x, y = pt
    n = len(loop)
    hit = False
    for i in range(n):
        (x0, y0), (x1, y1) = loop[i], loop[(i + 1) % n]
        if (y0 > y) != (y1 > y) and x < x0 + (y - y0) * (x1 - x0) / (y1 - y0):
            hit = not hit
    return hit


def dist_to_edges(pt, loop):
    x, y = pt
    best = 1e9
    for i in range(len(loop)):
        (x0, y0), (x1, y1) = loop[i], loop[(i + 1) % len(loop)]
        dx, dy = x1 - x0, y1 - y0
        t = max(0, min(1, ((x - x0) * dx + (y - y0) * dy) / (dx * dx + dy * dy)))
        best = min(best, ((x - x0 - t * dx) ** 2 + (y - y0 - t * dy) ** 2) ** .5)
    return best


def main():
    H = load()
    failures = []
    report = []
    for spec in H.VARIANTS:
        name = spec[0]
        g, info = H.build(spec, 0)
        rooms = {k: v for k, v in g.parts.items() if k.startswith('room_')}
        verts = [p for v in rooms.values() for p in v[0]]
        if not verts:
            failures.append(f'{name}: no rooms')
            continue
        H1 = info['H1']
        bad = 0
        for p in verts:
            loops = info['upper'] if (info['upper'] and p.z > H1 - .05) else info['outline']
            ok = any(inside((p.x, p.y), lp) for lp in loops) and min(dist_to_edges((p.x, p.y), lp) for lp in loops) >= MARGIN - 1e-6
            top = (H1 + 2.95 if p.z > H1 - .05 else H1) - .05
            if not ok or p.z > top:
                bad += 1
        floors = [v for v in rooms['room_floor'][1]] if 'room_floor' in rooms else []
        windows = len(g.parts.get('blinds', ([], []))[1])
        cards = len(g.parts.get('room', ([], []))[1])
        tris = g.triangles()
        report.append(f'{name}: {windows} windows, {len(floors)} rooms, {cards} behind closed blinds, {bad} room vertices outside, LOD0 {tris} tris')
        if bad:
            failures.append(f'{name}: {bad} room vertices outside the walls or above the ceiling')
        if len(floors) + cards != windows:
            failures.append(f'{name}: {windows} windows but {len(floors)} rooms and {cards} closed')
        if len(floors) * 2 < windows:
            failures.append(f'{name}: only {len(floors)} of {windows} windows show a room')
        if tris > BUDGET:
            failures.append(f'{name}: LOD0 {tris} tris over {BUDGET}')
    print('\n'.join(report))
    if failures:
        print('FAIL\n' + '\n'.join(failures))
        return 1
    print(f'PASS: {len(report)} houses')
    return 0


if __name__ == '__main__':
    sys.exit(main())
