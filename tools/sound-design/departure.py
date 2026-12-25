"""Town Drive 02: compare open air with a closing cabin. Offline study only."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
from scipy import signal
from scipy.io import wavfile

from audition import as_pcm, match, measure, mono
from bank import SR, TAU, band, frames, pitch, rms, shape
from baseline import ROOT

SOURCES = {
    'Core/DriveDeparture.cs': 'fabb2936555f38433014b83211ef7294bc9741bb69cdf0615cc6ce15d6f063e3',
    'Runtime/TownDriveExperience.Departure.cs': '30bd98a633bbe2f827b53fafc43d7a7079ee8251afd3e49ffdc985ca0e6dda9e',
    'Runtime/TownDriveDepartureSound.cs': '1460d361792a760e3261c62bfda9e203cbf630bf57701e3398844fe9730578ee',
    'Runtime/TownDriveRoadSound.cs': '133fb5064c49850b40ce9efcf81c53f0b6d1e011446c0f084320aa813d1c5b0c',
}
LENGTH, BOARD, PAUSE = 8., 3.2, .75
# An excerpt of the last few strides. The first four boarding events below
# follow the existing driver latch, belt, close and ignition thresholds.
EVENTS = {'latch': BOARD, 'belt': BOARD + 1.7, 'close': BOARD + 2.29,
          'start': BOARD + 2.45, 'seat_texture': BOARD + 1.18, 'probe': 6.64}


def contract(root=ROOT):
    town = root / 'unity/SpaceDragon/Assets/SpaceDragon/TownDrive'
    for name, digest in SOURCES.items():
        if hashlib.sha256((town / name).read_text(encoding='utf8').encode()).hexdigest() != digest:
            raise ValueError(f'Recheck departure timing and enclosure before auditioning {name}')


def scene():
    rng = np.random.default_rng(15302)
    time = np.arange(frames(LENGTH)) / SR
    exterior = np.column_stack([band(rng.normal(size=len(time)), 145, 8100) for _ in range(2)])
    exterior = .014 * exterior / rms(exterior)
    exterior *= (1 + .25 * np.sin(TAU * .65 * time))[:, None]
    # An approaching car sweeps from right to left past the parked van.
    tyre = band(rng.normal(size=len(time)), 280, 4850)
    pan = np.tanh((6.24 - time) * 1.3)
    weight = np.exp(-((time - 6.24) / 1.4)**2)
    exterior += (.027 * tyre * weight / rms(tyre))[:, None] * np.sqrt(np.column_stack([1-pan, 1+pan]))

    action = np.zeros_like(exterior)
    probe = np.zeros_like(action)

    def hit(at, duration, volume, hz, attack, decay, tilt=0, noise=None, side=0, target=action):
        t = np.arange(frames(duration)) / SR
        wave = np.sin(pitch(t, hz, tilt, .06))
        if noise:
            grain = band(rng.normal(size=len(t)), *noise)
            wave = grain / rms(grain)
        wave *= volume * shape(t, attack, decay) * np.minimum(1, (t[-1] - t) * 75)
        start = frames(at)
        target[start:start+len(t)] += wave[:, None] * np.sqrt([1-side, 1+side])

    for i, sec in enumerate((.32, .74, 1.15, 1.59, 2.04, 2.49)):
        side = .17 * (-1)**i
        hit(sec, .22, .155, 84 + rng.uniform(-6, 6), .005, .048, 48, side=side)
        hit(sec+.043, .22, .053, 0, .007, .058, noise=(520, 4200), side=side)
    latch, seat, belt, close, start = [EVENTS[k] for k in ('latch', 'seat_texture', 'belt', 'close', 'start')]
    hit(latch, .18, .14, 1250, .001, .022, side=-.48)
    hit(latch+.057, .25, .24, 267, .002, .043, -63, side=-.48)
    # Cloth compresses well before the sharp two-click belt.
    hit(seat, .45, .083, 0, .036, .113, noise=(185, 1540))
    hit(seat+.08, .31, .151, 94, .016, .071, 43)
    for dt, hz in [(0, 2120), (.041, 660)]:
        hit(belt+dt, .135, .172, hz, .001, .018, side=.28)
        hit(belt+dt, .125, .053, 0, .001, .016, noise=(1400, 6500), side=.28)
    hit(close, .36, .343, 67, .002, .067, 39, side=-.23)
    hit(close+.019, .23, .185, 183, .001, .049, side=-.23)
    hit(close+.058, .17, .095, 0, .002, .031, noise=(820, 3600), side=-.23)
    hit(start, .69, .137, 99, .11, .24, -73)
    hit(start, .69, .039, 0, .026, .21, noise=(260, 910))
    for dt, hz in [(0, 880), (.205, 1320)]:
        hit(EVENTS['probe']+dt, .36, .097, hz, .009, .076, target=probe)
    exterior *= np.minimum(1, np.minimum(time, time[-1]-time) / .18)[:, None]
    return exterior, action, probe


def lowpass(x, hz):
    return signal.sosfilt(signal.butter(2, hz, fs=SR, output='sos'), x, axis=0)


def cabin(exterior):
    # Crossfade between road filter endpoints instead of emulating Unity DSP.
    t = np.arange(len(exterior)) / SR - BOARD
    u = np.clip((t - 1.78) / (2.34 - 1.78), 0, 1)
    a = np.exp(-8 / SR)
    shut = signal.lfilter([1-a], [1, -a], u*u*(3-2*u))[:, None]
    air = lowpass(exterior, 7400)
    sealed = (1-shut)*air + shut*.37*lowpass(exterior, 1100)
    return air, sealed


def margin(sound, bed):
    start = frames(EVENTS['probe'])
    excerpt = slice(start, start + frames(.49))
    def level(x):
        return rms(band(x[excerpt].mean(axis=1), 700, 1550))
    return float(20 * np.log10(level(sound) / level(bed)))


def compare():
    exterior, action, probe = scene()
    beds = [x + action for x in cabin(exterior)]
    mixes = [x + probe for x in beds]
    gains = match(mixes)
    sides = [as_pcm(g*x) for g, x in zip(gains, mixes)]
    rows = []
    for label, x, bed in zip(('open', 'closing'), sides, beds):
        pcm = x.astype(float)/32768
        rows.append(dict(mode=label, **measure(pcm), mono_lufs=measure(mono(pcm))['lufs'],
                         probe_margin_db=round(margin(probe, bed), 2)))
    return sides, rows


def write(out):
    contract()
    out.mkdir(parents=True, exist_ok=False)
    (a, b), rows = compare()
    silence = np.zeros((frames(PAUSE), 2), dtype=a.dtype)
    wavfile.write(out / 'Home-to-Van-AB.wav', SR, np.concatenate([a, silence, b]))
    report = dict(scope='offline filter comparison, synthetic sound and diagnostic probe',
                  second_start=LENGTH+PAUSE, events=EVENTS, readings=rows, sources=SOURCES)
    (out / 'comparison.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf8')
    print(json.dumps(rows, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, required=True)
    write(parser.parse_args().out)
