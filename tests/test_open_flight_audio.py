"""The Dogfight's recorded flight sounds (SD-157): licensed, credited, traceable and seamless."""
import hashlib
import json
import pathlib
import re
import unittest
import wave

ROOT = pathlib.Path(__file__).resolve().parents[1]
CUES = ROOT / "assets" / "source" / "audio" / "open-flight" / "cues.json"
RAW = ROOT / "assets" / "source" / "audio" / "open-flight" / "raw"
UNITY = ROOT / "unity" / "SpaceDragon" / "Assets" / "SpaceDragon"
AUDIO = UNITY / "Dogfight" / "Imported" / "AudioOpen"
ALLOWED = {"CC0", "Public domain", "CC BY 3.0", "CC BY 4.0"}


def content_sha256(path):
    """The file's SHA-256, or the one an unfetched Git LFS pointer names (which is the same thing)."""
    data = path.read_bytes()
    if data.startswith(b"version https://git-lfs.github.com/spec/v1"):
        return re.search(rb"oid sha256:([0-9a-f]{64})", data).group(1).decode(), None
    return hashlib.sha256(data).hexdigest(), data


class OpenFlightAudioTest(unittest.TestCase):
    def setUp(self):
        self.receipt = json.loads(CUES.read_text(encoding="utf-8"))
        self.cues = self.receipt["cues"]

    def test_every_cue_is_the_file_its_receipt_names(self):
        self.assertEqual({c["id"] for c in self.cues}, {"air-slow-loop", "air-fast-loop", "engine-loop", "roll-air", "brake-air"})
        for cue in self.cues:
            digest, data = content_sha256(AUDIO / cue["file"])
            self.assertEqual(digest, cue["sha256"], cue["id"])
            if data is not None:
                with wave.open(str(AUDIO / cue["file"]), "rb") as wav:
                    self.assertEqual((wav.getnchannels(), wav.getframerate(), wav.getsampwidth()), (1, 48000, 2), cue["id"])
            original = cue["original"]
            digest, _ = content_sha256(RAW / original["file"])
            self.assertEqual(digest, original["sha256"], "original of " + cue["id"])

    def test_licenses_allow_game_use_and_every_attribution_is_credited(self):
        credits = (AUDIO / "AUDIO_CREDITS.md").read_text(encoding="utf-8")
        for cue in self.cues:
            original = cue["original"]
            self.assertIn(original["license"], ALLOWED, cue["id"])
            self.assertIn("`" + cue["file"] + "`", credits)
            self.assertIn(original["page"], credits)
            author = re.sub(r"\s+", " ", original["author"]).strip()
            self.assertIn(author, credits, cue["id"])
        hud = (UNITY / "Runtime" / "Dogfight" / "DogfightHud.cs").read_text(encoding="utf-8")
        self.assertIn("Flight sounds: Work With Sounds", hud, "the CC BY credit shows in the game's pause panel")

    def test_loops_repeat_without_a_seam_and_leave_headroom(self):
        for cue in self.cues:
            measured = cue["measured"]
            self.assertLessEqual(measured["peak"], .54, cue["id"])
            if cue["loop"]:
                self.assertLessEqual(measured["seam_step"], measured["step_p999"], cue["id"] + ": the wrap is no bigger than an ordinary step")
                self.assertLess(measured["seam_level_jump_db"], 1.5, cue["id"] + ": no level jump across the wrap")
                self.assertLess(measured["level_spread_db"], 6, cue["id"] + ": no gust loud enough to hear the loop repeat")

    def test_the_scene_generator_loads_each_cue_by_name(self):
        generator = (UNITY / "Editor" / "Dogfight" / "DogfightProject.cs").read_text(encoding="utf-8")
        for cue in self.cues:
            self.assertIn('OpenAudio("' + cue["id"] + '"', generator)


if __name__ == "__main__":
    unittest.main()
