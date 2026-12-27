"""Edit the downloaded originals into the Dogfight's recorded flight cues (SD-157).

Reads the untouched originals that the sound workshop saved (assets/source/audio/open-flight/raw),
checks each one against the SHA-256 in its fetch receipt, cuts the chosen stretch, filters it, makes
loops repeat with no seam (an equal-power crossfade of the tail into the head) and sets every cue to
the same loudness. Writes mono 48 kHz 16-bit WAV files for Unity and a receipt with every number.

    python3 tools/sound-workshop/prepare.py            # writes the cues and the receipt
    python3 tools/sound-workshop/prepare.py --check    # rebuilds in memory and compares with the files

Needs FFmpeg and NumPy. The recipe below is the single source of truth for what was cut and why.
"""
import argparse
import hashlib
import json
import os
import subprocess
import sys
import wave

import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "assets", "source", "audio", "open-flight", "raw")
OUT = os.path.join(ROOT, "unity", "SpaceDragon", "Assets", "SpaceDragon", "Dogfight", "Imported", "AudioOpen")
RECEIPT = os.path.join(ROOT, "assets", "source", "audio", "open-flight", "cues.json")
RATE = 48000
# Loops sit at the same loudness; one-shots peak at the same height. All stay under the 0.54 peak the
# Dogfight mixer's headroom budget assumes for prepared recordings (DogfightAudio.UpdateMix).
LOOP_RMS_DB = -19.0
PEAK_LIMIT = .5

RECIPE = [
    {"id": "air-slow-loop", "loop": True, "source": "storm-arwen.flac", "start": 101.75, "seconds": 10.0, "fade": .6,
     "filters": "highpass=f=45:p=2,lowpass=f=9000,equalizer=f=1800:t=q:w=1:g=2,acompressor=threshold=-30dB:ratio=2:attack=80:release=600:makeup=1",
     "why": "Real storm wind with the steadiest 10 seconds of the recording; a low, soft rush for cruising speed."},
    {"id": "air-fast-loop", "loop": True, "source": "oga-strong-wind.mp3", "start": 6.75, "seconds": 6.0, "fade": .5,
     "filters": "highpass=f=110:p=2,equalizer=f=3500:t=q:w=1.2:g=3,lowpass=f=12000,acompressor=threshold=-26dB:ratio=3:attack=60:release=500:makeup=1",
     "why": "Strong gusting wind, gusts evened out and brightened a little so the top speed sounds like air tearing past."},
    {"id": "engine-loop", "loop": True, "source": "wws-draken-start-taxi.ogg", "start": 93.5, "seconds": 8.0, "fade": .5,
     "filters": "highpass=f=55:p=2,lowpass=f=14000",
     "why": "A real Saab J35D Draken jet running steadily while taxiing: the turbine whine near 1.6 and 2.1 kHz over its roar."},
    {"id": "roll-air", "loop": False, "source": "wws-draken-passes.ogg", "start": 12.8, "seconds": 1.5, "attack": .35, "release": .55,
     "filters": "highpass=f=90:p=2,lowpass=f=13000",
     "why": "The first of two real Draken fly-bys, cut so its loudest moment falls mid-roll, like the synthesized whoosh it replaces."},
    {"id": "brake-air", "loop": False, "source": "oga-gas-leak.ogg", "start": 0.0, "seconds": 1.1, "attack": .02, "release": .45,
     "filters": "highpass=f=300:p=2,lowpass=f=9000",
     "why": "A recorded compressed-air release for the air brakes opening on a hard brake."},
]


def sha256(path):
    digest = hashlib.sha256()
    with open(path, "rb") as handle:
        for block in iter(lambda: handle.read(1 << 20), b""):
            digest.update(block)
    return digest.hexdigest()


def decode(path, start, seconds, filters):
    command = ["ffmpeg", "-v", "error", "-ss", str(start), "-t", str(seconds), "-i", path,
               "-af", filters + ",aresample=" + str(RATE) + ":resampler=soxr", "-ac", "1", "-f", "f64le", "-"]
    data = np.frombuffer(subprocess.run(command, capture_output=True, check=True).stdout, dtype=np.float64)
    return data.copy()


def loop(samples, length, fade):
    """Equal-power crossfade of the stretch after the loop's end into its start, as DogfightSynth.FlightBed does."""
    raw = samples[:length + fade]
    out = raw[:length].copy()
    x = (np.arange(fade) + .5) / fade
    out[:fade] = raw[length:length + fade] * np.cos(x * np.pi / 2) + raw[:fade] * np.sin(x * np.pi / 2)
    return out


