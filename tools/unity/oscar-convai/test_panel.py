"""VERANDA offline checks. No provider, browser, audio, clipboard or player."""

import base64
import io
import json
import os
from pathlib import Path
import queue
import secrets
import threading
import time
import tkinter as tk
import unittest
from unittest.mock import MagicMock, Mock, patch
import wave

import panel


CID = "Oscar-hyphen_001"


def private(**changes):
    return {**dict(character_id=CID, character_name="Oscar", listing="private",
                   memory_settings={"enabled": False}, voice_type="stock-test", language_code="en-US"),
            **changes}


class PanelTests(unittest.TestCase):
    def setUp(self):
        self.key = secrets.token_hex(24)
        # A missed patch must fail rather than submit a request or start a player.
        for target in (panel.api, panel.subprocess):
            name = "HTTPSConnection" if target is panel.api else "Popen"
            block = patch.object(target, name, side_effect=AssertionError("Unexpected external operation"))
            block.start()
            self.addCleanup(block.stop)

    def test_lookup_is_fixed_tls_post_and_large_enough_for_backstory(self):
        with patch.object(panel.api, "HTTPSConnection") as connect:
            conn = connect.return_value
            reply = conn.getresponse.return_value
            reply.status = 200
            reply.read.return_value = json.dumps(private(backstory="a" * 6000)).encode()
            self.assertEqual(panel.account(self.key), CID)
            connect.assert_called_once_with("api.convai.com", timeout=10)
            method, route, body, headers = conn.request.call_args.args
            self.assertEqual((method, route), ("POST", "/character/get"))
            self.assertEqual(json.loads(body), {"charName": "Oscar"})
            self.assertEqual(headers["CONVAI-API-KEY"], self.key)
            self.assertEqual(panel.account(self.key, CID), CID)
            self.assertEqual(json.loads(conn.request.call_args.args[2]), {"charID": CID})
            self.assertEqual(conn.close.call_count, 2)
            reply.status = 302
            with self.assertRaises(panel.api.ProviderError):
                panel.account(self.key)
            self.assertEqual(conn.request.call_count, 3)

    def test_bad_input_never_leaves_panel(self):
        with patch.object(panel.api, "get_character") as get:
            for key, cid in (("", ""), ("bad\nvalue", ""), ("fixture", "../bad"), ("fixture", "A" * 129)):
                with self.assertRaises(panel.Notice):
                    panel.account(key, cid)
            get.assert_not_called()

    def test_private_oscar_only(self):
        with patch.object(panel.api, "get_character") as get:
            for change in (dict(character_id="other-000"), dict(character_name="Another"),
                           dict(listing="public"), dict(listing="unlisted"), dict(voice_type=" "),
                           dict(memory_settings={"enabled": True}), dict(memory_settings={"enabled": "false"}),
                           dict(language_code="fr-FR")):
                get.return_value = private(**change)
                with self.assertRaises(panel.Notice):
                    panel.account(self.key, CID)
            get.return_value = private(character_name="OSCAR")
            del get.return_value["memory_settings"]
            self.assertEqual(panel.account(self.key), CID)

    def test_creation_only_after_unambiguous_name_miss(self):
        with patch.object(panel.api, "get_character") as get, patch.object(panel.api, "post") as send:
            for status, cid, expected in ((404, "", "missing"), (404, CID, "error"),
                                          (403, "", "error"), (500, "", "error")):
                get.side_effect = panel.api.ProviderError("untrusted", status=status)
                box = queue.Queue()
                panel.run_job(box, lambda: panel.account(self.key, cid))
                kind, message = box.get_nowait()
                self.assertEqual(kind, expected)
                self.assertNotIn("untrusted", message)
            send.assert_not_called()

    def test_creation_uses_private_payload_and_rechecks_result(self):
        with patch.object(panel.api, "get_character", return_value=private()) as get, \
                patch.object(panel.api, "post", return_value={"charID": CID}) as send:
            self.assertEqual(panel.provision(self.key), CID)
            self.assertEqual(send.call_args.args[0]["listing"], "private")
            self.assertTrue(send.call_args.kwargs["provisioning"])
            get.assert_called_once_with(self.key, character_id=CID)

    def test_ambiguous_failure_never_repeats_or_discloses_credentials(self):
        with patch.object(panel.api, "post", side_effect=TimeoutError(self.key)) as send:
            box = queue.Queue()
            panel.run_job(box, lambda: panel.provision(self.key))
            status, message = box.get_nowait()
            self.assertEqual(status, "error")
            self.assertNotIn(self.key, message)
            send.assert_called_once()
        panel.run_job(box, Mock(side_effect=RuntimeError(self.key)))
        self.assertNotIn(self.key, str(box.get_nowait()))

    def test_preview_uses_one_approved_turn_and_wraps_pcm_in_wave(self):
        raw = b"\x00\x00\x01\x00\xfe\xff"
        sound = Mock(SND_MEMORY=1, SND_NODEFAULT=2)
        session = Mock(attempts=0)
        session.turn.return_value = dict(pcm=base64.b64encode(raw), rate=24000)
        with patch.dict("sys.modules", winsound=sound):
            panel.audition(session)
        session.turn.assert_called_once_with(dict(id="test1", action="Talk", result="", subject="Are you scared?",
                                                 state="place=earth course=none phase=Idle last=None seen=1 scene=Dogfight mission=explore"))
        with wave.open(io.BytesIO(sound.PlaySound.call_args.args[0]), "rb") as wav:
            self.assertEqual(wav.getparams()[:3], (1, 2, 24000))
            self.assertEqual(wav.readframes(3), raw)
        session.turn.return_value = dict(pcm="", rate=0)
        with self.assertRaises(panel.Notice):
            panel.audition(session)

    def test_budget_bounds(self):
        for value in ("0", "25", "-1", "", "5.5", "1000"):
            with self.assertRaises(panel.Notice):
                panel.attempt_limit(value)
        for value in (1, 10, 24):
            self.assertEqual(panel.attempt_limit(str(value)), value)

    def test_launch_environment_and_shutdown_even_on_failure(self):
        session = Mock(maximum=10, attempts=1)
        relay = MagicMock()
        with patch.object(Path, "is_file", return_value=True), \
                patch.object(panel.broker, "Server", return_value=relay) as factory, \
                patch.object(panel.subprocess, "Popen") as spawn, \
                patch.dict(os.environ, {"CONVAI_API_KEY": self.key, "Convai_Character_ID": CID}, clear=True):
            spawn.return_value.wait.return_value = 0
            self.assertEqual(panel.fly(session), 0)
            factory.assert_called_once_with(panel.broker.ADDRESS, panel.broker.Handler)
            self.assertIs(relay.session, session)
            args, kwargs = spawn.call_args
            self.assertEqual(Path(args[0][0]).name, "SpaceDragonStory.exe")
            self.assertEqual(tuple(args[0][1:]), panel.FLAGS)
            self.assertNotIn(self.key, str(spawn.call_args))
            self.assertEqual(kwargs["env"], {"OSCAR_TURN_LIMIT": "9", "OSCAR_LOCAL_TOKEN": relay.token})
            self.assertRegex(relay.token, "^[0-9a-f]{64}$")
            relay.shutdown.assert_called_once()
            spawn.side_effect = OSError()
            with self.assertRaises(OSError):
                panel.fly(session)
            self.assertEqual(relay.shutdown.call_count, 2)

    def test_busy_relay_never_starts_player(self):
        with patch.object(Path, "is_file", return_value=True), \
                patch.object(panel.broker, "Server", side_effect=OSError()), \
                patch.object(panel.subprocess, "Popen") as spawn:
            with self.assertRaises(panel.Notice):
                panel.fly(Mock())
            spawn.assert_not_called()

    def test_withdrawn_ui_no_automatic_actions_double_launch_or_saved_key(self):
        try:
            root = tk.Tk()
        except tk.TclError:
            self.skipTest("No graphical session for the withdrawn Tk test")
        root.withdraw()
        panel_ui = panel.Panel(root)
        self.addCleanup(panel_ui.close)

        def finish():
            end = time.monotonic() + 3
            while panel_ui.job and time.monotonic() < end:
                root.update()
                time.sleep(.015)
            self.assertIsNone(panel_ui.job)

        settle = threading.Event()
        with patch.object(panel.api, "get_character", return_value=private()) as get, \
                patch.object(panel, "fly", side_effect=lambda _: int(not settle.wait(1))) as launch:
            self.assertEqual(root.state(), "withdrawn")
            self.assertEqual(panel_ui.limit.get(), "10")
            self.assertTrue(panel_ui.key_entry.cget("show"))
            panel_ui.key.set(self.key)
            get.assert_not_called()
            panel_ui.launch()
            launch.assert_not_called()
            panel_ui.check()
            finish()
            get.assert_called_once()
            self.assertIsNotNone(panel_ui.session)
            panel_ui.limit.set("25")
            panel_ui.launch()
            launch.assert_not_called()
            panel_ui.limit.set("1")
            panel_ui.launch()
            panel_ui.launch()
            settle.set()
            finish()
            launch.assert_called_once()
            self.assertIsNone(panel_ui.session)
            self.assertEqual(panel_ui.key.get(), "")


if __name__ == "__main__":
    unittest.main()
