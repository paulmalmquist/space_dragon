"""Check review-only paired glove samples emitted after arm IK and after finger fitting.

Each file contains four pairs of hands, each encoded as count followed by
count records of int32 finger flag, world position and world normal (float32).
A nearest vertex is a conservative upper bound on surface separation. A
negative normal projection flags possible overlap, not a penetration depth.
"""
from pathlib import Path
import argparse
import struct

import numpy as np
from scipy.spatial import cKDTree


def hand(stream):
    count, = struct.unpack('<I', stream.read(4))
    assert 0 < count < 65536
    rows = np.fromfile(stream, dtype=[('digit','<i4'),('p','<3f4'),('n','<3f4')], count=count)
    assert len(rows) == count and np.any(rows['digit'])
    assert np.isfinite(rows['p']).all() and np.isfinite(rows['n']).all()
    return rows


def inspect(first, second):
    fingers = first['p'][first['digit'] != 0]
    distance, j = cKDTree(second['p']).query(fingers)
    projection = np.sum((fingers - second['p'][j]) * second['n'][j], axis=1)
    return [distance.min()*1000, np.sum(distance < .004),
            np.sum((projection < -.003) & (distance < .012)),
            np.sum((projection < -.008) & (distance < .016))]


def frames(folder, phase):
    result = []
    for path in sorted(folder.glob(f'*-{phase}.bin')):
        assert (folder / (path.stem.split('-')[0] + f'-{1-phase}.bin')).exists()
        with path.open('rb') as stream:
            for _ in range(4):
                a, b = hand(stream), hand(stream)
                result.extend([inspect(a,b), inspect(b,a)])
            assert stream.read(1) == b''
    assert result
    return np.asarray(result)


def report(folder):
    for phase in (0,1):
        rows = frames(folder,phase)
        print('phase', phase, 'directional samples', len(rows))
        print('nearest mm, median / p95 / max', np.percentile(rows[:,0], [50,95,100]))
        print('under 4 mm and possible overlap flags at 3 / 8 mm', rows[:,1:].sum(axis=0))
        for i, label in enumerate(('Luke-Paul', 'Paul-Lyla', 'Lyla-Maria', 'Maria-Luna')):
            pair = rows.reshape(-1,4,2,4)[:,i].reshape(-1,4)
            print(label, 'max nearest mm', round(pair[:,0].max(),2), 'flags', pair[:,2:].sum(axis=0))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder',type=Path)
    report(parser.parse_args().folder)
