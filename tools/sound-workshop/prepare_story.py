"""Swap The Hum's weakest code-made effects for recorded designs, inside its one sound pack (SD-187).

The Hum (chapter one) keeps every sound in unity/SpaceDragon/StoryData/sounds.snd ("SND1": per sound a name,
rate, channels, frame count, IMA ADPCM per channel, then lip-sync rows), made by tools/story. This script designs
the listed effects with prepare_combat.py's engine from the originals in assets/source/audio/open-contact/raw and
its sibling sets, resamples each to the pack's 32 kHz, trims or pads it to the original's exact length and channel
count, encodes it with tools/story/adpcm.c and writes it back in place. Every other entry is copied byte for byte,
so the music, the voices and the timing of the chapter are untouched. The receipt keeps each replaced entry's
original SHA-256, so the swap can be undone from git.

    python3 tools/sound-workshop/prepare_story.py [--check]
"""
import hashlib
import json
import os
import struct
import subprocess
import sys
import tempfile

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import prepare_combat as base  # noqa: E402

ROOT = base.ROOT
PACK = os.path.join(ROOT, "unity", "SpaceDragon", "StoryData", "sounds.snd")
RECEIPT = os.path.join(ROOT, "assets", "source", "audio", "open-contact", "story-cues.json")
base.RAW = os.path.join(ROOT, "assets", "source", "audio", "open-contact", "raw")
C, P, K, D = "../../open-combat/raw/", "../../open-play/raw/", "../../open-cockpit/raw/", "../../open-drive/raw/"

def room(n):  # the electrical hum repeated with crossfades, and the yard far off through the walls
    layers = [{"src": "oga-electronic-device-loop.flac", "len": 1.74, "af": "lowpass=f=700", "gain": -8,
               "delay": round(1.45 * i, 2), "fade": [.3, .3]} for i in range(n)]
    return layers + [{"src": "oga-amb-morning.ogg", "at": 30.0, "len": 1.45 * n + .3, "af": "lowpass=f=1200", "gain": -6}]

RECIPE = [
    {"id": "amb_room", "ch": 1, "len": 12.0, "loop": 1.0, "rms": -33.0,
     "why": "The living room's quiet: a fridge-like hum and the yard heard faintly through the walls.", "layers": room(9)},
    {"id": "amb_night", "ch": 2, "len": 18.0, "loop": 2.0, "rms": -28.0,
     "why": "The yard at night: crickets on both sides and a little wind.",
     "layers": [
         {"src": "oga-crickets.mp3", "len": 11.4, "pan": -.55, "fade": [1.0, 1.0]},
         {"src": "oga-crickets.mp3", "len": 11.4, "pan": .5, "delay": 8.6, "fade": [1.0, 1.0]},
         {"src": "oga-crickets.mp3", "at": 3.0, "len": 8.4, "rate": .97, "pan": .1, "delay": 4.0, "gain": -5, "fade": [1.0, 1.0]},
         {"src": "oga-park-wind.wav", "at": 40.0, "len": 20.0, "af": "lowpass=f=1500", "gain": -12}]},
    {"id": "wind", "ch": 2, "len": 8.5, "loop": 1.2, "rms": -24.0,
     "why": "Wind across the yard and the launch field.",
     "layers": [
         {"src": "oga-park-wind.wav", "at": 30.0, "len": 9.7, "pan": -.4},
         {"src": "oga-park-wind.wav", "at": 80.0, "len": 9.7, "pan": .4, "gain": -1}]},
    # Crash() moves the pod for .95 s. Preserve the existing pack slot, but finish the pass before landing.
    {"id": "streak", "ch": 2, "len": 5.66, "attack": .09, "release": .05,
     "why": "One left-to-right rush crossing the house before the impact, with room for speech afterwards.",
     "layers": [
         {"src": P + "oga-air-whoosh.wav", "at": .87, "len": .76, "rate": 1.07, "pan": -.5,
          "af": "asoftclip=type=tanh:threshold=0.18", "fade": [.2, .35]},
         {"src": P + "oga-air-whoosh.wav", "at": .96, "len": .79, "rate": .88, "pan": .5, "delay": .25,
          "af": "asoftclip=type=tanh:threshold=0.18", "fade": [.39, .32]}]},
    {"id": "whump", "ch": 2, "len": 4.42, "attack": .001, "release": 2.5,
     "why": "The pod hits the ground: a deep thump, a metal knock and the ground settling.",
     "layers": [
         {"src": "oga-muffled-distant-explosion.wav", "len": 4.42},
         {"src": "oga-crash-collision.ogg", "len": .58, "rate": .7, "gain": -6, "af": "lowpass=f=5000"},
         {"src": "oga-cannon-hit.ogg", "at": .6, "len": 3.0, "delay": .35, "gain": -14, "af": "lowpass=f=2000", "pan": .3}]},
    {"id": "hiss", "ch": 1, "len": 1.5, "attack": .01, "release": .6,
     "why": "The pod venting as it cools.",
     "layers": [{"src": C + "oga-steam-release-sounds--steam_hisses_-_Marker_#2.wav", "len": 1.5, "af": "highpass=f=400"}]},
    {"id": "fence", "ch": 1, "len": 1.3, "attack": .005, "release": .4,
     "why": "The loose fence panel lifting: wood knocking against wood.",
     "layers": [
         {"src": "oga-wooden-dice-3.flac", "len": 1.3, "rate": .6, "af": "lowpass=f=4000"},
         {"src": D + "oga-different-steps--wood03.ogg", "len": .3, "rate": .7, "gain": -4}]},
    {"id": "creak", "ch": 1, "len": 1.6, "attack": .05, "release": .5,
     "why": "The fence panel's long creak as it swings.",
     "layers": [{"src": "oga-boardgame-piece-wobbles--wobble03.ogg", "at": .1, "len": 1.6, "rate": .55, "af": "lowpass=f=3500"}]},
    {"id": "thruston", "ch": 1, "len": 1.6, "attack": .002, "release": .5,
     "why": "The boot flames lighting: a pop and a rising roar.",
     "layers": [
         {"src": C + "oga-sci-fi-sounds--thrusterFire_000.ogg", "len": 1.6, "fade": [.15, .4]},
         {"src": C + "oga-boost-or-launch-or-thruster-sound-ef.mp3", "len": .5, "gain": -6}]},
    {"id": "thrust", "ch": 1, "len": 6.0, "loop": .8, "rms": -21.0,
     "why": "The boot flames holding: a steady jet roar.",
     "layers": [
         {"src": C + "oga-sci-fi-sounds--thrusterFire_002.ogg", "len": 5.0, "fade": [.4, .4]},
         {"src": C + "oga-sci-fi-sounds--thrusterFire_004.ogg", "len": 5.0, "delay": 2.6, "gain": -1, "fade": [.4, .4]},
         {"src": C + "oga-thruster.ogg", "len": 6.8, "gain": -9}]},
]
for i, (src, rate) in enumerate([("stone01", 1.0), ("stone01", 1.07), ("wood03", .9), ("stone01", .94)]):
    RECIPE.append({"id": f"tile{i}", "ch": 1, "len": .17, "attack": .001, "release": .07,
                   "why": "A step on the living room's tile, one of four takes.",
                   "layers": [{"src": D + f"oga-different-steps--{src}.ogg", "at": .03 if src == "stone01" else .01, "len": .17, "rate": rate}]})
