"""Private static outfits for the MakeHuman HM08 studies.

Uses MakeHuman system clothing and shoe data under CC0 plus an original
armored shell fitted to the garment helper in the CC0 HM08 base mesh.
All fitting happens in the neutral stance, before the common pose warp.
"""
from pathlib import Path
from functools import lru_cache
import numpy as np
from scipy.sparse import coo_matrix,diags
import humans

ROOT=Path(__file__).resolve().parents[2]/"artifacts/approval/BaseWear"
# Preserve the color choices from each earlier study, including provisional silver.
PALETTE=dict(luke=(.004,.04136,.36852),paul=(.01484,.01547,.01998),
             maria=(.18087,.01327,.30677),luna=(.79296,.06944,.23536),
             lyla=(.34802,.38369,.44941))

def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1.e-12)

def normals(v,f):
    q=v[f]
    n=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0])
    out=np.zeros_like(v)
    for i in range(3):
        np.add.at(out,f[:,i],n)
    return unit(out)

def adjacent(count,f):
    edges=np.stack([f,np.roll(f,-1,axis=1)],axis=-1).reshape(-1,2)
    s=coo_matrix((np.ones(len(edges)),edges.T),shape=(count,count)).tocsr()
    s=s+s.T
    s.data[:]=1
    return diags(1/np.maximum(s.sum(1).A1,1))@s

def tris(f):
    return np.vstack([f[:,[0,1,2]],f[:,[2,3,0]]])

@lru_cache(None)
def reference():
    # Stock coordinates are used only to select invariant topology, never as
    # an output shape. This preserves the cuts through stature and age changes.
    v=[];q=[];group=None
    for ln in humans.checked('base.obj').decode().splitlines():
        row=ln.split()
        if not row:continue
        if row[0]=='v':v.append([float(x) for x in row[1:4]])
        if row[0]=='g':group=row[1]
        if row[0]=='f' and group=='helper-tights':
            q.append([int(t.split('/')[0])-1 for t in row[1:]])
    p=np.array(v)*.1
    p[:,1]-=p[:13380,1].min()
    return p,np.array(q)

def subset(name,v,f,**attrs):
    idx,rev=np.unique(f,return_inverse=True)
    out=dict(name=name,v=v[idx],f=rev.reshape(f.shape))
    for k,x in attrs.items():out[k]=x[idx] if k in ('col','n','uv') else x
    return out

def smoothstep(x):
    t=np.clip(x,0,1)
    return t*t*(3-2*t)

@lru_cache(None)
def proxy(key):
    # Read the stock data formats without importing any third-party scripts.
    uv=[];geo=[];tex=[];rows=[];scale={};deleted=[];mode=''
    for ln in (ROOT/(key+'.mhclo')).read_text('utf8').splitlines():
        r=ln.split()
        if not r or r[0].startswith('#'):continue
        if r[0].endswith('_scale'):
            scale['xyz'.index(r[0][0])]=(int(r[1]),int(r[2]),float(r[3]))
        if r[0] in ('verts','delete_verts'):mode=r[0]
        if not r[0].isdigit():continue
        if mode=='verts':rows.append(list(map(float,r)))
        if mode=='delete_verts':
            for i,token in enumerate(r):
                if token=='-':deleted.extend(range(int(r[i-1])+1,int(r[i+1])))
                else:deleted.append(int(token))
    for ln in (ROOT/(key+'.obj')).read_text('utf8').splitlines():
        r=ln.split()
        if not r:continue
        if r[0]=='vt':uv.append([float(r[1]),float(r[2])])
        if r[0]=='f':
            assert len(r)==5
            idx=[c.split('/') for c in r[1:]]
            geo.append([int(c[0])-1 for c in idx])
            tex.append([int(c[1])-1 for c in idx])
    f=tris(np.asarray(geo));t=tris(np.asarray(tex))
    a=np.asarray(rows)
    assert a.shape==(f.max()+1,9)
    pairs,ix=np.unique(np.column_stack((f.ravel(),t.ravel())),axis=0,return_inverse=True)
    return a,scale,f,pairs[:,0],ix.reshape(f.shape),np.array(uv)[pairs[:,1]],np.unique(deleted)

