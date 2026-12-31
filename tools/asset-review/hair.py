"""Static model groom pass. Call after groom.enhance, before portrait.map_head.
All measurements below are relative to the existing eyes' horizontal separation.
Only the Fine strands primitive and its material are replaced.
"""
import numpy as np
from scipy.spatial import cKDTree
import groom as g

unit=g.unit
smooth=g.smooth

def dot(x,y):
    return np.sum(x*y,axis=-1,keepdims=True)

def tangent(x,n):
    return x-n*dot(x,n)

def towards(a,b,t):
    return a+(b-a)*t[...,None]

def _flow(role,pos):
    """Local tangent targets for a side part, short crop, fringe, or tied hair."""
    x,y,z=pos.T
    a=np.abs(x)
    side=np.tanh(4*x)
    top=smooth((y-.35)/1.04)
    front=smooth((z+1.07)/.99)
    crown=smooth((y-.75)/.99)
    fall=-.94+.14*np.sin(2.1*z+1.6*x)
    if role=='maria':
        # Parting follows the hair over the temples, then softened vertical
        # waves along the two long masses behind the shoulders.
        split=np.tanh(6.8*(x-.125+.105*z))
        D=split*(.11+1.14*top)+.14*np.sin(2.8*y+1.9*z)
        F=np.stack([D,fall+.43*top,-.24-.36*front+.14*np.sin(3*y+x)],1)
        drape=np.stack([.15*np.sin(y*3.8+z*2.6),fall,.085*np.sin(y*4.1+x)-.055],1)
        return towards(drape,F,smooth((y+.59)/1.28))
    if role=='paul':
        # Comb back from the frontal peak. Turn down over the ears and nape.
        part=np.tanh(9*(x+.48+.13*z))
        D=.73+.27*part+.14*np.sin(y*3+z*.5)
        frontedge=np.stack([D,.87+.21*np.sin(x*3),-.53-.37*y],1)
        neck=np.stack([.12*side+.11*np.sin(z*4+y),fall,-.38-.30*front],1)
        weight=smooth((y-.42)/.69)*smooth((z+2.01)/1.43)
        return towards(neck,frontedge,weight)
    if role=='luke':
        # Wind-swept short hair. A gently uneven part keeps the locks cohesive.
        fore=np.stack([-.54+.68*x+.2*np.sin(4*y+1.2*x),fall+.32*top,.78+.39*z],1)
        back=np.stack([.53*x-.24,fall,-.87+.3*top],1)
        return towards(back,fore,smooth((z+1.58+.23*x)/1.28))
    # Preserve Luna's side-swept fringe on both hairstyles.
    fringe=np.stack([-.86+.38*x,fall+.59*top,.16+.53*top],1)
    if role=='lyla':
        tx=side*1.36-x
        ty=.96-y
        tz=-1.86-z
        scalp=np.stack([tx+.15*side,ty,tz],1)
        # Arc outwards from each elastic and fall independently with gravity.
        spread=smooth((a-1.43)/.68)
        lift=.75*smooth((y-.40)/.65)
        tail=np.stack([side*((1-spread)*.98*lift-.14*smooth((.46-y)/.92)),fall+.51*lift,.14*np.sin(2.5*y)+.06],1)
        flow=towards(scalp,tail,smooth((a-1.32)/.22))
    else:
        # Up-swept sides meet the high elastic. Bend around the knot and
        # follow the gravity arc of the loose tail, including its front.
        scalp=np.stack([.04-x,2.0-y,-2.69-z],1)
        loose=smooth((-z-2.76)/1.54)
        tail=np.stack([.45+.12*np.sin(y*2),.97-2.57*loose-.74*smooth((1.55-y)/.84),-1.3+1.13*loose],1)
        flow=towards(scalp,tail,smooth((-z-2.44)/.51)*smooth((y-.2)/.71))
    weight=smooth((z+.7)/.8)*smooth((y-.28)/.46)*(1-smooth((a-.82)/.49))
    return towards(flow,fringe,weight)

def _swatch(role,c):
    # Linear RGB, already includes the darkening at the roots of the old groom.
    center,typical={
        'luke':([.045,.0185,.0078],[.042,.016,.007]),
        'maria':([.053,.019,.0098],[.024,.006,.0025]),
        'paul':([.247,.166,.102],[.027,.009,.004]),
        'luna':([.147,.065,.029],[.126,.051,.02]),
        'lyla':([.147,.065,.029],[.126,.051,.02])}[role]
    return np.array(center)*np.power(np.clip(c/typical,.52,1.87),.49)

