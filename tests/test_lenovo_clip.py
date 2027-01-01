"""Local recorder fixtures. No Unity process or real player assets."""
from copy import deepcopy
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from tools.clip import lenovo


class LenovoClipTests(unittest.TestCase):
    def test_local_control_switches_stay_with_the_correct_scene(self):
        for scene, option, flag in [("first-contact", "hands", "-storyOldMotion"),
                                    ("first-contact", "contact", "-storyOldShots"),
                                    ("first-contact", "story-looks", "-storyNewLooks"),
                                    ("town-drive", "street", "-oldStreetProps"),
                                    ("town-drive", "houses-cars", "-oldHouses")]:
            with self.subTest(scene=scene), tempfile.TemporaryDirectory() as tmp:
                player = Path(tmp) / "Player.exe"
                with patch.object(lenovo.film.subprocess, "Popen", side_effect=OSError("fixture")) as launch:
                    with self.assertRaisesRegex(OSError, "fixture"):
                        lenovo.film.record(player, Path(tmp), scene, 960, software=False, comparison=option)
                    self.assertIn(flag, launch.call_args.args[0])
                    if option == "houses-cars":
                        self.assertEqual(launch.call_args.args[0][-2:], ["-oldHouses", "-oldCars"])
                    if option == "contact":
                        self.assertEqual(launch.call_args.args[0][-4:],
                                         ["-storyOldMotion", "touch,heels", "-storyOldShots", "heads"])
                        with self.assertRaises(ValueError):
                            lenovo.film.record(player, Path(tmp), scene, 960, software=True, comparison=option)
                    with self.assertRaises(ValueError):
                        lenovo.film.record(player, Path(tmp), "dogfight", 960, software=False, comparison=option)
                    launch.assert_called_once()

    def test_the_whole_look_and_every_marker_survive_both_short_and_long_takes(self):
        for spacing in (200, 720):
            with self.subTest(spacing=spacing):
                # A non-integer second boundary exercises both sides of the edit.
                positions = [i * spacing + (2737 if i >= 5 else 0) for i in range(29)]
                take = dict(frames=positions[-1] + 120, source="Unity StoryVoice", channels=2, rate=48000,
                            markers=[dict(name=name, frame=frame) for name, frame in
                                     zip(lenovo.film.CHAPTER_WINDOWS, positions, strict=True)])
                result = deepcopy(take)
                with patch.object(lenovo.film, "CHAPTER_WINDOWS", lenovo.chapter_windows(take)):
                    spans = lenovo.film.chapter_cut(result)
                kept = [f for start, stop in spans for f in range(start, stop)]
                self.assertTrue(7200 <= len(kept) <= 10800)
                self.assertEqual([kept[m["frame"]] for m in result["markers"]], positions)
                self.assertTrue(set(range(positions[4], positions[5] + 1)).issubset(kept))

    def test_map_choice_verifier_and_resume_after_encoder_failure(self):
        for route, selection, first in (("town-drive", "v001", "hall"), ("town-afternoon", "v002", "afternoon")):
            with self.subTest(route=route), tempfile.TemporaryDirectory() as tmp:
                root = Path(tmp)
                player = root / "Game.exe"
                player.write_bytes(b"fixture")
                stamp = dict(codeWord="TEST", commit="b" * 40)
                (root / "build-code-word.json").write_text(json.dumps(stamp))
                output = root / "capture"
                args = [route, "--player", str(player), "--revision", stamp["commit"], "--out", str(output)]

                def record(exe, folder, scene, width, *, software, game_mix):
                    self.assertEqual(os.environ["SD_TOWN_MAP"], selection)
                    self.assertEqual((scene, software, game_mix), ("town-drive", False, True))
                    (folder / "take.json").write_text(json.dumps(
                        dict(source="Unity GameVoices", markers=[dict(name=first)])))

                # Restoring an emptied Windows environment can drop empty Git
                # settings for later subprocesses. Swap in a private dictionary.
                with patch.object(os, "environ", dict(os.environ, SD_TOWN_MAP="saved")), patch.object(lenovo.film, "record", side_effect=record) as launch, \
                        patch.object(lenovo.film, "encode") as encode, patch.object(lenovo.subprocess, "run") as verify:
                    encode.side_effect = OSError("encoder stopped")
                    with self.assertRaises(OSError):
                        lenovo.main(args)
                    verify.assert_not_called()
                    self.assertEqual(os.environ["SD_TOWN_MAP"], "saved")
                    raw = (output / "take.json").read_bytes()
                    encode.side_effect = None
                    lenovo.main(args + ["--resume"])
                    launch.assert_called_once()
                    self.assertEqual((output / "take.json").read_bytes(), raw)
                    self.assertEqual(verify.call_args.args[0][-3:], ["verify-offline", str(output.resolve()), stamp["commit"]])
                    self.assertTrue(verify.call_args.kwargs["check"])
