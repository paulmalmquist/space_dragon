"""Local vertex and texture repair for the private static Tripo study. Units in mm."""
from io import BytesIO
import numpy as np
from scipy.spatial import cKDTree
from scipy.ndimage import maximum_filter
from PIL import Image
import groom as g

# underside of chin, scale relative to adult, seal centre Z, neck-front Z,
# anterior edge of chin, target neck half-width, suit front recess from throat
FRAME={'maria':(1489.,1.,-58.,-8.,30.,50.,15.),
       'paul':(1578.,1.,6.,56.,87.,61.,18.),
       'luke':(959.,.63,3.,31.,59.,39.,11.),
       'luna':(730.,.515,-31.,6.,29.,33.,10.)}
FRAME['lyla']=FRAME['luna']
ramp=g.smooth

def put(d,b,i,p,key,value):
    idx=p['attributes'][key]
    acc=g.put(d,b,'VEC'+str(value.shape[1]),value)
    # Keep the corneal primitive sharing geometry without replacing its iris UV.
    for part in d['meshes'][i]['primitives']:
        if part['attributes'].get(key)==idx:part['attributes'][key]=acc

def garment(d,b,i,slot):
    p,a,t=g.mesh(d,b,i)
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    vv=a['POSITION']*1000
    seal=d['meshes'][i]['name']=='Suit seal'
    if seal:
        active=np.ones(len(vv),bool)
    else:
        # The raised band and piping are separate linked islands within
        # the suit. Do not pull the clavicles or shoulder plates down too.
        from scipy.sparse import coo_matrix
        from scipy.sparse.csgraph import connected_components
        points,ids=np.unique(vv.round(3),axis=0,return_inverse=True)
        ids=ids.ravel()
        edges=ids[t][:,[0,1,2,1,2,0]].reshape(-1,2)
        _,tags=connected_components(coo_matrix((np.ones(len(edges)),edges.T),
                        shape=(len(points),)*2),directed=False)
        active=tags[ids]==tags[ids[vv[:,1].argmax()]]
        assert active.sum()<.28*len(vv) and abs(vv[active,0]).max()<117
    # All four suit parts share the same deformation. Tighten the high
    # cylindrical cowl around the neck and seat the wrapped seal below the jaw.
    def warp(v):
        x,y,z=v.T
        h=(y-chin)/s
        radius=np.hypot(x,(z-cz)*.94)/s
        reach=ramp((226-radius)/82)*np.clip((h+119)/135,0,1)
        # Drop front of the collar a little farther than the nape.
        forward=ramp(((z-cz)/s+66)/132)
        drop=(34+17*forward)*reach
        fit=reach*ramp((radius-38)/38)*ramp((h+34)/38)*.33
        close=(.135 if slot=='paul' else .087)*ramp((radius-54)/49) if not seal else 0
        return v-active[:,None]*np.column_stack((.075*fit*x,s*drop,(.124*fit+close)*(z-cz)))
    deform(d,b,i,p,a,warp)

def deform(d,b,i,p,a,warp):
    v=a['POSITION']*1000
    n=a['NORMAL']
    u=(a['TANGENT'][:,:3] if 'TANGENT' in a else
       g.unit(np.cross(n,np.eye(3)[np.argmin(abs(n),axis=1)])))
    w=np.cross(n,u)
    changed=warp(v)
    tangent=g.unit(warp(v+u*.01)-changed)
    normals=g.unit(np.cross(tangent,warp(v+w*.01)-changed))
    mask=(np.linalg.norm(changed-v,axis=1)>1e-8)&(np.linalg.norm(normals,axis=1)>.9)
    n[mask]=normals[mask]
    put(d,b,i,p,'POSITION',changed*.001)
    put(d,b,i,p,'NORMAL',n)
    if 'TANGENT' in a:
        a['TANGENT'][mask,:3]=tangent[mask]
        put(d,b,i,p,'TANGENT',a['TANGENT'])
    return changed,n

def skin_field(v,slot):
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    x,y,z=v.T
    # Anatomical mask around the fitted jaw, ending at the clavicles.
    h=(y-chin)/s
    q=np.abs(x)/rx
    f=(z-cz)/s
    side=ramp((1.36-q)/.36)
    if slot=='maria':side*=ramp((1.14-q)/.24)*ramp((f+2)/32)
    return side*ramp((np.minimum(31.,18+13*q*q)-h)/29)*ramp((h+145)/62)*ramp((f+80)/38)

