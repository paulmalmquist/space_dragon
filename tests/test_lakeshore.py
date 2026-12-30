"""Check the shore as read by StorySet, without requiring the art tools."""
from pathlib import Path
import struct
import unittest

DATA = Path(__file__).resolve().parents[1] / "unity/SpaceDragon/StoryData"


class Shore(unittest.TestCase):
    def test_five_lots(self):
        with (DATA / "yard.sds").open("rb") as stream:
            def count():
                return struct.unpack("<I", stream.read(4))[0]

            self.assertEqual(stream.read(4), b"SDT1")
            names = []
            for _ in range(count()):
                key = stream.read(stream.read(1)[0]).decode()
                names.append(key)
                size, groups = count(), count()
                points = list(struct.iter_unpack("<fff", stream.read(size * 12)))
                stream.seek(8 * size, 1)
                for _ in range(groups):
                    indices = count()
                    if key not in ("far", "homes"):
                        stream.seek(4 * indices, 1)
                        continue
                    faces = struct.iter_unpack("<III", stream.read(4 * indices))
                    if key == "far":
                        above = {i for i, (x, y, z) in enumerate(points) if x > 31 and y > .5}
                        self.assertFalse(any(i in above for tri in faces for i in tri))
                        continue
                    self.assertEqual(groups, 1)
                    self.assertLessEqual(indices, 6000 * 3)
                    lots = [set() for _ in range(5)]
                    for tri in faces:
                        ids = {round((points[i][2]+23)/10) for i in tri}
                        self.assertEqual(len(ids), 1)
                        lot = ids.pop()
                        self.assertIn(lot, range(5))
                        lots[lot].update(tri)
                    for lot in lots:
                        self.assertTrue(lot)
                        heights = [points[i][1] for i in lot]
                        self.assertLessEqual(min(heights), .487)
                        self.assertGreater(max(heights), 3)
                        self.assertTrue(all(32.5 < points[i][0] < 47.5 for i in lot))
            self.assertEqual(stream.read(), b"")
            self.assertEqual(names.count("homes"), 1)
            self.assertEqual(names.count("far"), 1)
        for suffix in ("c", "l"):
            page = DATA / f"yard_homes_{suffix}.jpg"
            self.assertTrue(page.read_bytes().startswith(b"\xff\xd8"))
