"""Windows-only integration test. Generates both sides locally, keeps no recordings."""
import base64
import json
import os
from pathlib import Path
import statistics
import subprocess
import sys
import time

helper = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[3]/'artifacts/oscar/voice/OscarSpeech.exe'
phrases = [
    'Oscar are you scared', 'Oscar do a barrel roll', 'Oscar take us to Market Moon', 'Oscar take us home', 'Cancel that',
    'Can you get us out of here', 'Can you do a barrel roll', 'Take us there', 'Wait', 'Let me fly',
    'How do you do a barrel roll', "Actually let's go home", 'Take us to Viera', 'Go back to the last planet',
    'Which planet needs our help', 'Take us to the next SOS', 'Never mind', 'I like the grass in the trees',
    'Take us to Hatchery', 'Take us to Climbing Spires', 'Set a course for Forge Ring', 'What makes you happy',
    "No don't roll", 'We should never land here', 'Do not do a barrel roll',
]
env = {k: os.environ[k] for k in ('SystemRoot','WINDIR','TEMP','TMP','USERPROFILE','LOCALAPPDATA','APPDATA',
       'ProgramData','ProgramFiles','CommonProgramFiles') if k in os.environ}
asr, mismatches, sequence = [], [], 0


def request(op, data):
    global sequence
    sequence += 1
    payload = base64.b64encode(data).decode('ascii')
    start = time.perf_counter()
    pipe.stdin.write(f'{op} {sequence} {payload}\n')
    pipe.stdin.flush()
    code, tag, result = pipe.stdout.readline().rstrip('\n').split(' ')
    assert int(tag) == sequence, 'Speech packet sequence mismatch'
    return code, base64.b64decode(result), (time.perf_counter()-start)*1000


def clean(s):
    return s.lower().strip(' .,?!')


started = time.perf_counter()
with subprocess.Popen([helper], env=env, stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True) as pipe:
    try:
        init = pipe.stdout.readline().strip()
        assert init == 'READY 0 RV', 'Install English desktop speech recognition and TTS via Windows language settings.'
        startup = (time.perf_counter()-started)*1000
        for ix, phrase in enumerate(phrases):
            flag, pcm, _ = request('TEST', phrase.encode())
            assert flag == 'TEST' and 3200 < len(pcm) <= 320000
            heard, text, latency = request('MIC', pcm)
            asr.append(latency)
            if heard != 'HEARD' or clean(phrase) != clean(text.decode()):
                mismatches.append((ix, text.decode()))
        kind, reply, tts = request('SAY', b'Hold on. The stars are about to move.')
        assert kind == 'PCM' and len(reply) > 3200 and any(reply)
        assert request('MIC', bytes(32000))[0] == 'NO'
        assert request('MIC', b'bad')[0] == 'NO'
        assert request('MIC', bytes(3201))[0] == 'NO'
        assert request('SAY', b'A'*501)[0] == 'NO'
        print(json.dumps(dict(startupMs=round(startup,1), medianAsrMs=round(statistics.median(asr),1),
              maxAsrMs=round(max(asr),1), replyPcmMs=round(tts,1), replyDurationSec=len(reply)/32000,
              total=len(phrases), exact=len(phrases)-len(mismatches), mismatches=mismatches, rejectedBadInput=4)))
        for index, heard in mismatches:
            assert index >= 5, f'Showcase fixture {index} misrecognized'
            if index >= 22:
                assert not heard or any(w in clean(heard).split() for w in ("don't", "never", "not")), 'Lost negation'
        assert len(mismatches) < 5, 'Recognition regression'
    finally:
        pipe.stdin.write('QUIT\n')
        pipe.stdin.flush()
        pipe.wait(timeout=10)
        assert pipe.returncode == 0
