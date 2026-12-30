"""Read both cast streams independently and match them to the StoryData sources."""
import hashlib
import io
from pathlib import Path
import struct
import unittest


ROOT = Path(__file__).resolve().parents[1] / "unity/SpaceDragon"
CREW = ROOT / "Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoCrew"
DATA = ROOT / "StoryData"
WIDTHS = (12, 4, 4, 8, 4, 4)


class Packed(io.BytesIO):
    def count(self):
        return struct.unpack("<i", self.read(4))[0]

    def label(self):
        return self.read(self.read(1)[0]).decode("ascii")

    def indices(self):
        count = self.count()
        return struct.unpack(f"<{count}H", self.read(count * 2))

    def sparse(self, size):
        ids = self.indices()
        values = dict(zip(ids, (self.read(size) for _ in ids)))
        if len(values) != len(ids):
            raise AssertionError("Repeated vertex in sparse block")
        return values

    def bones(self):
        for _ in range(self.count()):
            self.label()
            self.read(30)


class StoryHomeTest(unittest.TestCase):
    def test_arena_parents_wear_the_workshop_helmets(self):
        for member in ("paul", "maria"):
            with self.subTest(member=member):
                helmet = (CREW / (member + ".helmet.bytes")).read_bytes()
                self.assertEqual(helmet[:4], b"SDH1")
                self.assertEqual(helmet, (DATA / (member + ".helmet")).read_bytes())

    def test_shared_cast_sidecars(self):
        for name in ("paul", "maria", "luke", "luna", "lyla"):
            with self.subTest(name=name):
                self.check_actor(name)

    def check_actor(self, name):
        original = DATA / ("tripo_" + name)
        shared = (CREW / (name + ".bytes")).read_bytes()
        cabin = Packed(shared)
        home = Packed((CREW / (name + ".home.bytes")).read_bytes())
        self.assertEqual(home.read(4), b"HOM1")
        self.assertEqual(home.read(32), hashlib.sha256(shared).digest())
        self.assertEqual(cabin.read(4), b"SCC1")
        cabin.seek(cabin.count() + 52, 1)  # common maps, height and four contact points
        cabin.bones()
        for _ in range(3):
            cabin.seek(cabin.count(), 1)
        face_count = cabin.count()
        self.assertEqual(cabin.count(), 2)
        face = [cabin.read(size * face_count) for size in WIDTHS]
        cabin.indices()
        cabin.indices()
        for _ in range(cabin.count()):
            self.assertNotEqual(cabin.label(), "suitFit")
            cabin.seek(cabin.count() * 14, 1)

        skin = Packed(original.with_suffix(".sdm").read_bytes())
        self.assertEqual(skin.read(4), b"SDM3")
        skin.bones()
        total = skin.count()
        self.assertEqual(skin.count(), 2)
        fields = [skin.read(size * total) for size in WIDTHS]
        self.assertEqual(skin.label(), "body")
        body = sorted(set(skin.indices()))
        self.assertEqual(skin.label(), "head")
        head = sorted(set(skin.indices()))
        # Runtime matches the edges by their unmodified atlas coordinates.
        # Ensure every match is the very same source point, even after a re-export.
        def uv_key(i):
            return fields[3][8*i:8*i+8]
        anchors = {uv_key(i): i for i in head}
        seam = {i for i in body if uv_key(i) in anchors}
        self.assertEqual(seam, set(head).intersection(body))
        self.assertTrue(all(anchors[uv_key(i)] == i for i in seam))
        self.assertEqual(home.count(), len(body))
        for size, stream in zip(WIDTHS, fields):
            expected = b"".join(stream[i * size:(i + 1) * size] for i in body)
            self.assertEqual(home.read(len(expected)), expected)

        wear = Packed(original.with_suffix(".wear").read_bytes())
        self.assertEqual(wear.read(4), b"WEAR")
        worn = wear.indices()
        self.assertEqual(tuple(body[i] for i in home.indices()), worn)
        self.assertEqual(home.read(len(worn) // 3 * 4), wear.read())

        shapes = {skin.label(): skin.sparse(12) for _ in range(skin.count())}
        fit = shapes["suitFit"]
        for source in (body, head):
            expected = {i: fit[k] for i, k in enumerate(source) if k in fit}
            self.assertEqual(home.sparse(12), expected)
        original_uv = [fields[3][k*8:k*8+8] for k in head]
        changed = {i: uv for i, uv in enumerate(original_uv) if uv != face[3][i*8:i*8+8]}
        self.assertTrue(changed)
        self.assertEqual(home.sparse(8), changed)

        # Match gear triangles and distances together to catch an order change.
        gear = Packed((DATA / (name + ".suit")).read_bytes())
        self.assertEqual(gear.read(4), b"SUIT")
        count = gear.count()
        self.assertEqual(cabin.count(), count)
        for stream in (gear, cabin):
            self.assertEqual(stream.count(), 3)
            stream.seek(sum(WIDTHS) * count, 1)
        for _ in range(3):
            n = gear.count()
            self.assertEqual(cabin.indices(), struct.unpack(f"<{n}i", gear.read(n * 4)))
            self.assertEqual(home.count(), n // 3)
            self.assertEqual(home.read(n // 3 * 4), gear.read(n // 3 * 4))
        self.assertEqual(home.read(), b"")


if __name__ == "__main__":
    unittest.main()
