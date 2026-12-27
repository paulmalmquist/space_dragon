"""MUS-01. Original offline SOS options, shared mallet and 96 BPM grid."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import wave

import numpy as np

from audition import match, measure, mono, variable_length
from bank import SR, TAU, band, rms, pitch, shape
from identity import BPM, PPQ, decode, pcm24, samples, ticks

# Onset and duration in sixteenths, then pitch. No note controls the game.
# Each two-bar call remains open. Home is reserved for a later answering line.
CALLS = {
    'A-Skip': [(1,2,67), (4,1,64), (6,5,69), (12,2,67), (17,2,65), (20,2,62), (24,4,59)],
    'B-Lantern': [(1,1,67), (3,4,70), (8,5,75), (15,2,74), (19,2,69), (23,5,74)],
    'C-Kite': [(1,4,62), (7,1,67), (9,4,66), (15,5,69), (22,6,71)]
}
MODES = ('C major', 'C Dorian', 'C Lydian')
ANSWERS = ((64,62,59,60), (67,63,62,60), (76,74,71,72))
CHORDS = (((48,55,64), (43,53,62), (48,55,64)),
          ((48,55,63), (41,57,60), (48,55,63)),
          ((50,57,66), (43,55,62), (48,55,64)))
ROLES = {'Call': 0, 'Chords': 1, 'Bass': 2, 'Percussion': 9}
BLOCK = 128


def arrange(i):
    notes = {k: [] for k in ROLES}
    phrase = list(CALLS.values())[i]
    for j, (s, n, key) in enumerate(phrase):
        vel = (95,74,99,84,90,78,88)[j]
        notes['Call'] += [(s,n,key,vel), (32+s,n,key,vel)]
        # Allow a larger breath in the quiet arrangement.
        q = s if j < 3 else s+2
        notes['Call'].append((64+q,min(3,n),key,round(.78*vel)))
    for (s,n,v), key in zip([(1,2,68), (5,2,66), (11,3,72), (16,9,80)], ANSWERS[i]):
        notes['Call'].append((96+s,n,key,v))
    for b in range(2):
        start = 32 + 16*b
        chord = CHORDS[i][b]
        for off, dur, vel in [(0,6,65), (10,4,48)]:
            notes['Chords'].extend((start+off,dur,k,vel) for k in chord)
        for off, dur, interval, vel in [(0,3,0,96), (6,2,7,74), (9,2,12,63), (12,3,7,85)]:
            notes['Bass'].append((start+off,dur,chord[0]-12+interval,vel))
        for off, key, vel in [(0,36,98), (3,63,47), (4,37,82), (7,36,65),
                              (9,63,62), (10,36,89), (12,37,94), (15,63,47)]:
            notes['Percussion'].append((start+off,1,key,vel))
        for off in (2,6,10,14):
            notes['Percussion'].append((start+off,1,82,62 if off in (2,10) else 39))
    for step, duration, chord, vel in [(64,8,0,44), (80,6,1,37), (112,10,2,56)]:
        notes['Chords'].extend((step,duration,k,vel) for k in CHORDS[i][chord])
    return {role: sorted(track) for role, track in notes.items()}


def midi(tracks, end):
    # Standard type 1 file. Export the whole edit, including bass and drums.
    def chunk(events):
        body = bytearray()
        last = 0
        for pos, message in sorted(events):
            body.extend(variable_length(ticks(pos-last)) + message)
            last = pos
        body.extend(variable_length(ticks(end-last)) + b'\xff\x2f\x00')
        return b'MTrk' + struct.pack('>I', len(body)) + body

    result = b'MThd'+struct.pack('>IHHH', 6, 1, len(tracks)+1, PPQ)
    result += chunk([(0,b'\xff\x51\x03'+(60_000_000//BPM).to_bytes(3,'big')),
                     (0,b'\xff\x58\x04\x04\x02\x18\x08')])
    for role, notes in tracks.items():
        events = [(0, bytes((255,3,len(role))) + role.encode())]
        for step, length, key, vel in notes:
            for at, v in [(step,vel), (step+length,0)]:
                events.append((at, bytes([0x90+ROLES[role],key,v])))
        result += chunk(events)
    return result


def note(role, key, length):
    t = np.arange(samples(length+4)) / SR
    phase = TAU * 440 * 2**((key-69)/12) * t
    if role == 'Call':
        x = sum(a * np.sin(phase*r) * shape(t,.003,d)
                for r,a,d in [(1,1,.42), (2.006,.29,.23), (3.01,.12,.088), (5.19,.10,.044)])
        x += .16*np.sin(phase*.5)*shape(t,.011,.26)
    elif role == 'Chords':
        x = (.16*np.sin(phase) + .10*np.sin(phase*.997) +
             .04*np.sin(2.004*phase)) * shape(t,.079,1.32)
    elif role == 'Bass':
        x = (.53*np.sin(phase) + .18*np.sin(phase*2)+.07*np.sin(3*phase))*shape(t,.007,.31)
    elif key == 36:
        x = .64*np.sin(pitch(t,57,132,.024))*shape(t,.002,.089)
    elif key == 63:
        x = .24*np.sin(pitch(t,216,72,.012))*shape(t,.001,.059)
    else:
        rng = np.random.default_rng(6200+key)
        n = band(rng.normal(size=len(t)), 1900 if key == 37 else 4800, 10800)
        if key == 37:
            x = (.26*np.sin(phase*4.8)+.11*n/rms(n))*shape(t,.0011,.023)
        else:
            x = .09*n/rms(n)*shape(t,.007,.03)
    return x*np.exp(-np.maximum(t-samples(length)/SR,0)/.11)*np.minimum(1,(t[-1]-t)*42)


def render(tracks):
    result = {}
    for role, events in tracks.items():
        layer = np.zeros((samples(BLOCK),2))
        for step, length, key, vel in events:
            x = note(role, key, length) * vel/127
            start = samples(step)
            pan = {'Call': .018*(key-67), 'Chords': .035*(key-54), 'Bass': 0,
                   'Percussion': {37:-.32,63:.27,82:.46}.get(key,0)}[role]
            n = min(len(x), len(layer)-start)
            layer[start:start+n] += x[:n,None]*np.sqrt([1-pan,1+pan])
        if role in ('Call','Chords'):
            direct = layer.copy()
            for delay, level in ((.021,.095),(.063,.069),(.128,.04),(.217,.032)):
                lag = round(SR*delay)
                layer[lag:] += direct[:-lag,::-1] * level
        # Clean edges on the separate solo export and each candidate.
        for end in (samples(32),len(layer)):
            layer[end-2400:end] *= np.linspace(1,0,2400)[:,None]
            if end < len(layer):
                layer[end:end+100] *= np.linspace(0,1,100)[:,None]
        result[role] = layer
    return result


def save(path, raw):
    with wave.open(str(path), 'wb') as stream:
        stream.setparams((2,3,SR,0,'NONE','not compressed'))
        stream.writeframes(raw)


def readings(raw):
    x = decode(raw)
    return dict(**measure(x), mono_lufs=measure(mono(x))['lufs'])


def write(out):
    out.mkdir(parents=True, exist_ok=False)
    (out/'Stems').mkdir()
    scores = [arrange(i) for i in range(3)]
    layers = [render(s) for s in scores]
    mixes = [sum(x.values()) for x in layers]
    solos = [x[:samples(32)] for x in mixes]
    sg, mg = match(solos), match(mixes)
    story, short, rows = [], [], []
    for i, label in enumerate(CALLS):
        raw = pcm24(solos[i]*sg[i])
        save(out/(label+'.wav'),raw)
        (out/(label+'.mid')).write_bytes(midi({'Call': [e for e in scores[i]['Call'] if e[0]<32]},32))
        short.append(raw)
        full = pcm24(mixes[i]*mg[i])
        story.append(full)
        rows.append(dict(id=label, mode=MODES[i], start=i*20, solo=readings(raw), story=readings(full),
                         solo_gain=sg[i], story_gain=mg[i], notes=CALLS[label]))
    save(out/'SOS-Calls.wav', b''.join(short))
    save(out/'SOS-Story.wav', b''.join(story))
    for role in ROLES:
        save(out/'Stems'/(role+'.wav'), b''.join(pcm24(x[role]*g) for x,g in zip(layers,mg)))
    tracks = {k: [(s+i*BLOCK,n,p,v) for i,score in enumerate(scores) for s,n,p,v in score[k]] for k in ROLES}
    (out/'SOS-Story.mid').write_bytes(midi(tracks,3*BLOCK))
    files = {p.relative_to(out).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
             for p in sorted(out.rglob('*')) if p.is_file()}
    doc = dict(scope='MUS-01 offline proposals, no selection or signoff',
               source='Space Dragon original MIDI and synthesis in sos.py. No samples or recordings.',
               version=1, bpm=BPM, meter='4/4', rate=SR, bits=24, options=rows,
               sections={'solo':0,'groove':5,'quiet':10,'answer':15}, sha256=files)
    (out/'manifest.json').write_text(json.dumps(doc,indent=2)+'\n',encoding='utf8')
    return rows


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, required=True)
    for row in write(parser.parse_args().out):
        print(row['id'], row['solo'], row['story'])
