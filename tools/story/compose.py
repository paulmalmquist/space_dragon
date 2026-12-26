# Puts baked color and baked light together and writes what the game loads.
#   python3 compose.py <plan.json> [gain]
import sys, json, struct, os, numpy as np, cv2
plan=json.load(open(sys.argv[1])); name=plan['name']; D=f'/home/claude/story/work/{name}/'; O='/home/claude/story/out/'; K=float(sys.argv[2]) if len(sys.argv)>2 else plan.get('gain',1.0); S=plan.get('range',3.0); which=sys.argv[3] if len(sys.argv)>3 else ''
rng0=np.random.default_rng(7)
def enc(x): x=np.clip(x,0,1); return np.where(x<=.0031308,x*12.92,1.055*np.power(x,1/2.4)-.055)
def save(n,x,q=93): cv2.imwrite(O+n,(np.clip(x,0,1)*255+rng0.random(x.shape[:2])[...,None]).astype(np.uint8)[::-1,:,::-1],[cv2.IMWRITE_JPEG_QUALITY,q,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])
def fill(x,mask,it=24):
    """Spread colors a little past the edge of every island."""
    k=np.ones((3,3),np.uint8); m=mask.astype(np.uint8)
    for _ in range(it):
        g=cv2.dilate(m,k); b=cv2.blur(x*m[...,None],(3,3)); w=cv2.blur(m.astype(np.float32),(3,3)); new=(g==1)&(m==0); x[new]=(b[new]/np.maximum(w[new],1e-4)[:,None]); m=g
    return x
def charts(uv,f,n):
    """Which island every triangle belongs to."""
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    k=np.round(uv*n*4).astype(np.int64); key=k[:,0]*1000003+k[:,1]; _,v=np.unique(key,return_inverse=True); v=v.reshape(-1,3); m=v.max()+1
    g=coo_matrix((np.ones(len(v)*2),(np.concatenate([v[:,0],v[:,1]]),np.concatenate([v[:,1],v[:,2]]))),shape=(m,m)); _,lab=connected_components(g,directed=False); return lab[v[:,0]]
def settle(L,uv,f):
    """Light is smooth. Average it inside each island, more on thin ones, never across a gap."""
    n=L.shape[0]; t=uv.reshape(-1,3,2)*n-.5; lab=charts(uv,f,n); ids=np.zeros((n,n),np.int32); o=np.argsort(lab)
    for i in o: cv2.fillConvexPoly(ids,np.round(t[i]*16).astype(np.int32),int(lab[i])+1,cv2.LINE_8,4)
    out=L.copy(); order=np.argsort(lab,kind='stable'); lo=np.searchsorted(lab[order],np.arange(lab.max()+2))
    for c in range(lab.max()+1):
        tri=t[order[lo[c]:lo[c+1]]].reshape(-1,2)
        if len(tri)==0: continue
        x0,y0=np.maximum(np.floor(tri.min(0)).astype(int)-2,0); x1,y1=np.minimum(np.ceil(tri.max(0)).astype(int)+3,n); m=(ids[y0:y1,x0:x1]==c+1)
        if not m.any(): continue
        thin=min(x1-x0,y1-y0)-4; s=4.0 if thin<10 else 2.4 if thin<26 else 1.1; mf=m.astype(np.float32); q=L[y0:y1,x0:x1]; a=cv2.GaussianBlur(q*mf[...,None],(0,0),s,borderType=cv2.BORDER_CONSTANT); b=cv2.GaussianBlur(mf,(0,0),s,borderType=cv2.BORDER_CONSTANT); r=a/np.maximum(b,1e-3)[...,None]; g=cv2.dilate(m.astype(np.uint8),np.ones((5,5),np.uint8)).astype(bool)&((ids[y0:y1,x0:x1]==0)|m); out[y0:y1,x0:x1][g]=r[g]
    return out
