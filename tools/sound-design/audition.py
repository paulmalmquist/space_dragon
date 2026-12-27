"""Matched offline study. Never writes under Unity, launches a player or contacts a service."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import struct
import subprocess
import wave

import numpy as np
from scipy import signal
from scipy.io import wavfile

import bank
from baseline import baseline, CUES, RATE, ROOT, SHA

DURATION = 22.5
MASTER = .48
# Seconds after the start of each side. Only the first two hits are authored reveal times.
# Later interactions are editorial cuts to illustrate the current event bindings.
EVENTS = [(.83,'Signal'), (1.65,'Impact'), (3.80,'Floor'), (4.21,'Floor'),
          (4.65,'Floor'), (5.09,'Floor'), (5.53,'Floor'), (5.98,'Floor'),
          (6.26,'Near'), (6.86,'Open'), (11.66,'Scan'), (13.55,'Block'),
          (14.28,'Block'), (15.01,'Block'), (15.98,'Block'), (17.59,'Grass'),
          (17.99,'Grass'), (18.38,'Grass'), (19.18,'FirstNote')]
GROUPS = {'Air': ('Room','Yard'), 'Steps': ('Floor','Grass'),
          'Contact': ('Signal','Impact','Near','Open'), 'Answers': ('Scan','Block','FirstNote')}


def as_pcm(x):
    if not np.isfinite(x).all() or np.max(abs(x)) >= .999:
        raise ValueError('Bad or clipped PCM')
    return np.round(x*32767).astype('<i2')


def audition(cues):
    n = bank.frames(DURATION)
    t = np.arange(n) / bank.SR
    inside = (t < 5.01) | ((t >= 12.96) & (t < 17.31))
    layers = {k:np.zeros((n,2)) for k in GROUPS}
    for name, a, b in [('Room',.86,.05),('Yard',.11,.95)]:
        r = np.exp(-1/(.17*bank.SR))
        gains = signal.lfilter([1-r],[1,-r],np.where(inside,a,b))
        one = signal.resample(cues[name],bank.frames(CUES[name]))
        layers['Air'] += (np.resize(one,n)*gains)[:,None]
    step = 0
    pitches = iter([1,1.125,1.25,1.5])
    last = {}
    for at, event in EVENTS:
        pitch, pan = 1,0
        if event == 'Block':
            pitch = next(pitches)
        if event in GROUPS['Steps']:
            step += 1
            pitch,pan = (.96,-.12) if step%2 else (1.04,.12)
        start = bank.frames(at)
        x = signal.resample(cues[event],round(len(cues[event])*bank.SR/RATE/pitch))[:n-start]
        target = next(layers[g] for g in GROUPS if event in GROUPS[g])
        if last.get(event,0)>start:
            if event != 'Block':
                raise ValueError('Overlapping one-shot '+event)
            # One Block voice is retriggered. Short edit ramp on the outgoing ring only.
            target[start-120:start] *= np.linspace(1,0,120)[:,None]
            target[start:last[event]] = 0
        target[start:start+len(x)] += x[:,None] * np.sqrt([1-pan,1+pan])
        last[event] = start+len(x)
    for track in layers.values():
        track *= MASTER
        track[-bank.frames(.45):] *= np.linspace(1,0,bank.frames(.45))[:,None]
    return layers


def measure(x):
    # loudnorm runs as a meter only. Mastering uses a single linear gain per side.
    cmd = ['ffmpeg','-hide_banner','-nostats','-f','f32le','-ar',str(bank.SR),'-ac','2',
           '-i','pipe:0','-af','loudnorm=I=-20:TP=-2:LRA=11:print_format=json','-f','null','-']
    result = subprocess.run(cmd,input=x.astype('<f4').tobytes(),stderr=subprocess.PIPE,check=True)
    stats = json.loads(re.search(r'\{[^{}]*"input_i"[^{}]*\}',result.stderr.decode())[0])
    return dict(lufs=float(stats['input_i']),true_peak_dbtp=float(stats['input_tp']))


def match(mixes):
    meters = [measure(x) for x in mixes]
    target = min([-19]+[m['lufs']-m['true_peak_dbtp']-2.2 for m in meters])
    gains = [10**((target-m['lufs'])/20) for m in meters]
    return gains


def mono(x):
    return np.repeat(x.mean(axis=1)[:,None],2,axis=1)


def validate(cues):
    if set(cues)!=set(CUES):
        raise ValueError('Incomplete bank')
    for name, duration in CUES.items():
        x=cues[name]
        if x.shape!=(int(duration*RATE+.5),) or not np.isfinite(x).all():
            raise ValueError('Damaged '+name)
        if np.max(abs(x))>.75 or abs(np.mean(x))>.001 or bank.rms(x)<.005:
            raise ValueError('Level or offset '+name)
        if name in GROUPS['Air']:
            if abs(x[-1]-x[0]) > np.percentile(abs(np.diff(x)),99.9):
                raise ValueError('Loop jump '+name)
        elif x[0]!=0 or x[-1]!=0:
            raise ValueError('One-shot endpoint '+name)


def variable_length(i):
    out=[i&127]
    while i>127:
        i >>= 7
        out.insert(0,128|(i&127))
    return bytes(out)


def guide(path):
    # Editable MIDI pitch guide in absolute time at 120 BPM, 960 PPQ.
    events=[]
    for t, notes in [(.83,[(.016,67,.195),(.284,64,.147),(.603,69,.186)]),
                     (6.86,[(.38,67,.24),(.65,64,.34),(1.04,69,.63),(1.86,74,1.1)]),
                     (11.66,[(.106,79,.12),(.238,86,.25)]),
                     (13.55,[(.017,72,.4),(.747,74,.4),(1.477,76,.4),(2.447,79,.5)]),
                     (19.18,[(.38,76,1.95)])]:
        for at,note,length in notes:
            for tick,velocity in [(t+at,88),(t+at+length,0)]:
                events.append((round(1920*tick),bytes([144,note,velocity])))
    track=bytearray.fromhex('00 ff 51 03 07 a1 20')
    last=0
    for tick,event in sorted(events):
        track.extend(variable_length(tick-last)+event)
        last=tick
    track.extend(bytes.fromhex('00 ff 2f 00'))
    path.write_bytes(b'MThd'+struct.pack('>IHHH',6,0,1,960)+b'MTrk'+struct.pack('>I',len(track))+track)


def write(out):
    out.mkdir(parents=True,exist_ok=False)
    before = baseline()
    stems = out/'Stems'
    clips = out/'Contact'
    stems.mkdir()
    clips.mkdir()
    after = {}
    rows=[]
    for name, x in bank.bank().items():
        path=clips/(name+'.wav')
        wavfile.write(path,RATE,as_pcm(x))
        with wave.open(str(path)) as w:
            if (w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getnframes()) != (1,2,RATE,len(before[name])):
                raise ValueError('Clip contract '+name)
        after[name]=wavfile.read(path)[1].astype(float)/32768
        rows.append(dict(event='Contact.'+name,file='Contact/'+path.name,frames=len(x),
                         loop=name in GROUPS['Air'],sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    validate(after)
    layers=audition(after)
    inputs=[sum(audition(before).values()),sum(layers.values())]
    gains=match(inputs)
    a,b=[as_pcm(x*g) for x,g in zip(inputs,gains)]
    for k,x in layers.items():
        wavfile.write(stems/(k+'.wav'),bank.SR,as_pcm(x*gains[1]))
    preview=np.concatenate([a,np.zeros((bank.SR,2),dtype='<i2'),b])
    wavfile.write(out/'First-Contact-AB.wav',bank.SR,preview)
    wavfile.write(out/'First-Contact-01.wav',bank.SR,b)
    guide(out/'Contact-guide.mid')
    stats=[measure(x.astype(float)/32768) for x in (a,b)]
    if max(s['true_peak_dbtp'] for s in stats)>-2 or abs(stats[0]['lufs']-stats[1]['lufs'])>.2:
        raise ValueError('Check comparison gain')
    downmix=measure(mono(b.astype(float)/32768))
    if abs(downmix['lufs']-stats[1]['lufs'])>.3:
        raise ValueError('Check mono mix')
    doc=dict(study='First Contact 01',source_sha256=SHA,rate=RATE,channels=1,
             provenance='Original synthesis. No recordings or voices.',
             runtime=False,events=rows,preview=dict(rate=bank.SR,start_seconds=[0,DURATION+1],
             duration_per_side=DURATION,sequence=EVENTS,linear_gains=gains,meters=stats,after_mono=downmix))
    (out/'manifest.json').write_text(json.dumps(doc,indent=2)+'\n',encoding='utf-8')
    print('Meter readings',stats,'After in mono',downmix)


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--out',type=Path,required=True)
    out=parser.parse_args().out.resolve()
    if (ROOT / 'unity') in out.parents or out == ROOT / 'unity':
        raise SystemExit('Use a fresh private output outside Unity')
    write(out)
