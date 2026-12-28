"""The Dogfight's boarding member wears chapter one's suit.

BoardingSuitFigure (Runtime/Dogfight) reads the same StoryData files as the story's StorySuit,
but the Dogfight assembly doesn't reference the story's, so its colour list is a copy. These
checks keep the copy equal to StoryCompany's and make sure every suit file it names reads to
its end the way the figure reads it.
"""
import re
import struct
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT / "unity" / "SpaceDragon"
COMPANY = UNITY / "Assets/SpaceDragon/Runtime/Story/StoryCompany.cs"
FIGURE = UNITY / "Assets/SpaceDragon/Runtime/Dogfight/BoardingSuitFigure.cs"
STORY = UNITY / "StoryData"

COLOUR = r"new Color\(([^)]*)\)"


def numbers(text):
    return tuple(round(float(part.strip().rstrip("f")), 4) for part in text.split(","))


def company_looks():
    found = {}
    for member, suit, plate, light, cloth in re.findall(
            r'new StorySuit\(cast\.(\w+), "([\w.]+)", paint, ' + COLOUR + ", " + COLOUR + ", " + COLOUR,
            COMPANY.read_text(encoding="utf-8")):
        found[member] = (suit, numbers(plate), numbers(light), numbers(cloth))
    return found


def figure_looks():
    found = {}
    for member, body, suit, plate, light, cloth in re.findall(
            r'\["(\w+)"\] = new Look \{ body = "([\w.]+)", suit = "([\w.]+)", plate = ' + COLOUR
            + ", light = " + COLOUR + ", cloth = " + COLOUR,
            FIGURE.read_text(encoding="utf-8")):
        found[member] = (body, suit, numbers(plate), numbers(light), numbers(cloth))
    return found


def read_suit(path):
    data = path.read_bytes()
    assert data[:4] == b"SUIT", path
    at = 4
    count, parts = struct.unpack_from("<ii", data, at)
    at += 8 + count * (12 + 4 + 4 + 8 + 4 + 4)
    triangles = []
    for _ in range(parts):
        (length,) = struct.unpack_from("<i", data, at)
        at += 4
        indices = struct.unpack_from("<%di" % length, data, at)
        at += 4 * length + 4 * (length // 3)
        assert max(indices) < count, path
        triangles.append(length // 3)
    (clothes,) = struct.unpack_from("<i", data, at)
    at += 4 + 2 * clothes + 4 * (clothes // 3)
    return count, triangles, at == len(data)


def read_skeleton(path):
    data = path.read_bytes()
    assert data[:4] == b"SDM3", path
    at = 4
    (count,) = struct.unpack_from("<i", data, at)
    at += 4
    names = []
    for _ in range(count):
        length = data[at]
        names.append(data[at + 1:at + 1 + length].decode("utf-8"))
        at += 1 + length + 2 + 12 + 16
    return names


class BoardingSuitTests(unittest.TestCase):
    def test_colours_match_chapter_one(self):
        company, figure = company_looks(), figure_looks()
        self.assertEqual(set(company), {"paul", "maria", "luke", "luna", "lyla"})
        self.assertEqual(set(figure), set(company))
        for member, (suit, plate, light, cloth) in company.items():
            self.assertEqual(figure[member][1:], (suit, plate, light, cloth), member)

    def test_every_suit_reads_to_its_end(self):
        for member, (body, suit, *_rest) in figure_looks().items():
            with self.subTest(member=member):
                count, triangles, whole = read_suit(STORY / suit)
                self.assertTrue(whole, suit + " has bytes the figure would not read")
                self.assertGreaterEqual(len(triangles), 3, suit + " needs under, plate and light pieces")
                self.assertTrue(all(t > 1000 for t in triangles[:3]), suit)
                names = read_skeleton(STORY / body)
                for part in ("Pelvis", "Head", "Spine2", "L UpperArm", "R UpperArm", "L Forearm", "R Forearm",
                             "L Hand", "R Hand", "L Thigh", "R Thigh", "L Calf", "R Calf", "L Foot", "R Foot"):
                    self.assertIn("Bip01 " + part, names, body)

    def test_pictures_are_there(self):
        for name in ("armor_c.jpg", "armor_n.jpg", "armor_m.png", "weave_c.jpg", "weave_n.jpg", "weave_m.png"):
            self.assertTrue((STORY / name).is_file(), name)
            self.assertIn('"' + name + '"', FIGURE.read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
