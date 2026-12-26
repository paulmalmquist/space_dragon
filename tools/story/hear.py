# Has a machine listen to every line and write down what it heard.
import json, glob, os, sys, re
from faster_whisper import WhisperModel
import numpy as np, wave
from scipy.signal import resample_poly
def wav(f):
    w=wave.open(f); r=w.getframerate(); a=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(np.float32)/32768; a=a.reshape(-1,w.getnchannels()).mean(1); from math import gcd; g=gcd(r,16000); return np.concatenate([np.zeros(3200,np.float32),resample_poly(a,16000//g,r//g).astype(np.float32),np.zeros(4800,np.float32)])
L=json.load(open('/home/claude/story/cfg/lines.json')); m=WhisperModel('small.en',device='cpu',compute_type='int8',cpu_threads=2); W='/home/claude/story/work/voice/'
n=lambda s:re.sub(r'[^a-z0-9 ]','',s.lower()).strip(); num={'10':'ten','9':'nine','8':'eight','7':'seven','6':'six','5':'five','4':'four','3':'three','715':'seven fifteen'}
bad=0; out=open('/home/claude/story/work/heard.txt','w')
only=sys.argv[1:]
for l in L:
    if only and not any(l[0].startswith(o) for o in only): continue
    f=W+l[0]+'.wav'
    if not os.path.exists(f): print('no file',l[0]); continue
    s,_=m.transcribe(wav(f),beam_size=5,language='en',condition_on_previous_text=False); t=' '.join(x.text.strip() for x in s); a,b=n(l[2]),' '.join(num.get(w,w) for w in n(t).split()); ok=a==b; out.write(f"{'  ' if ok else '! '}{l[0]} {l[1]:8} | {l[2]} | {t}\n"); out.flush(); bad+=not ok
out.write(f'{len(L)} lines, {bad} differ\n'); print('HEARD',len(L),'differ',bad)
