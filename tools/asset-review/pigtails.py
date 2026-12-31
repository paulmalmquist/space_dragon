"""Single static twin-tail variant for the two original Luna studies, in head-local metres.
Call style(doc, blob), then groom.enhance(doc, blob, 'luna') and eyes.enrich.
The supplied documents share head material UVs and have identity node transforms.
The pigtails intersect the scalp under the ties and are not independently rigged.
"""
from scipy.sparse.csgraph import connected_components
import numpy as np
import groom as g
import io
from PIL import Image

Q=np.array([3.58,899.28,-90.88])
U=g.unit(np.array([.152,.7943,-.5882]))
R=g.unit(np.cross(U,[0,0,-1.]))
L=g.unit(np.cross(U,R))
def part(v,t,level):
    weld,rev=np.unique(np.round(v,3),axis=0,return_inverse=True);rev=rev.reshape(-1)
    q=weld-Q
    active=((q@U)>level)&(np.linalg.norm(q,axis=1)<34)
    a=rev[t]
    edges=np.concatenate([a[:,[0,1]],a[:,[1,2]],a[:,[2,0]]])
    ok=~active[edges].any(1)
    mat=g.coo_matrix((np.ones(ok.sum()),tuple(edges[ok].T)),shape=(len(weld),)*2)
    n,labels=connected_components(mat,directed=False)
    head=(labels!=labels[weld[:,1].argmax()]) & ~active
    keep=head[a].all(1)
    tail=~head[a].any(1)
    edge=a[keep];pair=np.concatenate([edge[:,[0,1]],edge[:,[1,2]],edge[:,[2,0]]])
    uniq,k,c=np.unique(np.sort(pair,axis=1),axis=0,return_index=True,return_counts=True)
    rim=pair[k[c==1]]
    rim=rim[weld[rim[:,0],1]>853]
    return keep,tail,weld,rim,rev

def color(d,b,a,p):
 tex_id=d['materials'][p['material']]['pbrMetallicRoughness']['baseColorTexture']['index']
 im=d['images'][d['textures'][tex_id]['source']]; info=d['bufferViews'][im['bufferView']]
 start=info.get('byteOffset',0);tex=np.asarray(Image.open(io.BytesIO(b[start:start+info['byteLength']])).convert('RGB'))
 uv=(a['TEXCOORD_0']%1*tex.shape[1::-1]).astype(int)
 return tex[uv[:,1],uv[:,0]].astype(float)

