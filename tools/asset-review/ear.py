"""Static Luna study only. Before pigtails.style, after collar split. Distances in mm."""
import groom as g
import numpy as np
from scipy.sparse.csgraph import connected_components

def _patch(v,t,r,center,radius):
    # One connected patch with all internal charts and an unbroken boundary.
    dist=np.linalg.norm(v[t].mean(1)-center,axis=1)
    def major(mask):
        q=r[t[mask]]
        e=np.vstack((q[:,[0,1]],q[:,[1,2]],q[:,[2,0]]))
        adj=g.coo_matrix((np.ones(len(e)),tuple(e.T)),shape=(len(v),)*2)
        count,label=connected_components(adj,directed=False)
        return mask&(label[r[t[:,0]]]==np.bincount(label).argmax())
    sel=~major(~major(dist<radius))&(dist<radius+7)
    q=t[sel]
    e=np.vstack((q[:,[0,1]],q[:,[1,2]],q[:,[2,0]]))
    u,i,n=np.unique(np.sort(r[e],axis=1),axis=0,return_index=True,return_counts=True)
    loop=e[i[n==1]]
    link=dict(zip(r[loop[:,0]],loop[:,1]))
    walk=[loop[0,0]]
    for j in range(1,len(loop)):walk.append(link[r[walk[-1]]])
    assert len(set(r[walk]))==len(loop) and r[link[r[walk[-1]]]]==r[walk[0]]
    return sel,np.array(walk)

def _bridge(outer,inner,v,n):
    # Orient outer left ear rim and reflected donor rim in parallel.
    delta=v[outer,None]-v[inner]
    start,end=np.unravel_index(np.argmin(np.sum(delta**2,axis=2)),delta.shape[:2])
    a=np.roll(outer,-start)
    b=np.roll(inner,-end)
    A,B=len(a),len(b)
    a=np.r_[a,a[0]]
    b=np.r_[b,b[0]]
    def cost(i,j,k):
        e=v[j]-v[i]; f=v[k]-v[i]
        area=np.cross(e,f)
        facing=(g.unit(area)*g.unit(n[i]+n[j]+n[k])).sum(-1)
        l=(e*e+f*f+(e-f)**2).sum(-1)
        return l+8*l/(np.linalg.norm(area,axis=-1)+1e-6)+5000*np.minimum(facing-.15,0)**2
    left=cost(a[:-1,None],a[1:,None],b)
    right=cost(a[:,None],b[1:],b[:-1])
    c=np.full((A+1,B+1),np.inf)
    c[0,0]=0
    trace=np.zeros_like(c,bool)
    for i in range(A+1):
        for j in range(B+1):
            if not i and not j:continue
            x=c[i-1,j]+left[i-1,j] if i else np.inf
            y=c[i,j-1]+right[i,j-1] if j else np.inf
            trace[i,j]=x<y
            c[i,j]=min(x,y)
    faces=[]
    i,j=A,B
    while i or j:
        if trace[i,j]:
            faces.append([a[i-1],a[i],b[j]])
            i-=1
        else:
            faces.append([a[i],b[j],b[j-1]])
            j-=1
    return np.asarray(faces)

def repair(doc,blob):
    prim,a,t=g.mesh(doc,blob,0)
    v=a['POSITION']*1000.
    n=a['NORMAL']
    assert len(v)==14414 and v[:,1].max()<951.
    w,r=np.unique(v.round(3),axis=0,return_inverse=True)
    r=r.reshape(-1)
    gone,outer=_patch(v,t,r,[-59,787,-26],31.5)
    donor,inner=_patch(v,t,r,[61,789,-30],23.)
    # Use only retired vertices for the donor. Preserve all duplicate UV seam positions.
    vacant=np.setdiff1d(t[gone],t[~gone])
    src=np.unique(t[donor])
    dst=vacant[:len(src)]
    rem=vacant[len(src):]
    take=np.arange(len(v))
    take[src]=dst
    # Keep outer rim indices that survive, even if the patch has a UV split.
    survive=np.unique(t[~gone])
    back=np.full(len(w),-1)
    back[r[survive]]=survive
    outer=back[r[outer]]
    assert min(outer)>=0
    inner=take[inner]
    for q in a.values():q[dst]=q[src]
    v[dst]=v[src]*[-1,1,1]
    n[dst,0]*=-1
    if 'TANGENT' in a:a['TANGENT'][dst]*=[-1,1,1,-1]
    v[rem]=0.
    mirrored=take[t[donor]][:,::-1]
    weld,rr=np.unique(v.round(3),axis=0,return_inverse=True)
    rr=rr.reshape(-1)
    for loop in (outer,inner):
        xyz=v[loop].copy()
        xyz=.54*xyz+.23*(np.roll(xyz,1,0)+np.roll(xyz,-1,0))
        for k,point in zip(rr[loop],xyz):v[rr==k]=point
    strip=_bridge(outer,inner,v,n)
    # The back helix folds over the rim at this chart junction.
    ridge=np.linalg.norm(v-[-61.502,799.631,-53.302],axis=1)<.01
    v[ridge,2]-=.85
    out=np.vstack((t[~gone],mirrored,strip))
    # Blend geometric normals across UV splits on the bridge.
    weight=np.zeros(len(weld))
    weight[rr[np.r_[outer,inner]]]=.78
    tri=v[out]
    areas=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
    normal=np.zeros_like(weld)
    for k in range(3):np.add.at(normal,rr[out[:,k]],areas)
    fade=weight[rr,None]
    n[:]=g.unit(n*(1-fade)+g.unit(normal)[rr]*fade)
    a['POSITION']=v*.001
    # Chart duplicates leave vertex count (pigtails source check) and fitting unchanged.
    ids=out[-len(strip)-len(mirrored):].reshape(-1)
    parent=ids[:len(rem)].copy()
    for q in a.values():q[rem]=q[parent]
    ids[:len(rem)]=rem
    for key,q in a.items():
        prim['attributes'][key]=g.put(doc,blob,'VEC'+str(q.shape[1]),q)
    prim['indices']=g.put(doc,blob,'SCALAR',out)
