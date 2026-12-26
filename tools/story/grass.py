# Real blades for the lawn close to where things happen. Each one borrows the color
# and the painted light of the ground it grows from.
import sys, struct, math, numpy as np
O='/home/claude/story/out/'; sys.path.insert(0,'/home/claude/story/tools')
def load(f):
    b=open(f,'rb').read(); n=struct.unpack('<i',b[4:8])[0]; o=8; G={}
    for _ in range(n):
        l=b[o]; nm=b[o+1:o+1+l].decode(); o+=1+l; v,s=struct.unpack('<ii',b[o:o+8]); o+=8; P=np.frombuffer(b,'<f4',v*3,o).reshape(-1,3); o+=v*12; o+=v*4; U=np.frombuffer(b,'<u2',v*2,o).reshape(-1,2).astype(np.float64)/65535; o+=v*4; F=[]
        for _ in range(s): c=struct.unpack('<i',b[o:o+4])[0]; o+=4; F.append(np.frombuffer(b,'<u4',c,o).reshape(-1,3)); o+=c*4
        G[nm]=(P,F,U)
    return G
P,Fs,U=load(O+'yard.sds')['ground']; F=np.concatenate(Fs); T=P[F].astype(np.float64); n=np.cross(T[:,1]-T[:,0],T[:,2]-T[:,0]); up=np.abs(n[:,1])/np.maximum(np.linalg.norm(n,axis=1),1e-12)>.8; mid=T.mean(1)
def ground(x,z):
    d=np.hypot(x-5.55,z-3.75); dent=np.where(d<1.02,-.15*np.maximum(0,1-(d/1.02)**2),0); rim=.055*np.exp(-((d-1.12)/.17)**2); lump=.012*np.sin(x*1.7+z*.6)+.010*np.sin(z*2.3-x*.9); edge=np.where(np.abs(z)<4,np.clip((x-2.9)/.8,0,1),1); return -.10+dent+rim+lump*edge
lawn=up&(np.abs(mid[:,1]-ground(mid[:,0],mid[:,2]))<.02); F=F[lawn]; T=T[lawn]; print('lawn triangles',len(F))
e1=T[:,1]-T[:,0]; e2=T[:,2]-T[:,0]; area=np.abs(e1[:,0]*e2[:,2]-e1[:,2]*e2[:,0])/2; c=T.mean(1); r=np.random.default_rng(3)
d=np.hypot(c[:,0]-5.55,c[:,2]-3.75); want=np.where((c[:,0]>2.2)&(c[:,0]<10.0)&(np.abs(c[:,2])<5.3),1.0,.0)*np.where(d<1.05,0,1)*np.exp(-np.maximum(0,np.hypot(c[:,0]-4.8,(c[:,2]-1.4)*.8)-2.6)/3.2)
w=area*want; w/=w.sum(); N=int(sys.argv[1]) if len(sys.argv)>1 else 70000; k=r.choice(len(F),N,p=w); a=r.random((N,2)); a=np.where(a.sum(1,keepdims=True)>1,1-a,a); b=np.stack([1-a.sum(1),a[:,0],a[:,1]],1); base=(T[k]*b[...,None]).sum(1); uv=(U[F[k]]*b[...,None]).sum(1)
x,z=base[:,0],base[:,2]; off=((x<2.84)&(np.abs(z)<1.55))|((x<2.48)&(z>=1.5)&(z<3.9))|((x<1.55)&(z<=-1.5)&(z>-2.7))
for sx in (1.4,2.65,3.9): off|=(np.abs(x-sx)<.38)&(np.abs(z+2.7)<.42)
dd=np.hypot(x-5.55,z-3.75); off|=dd<1.05+.12*np.sin(np.arctan2(z-3.75,x-5.55)*7)+r.normal(0,.05,N); px,pz=(x-3.78)/.78,(z-1.02)/.62; off|=px*px+pz*pz<1
way=np.array([(3.78,1.02),(4.05,1.55),(4.45,2.05),(4.72,2.52),(4.86,2.86)])
for (a0,b0),(a1,b1) in zip(way[:-1],way[1:]):
    dx,dz=a1-a0,b1-b0; t=np.clip(((x-a0)*dx+(z-b0)*dz)/(dx*dx+dz*dz),0,1); off|=np.hypot(x-a0-t*dx,z-b0-t*dz)<.23
base,uv=base[~off],uv[~off]; N=len(base); print('blades',N)
h=r.uniform(.026,.062,N)*(1+.35*np.sin(base[:,0]*2.1)*np.sin(base[:,2]*1.7)); wd=r.uniform(.0035,.0065,N); a=r.uniform(0,2*np.pi,N); side=np.stack([np.cos(a),0*a,np.sin(a)],1); fw=np.stack([-np.sin(a),0*a,np.cos(a)],1); bend=r.uniform(.15,.75,N)
base[:,1]=ground(base[:,0],base[:,2])-.004; p=lambda t,s:base+np.array([0,1.,0])*(h*(t-.35*bend*t*t))[:,None]+fw*(h*bend*t*t)[:,None]+side*(wd*s)[:,None]
V=np.stack([p(0,-1),p(0,1),p(.55,-.8),p(.55,.8),p(1,0)],1); nr=np.stack([fw*.35+np.array([0,.95,0])]*5,1)+side[:,None]*np.array([-.25,.25,-.25,.25,0])[None,:,None]; nr/=np.linalg.norm(nr,axis=-1,keepdims=True)
jit=r.normal(0,.0016,(N,1,2)); UV=np.repeat(uv[:,None],5,1)+jit; f=np.array([[0,2,1],[1,2,3],[2,4,3]]); I=(np.arange(N)[:,None,None]*5+f[None]).reshape(-1,3)
b=[b'SDT1',struct.pack('<i',1),struct.pack('<B',5)+b'grass',struct.pack('<ii',N*5,1),V.reshape(-1,3).astype('<f4').tobytes(),np.concatenate([np.clip(np.round(nr.reshape(-1,3)*127),-127,127).astype(np.int8),np.zeros((N*5,1),np.int8)],1).tobytes(),np.clip(np.round(UV.reshape(-1,2)*65535),0,65535).astype('<u2').tobytes(),struct.pack('<i',I.size),I.astype('<u4').tobytes()]
open(O+'yard_grass.sds','wb').write(b''.join(b)); print('GRASS tris',len(I),'bytes',sum(map(len,b)))