def neck_shape(v,slot,suit):
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    x,y,z=v.T
    h=(y-chin)/s
    f=(z-cz)/s
    q=np.abs(x)/rx
    under=ramp((8-h)/30)
    frontmask=ramp((f+8)/40)
    # A small laryngeal prominence and the diagonal sternomastoid contours.
    muscle=np.exp(-((q-.68-.005*h)/.135)**2)
    adam=np.exp(-(q/.235)**2-((h+37)/14)**2)
    sup=1. if slot=='paul' else .23
    sculpt=under*frontmask*(.95*muscle+sup*1.48*adam)
    if suit:
        # Restore volume compressed under the former high seal.
        low=ramp((10-h)/35)*ramp((h+102)/39)
        move=-.12*low*(z-cz)
        change=-.24*low
        drop=1.8*s*low
    else:
        # Mild narrowing toward the throat with a smooth flare over the chest.
        low=ramp((10-h)/43)*ramp((h+141)/60)
        change=-.073*low
        move=-2.4*s*low*frontmask
        drop=2*s*low
    return v+skin_field(v,slot)[:,None]*np.column_stack((change*x,-drop,move+s*sculpt))

def complexion(v,slot,target):
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    x,y,z=v.T
    q=np.abs(x)/rx
    h=(y-chin)/s
    f=(z-cz)/s
    shade=np.exp(-((h+7+q*12)/26)**2)*ramp(((tip-z)/s+5)/38)
    muscle=np.exp(-((q-.68-.005*h)/.155)**2)
    value=.927-.223*shade-.067*np.minimum(q,1)+.038*muscle
    value+=.018*np.sin(.14*h+.11*x)*np.sin(.08*h-.16*x)
    return value[:,None]*target*np.array([1.,.975,.956])

def apply(d,b,slot,look):
    suit=look=='suit'
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    p,a,t=g.mesh(d,b,0)
    v=a['POSITION']*1000
    x,y,z=v.T
    c=a['COLOR_0']
    patch=(np.abs(x)<.57*rx)&(y>chin+3*s)&(y<chin+17*s)&(z>tip-7*s)
    target=np.median(c[patch],axis=0)
    assert patch.sum()>6 and np.all(np.isfinite(target))
    field=skin_field(v,slot)
    warm=ramp((c[:,0]-c[:,2]-.025)/.082)
    col=complexion(v,slot,target)
    amount=field*warm
    c+=amount[:,None]*(col-c)
    put(d,b,0,p,'COLOR_0',np.clip(c,0,1))
    warp=lambda w:neck_shape(w,slot,suit)
    vh,nh=deform(d,b,0,p,a,warp)
    if suit:
        for i,m in enumerate(d['meshes']):
            if m['name'] in ('Weave','Panels','Seams','Suit seal'):
                garment(d,b,i,slot)
        line_seal(d,b,slot,target)
    else:
        i=next(j for j,m in enumerate(d['meshes']) if m['name'].lower().endswith('everyday'))
        pp,aa,tt=g.mesh(d,b,i)
        vb,nb=deform(d,b,i,pp,aa,warp)
        lower_skin(d,b,slot,pp,aa,tt,vb,target)
        average_normals(d,b,[(0,p,a,vh,nh),(i,pp,aa,vb,nb)],slot)
    return target

def texture(d,b,material,key):
    item=material.get(key,material.get('pbrMetallicRoughness',{}).get(key))
    image=d['images'][d['textures'][item['index']]['source']]
    view=d['bufferViews'][image['bufferView']]
    start=view.get('byteOffset',0)
    return image,np.array(Image.open(BytesIO(b[start:start+view['byteLength']])).convert('RGB'))

def bake(d,b,image,tex):
    f=BytesIO()
    Image.fromarray(tex).save(f,format='PNG',compress_level=2)
    data=f.getvalue()
    image['bufferView']=len(d['bufferViews'])
    image['mimeType']='image/png'
    d['bufferViews'].append(dict(buffer=0,byteOffset=len(b),byteLength=len(data)))
    b.extend(data)
    b.extend(bytes(-len(b)%4))

