# Looks for places where a recording jumps, and for loops whose ends don't meet.
import struct, numpy as np, sys
b=open('/home/claude/story/out/motion.sda','rb').read(); o=4
def I():
    global o; v=struct.unpack('<i',b[o:o+4])[0]; o+=4; return v
def F():
    global o; v=struct.unpack('<f',b[o:o+4])[0]; o+=4; return v
def T():
    global o; n=b[o]; s=b[o+1:o+1+n].decode(); o+=1+n; return s
B=[T() for _ in range(I())]; C={}
for _ in range(I()):
    n=T(); f=I(); fps=F(); leg=F(); r=np.frombuffer(b,'<f4',f*3,o).reshape(-1,3); o+=f*12; q=np.frombuffer(b,'<i2',f*len(B)*4,o).reshape(f,len(B),4).astype(np.float64); o+=f*len(B)*8; C[n]=(f,fps,leg,r,q/np.linalg.norm(q,axis=-1,keepdims=True))
def ang(a,b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1)))
if __name__=='__main__':
    print(len(B),'bones',len(C),'clips')
    for n,(f,fps,leg,r,q) in C.items():
        a=ang(q[1:],q[:-1])*fps; acc=np.abs(a[1:]-a[:-1]); i=np.unravel_index(a.argmax(),a.shape); loop=ang(q[-1],q[0]); hip=np.linalg.norm((r[-1]-r[0])[[1]]); big=loop.argmax()
        flag='  JUMP' if a.max()>1100 else ''; print(f'{n:16s} {f/fps:6.1f}s fps{fps:.0f} fastest {a.max():6.0f} deg/s {B[i[1]]:18s} at {i[0]/fps:5.1f}s   ends differ {loop.max():5.1f} deg {B[big]:18s}{flag}')
