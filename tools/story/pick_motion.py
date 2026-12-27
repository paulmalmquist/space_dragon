# Keeps the recordings this chapter uses, and calms the odd frame where a hand teleports.
import re, glob, struct, shutil, os, numpy as np, sys
sys.path.insert(0,'/home/claude/story/tools'); A='/home/claude/story/work/motion_all.sda'; O='/home/claude/story/out/motion.sda'
if not os.path.exists(A): shutil.copy(O,A)
code=''.join(open(f).read() for f in glob.glob('/home/claude/together/unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/*.cs') if 'StoryShots' not in f); used=set(re.findall(r'"([mf]\.[a-z0-9]+)"',code)); b=open(A,'rb').read(); o=4
def take(n):
    global o; v=b[o:o+n]; o+=n; return v
def I(): return struct.unpack('<i',take(4))[0]
def T(): n=take(1)[0]; return take(n).decode()
B=[T() for _ in range(I())]; S=lambda s:struct.pack('<B',len(s))+s.encode(); out=[]; kept=[]
for _ in range(I()):
    n=T(); f=I(); fps,leg=struct.unpack('<2f',take(8)); r=take(f*12); q=np.frombuffer(take(f*len(B)*8),'<i2').reshape(f,len(B),4).astype(np.float64)
    if n not in used: continue
    q/=np.linalg.norm(q,axis=-1,keepdims=True); fixed=0
    for _pass in range(3):
        a=np.degrees(2*np.arccos(np.clip(np.abs((q[1:]*q[:-1]).sum(-1)),0,1)))*fps
        for i,k in np.argwhere(a>900):
            lo,hi=max(0,i-3),min(f-1,i+4); p0,p1=q[lo,k],q[hi,k]; p1=p1*np.sign((p0*p1).sum() or 1)
            for j in range(lo+1,hi): t=(j-lo)/(hi-lo); t=t*t*(3-2*t); v=p0*(1-t)+p1*t; q[j,k]=v/np.linalg.norm(v); fixed+=1
    out.append(S(n)+struct.pack('<iff',f,fps,leg)+r+np.round(q*32767).astype('<i2').tobytes()); kept.append((n,round(f/fps,1),fixed))
d=b'SDA2'+struct.pack('<i',len(B))+b''.join(S(x) for x in B)+struct.pack('<i',len(out))+b''.join(out); open(O,'wb').write(d); print(len(kept),'kept',len(d),[k for k in kept if k[2]]); print('missing',used-{k[0] for k in kept})
