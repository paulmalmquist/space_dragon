"""Check a local ASD3 export against the Town Drive route and house kit. Requires Pillow."""
import hashlib
import io
import json
import math
import struct
import sys
from pathlib import Path

if __package__:
    from .suburb_sites import DATA, ENTRY, LOCAL, lots
else:
    from suburb_sites import DATA, ENTRY, LOCAL, lots


def require(valid, message):
    if not valid:
        raise ValueError(message)


def check_sites():
    town = json.loads((DATA / 'town-drive-v001.json').read_bytes())['context']['lots']
    mapped = json.loads((DATA / 'town-drive-v002.json').read_bytes())
    require(len(town) == 83 and len(mapped['route']['sections']) == 56, 'Town inventory changed')

    # Replay DriveHouses.PickLots independently of the exporter. Only the
    # enabled compact variants from the two original sources participate.
    kit = Path(__file__).resolve().parents[2] / 'assets/game/houses'
    variants = []
    for source in ('v1', 'tripo-v1'):
        facts = json.loads((kit / source / 'houses.json').read_bytes())
        variants.extend(v['name'] for v in facts['variants'] if v['size'] == 'compact' and not v.get('off'))
    require(variants and all(lot['compact'] for lot in town), 'Recheck the compact house kit')
    picks, neighbors = [], []
    for i, lot in enumerate(town):
        near = [j for j in range(i) if math.hypot(lot['x'] - town[j]['x'], lot['z'] - town[j]['z']) < 35]
        neighbors.append(near)
        h = (lot['seed'] * 2654435761 + 40503) & 0xffffffff
        h = ((h ^ (h >> 15)) * 2246822519) & 0xffffffff
        index = (h ^ (h >> 13)) % len(variants)
        for _ in variants:
            if all(variants[index] != picks[j] for j in near):
                break
            index = (index + 1) % len(variants)
        picks.append(variants[index])

    sites = list(lots())
    scans = {i: name for i, name in enumerate(picks) if name.startswith('tripo-h')}
    require(len(sites) == 23 and scans == {i: f'tripo-h{scan:02}' for i, scan, *_ in sites},
            'Different scan selection in original town')
    plan = {i: design for i, _, design, *_ in sites}
    require(set(plan.values()) == set(ENTRY), 'Unmatched house design')
    for i, design in plan.items():
        require(all(plan.get(j, 0) % 10 != design % 10 for j in neighbors[i]), f'Repeated design near lot {i}')
    return sites


def check_entries(vertices, gate, design):
    _, sx, depth, gx, gd = ENTRY[design]
    # The two lower stair edges should flank the walkway, even after decimation.
    steps = [x for x, y, z, *_ in vertices if y < .65 and -z > depth - .24 and abs(x - sx) < 1.5]
    require(steps and min(steps) < sx - .72 and max(steps) > sx + .72, f'Missing steps on house {design}')
    if gd:
        # Each upright garage door faces the street at the stated opening.
        area = 0
        for a, b, c in gate:
            if all(abs(v[2] + gd) < .002 and abs(v[0] - gx) < 2 and v[5] < -.99 for v in (a, b, c)):
                area -= ((b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])) / 2
        require(10 < area < 11, f'Garage not facing driveway on house {design}')


def fit(site, levels):
    i, _, design, x, z, yaw, width, depth = site
    require(x*x + z*z + .16**2 < 250000 and abs(yaw) < 7 and 14 < width < 17 and 11 < depth < 14,
            f'Invalid pose or envelope at lot {i}')
    cap, sx, sd, gx, gd = ENTRY[design]
    lo, hi = levels['near']['bounds']
    # TownDriveSuburb cancels the old root scale on both renderer children.
    scale = min(cap, (width - .04) / (hi[0] - lo[0]), (depth - .8) / (hi[2] - lo[2]))
    require(.7 <= scale <= 1 and (hi[1] - lo[1]) * scale <= 9.5, f'Unsupported scale at lot {i}')
    for level, mesh in levels.items():
        lo, hi = mesh['bounds']
        require(max(-lo[0], hi[0]) * scale < width / 2 and max(-lo[2], hi[2]) * scale < depth / 2
                and abs(lo[1] * scale + .01) < .08 and hi[1] * scale + .01 < 9.5,
                f'{level} mesh exceeds original lot {i}')
    require(sd * scale < depth / 2 - .27 and abs(sx * scale) + .72 < width / 2,
            f'Walkway cannot reach steps at lot {i}')
    if gd:
        require(gd * scale < depth / 2 - .27 and abs(gx * scale - width * .27) + 1.87 * scale < 2.88,
                f'Garage opening outside driveway at lot {i}')
    return round(scale, 6)


