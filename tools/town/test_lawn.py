"""Check the original Town Drive material with no Asset Store dependency."""
import io
import math
from pathlib import Path
import statistics
import struct
import unittest

try:
    from PIL import Image, ImageStat
except ImportError:
    Image = None

TURF = (Path(__file__).resolve().parents[2] / "unity/SpaceDragon/Assets/SpaceDragon"
        / "TownDrive/Runtime/Resources/TownDriveTurf.bytes")


class LawnTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        with TURF.open("rb") as src:
            cls.header = struct.unpack("<4sf", src.read(8))
            cls.maps = []
            for _ in range(2):
                size, = struct.unpack("<i", src.read(4))
                cls.maps.append((size, src.read(size)))
            cls.trailing = src.read(1)

    def test_runtime_format(self):
        self.assertEqual(self.header, (b"SDT1", 12.0))
        self.assertFalse(self.trailing)
        for size, data in self.maps:
            self.assertTrue(4 <= size <= 8 * 1024**2)
            self.assertEqual(size, len(data))
            self.assertTrue(data.startswith(b"\xff\xd8") and data.endswith(b"\xff\xd9"))

    @unittest.skipUnless(Image, "Decoded map tests require Pillow")
    def test_wrap_is_continuous(self):
        for (_, data), n in zip(self.maps, (3072, 1536)):
            with Image.open(io.BytesIO(data)) as image:
                self.assertEqual((image.mode, image.size), ("RGB", (n, n)))
                pixels = image.load()
                for horizontal in (True, False):
                    def step(i, j):
                        a, b = (pixels[i-1, j], pixels[i, j]) if horizontal else (
                            pixels[j, i-1], pixels[j, i])
                        return sum(abs(x-y) for x, y in zip(a, b))

                    boundary = statistics.mean(step(0, j) for j in range(n))
                    interior = statistics.mean(step(i, j) for i in range(1, n, 31)
                                               for j in range(0, n, 13))
                    self.assertGreater(interior, 1)
                    self.assertLess(boundary, interior * 1.3)

    @unittest.skipUnless(Image, "Decoded map tests require Pillow")
    def test_grass_at_flight_height(self):
        with Image.open(io.BytesIO(self.maps[0][1])) as image:
            # Each block covers half a metre. Bound broad irrigation bands
            # separately from the tiny differences that make blades visible.
            distant = ImageStat.Stat(image.resize((24, 24), Image.Resampling.BOX))
            self.assertLess(max(distant.stddev), 4.5)
            self.assertGreater(min(distant.stddev), .6)
            self.assertGreater(ImageStat.Stat(image.convert("L")).stddev[0], 14)

    @unittest.skipUnless(Image, "Decoded map tests require Pillow")
    def test_normal_lengths(self):
        with Image.open(io.BytesIO(self.maps[1][1])) as image:
            pixels = image.load()
            vectors = [tuple(c / 127.5 - 1 for c in pixels[i, j])
                       for i in range(0, image.width, 17) for j in range(0, image.height, 17)]
            lengths = [math.hypot(*v) for v in vectors]
            self.assertAlmostEqual(statistics.mean(lengths), 1.0, delta=.05)
            self.assertLess(statistics.pstdev(lengths), .09)
            self.assertGreater(statistics.mean(v[2] for v in vectors), .5)