def fitted(v,key):
    a,scale,f,t,ti,uv,deleted=proxy(key)
    dims=np.array([abs(v[i,k]-v[j,k])/d for k,(i,j,d) in sorted(scale.items())])
    xyz=(v[a[:,:3].astype(int)]*a[:,3:6,None]).sum(1)+dims*a[:,6:9]
    return xyz,f,t,ti,uv,deleted

def stock(v,key,name):
    q,f,t,ti,uv,deleted=fitted(v,key)
    if key.startswith('shoes'):
        # Keep the sole on the datum; retain the stock sock overlap but
        # taper its concealed top under the jeans and suit gaiters.
        H=v[:13380,1].max()
        ref=fitted(reference()[0],key)[0]
        end=ref[:,1]>.119
        for s in (-1,1):
            part=end&(ref[:,0]*s>0)
            pivot=q[part].mean(0)
            inward=.25*smoothstep((ref[part,1]-.119)/.04)
            q[part,0]-=inward*(q[part,0]-pivot[0])
            q[part,2]-=inward*(q[part,2]-pivot[2])
        low=q[:,1].min()
        q[:,1]-=low*smoothstep((.12*H-q[:,1])/(.12*H))
    n=normals(q,f)
    mesh=dict(name=name,v=q[t],n=n[t],uv=uv,f=ti,
              texture=str(ROOT/(key+'_diffuse.png')),rough=.79)
    normal=ROOT/(key+'_normal.png')
    if normal.exists():mesh['normalmap']=str(normal)
    return mesh,deleted

def everyday(slot,v):
    from scipy.sparse.csgraph import connected_components
    key='male_casualsuit'+dict(paul='01',maria='03').get(slot,'02')
    shoes=dict(paul='01',maria='05',luke='06',luna='05',lyla='05')[slot]
    footwear,feet=stock(v,'shoes'+shoes,'Lace ups')
    cloth,remove=stock(v,key,'Casual clothes')
    # Preserve the open neckline, wrists and hands. Also mask the lower
    # calves in the small gap between the stock shoe and trouser masks.
    rest,_=reference()
    x,y,z=rest[:13380].T
    hide=np.unique(np.r_[remove,feet,np.where((y<1.246)&(abs(x)<.267))[0]])
    hide=hide[hide<13380]
    if key!='male_casualsuit02':
        return [cloth,footwear],hide
    # Use the actual stock denim and shoes. Make an unbranded long-sleeved
    # pullover with individual knit colors in place of the stock logo.
    q,f,t,ti,uv,_=fitted(v,key)
    _,labels=connected_components(adjacent(len(q),f),directed=False)
    top=labels[t]==labels[np.argmax(q[:,1])]
    pants=subset('Denim',cloth['v'],ti[~top[ti[:,0]]],n=cloth['n'],uv=uv,
                 texture=cloth['texture'],normalmap=cloth['normalmap'],rough=.81)
    rgb=np.asarray(dict(luke=(.047,.236,.415),luna=(.55,.196,.247),
                        lyla=(.21,.338,.298))[slot])
    sample=fitted(rest,key)[0]
    u,h,z=sample.T
    rib=(h<.895)|(h>1.394)|((abs(u)>.385)&(z>.118))
    c=rgb[None,:]*np.where(rib,.57,1.)[:,None]
    n=normals(q,f)
    H=v[:13380,1].max()
    side=np.where(u>0,1.,-1.)
    phase=dict(luke=.6,luna=.13,lyla=1.2)[slot]
    hem=smoothstep((1.12-h)/.21)*smoothstep((h-.85)/.045)
    sleeve=smoothstep((np.abs(u)-.18)/.15)
    slope=h+.22*u*np.sin(phase)+.013*np.sin(18*u+phase)
    wrinkle=.0042*hem*np.sin(slope*56.+phase)
    wrinkle+=.0027*sleeve*np.sin(40*(abs(u)+z-h)+phase*side)
    q+=H*wrinkle[:,None]*n
    pullover=subset('Soft knit',q,f[labels[f[:,0]]==labels[np.argmax(q[:,1])]],col=c,rough=.87)
    return [pullover,pants,footwear],hide

