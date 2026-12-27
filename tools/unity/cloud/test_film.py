"""Exercise archive boundaries, clocks and JPEG conversion without a Unity installation."""
import contextlib
import io
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import film
import uba


class Film(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.folder = Path(temporary.name)
        self.sha = "a" * 40
        self.stamp = {"codeWord": "TEST", "commit": self.sha}
        self.src = self.folder / "player.zip"
        self.out = self.folder / "extracted"
        with ZipFile(self.src, "w") as z:
            z.writestr("bin/build-code-word.json", json.dumps(self.stamp))
            for name in ("Game.exe", "Game_Data/globalgamemanagers", "UnityPlayer.dll",
                         "Game_Data/StreamingAssets/Story/motion.sda"):
                z.writestr("bin/" + name, b"fixture")
            z.writestr("build.log", "private")

    def test_only_pinned_player(self):
        with self.assertRaises(uba.Stop):
            film.unpack(self.src, "0" * 40, self.out)
        with contextlib.redirect_stdout(io.StringIO()):
            executable, stamp = film.unpack(self.src, self.sha, self.out)
        self.assertEqual(stamp, self.stamp)
        self.assertEqual(executable, self.out / "Game.exe")
        self.assertFalse((self.out / "build.log").exists())
        with self.assertRaises(ValueError):
            film.film_player(executable, self.folder / "take", "0" * 40, "town-drive", 960)

    def test_combined_player_requires_the_actual_scene_inventory_and_sound_credits(self):
        assets = "bin/Game_Data/StreamingAssets/"
        with self.assertRaisesRegex(uba.Stop, "older player"):
            film.unpack(self.src, self.sha, self.out, "town-drive")
        with ZipFile(self.src, "a") as z:
            z.writestr(assets + "SpaceDragonCloudScenes.txt", "FrontDoor\r\nFirstContact\r\nTownDrive\r\nDogfight\r\n")
        with self.assertRaisesRegex(uba.Stop, "credits"):
            film.unpack(self.src, self.sha, self.out, "dogfight")
        with ZipFile(self.src, "a") as z:
            z.writestr(assets + "Credits/AUDIO_CREDITS.md", "license")
        for scene in ("first-contact", "town-drive", "dogfight"):
            with contextlib.redirect_stdout(io.StringIO()):
                executable, stamp = film.unpack(self.src, self.sha, self.out / scene, scene)
            self.assertEqual(executable.name, "Game.exe")
            self.assertEqual(stamp, self.stamp)

    def test_reject_swapped_scene_order(self):
        with ZipFile(self.src, "a") as z:
            z.writestr("bin/Game_Data/StreamingAssets/SpaceDragonCloudScenes.txt",
                       "FirstContact\nFrontDoor\nTownDrive\nDogfight")
        with self.assertRaisesRegex(uba.Stop, "scene inventory"):
            film.unpack(self.src, self.sha, self.out, "dogfight")

    def test_wrong_target_cannot_be_packaged(self):
        (self.folder / "report.json").write_text(json.dumps({"scene": "first-contact"}))
        with self.assertRaisesRegex(ValueError, "recording target"):
            film.package(self.folder, self.sha, "town-drive")

    def test_no_escape(self):
        with ZipFile(self.src, "a") as z:
            z.writestr("bin/../leak", b"unwanted")
        with contextlib.redirect_stdout(io.StringIO()), self.assertRaises(ValueError):
            film.unpack(self.src, self.sha, self.out)
        self.assertFalse((self.folder / "leak").exists())

    def test_reject_missing_step_or_partial_mix_before_encode(self):
        take = dict(frames=7200, scene="first-contact", channels=2, rate=48000, platform="WindowsPlayer")
        (self.folder / "take.json").write_text(json.dumps(take))
        with self.assertRaisesRegex(ValueError, "Missing or extra"):
            film.encode(self.folder, take["scene"], self.stamp)
        images = (Path(f"{i:06d}.jpg") for i in range(7200))
        with patch.object(Path, "glob", return_value=images), self.assertRaisesRegex(ValueError, "one game mix"):
            (self.folder / "mix.f32le").write_bytes(b"")
            film.encode(self.folder, take["scene"], self.stamp)

    @unittest.skipUnless(shutil.which("ffmpeg") and shutil.which("ffprobe"), "FFmpeg required")
    def test_full_range_jpegs_and_partial_last_aac_packet(self):
        frames = self.folder / "frames"
        frames.mkdir()
        audio = self.folder / "mix.f32le"
        movie = self.folder / "movie.mp4"
        subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i", "testsrc2=size=96x54:rate=60",
                        "-frames:v", "17", "-threads", "1", "-start_number", "0", str(frames / "%06d.jpg")],
                       check=True)
        audio.write_bytes(bytes(17 * 800 * 2 * 4))
        film.mux(frames, audio, 48000, 2, movie, "Encoder check")
        result = subprocess.check_output(["ffprobe", "-v", "error", "-show_streams", "-of", "json", str(movie)])
        picture, sound = json.loads(result)["streams"]
        self.assertEqual(picture["pix_fmt"], "yuv420p")
        self.assertEqual(picture["avg_frame_rate"], "60/1")
        self.assertEqual(picture["nb_frames"], "17")
        self.assertEqual(sound["duration_ts"], 17 * 800)
        self.assertEqual(sound["time_base"], "1/48000")
