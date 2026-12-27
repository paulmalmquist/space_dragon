"""Exercise chapter proof, player launch and publication without executing a player."""
from contextlib import redirect_stdout
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import chapter
from uba import Stop


GUID = "0123456789abcdef" * 2


def evidence(step, guid=GUID):
    lines = [f"BUILD {guid}"]
    lines.append(f"PASS {step}")
    return "private test log\r\n" + "".join("[FrontDoor] " + line + "\r\n" for line in lines)


class Chapter(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.archive = self.root / "native.zip"
        self.output = self.root / "chapter"
        self.sha = "b" * 40
        self.build = dict(commit=self.sha, codeWord="TEST")
        with ZipFile(self.archive, "w") as z:
            z.writestr("bin/build-code-word.json", json.dumps(dict(self.build, extra="private")))
            for name in ("Game.exe", "Game_Data/globalgamemanagers", "UnityPlayer.dll",
                         "Game_Data/StreamingAssets/Story/motion.sda"):
                z.writestr("bin/" + name, b"fixture")
            z.writestr("bin/Game_Data/StreamingAssets/SpaceDragonCloudScenes.txt",
                       "FrontDoor\nFirstContact\nTownDrive\nDogfight\n")
            z.writestr("bin/Game_Data/StreamingAssets/Credits/AUDIO_CREDITS.md", "fixture")

    def test_three_launches_one_isolated_campaign_only_receipt_retained(self):
        saves = []

        def play(cmd, *, cwd, env, timeout, stdin, stdout, stderr):
            step = int(cmd[cmd.index("-frontDoorRehearsal") + 1])
            folder = Path(env["SD_FRONT_DOOR_OUTPUT"])
            self.assertTrue(folder.is_absolute() and folder.is_dir())
            self.assertNotIn("UNITY_SECRET_KEY", env)
            self.assertEqual(step, len(saves) + 1)
            self.assertIn("-force-driver-type-warp", cmd)
            self.assertIn("-force-d3d11", cmd)
            self.assertIn("-humTiming", cmd)
            self.assertNotIn("-offlineFilm", cmd)
            self.assertEqual(Path(cmd[0]), cwd / "Game.exe")
            self.assertTrue(Path(cmd[0]).is_file())
            self.assertEqual((stdin, stdout, stderr), (subprocess.DEVNULL,) * 3)
            self.assertGreater(timeout, 0)
            slot = folder / "disposable-rehearsal"
            if step == 1:
                slot.mkdir()
            else:
                self.assertTrue(slot.is_dir())
            saves.append(folder)
            Path(cmd[cmd.index("-logFile") + 1]).write_text(evidence(step), encoding="utf-8-sig")
            return subprocess.CompletedProcess(cmd, 0)

        with patch.dict(os.environ, UNITY_SECRET_KEY="private"), patch.object(chapter.subprocess, "run", play), \
                redirect_stdout(io.StringIO()) as captured:
            chapter.check(self.archive, self.sha, self.output)
        self.assertEqual(len(saves), 3)
        self.assertEqual(len(set(saves)), 1)
        self.assertFalse(saves[0].exists())
        self.assertEqual(list(self.output.iterdir()), [self.output / "report.json"])
        receipt = json.loads((self.output / "report.json").read_text(encoding="utf-8"))
        self.assertEqual(receipt["build"], self.build)
        self.assertEqual(receipt["result"], "PASS")
        self.assertEqual(receipt["markers"], ["PASS 1", "PASS 2", "PASS 3"])
        self.assertNotIn("private", captured.getvalue() + json.dumps(receipt))

    def test_log_rejects_partial_mixed_and_erroneous_evidence(self):
        log = self.root / "player.log"
        good = evidence(1)
        for invalid in (good.replace("PASS 1", ""), good.replace("BUILD", "MISSING"),
                        good.replace("PASS 1", "PASS 2"), evidence(1, "0" * 32), evidence(1, "bad"),
                        good + "[FrontDoor] FAIL private", good + "System.NullReferenceException: private",
                        good + "Shader error in private", good + evidence(1)):
            with self.subTest(log=invalid):
                log.write_text(invalid, encoding="utf-8")
                with self.assertRaises(Stop) as result:
                    chapter.proof(log, 1)
                self.assertNotIn("private", str(result.exception))
        log.write_text(good, encoding="utf-8")
        with self.assertRaises(Stop):
            chapter.proof(log, 2)

    def test_failed_launch_exposes_only_known_rehearsal_diagnostics(self):
        log = self.root / "private.log"
        for message in ("timeout", "wrong scene checkpoint", "missing sunrise"):
            log.write_text("private note\n[FrontDoor] FAIL " + message + "\n", encoding="utf-8")
            self.assertEqual(chapter.failure_reason(log), message)
        log.write_text("[FrontDoor] FAIL timeout private", encoding="utf-8")
        self.assertEqual(chapter.failure_reason(log), "unknown player error")

    def test_wrong_revision_exit_or_timeout_cannot_publish(self):
        with patch.object(chapter.subprocess, "run") as launch, redirect_stdout(io.StringIO()):
            with self.assertRaises(Stop):
                chapter.check(self.archive, "a" * 40, self.output)
            launch.assert_not_called()
            launch.side_effect = [subprocess.CompletedProcess([], 1), subprocess.TimeoutExpired([], 1)]
            for message in ("exited unsuccessfully", "timed out"):
                with self.assertRaisesRegex(Stop, message):
                    chapter.check(self.archive, self.sha, self.output)
                self.assertFalse(self.output.exists())
            self.assertEqual(launch.call_count, 2)

    def test_cold_start_must_use_same_build(self):
        def play(cmd, **kwargs):
            step = int(cmd[-1])
            slot = Path(kwargs["env"]["SD_FRONT_DOOR_OUTPUT"]) / "disposable-rehearsal"
            slot.mkdir(exist_ok=True)
            log = Path(cmd[cmd.index("-logFile") + 1])
            log.write_text(evidence(step, GUID if step == 1 else "a" * 32), encoding="utf-8")
            return subprocess.CompletedProcess(cmd, 0)

        with patch.object(chapter.subprocess, "run", play), redirect_stdout(io.StringIO()), \
                self.assertRaisesRegex(Stop, "build changed"):
            chapter.check(self.archive, self.sha, self.output)
        self.assertFalse(self.output.exists())
