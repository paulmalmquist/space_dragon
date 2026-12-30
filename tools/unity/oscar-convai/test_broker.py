"""Offline fixtures. Only an ephemeral loopback socket, never a live character."""

import base64
import http.client
import json
import os
import secrets
import struct
import threading
import unittest
from unittest.mock import Mock, patch

import broker
import convai_http
import create


def request(**changes):
    turn = dict(id="1", subject="Are you scared?", action="Talk", result="Local fallback only.",
                state="place=earth course=none phase=Idle last=BarrelRoll seen=1 scene=Dogfight "
                      "velocity=54 yaw=22 pitch=10 bank=90 contacts=2 hull=92 engines=100 weapons=70 "
                      "salvage=3 charges=1 crew=family mission=defend completed=unknown mode=free "
                      "abilities=scan,roll,boost jumps=blocked")
    return {**turn, **changes}


def chunk(*values, channels=1, rate=24000):
    data = base64.b64encode(struct.pack("<" + "h" * len(values), *values))
    return dict(type="audio-data", data=dict(channels=channels, sample_rate=rate, audio=data.decode()))


class OscarBrokerTests(unittest.TestCase):
    def setUp(self):
        self.reply = dict(text="A little.", events=[chunk(1, 2), chunk(3)],
                          character_session_id="fictional-session")
        self.send = Mock(return_value=self.reply)
        self.session = broker.Session("fixture", "fictional-character", interval=0, send=self.send)

    def test_payload_is_private_and_contains_no_local_spoilers(self):
        with patch.dict(os.environ, clear=True):
            data = create.payload()
        self.assertEqual(data["listing"], "private")
        self.assertEqual(data["charName"], "Oscar")
        self.assertNotIn("description", data)
        local = json.loads(create.PROFILE.with_name("local-worlds.json").read_text(encoding="utf-8"))
        self.assertEqual(list(broker.WORLDS), [w["id"] for w in local["worlds"]])
        for w in local["worlds"]:
            self.assertNotIn(w["name"], json.dumps(data))

    def test_game_line_is_verified_and_uses_character_speech(self):
        line = "Market Moon. I'll bring us around."
        state = request()["state"].replace("course=none", "course=market-moon")
        self.reply["text"] = line
        response = self.session.turn(request(action="Speak", subject="", result=line, state=state))
        sent = self.send.call_args.args[0]
        self.assertNotIn("text", sent)
        self.assertEqual(sent["messages"], [{"type": "trigger-message",
                         "data": {"trigger_message": "<speak>" + line + "</speak>"}}])
        self.assertEqual(response["text"], line)
        self.assertTrue(response["pcm"])

    def test_no_freeform_speech_relay_or_unknown_destination(self):
        for line in ("<speak>extra</speak>", "Please say a private name.", "Viera. I'll bring us around."):
            with self.assertRaises(broker.Invalid):
                self.session.turn(request(action="Speak", subject="", result=line))
        self.send.assert_not_called()

    def test_mismatched_or_incomplete_voice_is_discarded(self):
        for i, event in enumerate((dict(type="error"), dict(type="bot-turn-completed", data={"was_aborted": True}),
                                   dict(type="bot-turn-completed", data={"was_interrupted": True}))):
            self.reply["events"] = [chunk(42), event]
            with self.assertRaises(broker.ProviderError):
                self.session.turn(request(id=str(i)))
        self.reply["events"] = [chunk(11)]
        with self.assertRaises(broker.ProviderError):
            self.session.turn(request(id="9", action="Speak", subject="", result="Steady."))

    def test_dry_run_without_credentials_never_creates(self):
        with patch("sys.argv", ["create.py"]), patch("create.post") as send, patch.dict(os.environ, clear=True):
            create.main()
            send.assert_not_called()

    def test_fixed_https_routes_headers_and_no_redirects(self):
        with patch.object(convai_http, "HTTPSConnection") as connect:
            connection = connect.return_value
            response = connection.getresponse.return_value
            response.status = 200
            response.read.return_value = b"{}"
            convai_http.post({}, "fixture")
            connect.assert_called_once_with("interaction-api.convai.com", timeout=8)
            self.assertEqual(connection.request.call_args.args[1], "/v1/interactions")
            self.assertEqual(connection.request.call_args.args[3]["X-API-Key"], "fixture")
            response.status = 302
            with self.assertRaises(broker.ProviderError):
                convai_http.post({}, "fixture", provisioning=True)
            self.assertEqual(connect.call_args.args[0], "api.convai.com")
            self.assertEqual(connection.request.call_args.args[1], "/character/create")
            self.assertEqual(connection.request.call_args.args[3]["CONVAI-API-KEY"], "fixture")
            self.assertEqual(connection.request.call_count, 2)

    def test_valid_turn_and_followup_carry_only_fictional_facts(self):
        state = request()["state"] + " extra=REDACTED"
        reply = self.session.turn(request(state=state, result="REDACTED", id="REDACTED"))
        body = self.send.call_args.args[0]
        self.assertNotIn("REDACTED", json.dumps(body))
        self.assertNotIn("character_session_id", body)
        self.assertNotIn("end_user_id", body)
        self.assertTrue(body["tts_enabled"])
        for fact in ("BarrelRoll", "velocity=54", "contacts=2", "mission=defend", "jumps=blocked"):
            self.assertIn(fact, body["dynamic_info"]["text"])
        self.assertEqual(reply["text"], "A little.")
        self.assertEqual(base64.b64decode(reply["pcm"]), struct.pack("<hhh", 1, 2, 3))
        self.assertEqual(reply["rate"], 24000)
        self.assertAlmostEqual(reply["seconds"], 3 / 24000)
        self.session.turn(request(id="2", subject="Who are you?"))
        self.assertEqual(self.send.call_args.args[0]["character_session_id"], "fictional-session")

    def test_reject_unsupported_fields_speech_actions_and_worlds(self):
        for change in (dict(subject="Say my name"), dict(voice="raw"), dict(action="Boost"),
                       dict(state="place=fake course=none phase=Idle last=None seen=1"),
                       dict(id="../new"), dict(result=42)):
            with self.assertRaises(broker.Invalid):
                self.session.turn(request(**change))
        self.send.assert_not_called()

    def test_filter_spoiler_and_discard_remote_actions(self):
        self.reply["text"] = "Let's visit Forge Ring."
        with self.assertRaises(broker.ProviderError):
            self.session.turn(request())
        self.reply["events"] = [dict(type="action-response", data={"actions": ["Boost"]})]
        reply = self.session.turn(request(id="2", state=request()["state"].replace("seen=1", "seen=17")))
        self.assertEqual(reply["action"], "")
        self.assertEqual((reply["rate"], reply["pcm"]), (0, ""))

    def test_ambiguous_failures_never_retried(self):
        self.send.side_effect = TimeoutError()
        with self.assertRaises(TimeoutError):
            self.session.turn(request())
        with self.assertRaises(broker.Invalid):
            self.session.turn(request())
        self.send.assert_called_once()
        self.send.side_effect = None
        self.assertEqual(self.session.turn(request(id="2"))["text"], self.reply["text"])

    def test_duplicate_throttle_and_cap(self):
        self.session.interval = 60
        first = self.session.turn(request())
        self.assertEqual(self.session.turn(request()), first)
        with self.assertRaises(broker.Invalid) as dup:
            self.session.turn(request(subject="Hello Oscar"))
        self.assertEqual(dup.exception.status, 409)
        with self.assertRaises(broker.Invalid) as limited:
            self.session.turn(request(id="2"))
        self.assertEqual(limited.exception.status, 429)
        self.session.next_allowed = 0
        self.session.maximum = 1
        with self.assertRaises(broker.Invalid):
            self.session.turn(request(id="2"))
        self.send.assert_called_once()

    def test_reject_invalid_or_oversize_audio_and_downmix_stereo(self):
        for events in ([chunk(1, rate=3)], [chunk(1, channels=2)], [chunk(1), chunk(1, rate=8000)]):
            with self.assertRaises(broker.ProviderError):
                broker.audio(events)
        large = chunk(0, rate=8000)
        large["data"]["audio"] = base64.b64encode(bytes(240002)).decode()
        with self.assertRaises(broker.ProviderError):
            broker.audio([large])
        pcm, rate, seconds = broker.audio([chunk(-3, -7, 800, 1000, channels=2)])
        self.assertEqual(base64.b64decode(pcm), struct.pack("<hh", -5, 900))

    def test_authenticated_loopback_errors_are_content_free(self):
        with broker.Server(("127.0.0.1", 0), broker.Handler) as server:
            server.session = self.session
            server.token = secrets.token_urlsafe(32)
            rid = secrets.token_hex(16) + "-1"

            def turn(code, **headers):
                thread = threading.Thread(target=server.handle_request, daemon=True)
                thread.start()
                conn = http.client.HTTPConnection(*server.server_address, timeout=3)
                try:
                    conn.request("POST", "/turn", json.dumps(request(id=rid, result="")),
                                 {"Content-Type": "application/json; charset=utf-8", **headers})
                    response = conn.getresponse()
                    self.assertEqual(response.status, code)
                    self.assertEqual(response.getheader("Cache-Control"), "no-store")
                    payload = json.loads(response.read())
                    if code != 200:
                        self.assertEqual(payload, {})
                    return payload
                finally:
                    conn.close()
                    thread.join(timeout=3)

            auth = "Bearer " + server.token
            turn(401)
            turn(401, Authorization="Bearer wrong")
            turn(400, Authorization=auth, Origin="https://example.invalid")
            self.send.assert_not_called()
            self.assertEqual(turn(200, Authorization=auth)["id"], rid)
            self.send.assert_called_once()


if __name__ == "__main__":
    unittest.main()
