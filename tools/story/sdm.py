import struct, numpy as np
def read(path):
    d=open(path,'rb').read(); assert d[:4]==b'SDM3'; p=4
    def take(fmt):
        nonlocal p; v=struct.unpack_from('<'+fmt,d,p); p+=struct.calcsize('<'+fmt); return v
    def arr(t,n):
        nonlocal p; a=np.frombuffer(d,t,n,p); p+=a.nbytes; return a
    def text(): n,=take('B'); nonlocal_p=arr('S1',n); return b''.join(nonlocal_p).decode()
    nb,=take('i'); bones=[]
    for _ in range(nb): n=text(); q=take('h7f'); bones.append((n,q[0],np.array(q[1:4]),np.array(q[4:8])))
    n,m=take('ii'); out=dict(bones=bones); out['v']=arr('<f4',n*3).reshape(-1,3).astype(float); out['n']=arr('i1',n*4).reshape(-1,4)[:,:3]/127.; arr('i1',n*4); out['uv']=arr('<f4',n*2).reshape(-1,2); out['bi']=arr('u1',n*4).reshape(-1,4).astype(int); out['bw']=arr('u1',n*4).reshape(-1,4)/255.; out['parts']=[]
    for _ in range(m): name=text(); k,=take('i'); out['parts'].append((name,arr('<u2',k).reshape(-1,3).astype(int)))
    # world rest
    def rot(q):
        x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    W=[]
    for name,par,t,q in bones:
        M=np.eye(4); M[:3,:3]=rot(q); M[:3,3]=t; W.append(M if par<0 else W[par]@M)
    out['world']=W; out['name']=[b[0].replace('Bip01 ','') for b in bones]; return out
