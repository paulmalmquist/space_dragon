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

    def test_game_mix_is_opt_in_for_road_and_flight_only(self):
        with patch.object(subprocess, "Popen", side_effect=InterruptedError) as start:
            for scene in ("town-drive", "dogfight"):
                for enabled in (False, True):
                    with self.assertRaises(InterruptedError):
                        film.record(self.out / "Game.exe", self.folder, scene, 640, game_mix=enabled)
                    command = start.call_args.args[0]
                    self.assertEqual("-filmGameMix" in command, enabled)
                    self.assertEqual(command[command.index("-offlineFilm") + 1], scene)
            with self.assertRaisesRegex(ValueError, "chapter"):
                film.record(self.out / "Game.exe", self.folder, "first-contact", 640, game_mix=True)
            self.assertEqual(start.call_count, 4)

    def test_game_mix_rejects_a_player_that_ignored_the_switch(self):
        with patch.object(subprocess, "Popen") as launch, patch.object(film, "diagnostics"):
            player = launch.return_value.__enter__.return_value
            player.poll.return_value = player.returncode = 0
            take = self.folder / "take.json"
            take.write_text('{"source":"Unity AudioRenderer"}')
            with self.assertRaisesRegex(ValueError, "game voices"):
                film.record(self.out / "Game.exe", self.folder, "dogfight", 640, game_mix=True)
            take.write_text('{"source":"Unity GameVoices"}')
            film.record(self.out / "Game.exe", self.folder, "dogfight", 640, game_mix=True)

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

    def test_scene_mix_requires_the_fixed_step_pcm_before_conversion(self):
        take = dict(source="Unity GameVoices", frames=7200, channels=2, rate=48000, platform="WindowsPlayer",
                    unityVersion="6000.6.7f1", width=960, height=540, markers=[])
        receipt = self.folder / "take.json"
        images = [Path(f"{i:06d}.jpg") for i in range(take["frames"])]
        samples = take["frames"] * 800
        for scene in ("town-drive", "dogfight"):
            take["scene"] = scene
            for bad in (dict(scene="first-contact"), dict(rate=44100), dict(channels=1)):
                wrong = {**take, **bad}
                receipt.write_text(json.dumps(wrong))
                with self.assertRaisesRegex(ValueError, "Unity GameVoices"):
                    film.encode(self.folder, wrong["scene"], self.stamp)
            receipt.write_text(json.dumps(take))
            with patch.object(Path, "glob", return_value=images), patch.object(film, "mux") as mux:
                with (self.folder / "mix.f32le").open("wb") as pcm:
                    pcm.truncate((samples - 1) * 8)
                with self.assertRaisesRegex(ValueError, "one game mix"):
                    film.encode(self.folder, scene, self.stamp)
                mux.assert_not_called()
                with (self.folder / "mix.f32le").open("wb") as pcm:
                    pcm.truncate(samples * 8)
                (self.folder / "movie.mp4").write_bytes(b"test")
                with contextlib.redirect_stdout(io.StringIO()):
                    film.encode(self.folder, scene, self.stamp)
                mux.assert_called_once()
            report = json.loads((self.folder / "report.json").read_bytes())
            self.assertEqual(report["audio"], dict(source="Unity GameVoices", sampleRate=48000,
                                                    samples=samples, channels=2))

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

    def chapter(self):
        # Opening offsets from ORBIT. Later events are synthetic timings,
        # including a whole lap over town, landing, bedtime and the day card.
        positions = [0, 120, 1105, 1993, 2882, 3679, 4287, 5520, 6654, 7123, 7643,
                     8707, 8804, 8886, 9056, 9161, 9820, 10450, 10720, 11200, 11750,
                     12300, 13000, 13500, 15100, 15700, 16500, 18100, 18400]
        return dict(source="Unity StoryVoice", frames=18520, rate=48000, channels=2, markers=[
            dict(frame=i, name=name) for i, name in zip(positions, film.CHAPTER_WINDOWS, strict=True)
        ])

    def test_chapter_cut_preserves_every_marker_at_normal_speed(self):
        take = self.chapter()
        spans = film.chapter_cut(take)
        kept = [n for start, end in spans for n in range(start, end)]
        self.assertTrue(7200 <= len(kept) <= 10800)
        self.assertEqual(kept, sorted(set(kept)))
        self.assertEqual(len(kept), take["frames"])
        self.assertEqual(kept[-1], self.chapter()["frames"] - 1)
        for before, after in zip(self.chapter()["markers"], take["markers"]):
            self.assertEqual(before["frame"], kept[after["frame"]], before["name"])
        self.assertTrue(set(range(8707, 9162)).issubset(kept))

    def test_chapter_cut_rejects_skips_and_backwards_events(self):
        for index in range(len(film.CHAPTER_WINDOWS)):
            take = self.chapter()
            del take["markers"][index]
            with self.assertRaisesRegex(ValueError, "Day 2"):
                film.chapter_cut(take)
        take = self.chapter()
        take["markers"][2]["frame"] = 1
        with self.assertRaisesRegex(ValueError, "marker"):
            film.chapter_cut(take)

    @unittest.skipUnless(shutil.which("ffmpeg") and shutil.which("ffprobe"), "FFmpeg required")
    def test_picture_and_pcm_use_identical_frame_windows(self):
        from array import array
        frames = self.folder / "frames"
        frames.mkdir()
        audio = self.folder / "mix.f32le"
        movie = self.folder / "movie.mp4"
        # Silence/black, then omitted material, then a bright tone. The first
        # bright pixel and the onset of the tone must still coincide.
        subprocess.run(["ffmpeg", "-v", "error", "-f", "lavfi", "-i",
                        "color=black:size=96x54:rate=60,drawbox=color=white:t=fill:enable='gte(n,18)'",
                        "-frames:v", "30", "-threads", "1", "-start_number", "0", str(frames / "%06d.jpg")],
                       check=True)
        tone = array("f", [.5, .5, .0, .0, -.5, -.5, .0, .0] * 200 * 12)
        audio.write_bytes(bytes(18 * 800 * 2 * 4) + tone.tobytes())
        film.mux(frames, audio, 48000, 2, movie, "Cut test", [(0, 6), (15, 27)])
        read = lambda *args: subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(movie), *args, "-"])
        pixels = read("-vf", "scale=1:1,format=gray", "-f", "rawvideo")
        self.assertEqual([x > 128 for x in pixels], [False] * 9 + [True] * 9)
        samples = array("f", read("-f", "f32le", "-ac", "1"))
        onset = next(i for i, x in enumerate(samples) if abs(x) > .1)
        self.assertLess(abs(onset - 9 * 800), 8)
        streams = json.loads(subprocess.check_output(
            ["ffprobe", "-v", "error", "-show_streams", "-of", "json", str(movie)]))["streams"]
        self.assertEqual(streams[1]["duration_ts"], 18 * 800)
