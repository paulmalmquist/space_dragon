"""Adult developer relay. Loopback only, no account secrets in the game."""

import base64
import hashlib
import json
import math
import os
import re
import secrets
import sys
import time
from array import array
from pathlib import Path
from http.server import BaseHTTPRequestHandler, HTTPServer

from convai_http import ProviderError, post


ADDRESS = ("127.0.0.1", 47657)
TOPICS = frozenset(json.loads(Path(__file__).with_name("questions.json").read_text(encoding="utf8"))) | {
    "Tell me about yourself",  # Older OSCAR clients.
}
WORLDS = ("earth", "market-moon", "hatchery", "climbing-spires", "forge-ring", "viera")
PHASES = ("Idle", "Flying", "Aligning", "Charging", "Transit", "Arrival")
MANEUVERS = frozenset(("None TakeOff Land Hover Accelerate SlowDown Stop TurnLeft TurnRight Climb Dive "
                       "Bank BarrelRoll Loop Boost Invert Level Follow Landmark Evade Autopilot Travel "
                       "EnterOrbit ExitOrbit Jump Home Previous Objective Repair Scan").split())


class Invalid(Exception):
    def __init__(self, status=400):
        self.status = status


# Only fixed lines produced by the authoritative cockpit can reach the
# exact-speech channel. Never relay arbitrary text or markup as an event.
LINES = frozenset((
    "Clear.", "Steady.", "You have the helm.", "Patch secured.", "Orbit established.",
    "Clamps locked.", "Holding here.", "Nothing moving against us.", "I'll stay on its tail.",
    "I'll hold this heading.", "One fold. About nine seconds once we're lined up.",
    "I can roll, turn, scan, track a contact or plot a course. Take the stick whenever you like.",
    "Test flight. The navigation chart is open. Our story stays where we left it.",
    "The sky's clear. We can scout the first signal.", "We haven't set a course.", "No new distress signal yet.",
    "I tuck my wings and roll around our line of flight. Tap Q or E.",
    "Pick a clear route. I line up, charge the rings and fold through.",
))
READOUTS = re.compile(
    r"(?:Speed [0-9]{1,4}|[0-9]{1,6} metres to the orbital marker|"
    r"Hull [0-9]{1,3}\. Engines [0-9]{1,3}\. Weapons [0-9]{1,3}|"
    r"[0-9]{1,3} field repairs left\. [0-9]{1,5} salvage aboard|"
    r"[0-9]{1,3} hostile contacts\. Keep moving|"
    r"Keep the family clear\. [0-9]{1,3} contacts left in this wave)\."
)


def allowed_line(line, here, course):
    if line in LINES or READOUTS.fullmatch(line):
        return True
    name = here.replace("-", " ").title()
    if line in (name + ". We're clear. The helm is yours.", "We're near " + name + "."):
        return True
    if course != "none":
        target = course.replace("-", " ").title()
        return line in (target + ". I'll bring us around.", target + ". Course plotted.",
                        "We're pointed for " + target + ".")
    return False