def shape(samples, attack, release):
    n = len(samples); envelope = np.ones(n)
    a = max(1, int(attack * RATE)); r = max(1, int(release * RATE))
    envelope[:a] = np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    envelope[-r:] = np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    envelope[-1] = 0
    return samples * envelope


def rms_db(samples):
    return 20 * np.log10(np.sqrt(np.mean(samples ** 2)) + 1e-12)


def measure(samples, is_loop):
    step = np.abs(np.diff(samples)); window = RATE // 4
    blocks = 20 * np.log10(np.sqrt([np.mean(samples[i:i + window] ** 2) for i in range(0, len(samples) - window, window)]) + 1e-12)
    result = {"seconds": round(len(samples) / RATE, 4), "peak": round(float(np.abs(samples).max()), 4),
              "rms_db": round(float(rms_db(samples)), 2), "level_spread_db": round(float(blocks.max() - blocks.min()), 2)}
    if is_loop:
        seam = abs(samples[0] - samples[-1])
        result["seam_step"] = round(float(seam), 5)
        result["step_p999"] = round(float(np.quantile(step, .999)), 5)
        # Loudness either side of the seam: the last and first quarter second.
        result["seam_level_jump_db"] = round(float(abs(rms_db(samples[-window:]) - rms_db(samples[:window]))), 2)
    return result


def build(entry, sources):
    source = sources[entry["source"]]
    path = os.path.join(RAW, entry["source"])
    if sha256(path) != source["sha256"]:
        raise SystemExit(f"{entry['source']} does not match its fetch receipt")
    if entry["loop"]:
        length, fade = int(entry["seconds"] * RATE), int(entry["fade"] * RATE)
        samples = decode(path, entry["start"], entry["seconds"] + entry["fade"] + .05, entry["filters"])
        samples = samples - samples.mean()
        samples = loop(samples, length, fade)
        gain = 10 ** ((LOOP_RMS_DB - rms_db(samples)) / 20)
        gain = min(gain, PEAK_LIMIT / np.abs(samples).max())
    else:
        samples = decode(path, entry["start"], entry["seconds"], entry["filters"])
        samples = shape(samples - samples.mean(), entry["attack"], entry["release"])
        gain = PEAK_LIMIT / np.abs(samples).max()
    samples = samples * gain
    pcm = np.round(np.clip(samples, -1, 1) * 32767).astype("<i2")
    return pcm, samples


def wav_bytes(pcm):
    import io
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as writer:
        writer.setnchannels(1); writer.setsampwidth(2); writer.setframerate(RATE); writer.writeframes(pcm.tobytes())
    return buffer.getvalue()


def main():
    parser = argparse.ArgumentParser(); parser.add_argument("--check", action="store_true"); args = parser.parse_args()
    fetched = json.load(open(os.path.join(RAW, "fetch-receipt.json"), encoding="utf-8"))["files"]
    sources = {f["file"]: {"sha256": f["download_sha256"], **f} for f in fetched if f.get("file")}
    version = subprocess.run(["ffmpeg", "-version"], capture_output=True, text=True).stdout.splitlines()[0]
    cues, mismatches = [], []
    os.makedirs(OUT, exist_ok=True)
    for entry in RECIPE:
        pcm, samples = build(entry, sources)
        data = wav_bytes(pcm); target = os.path.join(OUT, entry["id"] + ".wav")
        if args.check:
            if not os.path.exists(target) or open(target, "rb").read() != data:
                mismatches.append(entry["id"])
        else:
            open(target, "wb").write(data)
        source = sources[entry["source"]]
        cues.append({"id": entry["id"], "file": entry["id"] + ".wav", "sha256": hashlib.sha256(data).hexdigest(), "bytes": len(data),
                     "loop": entry["loop"], "why": entry["why"],
                     "original": {k: source.get(k) for k in ("file", "page", "url", "author", "license", "source", "sha256")},
                     "cut": {"start": entry["start"], "seconds": entry["seconds"], "filters": entry["filters"],
                             **({"crossfade": entry["fade"]} if entry["loop"] else {"attack": entry["attack"], "release": entry["release"]})},
                     "measured": measure(pcm / 32767.0, entry["loop"])})
    if args.check:
        if mismatches:
            raise SystemExit("Rebuilt cues differ from the files: " + ", ".join(mismatches))
        print("All", len(cues), "cues rebuild byte for byte"); return
    json.dump({"made_with": version, "rate": RATE, "loop_rms_db": LOOP_RMS_DB, "peak_limit": PEAK_LIMIT, "cues": cues},
              open(RECEIPT, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    for cue in cues:
        print(cue["id"], cue["bytes"], cue["measured"])


if __name__ == "__main__":
    sys.exit(main())