for i, (side, rate) in enumerate([("l", 1.0), ("r", 1.0), ("l", 1.08), ("r", .93)]):
    RECIPE.append({"id": f"grass{i}", "ch": 1, "len": .24, "attack": .001, "release": .1,
                   "why": "A step on the yard's grass, one of four takes.",
                   "layers": [{"src": f"oga-grass-step-{side}.flac", "len": .24, "rate": rate}]})
for i, (n, at, rate) in enumerate([(2, 0, 1.0), (1, 0, 1.0), (4, 0, 1.0), (2, 0, 1.12)]):
    RECIPE.append({"id": f"block{i}", "ch": 1, "len": .16, "attack": .001, "release": .06,
                   "why": "A toy block set down, one of four sizes.",
                   "layers": [{"src": f"oga-wooden-dice-{n}.flac", "at": at, "len": .16, "rate": rate}]})


STEP = [7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130,
        143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282,
        1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630,
        9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767]
MOVE = [-1, -1, -1, -1, 2, 4, 6, 8] * 2


def decode_adpcm(body, frames):
    """tools/story/adpcm.c in reverse, as the game decodes it: one channel, two samples a byte."""
    p = k = 0; out = np.zeros(frames)
    for i in range(frames):
        c = (body[i >> 1] >> (4 * (i & 1))) & 15; st = STEP[k]; q = st >> 3
        if c & 4: q += st
        if c & 2: q += st >> 1
        if c & 1: q += st >> 2
        p = max(-32768, min(32767, p - q if c & 8 else p + q)); k = max(0, min(88, k + MOVE[c])); out[i] = p
    return out / 32768


def entry_rms_db(data, e):
    half = (e["frames"] + 1) // 2
    mono = np.mean([decode_adpcm(data[e["audio"] + c * half:e["audio"] + (c + 1) * half], e["frames"]) for c in range(e["channels"])], 0)
    return float(20 * np.log10(np.sqrt((mono ** 2).mean()) + 1e-12))


