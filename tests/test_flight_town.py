"""Verify the flight town with the same binary layout as StorySet."""
import struct
import unittest
from pathlib import Path

DATA = Path(__file__).resolve().parents[1] / "unity/SpaceDragon/StoryData"


class District(unittest.TestCase):
    def test_replacements(self):
        with (DATA / "town.sds").open("rb") as f:
            def count():
                return struct.unpack("<I", f.read(4))[0]

            self.assertEqual(f.read(4), b"SDT1")
            found = []
            for _ in range(count()):
                k = f.read(f.read(1)[0]).decode()
                found.append(k)
                size, groups = count(), count()
                points = list(struct.iter_unpack("<fff", f.read(12*size)))
                f.seek(8*size, 1)
                used = set()
                for _ in range(groups):
                    n = count()
                    self.assertEqual(n % 3, 0)
                    if k not in ("district", "homes", "arcade"):
                        f.seek(4*n, 1)
                        continue
                    used.update(i for i, in struct.iter_unpack("<I", f.read(4*n)))
                    self.assertTrue(all(i < size for i in used))
                if k == "homes":
                    a = removed = 0
                    while a < 140148:
                        end = a + (46 if points[a+4][1] > 2 else 30)
                        active = sum(i in used for i in range(a,end))
                        self.assertIn(active, (0,end-a))
                        removed += active == 0
                        a = end
                    self.assertEqual(removed,42)
                if k == "arcade":
                    self.assertEqual(groups,1)
                    self.assertTrue(10000 < n <= 12000*3)
                    self.assertTrue(all(-347 < z < -310 for x,y,z in points))
                    self.assertTrue(all(-.2 < y < 8 for x,y,z in points))
                if k == "district":
                    self.assertEqual(groups,1)
                    self.assertTrue(0 < n <= 51000*3)
                    self.assertTrue(all(-1 < y < 20 for x,y,z in points))
            self.assertEqual(found.count("district"),1)
            self.assertEqual(found.count("homes"),1)
            self.assertEqual(found.count("arcade"),1)
            self.assertEqual(f.read(),b"")
        for suffix in ("c","l"):
            self.assertTrue((DATA/f"town_arcade_{suffix}.jpg").read_bytes().startswith(b"\xff\xd8"))
            self.assertTrue((DATA/f"town_district_{suffix}.jpg").read_bytes().startswith(b"\xff\xd8"))