def context(request):
    # Reconstruct from fixed tokens. Never pass an arbitrary utterance, freeform
    # line, identifier, microphone buffer or unknown snapshot field to Convai.
    if (not isinstance(request, dict) or set(request) != {"id", "action", "state", "result", "subject"}
            or any(not isinstance(v, str) for v in request.values())
            or not re.fullmatch(r"[\w.-]{1,80}", request["id"], flags=re.ASCII)
            or request["action"] not in ("Talk", "Speak")
            or (request["action"] == "Talk" and request["subject"] not in TOPICS)
            or (request["action"] == "Speak" and request["subject"] != "")):
        raise Invalid()
    fields = {k: v for k, _, v in (s.partition("=") for s in request["state"].split())}
    here, course = fields.get("place"), fields.get("course")
    phase, last = fields.get("phase"), fields.get("last")
    seen = fields.get("seen", "")
    if (here not in WORLDS or (course != "none" and course not in WORLDS)
            or phase not in PHASES or last not in MANEUVERS
            or not re.fullmatch(r"[0-9]{1,2}", seen) or not 0 < int(seen) < 64):
        raise Invalid()
    if request["action"] == "Speak" and not allowed_line(request["result"], here, course):
        raise Invalid()
    known = {w for i, w in enumerate(WORLDS) if int(seen) & (1 << i)}
    known.add(here)
    if course != "none":
        known.add(course)  # A confirmed navigation selection, not an arrival.
    report = (f"Fictional cockpit. Near {here}. Course {course}. Flight phase {phase}. "
              f"Last completed maneuver {last}. Speak one short sentence as Oscar. "
              "Use only these facts. Never invent a destination, action or arrival.")
    for key in ("velocity", "yaw", "pitch", "bank", "contacts", "hull", "engines", "weapons", "salvage", "charges"):
        value = fields.get(key, "")
        if re.fullmatch(r"-?[0-9]{1,6}([.,][0-9]{1,4})?%?", value):
            report += f" {key}={value}"
    choices = {"scene": ("Dogfight",), "crew": ("family",), "mission": ("defend", "explore"),
               "completed": ("defense", "unknown"), "mode": ("docked", "orbit", "free"),
               "abilities": ("scan,roll,boost",), "jumps": ("blocked", "available")}
    for key, allowed in choices.items():
        if fields.get(key) in allowed:
            report += f" {key}={fields[key]}"
    return report, known


