"""Speak the Town Drive's directions with the story's narrator voice and pack them for Unity (SD-187).

Runs on GitHub's machines through the voice workshop (Kokoro lives on Hugging Face, which the channel's
machine can't reach). Writes unity/.../TownDrive/Runtime/Resources/TownDriveGuideVoice.bytes in the
format TownDriveAfternoonAudio reads (a .NET BinaryWriter string id, an int32 byte count, then 16-bit
mono PCM at 22,050 Hz, for each line), and a listening report where a recognizer writes down what it heard.

    python3 town_guide.py <output .bytes> <report .md>
"""
import io, json, os, re, struct, sys, wave
import numpy as np, soxr

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import voices  # noqa: E402  (the story's voice mixes and take-making)

RATE = 22050


def dotnet_string(text):
    data = text.encode("utf-8"); n = len(data); out = bytearray()
    while True:
        b = n & 0x7F; n >>= 7
        out.append(b | (0x80 if n else 0))
        if not n: break
    return bytes(out) + data


def main(target, report):
    cfg = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "cfg", "town_guide.json"), encoding="utf-8"))
    who = cfg["speaker"]; pack = bytearray(); takes = {}
    for key, text in cfg["lines"].items():
        seconds, hz = voices.make("town_" + key, who, text)
        with wave.open(voices.O + "town_" + key + ".wav") as w:
            x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(np.float32) / 32768; rate = w.getframerate()
        y = soxr.resample(x, rate, RATE, "VHQ")
        pcm = np.round(np.clip(y, -1, 1) * 32767).astype("<i2").tobytes()
        if len(pcm) < 4000: raise SystemExit("too short: " + key)
        pack += dotnet_string(key) + struct.pack("<i", len(pcm)) + pcm
        takes[key] = (text, y); print(f"{key:8s} {seconds:5.2f}s {hz:4.0f}Hz  {text}", flush=True)
    open(target, "wb").write(bytes(pack))
    # Listen back: a speech recognizer writes down each line, to catch any that don't come out clearly.
    from faster_whisper import WhisperModel
    from scipy.signal import resample_poly
    model = WhisperModel("small.en", device="cpu", compute_type="int8", cpu_threads=2)
    norm = lambda s: re.sub(r"[^a-z0-9 ]", "", s.lower()).strip()
    lines, bad = [], 0
    for key, (text, y) in takes.items():
        audio = np.concatenate([np.zeros(3200, np.float32), resample_poly(y, 320, 441).astype(np.float32), np.zeros(4800, np.float32)])
        segments, _ = model.transcribe(audio, beam_size=5, language="en", condition_on_previous_text=False)
        heard = " ".join(s.text.strip() for s in segments); ok = norm(heard) == norm(text); bad += not ok
        lines.append(f"{'  ' if ok else '! '}{key:8s} | {text} | {heard}")
    with open(report, "w", encoding="utf-8") as out:
        out.write("# Town Drive directions, heard back\n\nNarrator voice (Kokoro stock voices). `!` marks a line the recognizer heard differently.\n\n```\n")
        out.write("\n".join(lines) + f"\n{len(lines)} lines, {bad} differ\n```\n")
    print("bytes", len(pack), "differ", bad)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
