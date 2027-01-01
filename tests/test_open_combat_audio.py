"""The Dogfight combat set (SD-187): every cue present, readable, licensed, credited and within headroom."""
import array
import hashlib
import json
import pathlib
import re
import struct
import sys
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
SET = ROOT / "assets" / "source" / "audio" / "open-combat"
UNITY = ROOT / "unity" / "SpaceDragon" / "Assets" / "SpaceDragon"
CUES = UNITY / "Dogfight" / "Resources" / "DogfightCombat"
RULES = UNITY / "Runtime" / "Dogfight" / "CombatSoundRules.cs"
ALLOWED = {"CC0", "Public domain"}  # no on-screen credit needed, so the HUD stays untouched


def samples(path):
    data = path.read_bytes()
    magic, rate, channels, _ = struct.unpack("<iihh", data[:12])
    pcm = array.array("h"); pcm.frombytes(data[12:])
    if sys.byteorder != "little":
        pcm.byteswap()
    return magic, rate, channels, pcm


class OpenCombatAudioTest(unittest.TestCase):
    def setUp(self):
        self.receipt = json.loads((SET / "cues.json").read_text(encoding="utf-8"))
        self.cues = {c["id"]: c for c in self.receipt["cues"]}

    def test_every_cue_the_game_asks_for_exists_and_matches_its_receipt(self):
        names = set(re.findall(r'return "([a-z-]+)";', RULES.read_text(encoding="utf-8")))
        self.assertEqual(len(names), 32)
        self.assertEqual(set(self.cues), names)
        on_disk = {p.stem for p in CUES.glob("*.bytes")}
        self.assertEqual(on_disk, names, "no stray or missing cue files")
        for name, cue in self.cues.items():
            path = CUES / cue["file"]
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), cue["sha256"], name)
            self.assertTrue((CUES / (cue["file"] + ".meta")).exists(), name + " has a Unity .meta")
            self.assertEqual(name.endswith("-loop"), cue["loop"], name)

    def test_cue_files_read_as_the_game_reads_them_and_leave_headroom(self):
        for name, cue in self.cues.items():
            magic, rate, channels, pcm = samples(CUES / cue["file"])
            self.assertEqual((magic, rate), (0x31434453, 48000), name)
            self.assertIn(channels, (1, 2), name)
            self.assertEqual(len(pcm) % channels, 0, name)
            peak = max(abs(v) for v in pcm) / 32767
            self.assertGreater(peak, .05, name + " is not silent")
            self.assertLessEqual(peak, .501, name + " stays at or under the prepared peak")
            if not cue["loop"]:
                self.assertEqual(pcm[-channels:].tolist(), [0] * channels, name + " ends at silence")
                self.assertLess(cue["measured"]["onset_ms"], 200, name + " starts promptly")
            else:
                self.assertLess(cue["measured"]["seam_level_jump_db"], 1.5, name + ": no level jump across the wrap")
        self.assertLess(self.cues["laser-left"]["measured"]["seconds"], .3, "rapid-fire bolts stay short")

    def test_every_original_is_open_licensed_kept_and_credited(self):
        # A layer may come from a sibling set ("../../open-cockpit/raw/x.ogg"); each set keeps its own receipt and credits.
        sets = {}
        def lookup(src):
            folder = (SET / "raw" / src).resolve().parent
            if folder not in sets:
                by_file = {}
                for entry in json.loads((folder / "fetch-receipt.json").read_text(encoding="utf-8"))["files"]:
                    for kept in entry.get("kept") or []:
                        by_file[kept["file"]] = entry
                    if entry.get("file"):
                        by_file[entry["file"]] = entry
                sets[folder] = (by_file, (folder.parent / "README.md").read_text(encoding="utf-8"))
            by_file, credits = sets[folder]
            return folder, by_file[pathlib.PurePosixPath(src).name], credits
        for name, cue in self.cues.items():
            for layer in cue["layers"]:
                folder, entry, credits = lookup(layer["src"])
                self.assertIn(entry["license"], ALLOWED, layer["src"])
                self.assertIn(entry["page"], credits, layer["src"])
                self.assertTrue((SET / "raw" / layer["src"]).exists(), layer["src"] + " is kept")
                self.assertTrue((folder / "pages" / (entry["id"] + ".html")).exists(), "page of " + layer["src"])


if __name__ == "__main__":
    unittest.main()