def style(doc,blob):
    p,a,t=g.mesh(doc,blob,0)
    v=a['POSITION']*1000
    if 'COLOR_0' not in a:a['COLOR_0']=np.ones_like(v)
    assert len(v) in (14414,15566) and abs(v[:,1].max()-950.50)<.1, 'Expected Luna study head'
    keep,_,w,rim,rev=part(v,t,-13)
    _,tail,_,_,_=part(v,t,-11)
    mapping=dict(rim)
    chain=[rim[0,0]]
    for i in range(len(rim)-1):chain.append(mapping[chain[-1]])
    assert len(set(chain))==len(rim)==58 and mapping[chain[-1]]==chain[0]
    head,fi=np.unique(t[keep].reshape(-1),return_inverse=True)
    lock,li=np.unique(t[tail].reshape(-1),return_inverse=True)
    assert v[lock,1].min()>810 and v[head,1].max()<908
    H={k:q[head].copy() for k,q in a.items()}
    # Relax the back of the crown over the former elastic, welding UV boundaries.
    normals=a['NORMAL']
    base=w[chain]
    ring=base.copy()
    for _ in range(4):ring=.55*ring+.225*(np.roll(ring,1,0)+np.roll(ring,-1,0))
    q=ring-Q
    planar=q-np.outer(q@U,U)
    centre=Q-11.7*U
    def height(x):
        return centre+x-np.outer(np.sum(x*x,axis=1)*.006,U)
    def axis(x):return g.unit(U+x*.012)
    # Actual hair normals from the boundary and a ring of neighbouring locks.
    # Continue the direction of each fold inwards, fading at the centre of the patch.
    rimnorm=np.stack([normals[rev==i].mean(0) for i in chain])
    rimnorm=g.unit(.65*rimnorm+.175*(np.roll(rimnorm,1,0)+np.roll(rimnorm,-1,0)))
    rimnorm=g.unit(.80*rimnorm+.20*axis(planar))
    ids={j:i for i,j in enumerate(chain)}
    for i,r in enumerate(rev[head]):
        if r in ids:
            idx=ids[r];H['POSITION'][i]=height(planar)[idx]*.001
            H['NORMAL'][i]=rimnorm[idx]
    # The source right fringe has a few disconnected-looking upturned spikes.
    # Compress only projections exceeding the smooth skull envelope, preserving
    # the shared face and the full contour of the bangs.
    pts=H['POSITION']*1000
    scale_r=np.array([74.,95.])
    xy=(pts[:,:2]-[0.,810.])/scale_r
    radius=np.linalg.norm(xy,axis=1)
    weight=g.smooth((pts[:,0]-16.)/13.)*g.smooth((pts[:,1]-829.)/20.)*g.smooth((pts[:,2]+78.)/15.)
    adjust=.956*np.maximum(0,radius-.992)*weight
    H['POSITION'][:,:2]-=g.unit(xy)*adjust[:,None]*scale_r*.001
    N=g.unit(np.column_stack((xy,np.zeros(len(xy)))))
    NW=.87*g.smooth(adjust/.036)[:,None]
    H['NORMAL']=g.unit(N*NW+(1-NW)*H['NORMAL'])
    # Short circular rings close the scalp. Use a real 140px patch of the same hair chart.
    num=len(chain);patch=np.vstack([planar*f for f in (1,.83,.66,.49,.32,.15)]+[np.zeros((1,3))])
    n=np.vstack([g.unit((1-f)*U+f*rimnorm) for f in (1,.83,.66,.49,.32,.15)]+[U])
    cap=dict(POSITION=height(patch)*.001,NORMAL=n,
        TEXCOORD_0=(np.array([1869.,845.])+np.stack((patch@R,patch@L),axis=1)*2.5)/2048.,
        TANGENT=np.column_stack((g.unit(R-n*(n@R)[:,None]),np.ones(len(n)))))
    # Blend albedo across the UV seam without repainting the original map.
    rgb=color(doc,blob,a,p)
    target=np.stack([rgb[rev==i].mean(0) for i in chain])
    source=color(doc,blob,cap,p)[:num]
    delta=np.clip(((target+12)/(source+12))**1.4-.99,-.34,.24)
    original=np.stack([a['COLOR_0'][rev==i].mean(0) for i in chain])
    cap['COLOR_0']=np.clip(np.vstack([original*(.94+f*delta) for f in (1,.78,.58,.41,.22,.09)]+[original.mean(0)*.94]),.37,1)
    cut=[]
    for k in range(6):
        for i in range(num):
            j=(i+1)%num;i+=num*k;j+=num*k
            if k<5:cut.extend([[j,i,i+num],[j,i+num,j+num]])
            else:cut.append([j,i,6*num])
    sections=[H,cap]
    faces=[fi.reshape(-1,3),np.array(cut)+len(head)]
    base_id=len(head)+len(patch)
    # Bend the original tied lock into a gravity-led pair. Mirror tangent frames and
    # winding on the opposite side. Offset the two falls and vary the base pitch.
    for s in (-1,1):
        ang=np.deg2rad(25 if s==-1 else 21)
        pitch=np.deg2rad(24 if s==-1 else 27)
        az=np.deg2rad(26 if s==-1 else 31)
        out=np.array([s*np.cos(az),0,-np.sin(az)])
        cross=np.array([s*np.sin(az),0,np.cos(az)])
        up=np.array([0.,1.,0.])
        A=out*np.cos(pitch)-up*np.sin(pitch)
        Y=out*np.sin(pitch)+up*np.cos(pitch)
        rot=np.stack((np.sin(ang)*A+np.cos(ang)*cross,Y,-np.cos(ang)*A+np.sin(ang)*cross))
        scale=.81 if s==-1 else .79
        root=np.array([s*(66.7 if s<0 else 65.5),849 if s<0 else 847,-53.2 if s<0 else -51.5])
        T={k:q[lock].copy() for k,q in a.items()}
        bend=rot@np.diag([.66,1.32,.83])
        tt=((v[lock]-Q)@bend)*scale
        curl=g.smooth((-tt[:,1]+11)/115)
        tt[:,0]+=s*curl*(8 if s>0 else 9)
        tt[:,2]+=curl*(8 if s>0 else 3)
        # Sink the root boundary beneath the scalp. The tied strands remain
        # tangent to the lace wrap where they fan out.
        margin=np.linalg.norm(v[lock]-Q,axis=1)
        depth=(v[lock]-Q)@U
        tt[:,0]-=s*4.5*g.smooth((-depth+4.)/11.)*g.smooth((34.-margin)/12.)
        T['POSITION']=(tt+root)*.001
        T['NORMAL']=g.unit(normals[lock]@np.linalg.inv(bend).T)
        T['TANGENT'][:,:3]=a['TANGENT'][lock,:3]@bend
        tie=g.smooth((14-(v[lock]-Q)@U)/6)*(np.linalg.norm(v[lock]-Q,axis=1)<24)
        T['COLOR_0']*=1-tie[:,None]*[.896,.65,.934]
        indices=li.reshape(-1,3)
        if np.linalg.det(rot)<0:
            T['TANGENT'][:,3]*=-1
            indices=indices[:,::-1]
        sections.append(T);faces.append(base_id+indices);base_id+=len(lock)
    data={k:np.vstack([r[k] for r in sections]) for k in a}
    norm=data['NORMAL']
    tg=data['TANGENT']
    tg[:,:3]=g.unit(tg[:,:3]-np.sum(tg[:,:3]*norm,axis=1,keepdims=True)*norm)
    for key,x in data.items():
        p['attributes'][key]=g.put(doc,blob,'VEC'+str(x.shape[1]),x)
    p['indices']=g.put(doc,blob,'SCALAR',np.vstack(faces))
    doc['buffers'][0]['byteLength']=len(blob)