def read_pack(data):
    assert data[:4] == b"SND1"
    count = struct.unpack("<i", data[4:8])[0]; at = 8; entries = []
    for _ in range(count):
        start = at; n = data[at]; name = data[at + 1:at + 1 + n].decode(); at += 1 + n
        rate, channels, frames = struct.unpack("<iBi", data[at:at + 9]); at += 9
        audio = at; at += channels * ((frames + 1) // 2)
        rows = struct.unpack("<i", data[at:at + 4])[0]; at += 4 + 14 * rows
        entries.append({"name": name, "rate": rate, "channels": channels, "frames": frames, "start": start, "audio": audio, "end": at})
    assert at == len(data)
    return count, entries


def adpcm(samples):
    exe = os.path.join(tempfile.gettempdir(), "sd-adpcm")
    if not os.path.exists(exe):
        subprocess.run(["gcc", "-O2", "-o", exe, os.path.join(ROOT, "tools", "story", "adpcm.c")], check=True)
    return subprocess.run([exe], input=samples.astype("<i2").tobytes(), capture_output=True, check=True).stdout


def resample(pcm, channels, rate, frames):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-f", "s16le", "-ar", str(base.RATE), "-ac", str(channels), "-i", "-",
                          "-af", "aresample=resampler=soxr", "-ar", str(rate), "-f", "s16le", "-"],
                         input=pcm.astype("<i2").tobytes(), capture_output=True, check=True).stdout
    x = np.frombuffer(raw, "<i2").reshape(-1, channels)
    out = np.zeros((frames, channels), "<i2"); out[:min(frames, len(x))] = x[:frames]
    return out


def main():
    check = "--check" in sys.argv
    data = open(PACK, "rb").read()
    count, entries = read_pack(data)
    by = {e["name"]: e for e in entries}
    old = json.load(open(RECEIPT)) if os.path.exists(RECEIPT) else {}
    originals = {c["id"]: c["original_sha256"] for c in old.get("cues", [])}
    # Keep each sound as loud as the one it replaces, so the chapter's mix stays as it was tuned.
    targets = {c["id"]: c["original_rms_db"] for c in old.get("cues", []) if "original_rms_db" in c}
    replaced, cues = {}, []
    for cue in RECIPE:
        e = by[cue["id"]]
        assert cue["ch"] == e["channels"], cue["id"]
        assert abs(cue["len"] - e["frames"] / e["rate"]) < .02, (cue["id"], e["frames"] / e["rate"])
        rendered, used = base.render(cue)
        rendered = np.asarray(rendered).reshape(-1, cue["ch"])
        pcm = resample(rendered, cue["ch"], e["rate"], e["frames"])
        target = round(targets[cue["id"]] if cue["id"] in targets else entry_rms_db(data, e), 3)
        mono = pcm.astype(float).mean(1) / 32768
        gain = 10 ** ((target - 20 * np.log10(np.sqrt((mono ** 2).mean()) + 1e-12)) / 20)
        gain = min(gain, .95 / max(1e-9, np.abs(pcm).max() / 32768))
        pcm = np.clip(np.round(pcm.astype(float) * gain), -32768, 32767).astype("<i2")
        body = b"".join(adpcm(np.ascontiguousarray(pcm[:, c])) for c in range(e["channels"]))
        assert len(body) == e["channels"] * ((e["frames"] + 1) // 2)
        replaced[cue["id"]] = body
        current = data[e["audio"]:e["audio"] + len(body)]
        cues.append({"id": cue["id"], "why": cue["why"], "rate": e["rate"], "channels": e["channels"], "frames": e["frames"],
                     "loop": bool(cue.get("loop")), "layers": used,
                     "original_rms_db": round(target, 3), "gain_db": round(float(20 * np.log10(gain)), 2),
                     "original_sha256": originals.get(cue["id"], hashlib.sha256(current).hexdigest()),
                     "sha256": hashlib.sha256(body).hexdigest(),
                     "measured": base.measure(rendered, bool(cue.get("loop")))})
    out = bytearray()
    out += data[:8]
    for e in entries:
        if e["name"] in replaced:
            out += data[e["start"]:e["audio"]] + replaced[e["name"]] + data[e["audio"] + len(replaced[e["name"]]):e["end"]]
        else:
            out += data[e["start"]:e["end"]]
    assert len(out) == len(data)
    if check:
        differ = [c["id"] for c in cues if c["sha256"] != hashlib.sha256(data[by[c["id"]]["audio"]:by[c["id"]]["audio"] + len(replaced[c["id"]])]).hexdigest()]
        print("Story pack matches" if not differ else "Rebuilt story sounds differ: " + ", ".join(differ)); return
    open(PACK, "wb").write(out)
    json.dump({"pack": "unity/SpaceDragon/StoryData/sounds.snd", "made_with": "prepare_story.py, prepare_combat.py engine, tools/story/adpcm.c",
               "cues": cues}, open(RECEIPT, "w"), indent=1, default=float)
    for c in cues: print(f"{c['id']:12s} {c['frames'] / c['rate']:.2f}s {c['channels']}ch {c['measured'].get('rms_db')}")


if __name__ == "__main__":
    main()
