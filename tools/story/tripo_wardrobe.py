"""Package the five authored Tripo skins after tripo_cast.py.

The existing SUIT file is shared with Dogfight. Preserve it and transfer just
the clothing reveal to the new skin, with one distance per body triangle.
"""
from pathlib import Path
import argparse
import shutil
import struct

import numpy as np
from PIL import Image
from scipy.spatial import cKDTree
import sdm

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / 'unity/SpaceDragon/StoryData'
TEXTURES = ROOT / 'assets/game/characters/tripo-v1/textures'


def wardrobe(name):
    original = sdm.read(DATA / (('luna' if name == 'lyla' else name) + '.sdm'))
    model = sdm.read(DATA / f'tripo_{name}.sdm')
    assert original['bones'][0][0] == model['bones'][0][0]
    assert np.allclose(original['world'], model['world'])
    packed = (DATA / f'{name}.suit').read_bytes()
    mark, n, groups = struct.unpack_from('<4sii', packed)
    assert mark == b'SUIT' and groups == 3
    offset = 12 + n * 36
    for _ in range(groups):
        count, = struct.unpack_from('<i', packed, offset)
        offset += 4 + count * 4 + count // 3 * 4
    count, = struct.unpack_from('<i', packed, offset)
    faces = np.frombuffer(packed, '<u2', count, offset + 4).reshape(-1, 3)
    distance = np.frombuffer(packed, '<f4', offset=offset + 4 + count * 2)
    assert len(distance) == len(faces)
    body = model['parts'][0][1]
    tree = cKDTree(original['v'][faces].mean(axis=1))
    gap, index = tree.query(model['v'][body].mean(axis=1), k=4)
    weights = 1 / np.maximum(.0001, gap) ** 2
    along = (weights * distance[index]).sum(axis=1) / weights.sum(axis=1)
    order = np.argsort(along, kind='stable')
    assert np.isfinite(along).all()
    (DATA / f'tripo_{name}.wear').write_bytes(struct.pack('<4si', b'WEAR', body.size)
        + body[order].astype('<u2').tobytes() + along[order].astype('<f4').tobytes())
    print(name, len(body), 'clothing triangles')


def materials(name):
    for source, dest in [('basecolor', 'c'), ('normal', 'n')]:
        shutil.copyfile(TEXTURES / f'{name}_{source}.jpg', DATA / f'tripo_{name}_{dest}.jpg')
    # glTF G roughness, B metallic -> URP red metallic, alpha smoothness.
    with Image.open(TEXTURES / f'{name}_rm.jpg') as rm:
        rough = rm.getchannel('G').resize((512, 512), Image.Resampling.BOX)
        metal = rm.getchannel('B').resize(rough.size, Image.Resampling.BOX)
        zero = Image.new('L', rough.size)
        Image.merge('RGBA', (metal, zero, zero, rough.point(lambda r: 255-r))).save(
            DATA / f'tripo_{name}_m.png')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--wear-only', action='store_true')
    args = parser.parse_args()
    for actor in ['paul', 'maria', 'luke', 'luna', 'lyla']:
        wardrobe(actor)
        if not args.wear_only:
            materials(actor)