def check(path):
    from PIL import Image

    sites = check_sites()
    require(path.stat().st_size <= 24 * 1024**2, 'Oversized export')
    payload = path.read_bytes()
    stream = io.BytesIO(payload)

    def read(count):
        data = stream.read(count)
        require(len(data) == count, 'Truncated export')
        return data

    def integer(limit):
        value, = struct.unpack('<i', read(4))
        require(0 < value <= limit, 'Bad size or count')
        return value

    def level(parts, design):
        n = integer(65535)
        vertices = list(struct.iter_unpack('<8f', read(n * 32)))
        for x, y, z, a, b, c, u, v in vertices:
            require(abs(a*a + b*b + c*c - 1) < .001 and u*u + v*v < 100, 'Invalid normal or UV')
            require(x*x + y*y + z*z < 320, 'Invalid position')
        triangles, used, gate = 0, set(), []
        for part in range(parts):
            length = integer(60000)
            require(length % 3 == 0, 'Incomplete triangle')
            for indices in struct.iter_unpack('<3H', read(2 * length)):
                require(max(indices) < n and len(set(indices)) == 3, 'Invalid triangle')
                used.update(indices)
                if part == 1:
                    gate.append(tuple(vertices[i] for i in indices))
            triangles += length // 3
        require(len(used) == n, 'Unreferenced vertex')
        lo, hi = [tuple(map(fn, zip(*vertices)))[:3] for fn in (min, max)]
        w, h, d = (b - a for a, b in zip(lo, hi))
        if design:
            require(w > 0 and h > 0 and d > 0, 'Empty house bounds')
            check_entries(vertices, gate, design)
        else:
            require(max(w, d) < .38 and .80 < h < .87 and abs(lo[1]) < .01, 'Hydrant outside curb allowance')
        return dict(triangles=triangles, bounds=(lo, hi))

    def model(design):
        parts = integer(2)
        require(parts == (2 if design % 10 >= 3 else 1), 'Wrong number of material slots')
        near, far = level(parts, design), level(parts, design)
        require(far['triangles'] < near['triangles'], 'Missing distance reduction')
        for a, b in zip(near['bounds'], far['bounds']):
            require(math.dist(a, b) < .10, f'Pivot or size shifted at distance on model {design}')
        return dict(near=near, far=far)

    require(read(4) == b'ASD3', 'Expected ASD3')
    for material, size in (('walls', 2048), ('garage', 1024), ('hydrant', 1024)):
        for kind, width in (('A', size), ('N', size//2), ('AO', size//4), ('MS', size//4)):
            data = read(integer(6 * 1024**2))
            expected = 'JPEG' if kind == 'A' else 'PNG'
            if expected == 'JPEG':
                require(data.endswith(b'\xff\xd9'), 'Incomplete JPEG')
            else:
                # Validate PNG chunk checksums before decoding the pixels.
                with Image.open(io.BytesIO(data), formats=['PNG']) as probe:
                    probe.verify()
            with Image.open(io.BytesIO(data), formats=[expected]) as image:
                require(image.size == (width, width) and image.mode == ('RGBA' if kind == 'MS' else 'RGB'),
                        f'Incorrect {material} {kind} dimensions or channels')
                image.load()
                require(all(lo < hi for lo, hi in image.getextrema()), f'Flat channel in {material} {kind}')
    hydrant = model(0)
    require(integer(16) == len(ENTRY), 'Wrong design count')
    houses = {}
    for design, entry in ENTRY.items():
        require(read(24) == struct.pack('<i5f', design, *entry), f'Invalid metadata for house {design}')
        houses[design] = model(design)
        if design >= 10:
            require(houses[design] == houses[design % 10], 'Siding changed the mesh envelope or topology')
    require(integer(83) == len(sites), 'Wrong site count')
    scales = {}
    for site in sites:
        require(read(32) == struct.pack('<3i5f', *site), f'Altered placement at lot {site[0]}')
        scales[site[0]] = fit(site, houses[site[2]])
    require(not stream.read(1), 'Unexpected asset data')
    return dict(sha256=hashlib.sha256(payload).hexdigest(), hydrant=hydrant, houses=houses, scales=scales)


if __name__ == '__main__':
    print(json.dumps(check(Path(sys.argv[1]) if len(sys.argv) > 1 else LOCAL), indent=2))
