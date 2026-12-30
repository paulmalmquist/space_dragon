"""Check the private Town Drive export against the shipped town, without starting Unity."""
import hashlib
import json
import math
import struct
import sys
from pathlib import Path

PROJECT = Path(__file__).resolve().parents[2] / 'unity/SpaceDragon/Assets'
DATA = PROJECT / 'SpaceDragon/TownDrive/Data'
LOCAL = PROJECT / 'StreamingAssets/TownDriveLocal/suburb.bin'


def require(valid, message):
    if not valid:
        raise ValueError(message)


def check(path):
    original = json.loads((DATA / 'town-drive-v001.json').read_bytes())
    mapped = json.loads((DATA / 'town-drive-v002.json').read_bytes())
    lots = original['context']['lots']
    require(len(lots) == 83 and len(mapped['route']['sections']) == 56, 'Town inventory changed')
    require([i for i, lot in enumerate(lots) if lot['seed'] == 11206577] == [4], 'Lot index changed')
    lot = lots[4]
    require(lot['compact'] and lot['driveLength'] == 7.6 and lot['side'] == 1, 'Check driveway and garage')
    for key, value in [('x', -59.65285), ('z', -51.81491), ('yaw', 3.0476417)]:
        require(abs(lot[key] - value) < .00001, f'Check {key} on pilot site')

    def read(count):
        data = stream.read(count)
        require(len(data) == count, 'Truncated export')
        return data

    def integer(limit):
        value, = struct.unpack('<i', read(4))
        require(0 < value <= limit, 'Bad size or count')
        return value

    def level(parts, scale):
        n = integer(65535)
        points = []
        for x, y, z, a, b, c, u, v in struct.iter_unpack('<8f', read(n * 32)):
            require(math.isclose(a*a+b*b+c*c, 1, abs_tol=.001) and u*u+v*v < 100, 'Invalid normal or UV')
            require(x*x+y*y+z*z < 250, 'Vertex outside bounds')
            points.append((x*scale[0], y+scale[1], z*scale[2]))
        triangles = 0
        for part in range(parts):
            length = integer(60000)
            require(length % 3 == 0, 'Incomplete triangle')
            index = struct.unpack(f'<{length}H', read(2*length))
            require(max(index) < n, 'Invalid index')
            triangles += length//3
        low = tuple(map(min, zip(*points)))
        high = tuple(map(max, zip(*points)))
        size = [round(hi-lo, 4) for hi, lo in zip(high, low)]
        require(abs(low[1]) < .06, 'Base is off the ground')
        return dict(triangles=triangles, size=size, grade=round(low[1], 4))

    report = {}
    with path.open('rb') as stream:
        require(read(4) == b'ASD2', 'Expected ASD2')
        for name, parts, scale in [('house', 2, (.9902, .16, .9607)), ('hydrant', 1, (1, 0, 1))]:
            require(integer(2) == parts, 'Material count changed')
            for part in range(parts):
                for suffix in ('A', 'N', 'AO', 'MS'):
                    data = read(integer(6 * 1024**2))
                    if suffix == 'A':
                        require(data.startswith(b'\xff\xd8') and data.endswith(b'\xff\xd9'), 'Invalid JPEG')
                    else:
                        require(data.startswith(b'\x89PNG\r\n\x1a\n'), 'Invalid data map')
                        require(suffix != 'MS' or data[25] == 6, 'Smoothness needs an alpha channel')
            near, far = level(parts, scale), level(parts, scale)
            require(far['triangles'] < near['triangles'], 'Missing distance reduction')
            for model in (near, far):
                w, h, d = model['size']
                if name == 'house':
                    require(15 < w < 15.5 and h < 8.3 and d < 11.77, 'House exceeds existing envelope')
                else:
                    require(max(w, d) < .38 and .80 < h < .87, 'Hydrant outside curb allowance')
            report[name] = dict(near=near, far=far)
        require(not stream.read(1), 'Unexpected asset data')
    report['sha256'] = hashlib.sha256(path.read_bytes()).hexdigest()
    return report


if __name__ == '__main__':
    print(json.dumps(check(Path(sys.argv[1]) if len(sys.argv) > 1 else LOCAL), indent=2))