def audio(events):
    """Convert Convai's ordered PCM16LE events to mono for Unity."""
    pcm, rate = bytearray(), 0
    for event in events:
        if event.get("type") == "error":
            raise ProviderError("voice error")
        if event.get("type") == "bot-turn-completed":
            data = event.get("data", {})
            if data.get("was_aborted") or data.get("was_interrupted"):
                raise ProviderError("incomplete reply")
        if event.get("type") != "audio-data":
            continue  # Action proposals, markup and tool calls are never dispatched.
        data = event["data"]
        hz, channels = data["sample_rate"], data["channels"]
        chunk = base64.b64decode(data["audio"], validate=True)
        if (type(hz) is not int or not 8000 <= hz <= 48000 or rate not in (0, hz)
                or type(channels) is not int or channels not in (1, 2) or len(chunk) % (2 * channels)):
            raise ProviderError("bad audio")
        rate = hz
        if channels == 2:
            stereo = array("h", chunk)
            if sys.byteorder != "little":
                stereo.byteswap()
            mono = array("h", ((l + r) // 2 for l, r in zip(stereo[::2], stereo[1::2])))
            if sys.byteorder != "little":
                mono.byteswap()
            chunk = mono.tobytes()
        pcm.extend(chunk)
        if len(pcm) > 2 * rate * 15:
            raise ProviderError("long audio")
    return (base64.b64encode(pcm).decode("ascii"), rate if pcm else 0,
            len(pcm) / (2 * rate) if rate else 0.0)


class Session:
    """One developer process and character. No persistent logs or user history."""

    def __init__(self, key, character, *, maximum=24, interval=2.0, send=post):
        self.key, self.character = key, character
        self.maximum, self.interval, self.send = maximum, interval, send
        self.attempts = self.replies = 0
        self.seconds = self.next_allowed = 0.0
        self.session = self.latest = None
        self.receipts = {}

    def turn(self, request):
        report, known = context(request)
        rid = request["id"]
        digest = hashlib.sha256(json.dumps(request, sort_keys=True).encode()).digest()
        if rid in self.receipts:
            if digest == self.receipts[rid] and self.latest and self.latest["id"] == rid:
                return self.latest
            raise Invalid(409)  # Stale, changed or previously timed out. Never repeat the charge.
        if self.attempts >= self.maximum or time.monotonic() < self.next_allowed:
            raise Invalid(429)
        self.receipts[rid] = digest
        self.next_allowed = time.monotonic() + self.interval
        self.attempts += 1
        body = dict(character_id=self.character, dynamic_info={"text": report},
                    tts_enabled=True, preserve_markdown_in_output=False)
        exact = request["action"] == "Speak"
        if exact:
            body["messages"] = [{"type": "trigger-message", "data": {
                "trigger_message": "<speak>" + request["result"] + "</speak>"}}]
        else:
            body["text"] = request["subject"]
        if self.session:
            body["character_session_id"] = self.session
        reply = self.send(body, self.key)
        text, session = reply.get("text"), reply.get("character_session_id")
        if (not isinstance(text, str) or not text.strip() or len(text) > 300 or "<" in text or ">" in text
                or not isinstance(session, str) or not 1 <= len(session) <= 256):
            raise ProviderError("invalid turn")
        # Reject the entire matching audio response too. Unvisited names stay local.
        words = re.sub("[^a-z]", "", text.lower())
        if any(w.replace("-", "") in words for w in set(WORLDS) - known):
            self.session = None
            raise ProviderError("undiscovered destination")
        pcm, rate, seconds = audio(reply.get("events", []))
        if exact and (text.strip() != request["result"] or not pcm):
            self.session = None
            raise ProviderError("unconfirmed game line")
        self.session = session
        self.replies += 1
        self.seconds += seconds
        self.latest = dict(id=rid, text=text.strip(), pcm=pcm, rate=rate, seconds=seconds, action="")
        return self.latest


class Handler(BaseHTTPRequestHandler):
    timeout = 3

    def log_message(self, *args):
        pass  # Includes untrusted request paths. No HTTP access logs.

    def do_POST(self):
        try:
            if self.path != "/turn" or self.headers.get("Origin") or self.headers.get("Transfer-Encoding"):
                raise Invalid()
            auth = self.headers.get("Authorization", "")
            if not auth.isascii() or not secrets.compare_digest(auth, "Bearer " + self.server.token):
                raise Invalid(401)
            length = self.headers.get("Content-Length", "")
            if (self.headers.get_content_type() != "application/json" or len(self.headers.get_all("Content-Length", [])) != 1
                    or not re.fullmatch("[0-9]{1,4}", length) or not 0 < int(length) <= 4096):
                raise Invalid()
            try:
                request = json.loads(self.rfile.read(int(length)))
            except (ValueError, RecursionError):
                raise Invalid() from None
            response = self.server.session.turn(request)
            status = 200
        except Invalid as exc:
            status, response = exc.status, {}
        except TimeoutError:
            status, response = 504, {}
        except Exception:
            status, response = 502, {}
        data = json.dumps(response).encode("ascii")
        self.send_response(status)
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)


class Server(HTTPServer):
    allow_reuse_address = False

    def handle_error(self, request, client_address):
        pass  # Disconnected Unity client. No traceback, request data or secrets.


def main():
    token = os.environ.get("OSCAR_LOCAL_TOKEN", "")
    key = os.environ.get("CONVAI_API_KEY")
    cid = os.environ.get("CONVAI_CHARACTER_ID")
    limit = int(os.environ.get("OSCAR_TURN_LIMIT", "24"))
    cost = float(os.environ.get("OSCAR_USD_PER_TURN", "0"))
    if (not key or not cid or not re.fullmatch(r"[A-Za-z0-9_-]{32,128}", token)
            or not 0 <= limit <= 100 or not math.isfinite(cost) or cost < 0):
        raise SystemExit("Set broker credentials, a random local token and valid usage limits.")
    session = Session(key, cid, maximum=limit)
    with Server(ADDRESS, Handler) as server:
        server.token, server.session = token, session
        print(f"Oscar local relay ready. Up to {limit} attempts. Ctrl+C to close.")
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            estimate = f"USD {session.attempts * cost:.4f}" if cost else "unknown"
            print(f"{session.attempts} attempts, {session.replies} replies, {session.seconds:.2f}s audio, "
                  f"estimated cost {estimate}.")


if __name__ == "__main__":
    try:
        main()
    except Exception:
        raise SystemExit("Could not start Oscar. Verify local configuration and port availability.") from None
