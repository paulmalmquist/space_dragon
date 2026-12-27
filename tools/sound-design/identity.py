"""MUS-01 excerpt. One provisional two-bar phrase, three synthesized timbres."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import wave

import numpy as np

from audition import match, measure, mono, variable_length
from bank import SR, TAU, band, rms, shape

MOTIF = 'luna.ripple.01'
BPM, PPQ = 96, 960
TICKS = PPQ * 8
STAGES = ('wood', 'blend', 'synth')
# Onset, note length (sixteenths), MIDI pitch and velocity. The same note
# events drive the editable MIDI and all three performances.
PHRASE = ((0, 2, 62, 96), (3, 1, 69, 79), (5, 3, 67, 98), (10, 4, 64, 75),
          (16, 1, 76, 86), (18, 2, 74, 96), (22, 5, 67, 89))


def ticks(step):
    return step * PPQ // 4


def samples(step):
    return round(ticks(step) * SR * 60 / (PPQ * BPM))


def midi():
    # Standard MIDI file, type 0. Keep the unplayed tail inside the two bars.
    track = bytearray(b'\x00\xff\x51\x03' + (60_000_000 // BPM).to_bytes(3, 'big'))
    track.extend(b'\x00\xff\x58\x04\x04\x02\x18\x08')
    last = 0
    for step, length, key, velocity in PHRASE:
        for at, vel in ((ticks(step), velocity), (ticks(step + length), 0)):
            track.extend(variable_length(at-last))
            track.extend((0x90, key, vel))
            last = at
    track.extend(variable_length(TICKS-last) + b'\xff\x2f\x00')
    return b'MThd' + struct.pack('>IHHH', 6, 0, 1, PPQ) + b'MTrk' + struct.pack('>I', len(track)) + track


def voices():
    rng = np.random.default_rng(15305)
    wood, synth = (np.zeros((samples(32), 2)) for _ in range(2))
    for step, length, key, velocity in PHRASE:
        start = samples(step)
        hold = samples(length)/SR
        t = np.arange(samples(length + 4)) / SR
        hz = 440 * 2**((key-69)/12)
        phase = TAU*hz*t
        # A shared mallet impact preserves the attack as the body changes.
        grain = band(rng.normal(size=len(t)), 480, 4900)
        tap = .115 * grain / rms(grain) * shape(t, .0009, .008)
        body = sum(v * np.sin(ratio*phase) * shape(t, .002, decay)
                   for ratio, v, decay in ((1, 1, .285), (4, .42, .058), (9.62, .14, .024)))
        # Short upward scoop into the pitch. FM sidebands soften after contact.
        glide = phase + TAU*hz*.119*.018*np.expm1(-t/.018)
        liquid = np.sin(glide + 2.8*np.exp(-t/.062)*np.sin(2*glide))
        liquid *= shape(t, .003, .37)
        liquid += .18*np.sin(2*glide + .6*np.sin(3*glide))*shape(t, .008, .25)
        decay = np.exp(-np.maximum(0, t-hold)/.112) * np.minimum(1, (t[-1]-t)*40)
        pan = (key-69)*.026
        for voice, tone in ((wood, body), (synth, liquid)):
            note = velocity/127 * (tap+tone) * decay
            voice[start:start+len(t)] += note[:, None]*np.sqrt([1-pan, 1+pan])
            # Early room reflection, below the direct sound and within its tail.
            lag = round(SR*.031)
            voice[start+lag:start+len(t)] += .14*note[:-lag, None]*np.sqrt([1+pan, 1-pan])
    return wood, synth


def pcm24(x):
    if not np.isfinite(x).all() or np.max(abs(x)) >= 1:
        raise ValueError('Invalid level')
    words = np.rint(x * (2**23-1)).astype('<i4')
    return words.view('u1').reshape(-1, 4)[:, :3].tobytes()


def decode(raw):
    octets = np.frombuffer(raw, 'u1').reshape(-1, 3).astype('i4')
    values = octets @ np.array([1, 256, 65536], dtype='i4')
    return (((values ^ 0x800000) - 0x800000) / 2**23).reshape(-1, 2)


def comparison():
    wood, synth = voices()
    mixes = (wood, .5*(wood+synth), synth)
    rows, rendered = [], []
    for name, x, gain in zip(STAGES, mixes, match(mixes)):
        raw = pcm24(x*gain)
        side = decode(raw)
        rows.append(dict(stage=name, start=len(rendered)*len(x)/SR, frames=len(x),
                         linear_gain=float(gain), **measure(side), mono_lufs=measure(mono(side))['lufs']))
        rendered.append(raw)
    return b''.join(rendered), rows


def write(out):
    out.mkdir(parents=True, exist_ok=False)
    audio, rows = comparison()
    master = out / 'Ripple-Three-Voices.wav'
    guide = out / 'Ripple.mid'
    with wave.open(str(master), 'wb') as f:
        f.setparams((2, 3, SR, 0, 'NONE', 'not compressed'))
        f.writeframes(audio)
    guide.write_bytes(midi())
    files = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in (master, guide)}
    report = dict(motif=MOTIF, status='proposed, offline only, no listening signoff',
                  source='Original synthesis and MIDI from identity.py, no samples or recordings',
                  bpm=BPM, meter='4/4', sample_rate=SR, bits=24, notes=PHRASE, stages=rows, sha256=files)
    (out / 'identity.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf8')
    print(json.dumps(rows, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, required=True)
    write(parser.parse_args().out)