def chart(v,uv,tri,size):
    """Rasterize only the upper torso in its original UV chart."""
    pts=uv[tri]*size-.5
    lo=np.maximum(0,np.floor(pts.min(1)).astype(int))
    hi=np.minimum(size-1,np.ceil(pts.max(1)).astype(int))
    dims=np.maximum(0,hi-lo+1)
    counts=dims[:,0]*dims[:,1]
    j=np.repeat(np.arange(len(tri)),counts)
    pos=np.arange(len(j))-(counts.cumsum()-counts)[j]
    x,y=(lo[j]+np.column_stack((pos%dims[j,0],pos//dims[j,0]))).T
    a,u,w=pts[j].transpose(1,0,2)
    px=x-a[:,0];py=y-a[:,1]
    ux,uy=(u-a).T;wx,wy=(w-a).T
    det=ux*wy-uy*wx
    with np.errstate(divide='ignore',invalid='ignore'):
        s=(px*wy-py*wx)/det;r=(py*ux-px*uy)/det
    weights=np.stack((1-s-r,s,r),1)
    ok=(weights.min(1)>-1e-6)&(abs(det)>1.e-9)
    pt=(weights[ok,:,None]*v[tri[j[ok]]]).sum(1)
    return x[ok],y[ok],pt

def lower_skin(d,b,slot,pp,a,t,v,goal):
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    mat=d['materials'][pp['material']]
    image,tex=texture(d,b,mat,'baseColorTexture')
    size=np.array(tex.shape[:2][::-1])
    near=(v[:,1]>chin-150*s)&(abs(v[:,0])<1.74*rx)
    tri=t[near[t].any(1)]
    x,y,w=chart(v,a['TEXCOORD_0'],tri,size)
    r,gc,blue=tex[y,x].astype(float).T/255
    # Preserve the garment trim, hair, and shadow inside the collar.
    mask=ramp((r-gc-.057)/.087)*ramp((r-blue-.104)/.094)*ramp((r-.358)/.195)
    amount=skin_field(w,slot)*mask*ramp((gc-blue+.004)/.026)
    desired=complexion(w,slot,goal)
    srgb=np.clip(desired,0,1)**(1/2.4)*1.055-.055
    vld=amount>.01
    # A narrow gutter follows the UV islands to prevent dark mipmap stripes.
    seeds=np.zeros(tex.shape[:2],bool)
    seeds[y[vld],x[vld]]=True
    box=np.zeros_like(seeds)
    box[y,x]=True
    yy,xx=np.where((maximum_filter(seeds,7))&~box)
    if len(xx):
        dist,src=cKDTree(np.stack((x[vld],y[vld]),1)).query(np.stack((xx,yy),1))
        idx=np.flatnonzero(vld)[src]
    else:idx=np.array([],int)
    xx=np.r_[x[vld],xx]
    yy=np.r_[y[vld],yy]
    u=np.r_[np.flatnonzero(vld),idx]
    k=amount[u,None]
    tex[yy,xx]=np.clip(np.rint(tex[yy,xx]*(1-k)+255*srgb[u]*k),0,255)
    bake(d,b,image,tex)
    bump,relief=texture(d,b,mat,'normalTexture')
    assert relief.shape==tex.shape
    relief[yy,xx]=np.rint(relief[yy,xx]*(1-k*.86)+np.array([128,128,255])*k*.86)
    bake(d,b,bump,relief)
    # Keep the skin response at the boundary in the same satin range.
    rough,orm=texture(d,b,mat,'metallicRoughnessTexture')
    jj=yy*len(orm)//len(tex)
    ii=xx*orm.shape[1]//tex.shape[1]
    orm[jj,ii,1]=np.rint(orm[jj,ii,1]*(1-k[:,0])+k[:,0]*146)
    bake(d,b,rough,orm)

def average_normals(d,b,entries,slot):
    # Weld the lighting frame across a cut in the head/body chart without
    # changing topology or anatomical positions.
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    fields=[skin_field(v,slot) for i,p,a,v,n in entries]
    use=[q>.01 for q in fields]
    vert=np.vstack([v[j] for (_,_,_,v,_),j in zip(entries,use)])
    norm=np.vstack([n[j] for (_,_,_,_,n),j in zip(entries,use)])
    dist,ind=cKDTree(vert).query(vert,k=22)
    coef=np.exp(-(dist/(8*s))**2)*ramp(((norm[ind]*norm[:,None]).sum(2)-.52)/.42)
    result=g.unit((norm[ind]*coef[:,:,None]).sum(1))
    off=0
    for (i,p,a,v,n),mask,field in zip(entries,use,fields):
        count=mask.sum()
        n[mask]=g.unit(n[mask]+.84*field[mask,None]*(result[off:off+count]-n[mask]))
        put(d,b,i,p,'NORMAL',n)
        tg=a['TANGENT']
        vec=tg[mask,:3]
        tg[mask,:3]=g.unit(vec-n[mask]*(n[mask]*vec).sum(1,keepdims=True))
        put(d,b,i,p,'TANGENT',tg)
        off+=count

def line_seal(d,b,slot,goal):
    """Reform the cut-back inside of the collar using its 64x18 radial cage.
    Overlap both neighbouring surfaces so the original throat cut never opens."""
    chin,s,cz,front,tip,rx,gap=FRAME[slot]
    i=next(i for i,m in enumerate(d['meshes']) if m['name']=='Suit seal')
    _,a,t=g.mesh(d,b,i)
    original=a['POSITION'].reshape(18,64,3)*1000
    ring=original[11]
    angle=np.unwrap(np.arctan2((ring[:,2]-cz)/np.ptp(ring[:,2]),ring[:,0]/np.ptp(ring[:,0])))
    h=np.linspace(-77.,51.,18)[:,None]
    dx=np.cos(angle)[None,:];dz=np.sin(angle)[None,:]
    # Subtle taper to the skull base, paired tendons and a shallow pit at the throat.
    base=ramp((-h-19)/48)
    top=ramp((h+9)/43)
    width=rx*({'maria':.84,'paul':.813,'luke':.819,'luna':.82,'lyla':.82}[slot])
    fl=.923+.282*base-.24*top+.025*np.cos(h*.13)
    tendon=np.exp(-((np.abs(dx)-.61-.0061*h)/.15)**2)*ramp(dz/.35)
    pit=np.exp(-(dx/.27)**2)*ramp(dz/.59)
    swell=(1.18*tendon-1.22*pit*base)*s
    x=dx*(width*fl+swell)
    rear=width*.806
    fwidth=(front-cz)*(.907-.138*top+.069*base)
    z=cz+dz*(np.where(dz>0,fwidth,rear*fl)+swell)-s*(3.5*top-1.7*base)
    y=chin+s*h+dx*0
    grid=np.stack((x,y,z),axis=2)
    along=np.gradient(grid,axis=0)
    around=np.roll(grid,-1,axis=1)-np.roll(grid,1,axis=1)
    n=g.unit(np.cross(along,around))
    if n[9,0,2]<0:n=-n
    v=grid.reshape(-1,3)
    n=n.reshape(-1,3)
    c=complexion(v,slot,goal)
    # Keep a soft penumbra under the mandible, and a broad, rounded tendon
    # below each ear. At the top, match the cut underside of the original jaw.
    rise=h.repeat(64,axis=1).ravel()
    side=np.abs(v[:,0]/width)
    shadow=ramp((rise+42)/51)
    tendon=np.exp(-((side-.70-.007*rise)/.145)**2)
    c*=(1-.235*ramp((-rise-28)/32)-.227*shadow-.046*tendon)[:,None]
    _,a0,_=g.mesh(d,b,0)
    neck0=a0['POSITION']*1000
    keep=(abs(neck0[:,0])<1.24*rx)&(neck0[:,1]>chin-35*s)&(neck0[:,1]<chin+62*s)
    dist,ix=cKDTree(neck0[keep]).query(v,k=12)
    weight=1/(.6+dist*dist)
    weight/=weight.sum(1,keepdims=True)
    local=g.unit((a0['NORMAL'][keep][ix]*weight[:,:,None]).sum(1))
    mix=ramp((16*s-dist[:,0])/(14*s))*ramp((rise+21)/25)
    n=g.unit(n+mix[:,None]*.63*(local-n))
    c*=1-.084*mix[:,None]
    # Use the existing band indexing for all adjacent rows. Skip the rolled
    # seam joining last to first because the neck extends into the jacket.
    tri=t[np.ptp(t//64,axis=1)==1]
    assert len(tri)==17*128
    u,w,e=v[tri].transpose(1,0,2)
    if ((np.cross(w-u,e-u)*n[tri[:,0]]).sum(1)<0).mean()>.5:tri=tri[:,::-1]
    m=len(d['materials'])
    d['materials'].append(dict(name='Throat skin',doubleSided=True,
        pbrMetallicRoughness=dict(roughnessFactor=.596,metallicFactor=0)))
    attr=dict(POSITION=g.put(d,b,'VEC3',v*.001),NORMAL=g.put(d,b,'VEC3',n),COLOR_0=g.put(d,b,'VEC3',c))
    d['scenes'][0]['nodes'].append(len(d['nodes']))
    d['nodes'].append(dict(name='Neck join',mesh=len(d['meshes'])))
    d['meshes'].append(dict(name='Neck join',primitives=[
        dict(attributes=attr,indices=g.put(d,b,'SCALAR',tri),material=m)]))
