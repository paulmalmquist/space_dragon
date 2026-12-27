# Every spoken line of the first night. Synthetic, generic voices (Kokoro, Apache-2.0),
# nobody's likeness. Also works out what the mouth does.
import sys, os, json, numpy as np, onnxruntime as ort, soxr, soundfile as sf
from kokoro_onnx.tokenizer import Tokenizer
O='/home/claude/story/work/voice/'; os.makedirs(O,exist_ok=True)
V=np.load('/home/claude/tts/voices.bin'); T=Tokenizer()
opt=ort.SessionOptions(); opt.intra_op_num_threads=2
S=None
CAST={ # voice mix, how much smaller the speaker is, pace, loudness
 'paul':({'am_michael':1.0},1.0,.98,1.0),
 'maria':({'af_heart':1.0},1.0,.98,1.0),
 'luke':({'af_sky':.8,'am_puck':.2},1.33,1.0,1.0),
 'luna':({'af_bella':.8,'af_sky':.2},1.40,.90,1.0),
 'lyla':({'af_sarah':.7,'af_nova':.3},1.37,.88,1.0),
 'stream':({'bm_george':1.0},1.0,1.0,1.0),
 'narrator':({'bf_emma':.75,'af_heart':.25},1.0,.90,1.0),
}
LINES=json.load(open('/home/claude/story/cfg/lines.json'))
SHAPES=["PP","FF","TH","DD","KK","CH","SS","NN","RR","aa","E","I","O","U"]
MAP={}
for k,v in {'PP':'pbm','FF':'fv','TH':'θð','DD':'tdlɾʔ','KK':'kɡg','CH':'ʃʒʧʤ','SS':'sz','NN':'nŋɲ','RR':'ɹɚɜɝr','aa':'aɑæʌɐɒ','E':'eɛəᵊ','I':'iɪjᵻ','O':'oɔ','U':'uʊw'}.items():
    for c in v: MAP[c]=SHAPES.index(k)
def say(text,mix,speed):
    global S
    if S is None: S=ort.InferenceSession('/home/claude/tts/kokoro-ts.onnx',opt,providers=['CPUExecutionProvider'])
    ph=T.phonemize(text,'en-us'); ids=T.tokenize(ph); st=sum(V[n]*w for n,w in mix.items())[min(len(ids),509)]
    wav,dur=S.run(None,{'input_ids':np.array([[0,*ids,0]],np.int64),'style':st.astype(np.float32).reshape(1,256),'speed':np.array([speed],np.float32)})
    keep=[c for c in ph if T.tokenize(c)]
    return wav.reshape(-1),dur.reshape(-1),keep
def inside(text,mix,speed,before='Listen to me. ',after_=' Listen to me.'):
    """A word on its own comes out with a stray sound in front. Say it in the middle of something, and cut it out."""
    wav,dur,ph=say(before+text+after_,mix,speed); want=[c for c in T.phonemize(text,'en-us') if T.tokenize(c)]; full=''.join(ph); word=''.join(want).strip()
    core=word.rstrip('.!?, '); i=full.find(core,len(''.join(c for c in T.phonemize(before.strip(),'en-us') if T.tokenize(c)))-2)
    if i<0: print('  not found',text,core,full); return say(text,mix,speed)
    t=np.concatenate([[0],np.cumsum(dur)])*600; a=t[i+1]; b=t[i+1+len(core)]; j=i+len(core); tail=sum(dur[j+1:j+1+sum(1 for c in full[j:j+3] if c in '.!?, ')])*600
    env=np.sqrt(np.convolve(wav**2,np.ones(480)/480,'same')); lo=max(0,int(a-.16*24000)); q=int(lo+np.argmin(env[lo:int(a+.03*24000)])); e1=int(b+.20*tail); e2=min(len(wav),int(b+.70*tail)+1); z=int(e1+np.argmin(env[e1:e2])) if e2>e1 else int(b)
    return wav[q:z],np.concatenate([[ (a-q)/600 ],dur[i+1:i+1+len(core)],[ (z-b)/600 ]]),list(core)
def pitch(x,sr):
    import pyworld as pw
    f,_=pw.harvest(x.astype(np.float64),sr,f0_floor=70,f0_ceil=600); f=f[f>0]; return float(np.median(f)) if len(f) else 0
def make(id,who,text,**k):
    mix,small,pace,loud=CAST[who]; small=k.get('small',small); pace=k.get('pace',pace); mix=k.get('mix',mix)
    wav,dur,ph=inside(text,mix,pace/small,k.get('before','Listen to me. '),k.get('after',' Listen to me.')) if (small!=1 or k.get('inside')) and not k.get('plain') else say(text,mix,pace/small)                     # say it slowly, then play it faster: a smaller throat
    sr=24000; hop=600
    if small!=1: wav=soxr.resample(wav,sr*small,sr,'VHQ'); hop=hop/small
    # mouth shapes at 60 a second
    n=int(len(wav)/sr*60)+4; M=np.zeros((n,14),np.float32); t=0; tok=['']+ph+['']
    if len(dur)!=len(tok): print('  length',id,len(dur),len(tok))
    env=np.sqrt(np.convolve(wav**2,np.ones(960)/960,'same')+1e-9); top=np.percentile(env,97)+1e-6
    for c,d in zip(tok,dur):
        a=t*hop/sr; b=(t+d)*hop/sr; t+=d
        if c not in MAP: continue
        i=MAP[c]; mid=(a+b)/2; half=max((b-a)/2,.035)+.030
        f=np.arange(n)/60; w=np.clip(1.35*(1-((f-mid)/half)**2),0,1); e=np.interp(f*sr,np.arange(len(env)),env)/top
        size=(.55+.45*np.clip(e,0,1)) if i>=8 else 1.0
        M[:,i]=np.maximum(M[:,i],w*size*(.82 if i>=9 else .75))
    s=M.sum(1,keepdims=True); M/=np.maximum(1,s/1.05)
    # trim silence, set level
    loudest=np.where(env>top*.03)[0]; a=max(0,loudest[0]-int(.03*sr)); b=min(len(wav),loudest[-1]+int(.12*sr)); wav=wav[a:b]; M=M[int(a/sr*60):int(b/sr*60)+2]
    rms=np.sqrt(np.mean(wav[np.abs(wav)>.02*np.abs(wav).max()]**2)); wav=wav*(.105*loud*k.get('loud',1)/rms); wav=np.tanh(wav*1.15)/1.15
    f=int(.008*sr); wav[:f]*=np.linspace(0,1,f); wav[-f*4:]*=np.linspace(1,0,f*4)
    sf.write(O+id+'.wav',wav,sr,subtype='PCM_16'); np.save(O+id+'.npy',(np.clip(M,0,1)*255).astype(np.uint8)); return len(wav)/sr,pitch(wav,sr)
if __name__=='__main__':
    only=sys.argv[1:]; total=0
    for l in LINES:
        id,who,text=l[:3]; k=l[3] if len(l)>3 else {}
        if only and not any(id.startswith(o) for o in only): continue
        s,p=make(id,who,text,**k); total+=s; print(f'{id:14s}{who:9s}{s:5.2f}s {p:4.0f}Hz  {text}',flush=True)
    print('total',round(total,1),'s')
