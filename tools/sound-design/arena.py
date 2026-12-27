"""Arena 03. Compare three original rhythms in stereo and folded mono."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
from scipy.io import wavfile

from audition import as_pcm, match, measure, mono
from bank import SR, TAU, band, frames, pitch, rms, shape
from baseline import ROOT

SOURCES = {
    'Playground/Runtime/ArenaGame.cs': '446f4adab587777bc3ba3731261edfee106e629744473466fe8488fb5ddbea1e',
    'Traversal/Core/ArenaTypes.cs': 'd7e341578f811a39af8a8767acf97d4a6af158669b413a6c6ceda774ebdfd141',
    'Traversal/Core/ArenaSimulation.cs': '2c652895d542839a36e6c1032f180d475d20b247071ce11683c27f55b8179753',
    'Traversal/Core/HeroSimulation.cs': '4344989192a8a1a4c8cb63038520d39b28560f2f1bee6c3eddc683be19e0764e',
}
LENGTH, GAP = 6., .65
# Times are editorial. Stun is the successful out-of-ring assist. Land follows
# a swing in this edit. The parry has no ArenaEvent and stays a separate sketch.
CUES = {'assist': .72, 'landing': 2.95, 'parry_sketch': 4.83}


def contract(root=ROOT):
    for relative, expected in SOURCES.items():
        src = root / 'unity/SpaceDragon/Assets/SpaceDragon' / relative
        if hashlib.sha256(src.read_text(encoding='utf8').encode()).hexdigest() != expected:
            raise ValueError(f'Recheck Arena event bindings in {relative}')


def render():
    rng = np.random.default_rng(15303)
    t = np.arange(frames(LENGTH)) / SR
    air = np.column_stack([band(rng.normal(size=len(t)), 100, 5200) for _ in range(2)])
    bed = air * (.006 / rms(air))
    # A rolling motor and changing arm position keep the bed moving.
    motor = .017 * np.sin(TAU * 113 * t + 6*np.sin(TAU*1.27*t))
    motor += .011 * np.sin(TAU * 338 * t + 14*np.sin(TAU*1.27*t))
    pan = .63 * np.sin(TAU * .58 * t)
    bed += motor[:, None] * np.sqrt(np.column_stack([1-pan, 1+pan]))
    bed *= np.minimum(1, np.minimum(t, t[-1]-t) / .2)[:, None]
    layers = {k: np.zeros_like(bed) for k in CUES}

    def pulse(track, at, volume, hz, decay, side=0., bend=0., grain=None, rise=.002):
        j = frames(at)
        x = np.arange(frames(min(.7, 7*decay))) / SR
        if grain:
            wave = band(rng.normal(size=len(x)), *grain)
            wave /= rms(wave)
        else:
            wave = np.sin(pitch(x, hz, bend, .032))
        sound = wave * volume * shape(x, rise, decay) * np.minimum(1, (x[-1]-x)*120)
        track[j:j+len(x)] += sound[:, None] * np.sqrt([1-side, 1+side])

    # Attach, motion through air and a rising wind-up are context, never rewards.
    pulse(bed, 1.72, .059, 1630, .06, -.31, -790)
    pulse(bed, 2.21, .027, 0, .23, .39, grain=(180, 1980), rise=.09)
    pulse(bed, 4.07, .041, 570, .24, -.33, -305, rise=.053)

    # Two rising bell taps retain the existing stun octave.
    for dt, hz in [(0., 660), (.172, 1320)]:
        at = CUES['assist'] + dt
        pulse(layers['assist'], at, .173, hz, .078, -.21, 28)
        pulse(layers['assist'], at, .064, hz*2.58, .021, -.21)
    # One weighted contact. Upper resonance carries the onset on small speakers.
    at = CUES['landing']
    pulse(layers['landing'], at, .267, 70, .076, bend=80)
    pulse(layers['landing'], at, .103, 369, .044, bend=204)
    pulse(layers['landing'], at, .046, 0, .048, grain=(630, 2920))
    # Three short metallic skips, only in this optional study.
    for i, hz in enumerate((1490, 1720, 2040)):
        at = CUES['parry_sketch'] + .088*i
        pulse(layers['parry_sketch'], at, .157, hz, .029, .24, -86)
        pulse(layers['parry_sketch'], at, .049, 0, .019, .24, grain=(1440, 4700))
    return bed, layers


def compare():
    bed, layers = render()
    stereo = sum(layers.values(), bed)
    mixes = (stereo, mono(stereo))
    gains = match(mixes)
    pcm = [as_pcm(x*g) for x, g in zip(mixes, gains)]
    levels = []
    for label, data, gain in zip(('stereo', 'dual_mono'), pcm, gains):
        levels.append(dict(mode=label, gain=float(gain), **measure(data.astype(float)/32768)))
    return pcm, levels


def write(out):
    contract()
    out.mkdir(parents=True, exist_ok=False)
    (a, b), levels = compare()
    silence = np.zeros((frames(GAP), 2), dtype=a.dtype)
    wavfile.write(out / 'Arena-Rhythms-AB.wav', SR, np.concatenate((a, silence, b)))
    report = dict(scope='Original offline synthesis. Parry is a concept only.',
                  seconds=CUES, mono_start=LENGTH+GAP, levels=levels, sources=SOURCES)
    (out / 'comparison.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf8')
    print(json.dumps(levels, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', required=True, type=Path)
    write(parser.parse_args().out)
