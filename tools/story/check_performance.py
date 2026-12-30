"""Validate a local Chapter One performance bake without launching Unity.

Run with Python, NumPy and Pillow. The directory argument is the output of
retarget_family.py and veranda_flight.py. No source art is copied.
"""
import argparse
import struct
from pathlib import Path

import numpy as np
from PIL import Image

from flight_homes import DATA, groups, nearby


def check_motion(path):
    with path.open('rb') as stream:
        assert stream.read(4) == b'ACT1'
        face = np.fromfile(stream, '<f4', 12)
        assert np.isfinite(face).all() and len(face) == 12
        assert face[0] == 0 < face[2] < face[4]
        np.testing.assert_allclose(face[1:6:2], [0, 1, 0])
        for name in ('sit A', 'reach A', 'sit B', 'reach B', 'stand'):
            count, rate = struct.unpack('<if', stream.read(8))
            assert 2 <= count <= 600 and 0 < rate <= 120
            q = np.fromfile(stream, '<f4', count*23*4).reshape(count, 23, 4)
            assert np.isfinite(q).all()
            np.testing.assert_allclose(np.linalg.norm(q, axis=2), 1, atol=1e-5)
            np.testing.assert_allclose(q[0, :, 3], 1, atol=1e-5)
            # Arms must be animated, including the right side used for mirrored reaches.
            assert np.max(np.abs(q[:, 15:17, :3])) > .05
            print(name, count, rate)
        assert not stream.read(1)


def check_town(folder):
    def read(root):
        return {k: (p, n, uv, fs) for k, p, n, uv, fs in groups(root/'town.sds')}

    before, after = read(DATA), read(folder)
    assert before.keys()-after.keys() == {'district'}
    assert after.keys()-before.keys() == {'residence'}
    for key in before.keys() & after.keys():
        a, b = before[key], after[key]
        for x, y in zip(a[:3], b[:3]):
            np.testing.assert_array_equal(x, y)
        assert len(a[3]) == len(b[3])
        keep = np.ones(len(a[0]), bool)
        if key == 'homes':
            lots = nearby(a[0])[:64]
            assert len(lots) == 64
            for _, start, end, _, _ in lots:
                keep[start:end] = False
        for old, new in zip(a[3], b[3]):
            np.testing.assert_array_equal(old[keep[old].all(axis=1)], new)
    p, n, uv, (faces,) = after['residence']
    assert np.isfinite(p).all() and faces.max() < len(p)
    assert len(np.unique(faces)) == len(p)
    np.testing.assert_allclose(np.linalg.norm(n[:, :3], axis=1), 127, atol=1)
    assert uv[:, 0].min() < 32768 < uv[:, 0].max()
    for suffix in ['c', 'l']:
        with Image.open(folder/f'town_residence_{suffix}.jpg') as page:
            assert page.size == (2048, 1024)
            page.verify()
    for town in [before, after]:
        meshes = [batch for *_, batches in town.values() for batch in batches]
        print('Town groups, sections, triangles', len(town), len(meshes), sum(map(len, meshes)))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    args = parser.parse_args()
    check_motion(args.folder/'acting.bin')
    check_town(args.folder)