def refine(d,b,role):
    index=next(i for i,m in enumerate(d['meshes']) if m.get('name')=='Fine strands')
    pr,a,_=g.mesh(d,b,index)
    eye=g.mesh(d,b,1)[1]['POSITION'].reshape(2,-1,3)
    origin=eye.mean((0,1))
    scale=np.diff(eye.mean(1)[:,0])[0]
    assert scale>.03 and a['POSITION'].shape[0]%12==0
    rng=np.random.default_rng({'luke':159,'maria':953,'paul':462,'luna':759,'lyla':852}[role])
    # Use existing, vetted scalp roots as an oriented point cloud so that UV
    # charts, sockets, exposed ears, the collar and hair ties are respected.
    xyz=a['POSITION'].reshape(-1,6,2,3)
    ns=a['NORMAL'].reshape(-1,6,2,3)
    col=a['COLOR_0'].reshape(-1,6,2,3)
    normals=unit(ns[:,0].mean(1))
    points=(xyz[:,0].mean(1)+normals*.00028-origin)/scale
    pigment=col[:,0].mean(1)
    if role=='luna' and np.abs(points[:,0]).max()>2.07:role='lyla'
    # The original groom deliberately cut short at the temples. Restore
    # hair-only guide points from the head chart there and along the side part.
    hp,head,faces=g.mesh(d,b,0)
    mat=d['materials'][hp['material']]
    tex_id=mat['pbrMetallicRoughness']['baseColorTexture']['index']
    view=d['bufferViews'][d['images'][d['textures'][tex_id]['source']]['bufferView']]
    import io
    from PIL import Image
    off=view.get('byteOffset',0)
    tex=np.asarray(Image.open(io.BytesIO(b[off:off+view['byteLength']])).convert('RGB'))
    xy=((head['TEXCOORD_0']%1)*tex.shape[1::-1]).astype(int)
    rgb=tex[xy[:,1],xy[:,0]]/255.
    vv=(head['POSITION']-origin)/scale
    sx,sy,sz=vv.T
    lim={'luke':.403,'paul':.301,'maria':.317,'lyla':.466,'luna':.466}[role]
    ok=(rgb@np.array([.24,.65,.11])<lim)&(rgb[:,0]>1.25*rgb[:,2])
    temple=(abs(sx)>.89)&(sy<.75)&(sy>(-1.65 if role=='maria' else -.51))&(sz> -1.97)&(sz<.33)
    if role in ('luke','paul'):
        temple|=(sy<.04)&(sy>-.98)&(sz<-1.94)
    ok&=temple
    ff=faces[ok[faces].all(1)]
    if len(ff):
        patch=vv[ff]
        area=np.linalg.norm(np.cross(patch[:,1]-patch[:,0],patch[:,2]-patch[:,0]),axis=1)
        count=int(min(2400,area.sum()*216))
        at=ff[rng.choice(len(ff),count,p=area/area.sum())]
        bary=rng.dirichlet([1.,1.,1.],size=count)[:,None,:]
        def interp(arr):return (bary@arr[at])[:,0,:]
        points=np.vstack((points,interp(vv)))
        normals=np.vstack((normals,unit(interp(head['NORMAL']))))
        pigment=np.vstack((pigment,g.color_linear(interp(rgb))*.7))
    x,y,z=points.T
    ax=np.abs(x)
    disallow=(ax<.94)&(y<.42)&(z>-.58)
    # Throttle pink ties, nape and any accidental forehead-skin roots.
    disallow|=(pigment[:,2]>pigment[:,1]*1.17)
    if role=='paul':
        disallow|=(y<.33)&(ax>1.06)&(z> -1.94)&(z< -1.25)
    if role in ('lyla','luna','luke'):
        disallow|=(y<.245)&(ax>1.22)&(ax<1.70)&(z> -1.85)&(z<-.86)
    if role in ('lyla','luna'):
        disallow|=(y<.27)&(ax<1.71)&(z>-1.92)&(z<-.59)
        disallow|=(abs(x)<.41)&(abs(y-2.07)<.21)&(abs(z+2.66)<.37)
    disallow|=(ax<.95)&(y<.24)&(z>-.88)
    ids=np.flatnonzero(~disallow)
    count={'maria':5650,'luke':4300,'paul':4350,'luna':5200,'lyla':5200}[role]
    weight=1.0+.82*smooth((z+1.98)/1.42)+.34*smooth((y-.62)/.51)
    if role=='luna':weight*=1-.55*smooth((-z-2.8)/.89)
    if role=='lyla':weight*=1-.28*smooth((ax-1.6)/.61)
    if role=='maria':weight*=1-.35*smooth((-y-.95)/1.26)
    roots=rng.choice(ids,min(count,len(ids)),replace=False,p=weight[ids]/weight[ids].sum())
    idx=cKDTree(points[ids])
    def project(v,n):
        dist,nb=idx.query(v,k=12)
        nb=ids[nb]
        nearby=points[nb]
        nn=normals[nb]
        delta=nearby-v[:,None,:]
        confidence=np.clip(np.sum(nn*n[:,None,:],2),0,1)
        k=confidence**2*np.exp(-(dist/.108)**2)
        k=k/np.maximum(k.sum(1,keepdims=True),1e-12)
        q=unit(.22*n+np.sum(nn*k[:,:,None],1))
        nearest=(k[:,:,None]*delta).sum(1)
        adjust=np.clip(dot(nearest,q),-.052,.052)
        return v+adjust*q,q,dist[:,0],confidence.max(1)
    n=len(roots)
    p=points[roots]
    normal=normals[roots]
    _,normal,_,_=project(p,normal)
    uvw=unit(tangent(_flow(role,p),normal))
    sideways=rng.normal(0,.055,(n,1))
    loose=(rng.random((n,1))<.044)
    length=rng.uniform(.34,.77,(n,1))
    length*=np.where(rng.random((n,1))<.12,.65,1.)
    length*={'maria':1.58,'luke':.85,'paul':.81,'luna':1.14,'lyla':1.22}[role]
    theta=rng.uniform(0,2*np.pi,(n,1))
    # Follow coherent guides constrained by moving planes along the hair mesh.
    # Stop projecting once a guide leaves a boundary, instead of crossing bare skin.
    steps=9
    center=[p]
    basis=[normal]
    lengths=np.full(n,steps)
    for k in range(1,steps+1):
        t=k/steps
        aimed=unit(tangent(_flow(role,p),normal))
        follow=unit(uvw*.64+aimed*.36)
        wave=.032*np.sin(theta+3.75*t)
        direction=unit(tangent(follow+np.cross(follow,normal)*(sideways+wave),normal))
        pred=p+length/steps*direction
        point,new,dist,align=project(pred,normal)
        x,y,z=point.T
        forbidden=((np.abs(x)<.99)&(z>-.49)&(y<.406))
        if role in ('luna','lyla'):
            forbidden|=(y<.20)&(np.abs(x)<1.67)&(z>-1.865)&(z<-.58)
        forbidden|=(np.abs(x)<.84)&(z>-.26)&(y<.51)
        dead=forbidden | (dist>.112) | (align<.42)
        lengths=np.where(dead & (lengths==steps),k-1,lengths)
        uvw=unit(tangent(direction,new))
        normal=unit(.33*normal+.67*new)
        p=point
        center.append(p)
        basis.append(normal)
    valid=lengths>=3
    centers=np.stack(center,1)[valid]
    norm=unit(np.stack(basis,1)[valid])
    hue=_swatch(role,pigment[roots[valid]])
    size=lengths[valid]
    n=len(size)
    # Smooth out piecewise-linear kinks in the guide without changing its anchor.
    for _ in range(2):
        centers[:,1:-1]=.25*centers[:,:-2]+.50*centers[:,1:-1]+.25*centers[:,2:]
        norm[:,1:-1]=unit(norm[:,:-2]+2*norm[:,1:-1]+norm[:,2:])
    rngshape=(n,1,1)
    tt=np.minimum(1,np.arange(steps+1)[None,:,None]/size[:,None,None])
    arc=4*tt*(1-tt)
    run=unit(np.gradient(centers,axis=1))
    across=unit(np.cross(run,norm))
    norm=unit(np.cross(across,run))
    # Glancing silk highlights move across each lock. Each has its own pitch,
    # and a thin halo strand is released from only a few of them.
    mainlift=rng.uniform(.016,.045,rngshape)
    curl=rng.normal(0,.022,rngshape)
    phase=theta[valid,None,:]
    wave=np.sin(3.2*tt+phase)-np.sin(phase)
    basehue=hue[:,None,:]*rng.lognormal(-.04,.23,rngshape)
    pos=[];ns=[];cols=[];faces=[]
    count=0;start=0
    for j in range(3):
        loosefiber=loose[valid,None,:] & (j==2)
        move=(j==1)-(j==2)
        width=rng.uniform(.0039,.0076,rngshape) if not j else rng.uniform(.00105,.00285,rngshape)
        # Width is the half-width of the ribbon, tapering to a fine tip.
        width*=np.where(loosefiber,.78,1.0)
        width=width*(1-.973*tt**1.68)*(.75+.25*smooth(tt/.17))
        drift=move*rng.uniform(.004,.016,rngshape)*(1.24-.51*tt)
        drift=drift+arc*curl*.54+wave*tt*rng.normal(0,.0035 if j==0 else .011,rngshape)
        height=mainlift*arc*(1 if not j else rng.uniform(1.,1.32,rngshape))
        height=height+.008*tt-.0057*(1-tt)
        height+=loosefiber*(rng.uniform(.023,.066,rngshape)*arc+.019*tt**2)
        if j:
            height+=rng.uniform(.001,.006,rngshape)*smooth(tt/.22)
        path=centers+norm*height+across*drift
        twist=rng.uniform(-.31,.31,rngshape)+.13*wave
        cross=unit(across+norm*twist)
        aim=unit(np.cross(cross,run))
        pair=np.array([-1.,1.])[None,None,:,None]
        strands=path[:,:,None,:]+width[:,:,None,:]*cross[:,:,None,:]*pair
        # Give both edges a rounded cross-section for softer diffuse/specular response.
        normals2=unit(aim[:,:,None,:]+pair*across[:,:,None,:]*(.30 if not j else .224))
        end=rng.uniform(.94,1.15,rngshape)
        val=(.64+.41*smooth(tt/.30)+.08*arc)*((1-tt)+tt*end)
        val=val*(1+.09*np.sin(tt*5.3+phase))
        val*=rng.lognormal((-.08,.115,.01)[j],.16,rngshape)
        tint=np.clip(val*basehue,0.001,.87)
        colors=tint[:,:,None,:]*np.array([.89,1.07])[None,None,:,None]
        # Crop to valid points; don't leave unreferenced tail triangles.
        V=np.arange(steps+1)[None,:]<=size[:,None]
        F=np.arange(steps)[None,:]<size[:,None]
        q=start+np.cumsum(V.ravel().astype(int)).reshape(n,steps+1)*2-2
        i=q[:,:-1][F]
        faces.append(np.column_stack((i,i+1,i+2,i+1,i+3,i+2)).reshape(-1,3))
        pflat=strands[V].reshape(-1,3)
        pos.append(pflat*scale+origin)
        ns.append(normals2[V].reshape(-1,3))
        cols.append(colors[V].reshape(-1,3))
        count+=n;start+=len(pflat)
    if role=='luke':
        # The wide central fringe has a few exposed patches of the old atlas.
        # A second set of locks follows that volume down to independent tips.
        locks = [(-.09,-.335,.61,.031),(.044,-.154,.464,.054),
                 (.092,-.022,.422,.045),(.132,.072,.459,.05),
                 (.167,.167,.481,.044),(.192,.264,.466,.040),
                 (.223,.36,.54,.039),(.257,.448,.565,.045),
                 (.29,.526,.525,.038),(.312,.582,.538,.035),
                 (.282,.539,.509,.021),(.32,.584,.656,.025)]
        for root,tip,low,spread in locks:
            n=76
            u=np.linspace(0,1,10)[None,:]
            offset=rng.normal(0,spread,(n,1)).clip(-2*spread,2*spread)
            y=(1-u)*rng.uniform(.978,1.128,(n,1))+u*rng.normal(low,.04,(n,1))
            x=root+(tip-root)*u**1.43+offset*(1.24-.82*u)+.021*np.sin(3.7*u)
            z=.349-.89*(x-.015)**2-.130*(1-y)+.057*np.sin(2.85*u)
            z+=.047*smooth((x-.331)/.145)+rng.normal(0,.009,(n,1))-.075*(1-u)**6
            curve=np.stack((x,y,z),2)
            direction=unit(np.gradient(curve,axis=1))
            axis=unit(np.stack((x*1.41,y*.2,np.ones_like(y)),2))
            side=unit(np.cross(direction,axis))
            shape=rng.uniform(.001,.0036,(n,1))*(1-.98*u**1.4)
            w=side*shape[:,:,None]
            pos.append(np.stack((curve-w,curve+w),axis=2).reshape(-1,3)*scale+origin)
            ns.append(unit(np.stack((axis-side*.32,axis+side*.32),axis=2)).reshape(-1,3))
            intensity=rng.lognormal(-.06,.37,(n,1))*(.84+.22*u)
            cols.append(np.repeat((intensity[:,:,None]*[.043,.018,.009]).reshape(-1,3),2,axis=0))
            i=(start+np.arange(n*10).reshape(n,10)[:,:-1]*2).ravel()
            faces.append(np.column_stack((i,i+1,i+2,i+1,i+3,i+2)).reshape(-1,3))
            start+=n*20
            count+=n
    xyz=np.concatenate(pos);normal=np.concatenate(ns);rgb=np.concatenate(cols);tri=np.concatenate(faces)
    assert np.isfinite(xyz).all() and np.isfinite(normal).all() and np.isfinite(rgb).all()
    assert tri.min()==0 and tri.max()==len(xyz)-1 and np.min(np.linalg.norm(normal,axis=1))>.99
    pr['attributes']={k:g.put(d,b,'VEC3',arr) for k,arr in [('POSITION',xyz),('NORMAL',normal),('COLOR_0',rgb)]}
    pr['indices']=g.put(d,b,'SCALAR',tri)
    m=d['materials'][pr['material']]
    m.update(name='Combed fibers',doubleSided=True,pbrMetallicRoughness=dict(roughnessFactor=.60,metallicFactor=0.))
    d['buffers'][0]['byteLength']=len(b)
    return count
