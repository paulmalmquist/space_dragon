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
legacy_count = len(phrases)
# Independently exercise every prescribed fictional question with its wake word.
questions = [
    "who are you", "tell me about yourself", "what are you", "are you alive", "are you a dragon", "are you a machine", "what is your name", "how old are you",
    "how are you", "are you okay", "how do you feel", "how are you feeling", "are you ready", "do you get lonely",
    "what do you like", "what do you love", "what makes you happy", "what is your favorite thing", "what is your favorite color", "what is your favorite planet", "what do you do for fun",
    "are you scared", "are you afraid", "what are you afraid of", "what scares you", "do you ever get scared", "what makes you nervous",
    "what do you remember", "what is your earliest memory", "what is your first memory", "do you remember us", "do you remember Earth", "do you remember your first flight",
    "where are you from", "where did you come from", "who made you", "who built you", "tell me your story", "tell me about your past",
    "tell me about your wings", "how do your wings work", "can you feel your wings", "do your wings get tired",
    "do you like the stars", "what do you see in the stars", "tell me about the stars", "what do the stars look like to you",
    "do you like flying", "do you love flying", "what does flying feel like", "what is it like to fly", "how does it feel to fly", "what is your favorite part of flying",
    "what do you think of our family", "do you like our family", "do you love us", "are we your family", "what does family mean to you", "tell me about our family",
    "why", "why is that", "tell me more", "go on", "what do you mean", "what else", "and then", "what happened next", "can you explain", "really",
]
questions += [s.replace("what is ", "what's ") for s in questions if s.startswith("what is ")]
phrases.extend("Oscar " + question for question in questions)
negation_start = len(phrases)
phrases.extend(["Oscar don't land", "Oscar do not jump", "Oscar please don't turn right", "Oscar never boost"])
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
        missed_questions = sum(legacy_count <= i < negation_start for i, _ in mismatches)
        print(json.dumps(dict(startupMs=round(startup,1), medianAsrMs=round(statistics.median(asr),1),
              questions=len(questions), exactQuestions=len(questions)-missed_questions,
              maxAsrMs=round(max(asr),1), replyPcmMs=round(tts,1), replyDurationSec=len(reply)/32000,
              total=len(phrases), exact=len(phrases)-len(mismatches), mismatches=mismatches, rejectedBadInput=4)))
        for index, heard in mismatches:
            assert index >= 5, f'Showcase fixture {index} misrecognized'
            if 22 <= index < legacy_count or index >= negation_start:
                assert not heard or any(w in clean(heard).split() for w in ("don't", "never", "not")), 'Lost negation'
        assert sum(i < legacy_count for i, _ in mismatches) < 5, 'Recognition regression'
        assert missed_questions < 5, 'Question recognition regression'
    finally:
        pipe.stdin.write('QUIT\n')
        pipe.stdin.flush()
        pipe.wait(timeout=10)
        assert pipe.returncode == 0