@lru_cache(None)
def pattern():
    rest,quads=reference()
    idx,quads0=np.unique(quads,return_inverse=True)
    q=quads0.reshape(quads.shape)
    pairs=np.sort(np.stack([q,np.roll(q,-1,axis=1)],axis=2),axis=2).reshape(-1,2)
    edges,rev=np.unique(pairs,axis=0,return_inverse=True)
    ei=rev.reshape(q.shape)+len(idx)
    center=np.arange(len(q))+len(idx)+len(edges)
    sub=np.vstack([np.column_stack([q[:,j],ei[:,j],center,ei[:,j-1]]) for j in range(4)])
    R=np.vstack([rest[idx],rest[idx][edges].mean(1),rest[idx][q].mean(1)])
    avg=adjacent(len(R),sub)
    return idx,q,edges,sub,R,avg


WEAVE=dict(luke=(.0059,.01667,.07055),paul=(.0231,.02326,.03035),
           maria=(.0553,.00737,.097),luna=(.2766,.02196,.08396),lyla=(.0687,.0796,.1032))
SIGNAL=dict(luke=(1.,.2633,.0100),paul=(1.,.0035,.0023),maria=(.6038,.1706,1.),
            luna=(1.,.2633,.5705),lyla=(.2633,.6921,1.))

def panel(label,v,n,f,distance,depth,rgb,metal=.36,rough=.42):
    """Trim a shell to an interpolated contour. Keep shared crossing vertices,
    add a sloped edge returning to the underlayer around each boundary.
    """
    inside=distance[f]>0.
    count=inside.sum(1)
    faces=[f[count==3]]
    intersect=[]
    for j in (1,2):
        sel=(count==j)
        single=inside[sel] if j==1 else ~inside[sel]
        start=np.argmax(single,axis=1)
        t=np.take_along_axis(f[sel],(start[:,None]+np.arange(3))%3,axis=1)
        intersect.append(t)
    ids=np.vstack(intersect)
    a=ids[:,[0,0]].ravel()
    b=ids[:,1:].ravel()
    edges,ind=np.unique(np.sort(np.stack([a,b],axis=1),axis=1),axis=0,return_inverse=True)
    a,b=edges.T
    t=(distance[a]/(distance[a]-distance[b]))[:,None]
    norms=unit((1-t)*n[a]+t*n[b])
    points=(1-t)*v[a]+t*v[b]
    cut=ind.reshape(-1,2)+len(v)
    first,second=intersect
    A,B=cut[:len(first)].T
    C,D=cut[len(first):].T
    faces += [np.column_stack([first[:,0],A,B]),np.column_stack([C,second[:,1:]]),
              np.column_stack([C,second[:,2],D])]
    # If a face winds out of the visible region the intersection order flips.
    i=np.r_[A,D];j=np.r_[B,C]
    off=len(edges)
    faces += [np.column_stack([j,i,i+off]),np.column_stack([j,i+off,j+off])]
    surf=np.vstack([v+depth*n,points+depth*norms,points-.00015*norms])
    # Keep the plate top smooth. Shade the return darker for the bevel.
    direction=np.vstack([n,norms,norms])
    col=np.ones_like(direction)
    col[len(v):len(v)+off]=.82
    col[len(v)+off:]=.27
    return subset(label,surf,np.vstack(faces),n=direction,col=col,rgb=rgb,metal=metal,rough=rough)

def badge(mesh,R,H,signal):
    """Concentric, raised service light following the fitted sternum."""
    from scipy.interpolate import LinearNDInterpolator
    X,Y,Z=R.T
    select=(Z>.046)&(abs(X)<.095)&(Y>1.197)&(Y<1.369)
    mapping=LinearNDInterpolator(R[select,:2],mesh[select])
    radii=np.array([.042,.039,.033,.031,.025,.023,.017,.0145,.010])
    depth=np.array([.0064,.008,.008,.0084,.0084,.0079,.0079,.009,.009])
    bands=np.array([[.03,.045,.068],[.20,.26,.30],[.36,.41,.44],signal,signal,
                    [.015,.023,.031],[.015,.023,.031],signal,signal])
    count=48
    theta=np.arange(count)*(2*np.pi/count)
    ring=np.stack([np.cos(theta),np.sin(theta)],axis=1)
    grid=(radii[:,None,None]*ring).reshape(-1,2)
    center=np.array([0.,1.281])
    positions=mapping(np.vstack([grid+center,center]))
    positions[:,2]+=H*np.r_[np.repeat(depth,count),depth[-1]]
    if not np.isfinite(positions).all():
        raise ValueError('Chest plate projection left sewn surface')
    c=np.vstack([np.repeat(bands,count,axis=0),bands[-1]])
    i=np.arange(count*(len(radii)-1))
    j=np.where(i%count==count-1,i-count+1,i+1)
    last=np.arange(count)+len(i)
    f=np.vstack([np.column_stack((i,j,j+count)),np.column_stack((i,j+count,i+count)),
                 np.column_stack((last,np.roll(last,-1),np.full(count,len(positions)-1)))])
    return dict(name='Flight light',v=positions,f=f,col=c,rough=.30,metal=.48)

