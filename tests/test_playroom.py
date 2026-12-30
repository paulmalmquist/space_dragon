"""Independent check of the furnished room as loaded by StorySet."""
import struct
import unittest
from pathlib import Path

DATA = Path(__file__).resolve().parents[1] / 'unity/SpaceDragon/StoryData'


class Playroom(unittest.TestCase):
    def test_playroom(self):
        with (DATA / 'room.sds').open('rb') as f:
            def count():
                return struct.unpack('<I', f.read(4))[0]

            self.assertEqual(f.read(4), b'SDT1')
            parts = {}
            for _ in range(count()):
                key = f.read(f.read(1)[0]).decode()
                self.assertNotIn(key, parts)
                for suffix in ('c', 'l'):
                    path = DATA / f"room_{key.split('+')[0]}_{suffix}.jpg"
                    self.assertEqual(path.read_bytes()[:2], b'\xff\xd8')
                size, groups = count(), count()
                self.assertTrue(1 <= groups <= 3)
                points = list(struct.iter_unpack('<fff', f.read(12 * size)))
                f.seek(8 * size, 1)
                for _ in range(groups):
                    indices = count()
                    self.assertEqual(indices % 3, 0)
                    self.assertTrue(all(i < size for i, in struct.iter_unpack('<I', f.read(4 * indices))))
                parts[key] = points
            self.assertEqual(f.read(), b'')
        self.assertIn('walls+hall', parts)
        self.assertTrue(any(-.83 < x < -.80 and 1.06 < y < 1.12 and 1.30 < z < 1.38
                            for x, y, z in parts['props']), 'TV corner missing')
        self.assertTrue(any(-1.19 < x < -1.09 and .96 < y < 1.02 and 1.4 < z < 2.5
                            for x, y, z in parts['play']), 'play kitchen missing')
        for x, y, z in parts['play']:
            self.assertFalse(-1.45 < x < 0 and y > .115 and abs(z) < .95, 'doorway blocked')
            self.assertFalse(-1.3 < x < -.825 and 1.09 < y < 1.79 and 1.36 < z < 2.56,
                             'story screen obscured')