b=[b'SDT1',struct.pack('<i',0)]; made=0
for g in plan['groups']:
    n=g['name']
    if not os.path.exists(D+n+'.light.clean.npy'): print('skip',n); continue
    size=g.get('size',plan['color']); c=np.load(D+n+'.color.npy').astype(np.float32); L=np.load(D+n+('.light'+which)+'.clean.npy').astype(np.float32); e=np.load(D+n+'.emit.npy').astype(np.float32)
    uv0=np.load(D+n+'.uv.npz')['uv'].reshape(-1,2); L=settle(L,uv0,None)
    up=lambda x: cv2.resize(x,(c.shape[1],c.shape[0]),interpolation=cv2.INTER_CUBIC)
    lit=np.maximum(0,up(L)); em=np.maximum(0,cv2.resize(e,(c.shape[1],c.shape[0]),interpolation=cv2.INTER_LINEAR)); out=(c*(lit+np.array(g.get('ambient',plan.get('ambient',[0,0,0])),np.float32))+em)*K
    rng=np.random.default_rng(1); out*=1+rng.normal(0,.012,out.shape[:2])[...,None].astype(np.float32)
    if size!=c.shape[0]: out=cv2.resize(out,(size,size),interpolation=cv2.INTER_AREA)
    v=out[out.sum(-1)>1e-5]; print(n,'median',np.round(np.median(v,0),3),'p95',np.round(np.percentile(v,95,axis=0),3))
    save(f'{name}_{n}{which}_l.jpg',enc(out/S),92)
    if not which: a=cv2.resize(c,(size//2,size//2),interpolation=cv2.INTER_AREA); save(f'{name}_{n}_c.jpg',enc(a),88)
    z=np.load(D+n+'.geo.npz'); uv=np.load(D+n+'.uv.npz')['uv'].reshape(-1,2); f=z['f']; pos=z['v']; pos=np.stack([-pos[:,0],pos[:,2],-pos[:,1]],-1); nr=z['n']; nr=np.stack([-nr[:,0],nr[:,2],-nr[:,1]],-1); shine=z['rough'][z['m']]
    # Some triangles go in a piece of their own, so the game can put them away: "split": {"walls": {"hall": [x0,y0,z0,x1,y1,z1]}}
    corner=pos[f]; left=np.ones(len(f),bool); pieces=[]
    for part,box in plan.get('split',{}).get(n,{}).items():
        inside=(corner>=np.array(box[:3])).all((1,2))&(corner<=np.array(box[3:])).all((1,2))&left; left&=~inside; pieces.append((n+'+'+part,inside))
    for part,mask in [(n,left)]+pieces:
        tri=np.repeat(mask,3); vi=f[mask].reshape(-1); N3,U3=nr[tri],uv[tri]
        q=np.concatenate([vi[:,None],np.round(N3*63).astype(int),np.round(U3*65535).astype(int)],1); _,first,inv=np.unique(q,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1,3)[:,[0,2,1]]
        rough=shine[mask]; cls=np.where(rough>.6,0,np.where(rough>.33,1,2)); P=pos[vi[first]].astype('<f4'); N=np.clip(np.round(N3[first]*127),-127,127).astype(np.int8); U=np.clip(np.round(U3[first]*65535),0,65535).astype('<u2')
        b.append(struct.pack('<B',len(part))+part.encode()); b.append(struct.pack('<ii',len(first),3)); b.append(P.tobytes()); b.append(np.concatenate([N,np.zeros((len(N),1),np.int8)],1).tobytes()); b.append(U.tobytes())
        for k in range(3): t=inv[cls==k].astype('<u4'); b.append(struct.pack('<i',t.size)); b.append(t.tobytes())
        made+=1; print('  ',part,'verts',len(first),'tris',len(inv))
b[1]=struct.pack('<i',made); data=b''.join(b)
if not which: open(O+name+'.sds','wb').write(data)
print('WROTE',name,len(data))