def suit(slot,v):
    rest,_=reference()
    x,y,z=rest[:13380].T
    wrist=(abs(x)-.426)*.5+(1.05-y)*.42+(z-.179)*.73
    skin=((abs(x)>.29)&(wrist>-.055))|((y>1.363)&(abs(x)<.105))|(y>1.432)
    hidden=np.where(~skin)[0]
    idx,q,edges,sub,R,avg=pattern()
    source=v[idx]
    mesh=np.vstack([source,source[edges].mean(1),source[q].mean(1)])
    H=v[:13380,1].max()
    # Ease over the torso and hip, retaining sleeves and ankle openings.
    X,Y,Z=R.T
    x=np.abs(X)
    belt=(Y>.737)&(Y<1.32)&(x<.205)
    for i in range(6):
        weight=.45 if i<2 else .48*belt[:,None]
        mesh=mesh+(avg@mesh-mesh)*weight
    n=normals(mesh,tris(sub))
    ease=smoothstep((Y-.657)/.14)*smoothstep((1.363-Y)/.081)*smoothstep((.254-x)/.056)
    mesh+=n*H*(.005+.008*ease[:,None])
    foot,feet=stock(v,'shoes03','Flight boots')
    T=tris(sub[R[sub,1].mean(1)>.135])
    weave=subset('Technical weave',mesh,T,n=n,rgb=WEAVE[slot],rough=.76)
    # Signed distances on the neutral garment pattern. Every sleeve,
    # kneecap, collar and waist band follows the same cut for every slot.
    def low(*a):return np.minimum.reduce(a)
    def high(*a):return np.maximum.reduce(a)
    arm=x-.193+.11*(Y-1.25)
    shoulder=low(arm-.015,Y-1.223+.34*(x-.249))
    glove=low(x-.274,Y-.995,1.140-Y-.45*(x-.31))
    yoke=low(-arm-.015,Y-1.116-.44*x,1.384-Y-.08*x)
    abdomen=low(.116-x,Y-.993-.14*x,1.092+.29*x-Y)
    belt=low(Y-.856+.08*x,.952-Y-.11*x)
    upper=low(Y-.562-.18*(x-.13),.753-Y-.18*(x-.09),x-.041)
    shin=low(Y-.143,.347-Y-.135*(x-.157))
    knee=low(.066-abs(Y-.452)-.21*abs(x-.16),Z+.009)
    shape=high(yoke,shoulder,glove,abdomen,belt,upper,shin,knee)
    # Round the joins between pattern pieces without rounding off the piping.
    shape=.69*shape+.31*(avg@shape)
    armor=panel('Ceramic plates',mesh,n,T,shape,H*.0059,PALETTE[slot])
    trim=panel('Metal binding',mesh,n,T,shape+.0065,H*.0033,(.106,.145,.174),.64,.34)
    seam=high(yoke,glove,knee,abdomen,shin)
    seam=.69*seam+.31*(avg@seam)
    cord=panel('Safety piping',mesh,n,T,seam+.0033,H*.0044,SIGNAL[slot],.22,.35)
    return [weave,trim,armor,cord,badge(mesh,R,H,SIGNAL[slot]),foot],hidden

def cloth(slot,look,v):
    if slot not in PALETTE or look not in ('everyday','suit'):
        raise ValueError('Unknown outfit or wardrobe slot')
    if v.shape!=(19158,3) or not np.isfinite(v).all():
        raise ValueError('Expected a fitted HM08 mesh including all helpers')
    return (suit if look=='suit' else everyday)(slot,v)
