"""Boarding, cabin and chapter performances use the same family definitions.

The exterior view still reads a helmet, skeleton and complete suit from StoryData.
Check those inputs independently of the fitted portraits and home wardrobes.
"""
import json
import re
import struct
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT / "unity" / "SpaceDragon"
RUNTIME = UNITY / "Assets/SpaceDragon/Runtime"
MEMBERS = RUNTIME / "Family/FamilyMember.cs"
FIGURE = RUNTIME / "Dogfight/BoardingSuitFigure.cs"
STORY = UNITY / "StoryData"

def code(path):
    source = (RUNTIME / path).read_text(encoding="utf-8")
    return re.sub(r"\s+", "", re.sub(r"//[^\n]*", "", source))


def suits():
    # Lyla shares Luna's original skeleton, but the suit and helmet are her own.
    return re.findall(r'newFamilyMember\("(\w+)",[^"]*"(\w+)",', code(MEMBERS))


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
        for area in ("Story", "Dogfight"):
            assembly = RUNTIME / area / f"SpaceDragon.{area}.asmdef"
            self.assertIn("SpaceDragon.Family", json.loads(assembly.read_text())["references"])
        for path in ("Story/StoryCompany.cs", "Story/StoryShots.cs"):
            self.assertIn("cast.all", code(path), path)
            self.assertIn("newStorySuit(actor,paint)", code(path), path)
        chapter = code("Story/StorySuit.cs")
        boarding = code(FIGURE)
        cabin = code("Dogfight/CabinActor.cs")
        self.assertIn("member=wearer.member;", chapter)
        self.assertIn("Looks=>FamilyMember.ById;", boarding)
        self.assertIn("Looks.TryGetValue(", boarding)
        self.assertIn("look=Figure.Member;", cabin)
        for field in ("Plate", "Light", "Cloth"):
            self.assertIn("member." + field, chapter)
            self.assertIn("look." + field, boarding)
            self.assertIn("look." + field, cabin)
        self.assertIn("FamilyMember.ById[member].Plate", code("Family/FamilyHelmet.cs"))
        self.assertIn("newFamilyHelmet(", code("Dogfight/BoardingHelmet.cs"))
        for source in (chapter, boarding):
            self.assertIn("FamilyMember.SeamPulse(", source)

    def test_shared_motion_reaches_the_chapter_and_cabin(self):
        chapter = code("Story/StoryRig.Performance.cs")
        cabin = code("Dogfight/CabinCrew.cs")
        crew = code("Dogfight/CrewMotion.cs")
        self.assertIn("rhythm=member.Motion;", chapter)
        self.assertIn("rhythm.Breath(", chapter)
        self.assertIn("member.Motion.BlinkAge(", chapter)
        self.assertIn("actor.Figure.Member.Motion.Breath(", cabin)
        self.assertIn("post.Member.Motion", crew)
        for name in ("Paul", "Maria", "Luke", "Luna", "Lyla"):
            self.assertIn("newCrewPost(FamilyMember." + name + ",", crew)
        self.assertIn("FamilyMotion.Lid(motion.BlinkAge(", crew)
        for method in ("Openness", "Squint", "EyeTarget"):
            for source in (chapter, cabin):
                self.assertIn("FamilyMotion." + method + "(", source)

    def test_every_suit_reads_to_its_end(self):
        self.assertCountEqual(suits(), [("Paul", "paul"), ("Maria", "maria"), ("Luke", "luke"),
                                        ("Luna", "luna"), ("Lyla", "luna")])
        self.assertIn('Body=body+".sdm";', code(MEMBERS))
        self.assertIn('Suit=Id+".suit";', code(MEMBERS))
        for member, skeleton in suits():
            with self.subTest(member=member):
                body = skeleton + ".sdm"
                suit = member.lower() + ".suit"
                self.assertTrue((STORY / (member.lower() + ".helmet")).is_file())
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
