"""Read the five replacement skins as StoryRig and StorySuit do, without Unity."""
from collections import Counter
from io import BytesIO
from math import isfinite
from pathlib import Path
import struct
import unittest


DATA = Path(__file__).resolve().parents[1] / 'unity/SpaceDragon/StoryData'
SHAPES = set('PP FF TH DD KK CH SS NN RR aa E I O U jaw funnel smile frown '
             'blinkL blinkR wide squint browUp browDown browSad '
             'lookLeft lookRight lookUp lookDown suitFit'.split())


class Packed(BytesIO):
    def take(self, fmt):
        record = struct.Struct('<' + fmt)
        return record.unpack(self.read(record.size))

    def count(self):
        return self.take('i')[0]

    def text(self):
        return self.read(self.take('B')[0]).decode('utf-8')


class StoryTripoTest(unittest.TestCase):
    def skeleton(self, skin):
        self.assertEqual(skin.read(4), b'SDM3')
        # Name, parent index, local position and rotation in animation order.
        return [(skin.text(), *skin.take('h7f')) for _ in range(skin.count())]

    def triangles(self, stream, vertices):
        count = stream.count()
        self.assertGreater(count, 0)
        self.assertEqual(count % 3, 0)
        indices = stream.take(f'{count}H')
        self.assertLess(max(indices), vertices)
        corners = iter(indices)
        return Counter(zip(corners, corners, corners))

    def test_cast_skin_and_wardrobe(self):
        for actor in ('paul', 'maria', 'luke', 'luna', 'lyla'):
            with self.subTest(actor=actor):
                prefix = 'tripo_' + actor
                for suffix, magic in (('_c.jpg', b'\xff\xd8'), ('_n.jpg', b'\xff\xd8'),
                                      ('_m.png', b'\x89PNG\r\n\x1a\n')):
                    with (DATA / (prefix + suffix)).open('rb') as texture:
                        self.assertEqual(texture.read(len(magic)), magic, suffix)

                skin = Packed((DATA / (prefix + '.sdm')).read_bytes())
                bones = self.skeleton(skin)
                original = 'luna' if actor == 'lyla' else actor
                self.assertEqual(bones, self.skeleton(Packed((DATA / (original + '.sdm')).read_bytes())))
                vertices, parts = skin.take('ii')
                self.assertTrue(0 < vertices <= 65535)
                self.assertEqual(parts, 2)
                self.assertTrue(all(map(isfinite, skin.take(f'{3 * vertices}f'))))
                for stream in ('normal', 'tangent'):
                    vectors = struct.iter_unpack('<4b', skin.read(4 * vertices))
                    self.assertTrue(all(any(v[:3]) for v in vectors), stream)
                self.assertTrue(all(map(isfinite, skin.take(f'{2 * vertices}f'))))
                self.assertLess(max(skin.read(4 * vertices)), len(bones))
                weights = struct.iter_unpack('<4B', skin.read(4 * vertices))
                self.assertTrue(all(sum(w) == 255 for w in weights))

                self.assertEqual(skin.text(), 'body')
                body = self.triangles(skin, vertices)
                self.assertEqual(skin.text(), 'head')
                self.triangles(skin, vertices)
                shapes = set()
                for _ in range(skin.count()):
                    label, moved = skin.text(), skin.count()
                    self.assertNotIn(label, shapes)
                    shapes.add(label)
                    self.assertTrue(0 < moved <= vertices, label)
                    indices = skin.take(f'{moved}H')
                    self.assertLess(max(indices), vertices, label)
                    self.assertEqual(len(set(indices)), moved, label)
                    offsets = skin.take(f'{3 * moved}f')
                    self.assertTrue(any(offsets) and all(map(isfinite, offsets)), label)
                self.assertFalse(SHAPES - shapes, 'missing shapes: ' + str(SHAPES - shapes))
                self.assertEqual(skin.read(1), b'')

                # Suit reveal uses a binary search over the same body faces,
                # reordered by distance. Preserve duplicates and winding.
                wear = Packed((DATA / (prefix + '.wear')).read_bytes())
                self.assertEqual(wear.read(4), b'WEAR')
                worn = self.triangles(wear, vertices)
                self.assertTrue(worn == body, 'wardrobe must be a permutation of the body triangles')
                distances = wear.take(f'{body.total()}f')
                self.assertTrue(all(map(isfinite, distances)))
                self.assertTrue(all(a <= b for a, b in zip(distances, distances[1:])))
                self.assertEqual(wear.read(1), b'')


if __name__ == '__main__':
    unittest.main()
