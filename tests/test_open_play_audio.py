"""Luke's Playground and Arena sounds and the Town Drive guide voice (SD-187): present, readable, licensed and credited."""
import array
import hashlib
import json
import pathlib
import re
import struct
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SET = ROOT / "assets" / "source" / "audio" / "open-play"
UNITY = ROOT / "unity" / "SpaceDragon" / "Assets" / "SpaceDragon"
CUES = UNITY / "Playground" / "Runtime" / "Resources" / "PlaygroundSound"
GAMES = [UNITY / "Playground" / "Runtime" / name for name in ("PlaygroundGame.cs", "ArenaGame.cs")]
GUIDE = UNITY / "TownDrive" / "Runtime" / "Resources" / "TownDriveGuideVoice.bytes"
GUIDE_LINES = ROOT / "tools" / "story" / "cfg" / "town_guide.json"


def samples(path):
    data = path.read_bytes()
    magic, rate, channels, _ = struct.unpack("<iihh", data[:12])
    pcm = array.array("h"); pcm.frombytes(data[12:])
    if sys.byteorder != "little":
        pcm.byteswap()
    return magic, rate, channels, pcm


class OpenPlayAudioTest(unittest.TestCase):
    def setUp(self):
        self.cues = {c["id"]: c for c in json.loads((SET / "cues.json").read_text(encoding="utf-8"))["cues"]}

    def test_every_sound_the_games_ask_for_has_a_recording(self):
        asked = set()
        for game in GAMES:
            asked |= set(re.findall(r'recorded\.Pick\("([a-z]+)"', game.read_text(encoding="utf-8")))
        self.assertEqual(len(asked), 18)
        takes = {name.split("-")[0] for name in self.cues}
        self.assertEqual(takes, asked, "one recording per sound, plus takes")
        self.assertEqual({p.stem for p in CUES.glob("*.bytes")}, set(self.cues), "no stray or missing files")
        for name in ("jump", "land"):
            self.assertIn(name + "-3", self.cues, name + " has three takes")
        for name, cue in self.cues.items():
            path = CUES / cue["file"]
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), cue["sha256"], name)
            self.assertTrue((CUES / (cue["file"] + ".meta")).exists(), name + " has a Unity .meta")

    def test_files_read_as_the_game_reads_them(self):
        for name, cue in self.cues.items():
            magic, rate, channels, pcm = samples(CUES / cue["file"])
            self.assertEqual((magic, rate, channels), (0x31434453, 48000, 1), name)
            peak = max(abs(v) for v in pcm) / 32767
            self.assertGreater(peak, .05, name)
            self.assertLessEqual(peak, .501, name)
            self.assertEqual(pcm[-1], 0, name + " ends at silence")
            self.assertLess(cue["measured"]["onset_ms"], 60, name + " lands on the action")
            self.assertLess(cue["measured"]["seconds"], 2, name + " stays short")

    def test_every_original_is_cc0_kept_and_credited(self):
        credits = (SET / "README.md").read_text(encoding="utf-8")
        sources = {e["id"]: e for e in json.loads((SET / "sources.json").read_text(encoding="utf-8"))["sources"]}
        for cue in self.cues.values():
            for layer in cue["layers"]:
                src = layer["src"]
                path = (SET / "raw" / src).resolve()
                self.assertTrue(path.exists(), src + " is kept")
                if src.startswith(".."):
                    self.assertIn("open-combat", str(path), src)
                    continue
                entry = sources[src.split("--")[0] if "--" in src else src.rsplit(".", 1)[0]]
                self.assertEqual(entry["license"], "CC0", src)
                self.assertIn(entry["page"], credits, src)
                self.assertTrue((SET / "raw" / "pages" / (entry["id"] + ".html")).exists(), "page of " + src)

    def test_town_guide_voice_holds_every_line(self):
        lines = json.loads(GUIDE_LINES.read_text(encoding="utf-8"))
        ids = list(lines["lines"])
        data = GUIDE.read_bytes()
        self.assertTrue((GUIDE.parent / (GUIDE.name + ".meta")).exists())
        found, at = [], 0
        while at < len(data):
            length, shift = 0, 0
            while True:  # BinaryWriter string: 7-bit length
                b = data[at]; at += 1; length |= (b & 0x7F) << shift; shift += 7
                if b < 0x80:
                    break
            found.append(data[at:at + length].decode("utf-8")); at += length
            size = struct.unpack_from("<i", data, at)[0]; at += 4
            self.assertGreater(size, 22050 * 2 // 2, found[-1] + " is at least half a second")
            at += size
        self.assertEqual(found, ids)


if __name__ == "__main__":
    unittest.main()


DRIVE = ROOT / "assets" / "source" / "audio" / "open-drive"
DRIVE_CUES = UNITY / "TownDrive" / "Runtime" / "Resources" / "TownDriveSound"


class OpenDriveAudioTest(unittest.TestCase):
    """The Town Drive's recorded car, door, belt, engine, road and footstep sounds (SD-187)."""

    def setUp(self):
        self.cues = {c["id"]: c for c in json.loads((DRIVE / "cues.json").read_text(encoding="utf-8"))["cues"]}

    def test_every_file_is_one_the_drive_asks_for(self):
        code = "".join((UNITY / "TownDrive" / "Runtime" / name).read_text(encoding="utf-8")
                       for name in ("TownDriveDepartureSound.cs", "TownDriveRoadSound.cs"))
        asked = set(re.findall(r'"([a-z]+(?:-[a-z]+)*)"', code)) & {p.stem for p in DRIVE_CUES.glob("*.bytes")}
        self.assertEqual({p.stem for p in DRIVE_CUES.glob("*.bytes")}, set(self.cues))
        self.assertEqual(asked, set(self.cues), "every recording is named in the drive's code")
        for name, cue in self.cues.items():
            path = DRIVE_CUES / cue["file"]
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), cue["sha256"], name)
            self.assertTrue((DRIVE_CUES / (cue["file"] + ".meta")).exists(), name)
            magic, rate, channels, pcm = samples(path)
            self.assertEqual((magic, rate, channels), (0x31434453, 48000, 1), name + " is mono, as TownDriveRecordings reads it")
            self.assertLessEqual(max(abs(v) for v in pcm) / 32767, .801, name)
            if cue["loop"]:
                self.assertLess(cue["measured"]["seam_level_jump_db"], 1.5, name)
            else:
                self.assertEqual(pcm[-1], 0, name)

    def test_cruise_layers_do_not_replay_a_passing_car(self):
        # A clean seam can still have a surge in the middle. At constant speed the
        # 200 ms windows should stay within 3 dB, including across the loop seam.
        for name in ("tires-loop", "air-loop"):
            _, rate, _, pcm = samples(DRIVE_CUES / self.cues[name]["file"])
            window = rate // 5
            loop = pcm + pcm[:window]
            power = [sum(v * v for v in loop[i:i + window]) for i in range(0, len(pcm), window // 2)]
            self.assertLess(max(power), 2 * min(power), name)

    def test_every_original_is_cc0_kept_and_credited(self):
        credits = (DRIVE / "README.md").read_text(encoding="utf-8")
        sources = {e["id"]: e for e in json.loads((DRIVE / "sources.json").read_text(encoding="utf-8"))["sources"]}
        for cue in self.cues.values():
            for layer in cue["layers"]:
                src = layer["src"]
                self.assertTrue((DRIVE / "raw" / src).exists(), src)
                if src.startswith(".."):
                    if "open-flight" in src:  # the credited wind recording, CC BY 4.0
                        self.assertIn("Flixberry Entertainment | CC BY 4.0", credits, src)
                    continue
                entry = sources[src.split("--")[0] if "--" in src else src.rsplit(".", 1)[0]]
                self.assertEqual(entry["license"], "CC0", src)
                self.assertIn(entry["page"], credits, src)
                self.assertTrue((DRIVE / "raw" / "pages" / (entry["id"] + ".html")).exists(), src)


CONTACT = ROOT / "assets" / "source" / "audio" / "open-contact"
CONTACT_CUES = UNITY / "Runtime" / "Resources" / "ContactSound"
PACK = ROOT / "unity" / "SpaceDragon" / "StoryData" / "sounds.snd"


class OpenContactAudioTest(unittest.TestCase):
    """First Contact's recorded room, yard, steps, block and pod, and The Hum's swapped effects (SD-187)."""

    def test_first_contact_files_are_the_ones_it_asks_for(self):
        code = (UNITY / "Runtime" / "ContactSound.cs").read_text(encoding="utf-8")
        names = set(re.findall(r'"([a-z]+(?:-loop)?)"', code.split("RecordedNames")[1].split(";")[0]))
        cues = {c["id"]: c for c in json.loads((CONTACT / "cues.json").read_text(encoding="utf-8"))["cues"]}
        self.assertEqual(set(cues), names)
        self.assertEqual({p.stem for p in CONTACT_CUES.glob("*.bytes")}, names)
        for name, cue in cues.items():
            path = CONTACT_CUES / cue["file"]
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), cue["sha256"], name)
            self.assertTrue((CONTACT_CUES / (cue["file"] + ".meta")).exists(), name)
            magic, rate, channels, pcm = samples(path)
            self.assertEqual((magic, rate, channels), (0x31434453, 48000, 1), name)
        for step in ("floor", "grass"):
            self.assertLess(cues[step]["measured"]["seconds"], .22, step + " ends before the next step")

    def test_the_hum_pack_holds_the_swapped_effects_and_nothing_else_moved(self):
        import struct as s
        story = json.loads((CONTACT / "story-cues.json").read_text(encoding="utf-8"))
        data = PACK.read_bytes()
        self.assertEqual(data[:4], b"SND1")
        at, found = 8, {}
        for _ in range(s.unpack("<i", data[4:8])[0]):
            n = data[at]; name = data[at + 1:at + 1 + n].decode(); at += 1 + n
            rate, channels, frames = s.unpack("<iBi", data[at:at + 9]); at += 9
            body = data[at:at + channels * ((frames + 1) // 2)]; at += len(body)
            rows = s.unpack("<i", data[at:at + 4])[0]; at += 4 + 14 * rows
            found[name] = (rate, channels, frames, hashlib.sha256(body).hexdigest())
        self.assertEqual(at, len(data))
        self.assertEqual(len(story["cues"]), 22)
        for cue in story["cues"]:
            self.assertEqual(found[cue["id"]], (cue["rate"], cue["channels"], cue["frames"], cue["sha256"]), cue["id"])
        self.assertIn("open-contact", (PACK.parent / "NOTICE.md").read_text(encoding="utf-8"))

    def test_every_original_is_kept_licensed_and_credited(self):
        credits = (CONTACT / "README.md").read_text(encoding="utf-8")
        sources = {e["id"]: e for e in json.loads((CONTACT / "sources.json").read_text(encoding="utf-8"))["sources"]}
        for receipt in ("cues.json", "story-cues.json"):
            for cue in json.loads((CONTACT / receipt).read_text(encoding="utf-8"))["cues"]:
                for layer in cue["layers"]:
                    src = layer["src"]
                    path = CONTACT / "raw" / src
                    listen = path.parent / "listen" / (pathlib.Path(src).stem + ".ogg")
                    self.assertTrue(path.exists() or listen.exists(), src)
                    if src.startswith(".."):
                        continue
                    entry = sources[src.split("--")[0] if "--" in src else src.rsplit(".", 1)[0]]
                    self.assertIn(entry["license"], {"CC0", "CC BY 3.0"}, src)
                    self.assertIn(entry["page"], credits, src)
