"""Static model groom pass. Call after groom.enhance, before portrait.map_head.
All measurements below are relative to the existing eyes' horizontal separation.
Call finish(d,b) after outfit transfer and before portrait.compact(d,b).
The low forelock and twin tails are fitted to their underlying surfaces.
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
        D=split*(.095+1.17*top)+.19*np.sin(2.5*y+1.9*z)
        F=np.stack([D,fall+.43*top,-.24-.36*front+.14*np.sin(3*y+x)],1)
        drape=np.stack([.19*np.sin(y*3.2+z*2.6)+.11*np.sin(y*2.9+x),fall,.11*np.sin(y*3.4+x)-.055],1)
        shoulder=smooth((-y-1.09)/.77)*smooth((z+1.34)/.57)*smooth((-x-.55)/.37)
        comb=np.stack([-.54*np.exp(-((y+3.68)/.52)**2)+.14*np.sin(2.9*y+2*x),fall,.45-.15*np.sin(2.9*y)],1)
        drape=towards(drape,comb,shoulder)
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
        fore=np.stack([-.73+.40*x+.45*np.sin(4.4*y+1.3*x),fall+.32*top,.84+.39*z],1)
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
        temple|=(sy<.095)&(sy>-1.24)&(sz<-1.85)
    if role=='paul':
        ok|=(sy<-.17)&(sy>-1.25)&(sz<-1.94)&(rgb[:,1]<.318)&(rgb[:,0]>rgb[:,2]*1.33)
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
    if role=='maria' and d['meshes'][2].get('name','').endswith('Everyday'):
        # The hair over the left shoulder belongs to the clothing mesh.
        body,attr,tri=g.mesh(d,b,2)
        from pigtails import color
        shades=color(d,b,attr,body)/255.
        vs=(attr['POSITION']-origin)/scale
        bx,by,bz=vs.T
        inside=(by< -1.33)&(by> -5.12)&(bx<-.68)&(bx> -2.37)&(bz>-.89)
        brown=(shades[:,0]>shades[:,2]*1.72)&(shades[:,1]<.20)&(shades[:,0]<.34)
        patch=tri[(inside & brown)[tri].all(1)]
        q=vs[patch]
        area=np.linalg.norm(np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]),axis=1)
        at=patch[rng.choice(len(patch),3850,p=area/area.sum())]
        bary=rng.dirichlet([1.,1.,1.],size=len(at))[:,None,:]
        points=np.vstack((points,(bary@vs[at])[:,0,:]))
        normals=np.vstack((normals,unit((bary@attr['NORMAL'][at])[:,0,:])))
        pigment=np.vstack((pigment,g.color_linear((bary@shades[at])[:,0,:])*.66))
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
    count={'maria':7050,'luke':4520,'paul':4650,'luna':5320,'lyla':5520}[role]
    weight=1.0+.82*smooth((z+1.98)/1.42)+.34*smooth((y-.62)/.51)
    if role=='luna':weight*=1-.55*smooth((-z-2.8)/.89)
    if role=='lyla':weight*=1-.28*smooth((ax-1.6)/.61)
    if role=='maria':weight*=1+.28*smooth((-y-1.16)/.86)*smooth((z+1.22)/.76)
    if role=='paul':weight*=1+1.69*smooth((-y+.18)/.83)*smooth((-z-1.87)/.51)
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
    sideways=rng.normal(0,.043,(n,1))
    loose=(rng.random((n,1))<(.138 if role!="paul" else .091))
    length=rng.uniform(.41,.87,(n,1))
    length*=np.where(rng.random((n,1))<.12,.65,1.)
    length*={'maria':1.82,'luke':.89,'paul':.82,'luna':1.25,'lyla':1.36}[role]
    if role=='paul':
        length*=1-.59*smooth((-p[:,1:2]+.25)/.8)*smooth((-p[:,2:3]-1.6)/.57)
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
        wave=.059*np.sin(theta+4.28*t)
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
    # Graduated undercut follows the curve of the nape, thinning into the neck.
    if role=='paul':
        ny=centers[:,0,1];nz=centers[:,0,2]
        root=smooth((-ny+.20)/1.14)*smooth((-nz-1.6)/.67)
        hue*=1-.47*root[:,None]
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
    mainlift=rng.uniform(.023,.069,rngshape)
    if role=='paul':mainlift*=1-.60*root[:,None,None]
    curl=rng.normal(0,.022,rngshape)
    phase=theta[valid,None,:]
    wave=np.sin(3.2*tt+phase)-np.sin(phase)
    # Graduated bands of highlights within each lock rather than per-fiber dots.
    xx,yy,zz=centers[:,0].T
    groove=np.sin(14*xx-4*np.cos(1.9*yy)+8*zz)
    if role=='maria':
        groove=np.sin(19*xx+1.8*np.sin(2.7*yy)+8*zz)
    basehue=hue[:,None,:]*rng.lognormal(-.054,.246,rngshape)*(1+.185*groove[:,None,None])
    pos=[];ns=[];cols=[];faces=[]
    count=0;start=0
    for j in range(3):
        loosefiber=loose[valid,None,:] & (j==2)
        move=(j==1)-(j==2)
        width=rng.uniform(.00346,.00695,rngshape) if not j else rng.uniform(.00126,.00349,rngshape)
        # Width is the half-width of the ribbon, tapering to a fine tip.
        width*=np.where(loosefiber,.78,1.0)
        width=width*(1-.973*tt**1.68)*(.75+.25*smooth(tt/.17))
        drift=move*rng.uniform(.004,.016,rngshape)*(1.24-.51*tt)
        drift=drift+arc*curl*.54+wave*tt*rng.normal(0,.0035 if j==0 else .011,rngshape)
        height=mainlift*arc*(1 if not j else rng.uniform(1.,1.32,rngshape))
        height=height+.008*tt-.0057*(1-tt)
        height+=loosefiber*(rng.uniform(.031,.105,rngshape)*arc+.035*tt**2)
        drift+=loosefiber*rng.normal(0,.048,rngshape)*tt**1.53
        if j:
            height+=rng.uniform(.001,.006,rngshape)*smooth(tt/.22)
        path=centers+norm*height+across*drift
        twist=rng.uniform(-.26,.26,rngshape)+.17*wave
        cross=unit(across+norm*twist)
        aim=unit(np.cross(cross,run))
        pair=np.array([-1.,1.])[None,None,:,None]
        strands=path[:,:,None,:]+width[:,:,None,:]*cross[:,:,None,:]*pair
        # Give both edges a rounded cross-section for softer diffuse/specular response.
        normals2=unit(aim[:,:,None,:]+pair*across[:,:,None,:]*(.30 if not j else .224))
        end=rng.uniform(.94,1.15,rngshape)
        val=(.58+.46*smooth(tt/.37)+.08*arc)*((1-tt)+tt*end)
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
    def comb(curve,axis,tone,half,variance=.25):
        """Add swept, tapered ribbons following explicitly drawn guide families."""
        nonlocal start,count
        n,N=curve.shape[:2]
        u=np.linspace(0.,1.,N)[None,:,None]
        # Seat each added guide on an actual scalp/lock sample. Ease the
        # correction down its first arc so flyaways cannot float in space.
        nn=ids[idx.query(curve[:,0],k=1)[1]]
        anchor=points[nn]-.004*normals[nn]
        curve=curve+(anchor-curve[:,0])[:,None,:]*(1-smooth(u/.27))
        run=unit(np.gradient(curve,axis=1))
        side=unit(np.cross(run,axis))
        phase=rng.uniform(-np.pi,np.pi,(n,1,1))
        twist=.22*np.sin(3.6*u+phase)+rng.normal(0,.12,(n,1,1))
        cross=unit(side+axis*twist)
        width=rng.uniform(*half,(n,1,1))*(1-.962*u**1.68)*(.64+.36*smooth(u/.19))
        w=cross*width
        pos.append(np.stack((curve-w,curve+w),axis=2).reshape(-1,3)*scale+origin)
        aim=unit(np.cross(cross,run))
        ns.append(unit(np.stack((aim-side*.26,aim+side*.26),axis=2)).reshape(-1,3))
        sheen=.88+.15*np.sin(4.1*u+phase)+.23*smooth(u/.50)
        intensity=rng.lognormal(-.045,variance,(n,1,1))*(.63+.39*smooth(u/.28))*sheen
        color=intensity*tone
        cols.append(np.clip(np.stack((color*.90,color*1.055),axis=2).reshape(-1,3),.001,.89))
        i=(start+np.arange(n*N).reshape(n,N)[:,:-1]*2).ravel()
        faces.append(np.column_stack((i,i+1,i+2,i+1,i+3,i+2)).reshape(-1,3))
        start+=n*N*2
        count+=n

    if role=='luke':
        # Asymmetric overlapping sweeps. Root and falling end are offset so
        # the fringe breaks into arcs rather than radiating from one point.
        locks=[(-.233,-.79,.93,.068),(-.174,-.682,.788,.049),
               (-.098,-.542,.756,.022),(-.04,-.518,.706,.057),
               (.009,-.409,.58,.042),(.078,-.457,.624,.061),
               (.124,-.232,.641,.029),(.163,-.185,.507,.038),
               (.178,-.095,.626,.073),(.211,.033,.479,.069),
               (.232,.062,.503,.12),(.237,.216,.614,.131),
               (.254,.338,.489,.125),(.303,.499,.522,.118),
               (.347,.683,.622,.148),(.35,.592,.526,.159),
               (.41,.763,.682,.157),(.455,.718,.732,.152)]
        for root,tip,low,arc in locks:
            n=31
            u=np.linspace(0,1,13)[None,:]
            h=rng.uniform(1.247,1.326,(n,1))
            level=rng.normal(low,.029,(n,1)).clip(.403,1.04)
            y=h+(level-h)*u
            offs=np.clip(rng.normal(0,.038,(n,1)),-.091,.091)
            bend=arc+rng.normal(0,.012,(n,1))
            x=root+(tip-root)*u**1.34+bend*np.sin(3.14*u)+offs*(1.42-.87*u)
            x+=.022*np.sin(5.6*u+root*11)+rng.normal(0,.017,(n,1))*u**3
            z=.378-.72*(x-.016)**2-.139*(1-y)
            z+=.094*smooth((x-.328)/.208)+.051*smooth((-x-.262)/.206)
            z+=.053*np.sin(2.94*u)+rng.normal(0,.013,(n,1))
            z-=.32*(1-u)**4+.017*u**6
            # A few fine tips stray from the clump and catch a grazing light.
            z+=rng.uniform(.013,.069,(n,1))*(rng.random((n,1))<.18)*np.sin(np.pi*u)
            curve=np.stack((x,y,z),2)
            axis=unit(np.stack((x*1.25,.17*y,np.ones_like(y)),2))
            color=np.array([.053,.022,.010])*rng.uniform(.72,1.22)
            comb(curve,axis,color,(.00145,.0042),.33)
        # Separate the front wave into lazy, left-swept curls with individual
        # thinner, darker underlayers. Local arcs cross the bright atlas seam.
        for xa,xb,xc,low,bump,tint in [
                (.24,.055,-.596,.794,.043,1.06),
                (.14,-.021,-.493,.562,.071,1.38),
                (.213,.038,-.324,.556,.068,.62),
                (.255,.089,-.184,.393,.091,1.34),
                (.309,.178,-.021,.524,.08,.64),
                (.336,.29,.192,.385,.082,1.24),
                (.46,.425,.289,.534,.095,.68),
                (.30,.499,.396,.383,.096,1.36),
                (.331,.57,.587,.493,.092,.89),
                (.399,.637,.647,.541,.073,1.20),
                (.412,.717,.719,.635,.048,.77),
                (.455,.754,.806,.617,.046,1.26)]:
            n=21 if xc<.54 else 41
            u=np.linspace(0.,1.,14)[None,:]
            y0=rng.normal(1.37,.026,(n,1))
            y=y0+(rng.normal(low,.037,(n,1)).clip(.38,1.1)-y0)*u
            x=xa*(1-u)**2+xc*u**2+2*xb*u*(1-u)
            x=x+rng.normal(0,.034,(n,1))*(1.31-.87*u)+.054*np.sin(4.2*u+2.1*xc)
            x+=rng.normal(0,.021,(n,1))*u**4
            z=.37-.70*(x-.013)**2-.108*(1-y)+bump*np.sin(2.7*u)
            z+=.094*smooth((x-.42)/.193)+.059*smooth((-x-.279)/.234)
            z+=rng.normal(0,.006,(n,1))-.309*(1-u)**4
            axis=unit(np.stack([1.16*x,.19*y,np.ones_like(x)],2))
            tone=np.array([.058,.023,.011])*tint
            comb(np.stack((x,y,z),2),axis,tone,(.0013,.0039),.24)
    elif role=='maria' and d['meshes'][2].get('name','').endswith('Everyday'):
        # A long gravity-led section joins the crown and shoulder mesh. Fine
        # traveling bands follow the slope of the fabric along its outer hem.
        for j,q in enumerate(np.linspace(-1,1,16)):
            n=23
            u=np.linspace(0,1,25)[None,:]
            y0=rng.normal(-1.21,.108,(n,1))
            y=y0+(-4.91+.45*abs(q)+rng.normal(0,.123,(n,1))-y0)*u
            axis0=np.interp(-y,[.9,1.5,2.5,3.2,3.9,4.5,5.1],[-1.389,-1.455,-1.32,-1.39,-1.62,-1.67,-1.45])
            spread=.292+.178*np.sin(u*np.pi)
            x=axis0+q*spread+.047*np.sin(7.34*u+q*2)+rng.normal(0,.029,(n,1))
            x+=rng.normal(0,.049,(n,1))*u**2
            z=np.interp(-y,[.91,1.48,1.74,2.46,3.10,3.43,3.99,4.51,5.19],
                           [-.28,-.455,-.378,-.135,.063,.15,.56,.89,1.16])
            z+=.064-.128*q*q+.036*np.sin(2.4*j+6*u)+rng.normal(0,.015,(n,1))
            z-=.28*(1-u)**8
            axis=unit(np.stack([1.26*(x-axis0),.32+u*.15+y*0,np.ones_like(y)],2))
            tone=np.array([.058,.021,.009])*rng.uniform(.78,1.27)
            comb(np.stack((x,y,z),2),axis,tone,(.00145,.0045),.273)
    elif role=='luna':
        # Arc across the crest of the ponytail, then fold down around the
        # outside of the plume. Loosen each section separately at the tips.
        from scipy.interpolate import CubicSpline
        knots=[0.,.13,.25,.39,.56,.72,.86,1.]
        line=np.array([[.28,2.59,-2.95],[.63,2.98,-3.29],[1.02,2.97,-3.69],
                       [1.38,2.54,-3.87],[1.574,1.82,-4.01],[1.482,1.20,-4.06],
                       [1.15,.715,-4.13],[.81,.282,-4.135]])
        spline=CubicSpline(knots,line,axis=0)
        for q in np.linspace(-1,1,12):
            n=16
            u=np.linspace(0.,1.,23)[None,:]
            fraction=u*rng.uniform(.94,1.039,(n,1))
            curve=spline(fraction)
            run=unit(np.gradient(curve,axis=1))
            side=unit(np.cross(run,[0.,0.,1.]))
            axis=unit(-side+.44*q*np.array([0.,0.,1.]))
            drift=q*(.215+.13*np.sin(np.pi*u))+.04*np.sin(10*u+q)+rng.normal(0,.024,(n,1))
            move=.049-.119*q*q+.023*np.sin(7*u+q)+rng.normal(0,.012,(n,1))
            curve+=axis*move[:,:,None]
            curve[:,:,2]+=drift
            comb(curve,axis,np.array([.141,.061,.026])*rng.uniform(.84,1.22),(.0016,.0037))
    elif role=='lyla':
        # Loose ends released as the elastic's tension fades. Their narrow
        # spread follows the two slightly different tip shapes.
        for sign in (-1,1):
            for j in range(11):
                n=16
                u=np.linspace(0.,1.,15)[None,:]
                y0=rng.uniform(-.41,.24,(n,1))
                y=y0+(rng.normal(-1.44,.11,(n,1))-y0)*u
                q=(j-5)/5
                ax=2.08-.11*u**1.86+.31*q*(1-.64*u)
                x=sign*(ax+.045*np.sin(5*u+q*2)+rng.normal(0,.03,(n,1)))
                x+=rng.normal(0,.038,(n,1))*u**3
                z=-1.61-.175*(sign<0)-.12*q*q-.355*u**2-.268*(1-u)**7
                z=z+.038*np.sin(6.4*u+q)+rng.normal(0,.014,(n,1))
                axis=unit(np.stack([1.76*(x-sign*2.04),-.21-.5*u**3+0*y,np.ones_like(y)],2))
                tone=np.array([.149,.068,.028])*rng.uniform(.78,1.24)
                comb(np.stack((x,y,z),2),axis,tone,(.0016,.0039))
    if role=='maria':
        from scipy.interpolate import CubicSpline
        # The shoulder lock on the everyday study continues over the outfit.
        # Build the other lock with actual independent sections instead of
        # duplicating the woven fabric geometry or covering a panel with paint.
        is_suit=not d['meshes'][2].get('name','').endswith('Everyday')
        if is_suit:
            front=CubicSpline([.33,.67,1.03,1.46,2.07,2.51,3.02,3.46,3.89,4.37,4.86,5.33],[
                [-1.193,-.030,.25],[-1.285,-.10,.308],[-1.345,-.177,.355],
                [-1.386,-.223,.407],[-1.445,-.071,.44],[-1.49,.023,.45],
                [-1.525,.115,.469],[-1.595,.173,.48],[-1.667,.359,.47],
                [-1.675,.731,.441],[-1.62,1.027,.384],[-1.595,1.155,.342]],axis=0)
            # Underlayers and curls have distinct root heights, color and
            # lengths. A slight convex cross-section reads from both sides.
            for layer,nlock,n in [(0,17,28),(1,15,24),(2,13,16)]:
                for j,q in enumerate(np.linspace(-1,1,nlock)):
                    u=np.linspace(0.,1.,24)[None,:]
                    y0=rng.uniform(.34,.64,(n,1))
                    low=5.13-.43*abs(q)+rng.uniform(-.13,.16)-.061*layer
                    h=y0+(rng.normal(low,.123,(n,1)).clip(4.35,5.36)-y0)*u
                    axis0,z0,span=front(h).transpose(2,0,1)
                    phi=q*5.2+.46*layer
                    scatter=rng.normal(0.,.030,(n,1))
                    ripple=np.sin(9.41*u+phi)*(.014+.041*u)
                    tip=(rng.normal(0,.059,(n,1))-.06*np.sin(4.17*q))*u**4
                    x=axis0+span*q+scatter+ripple+tip
                    # Approach the front of the breastplate gradually. The
                    # inner side clears the seal even before its final lowering.
                    z=z0-.22*q*q*(1.-smooth((h-2.64)/1.62))
                    z+=.133*q+.073*layer+.037*np.cos(6.6*u+phi)+rng.normal(0,.021,(n,1))
                    z+=.062*smooth((h-3.32)/.58)
                    z+=.083*smooth((q-.26)/.55)*smooth((h-1.29)/.62)*(1.-smooth((h-2.49)/.59))
                    # Lay the lower fall onto the sloping front of the armor
                    # rather than carrying the collar stand-off to the tips.
                    z-=.096*smooth((h-1.13)/.67)+.133*smooth((h-2.44)/.95)-.064*smooth((h-4.40)/.82)
                    z-=.151*(1.-u)**10
                    # Separate wisps skim the boundary and give the tips weight.
                    z+=.082*np.sin(2.95*u)*(rng.random((n,1))<.17)
                    axis=unit(np.stack([1.41*(x-axis0)-.27,.13+.51*smooth((h-3.14)/1.06),np.ones_like(h)],2))
                    tone=np.array([.049,.0175,.008])*rng.uniform(.74,1.27)*(.868+.143*layer)
                    comb(np.stack((x,-h,z),2),axis,tone,[(.0047,.0102),(.0024,.0062),(.00132,.0038)][layer],.23)
        # A fold behind each shoulder fills the small daylight gap left by
        # the separate long-hair section. Guide the tips over the trapezius
        # and away from the back of the shoulder as the cape of hair falls.
        for sign in (-1,1):
            for j,q in enumerate(np.linspace(-1,1,13)):
                n=13
                u=np.linspace(0.,1.,17)[None,:]
                y0=rng.uniform(1.03,1.37,(n,1))
                h=y0+(rng.normal(3.42+.06*q,.154,(n,1))-y0)*u
                turn=smooth((h-1.36)/1.62)
                x0=1.71+.091*(sign<0)
                x=sign*(x0+.096*np.sin(3.4*u)-.046*q*q-.102*turn+rng.normal(0,.025,(n,1)))
                z=-1.48+.77*q-1.67*turn-.19*turn*q+.033*np.cos(8*u+q)
                z=z+rng.normal(0.,.034,(n,1))
                axis=unit(np.stack([np.full_like(h,sign),-.16*np.sin(u*2.2)+0*h,.32*q-1.20*turn],2))
                tone=np.array([.045,.016,.007])*rng.uniform(.80,1.21)
                comb(np.stack((x,-h,z),2),axis,tone,(.0021,.0058),.25)
    # Baby hairs along the temples and forehead. Sample only roots that have
    # neighbours in the existing groom and in the exposed skin chart; follow
    # those physical surfaces, never project onto the iris, brow, ear or neck.
    point_x,point_y,point_z=points[ids].T
    scalp=(np.abs(point_x)<1.28)&(point_z>-.98)&(point_y>.048)&(point_y<1.22)
    skin=(rgb[:,0]>.52)&(rgb[:,1]>.319)&(rgb[:,2]>.216)&(sy>.035)&(sy<1.24)&(sz>-.97)&(np.abs(sx)<1.24)
    if np.any(skin) and np.any(scalp):
        skin_id=np.flatnonzero(skin)
        scalp_id=ids[scalp]
        gap,target=cKDTree(vv[skin_id]).query(points[scalp_id])
        ok=(gap<.144)&(gap>.025)
        edge=scalp_id[ok]
        if len(edge):
            n=min(len(edge)*2,445)
            choice=rng.choice(len(edge),n,replace=True)
            idx0=edge[choice]
            target0=skin_id[target[ok][choice]]
            p0=points[idx0]
            support=normals[idx0]
            t=np.linspace(0,1,9)[None,:,None]
            drift=unit(tangent(vv[target0]-p0,support))
            along=unit(tangent(_flow(role,p0),support))
            turn=unit(np.cross(support,drift))
            # A very short soft fringe at the root; every fiber then curves
            # back towards the predominant comb direction along the temple.
            arc=rng.uniform(.055,.138,(n,1,1))*np.sin(2.81*t)
            cross=rng.normal(0,.027,(n,1,1))*t
            crv=p0[:,None,:]+drift[:,None,:]*arc+turn[:,None,:]*cross
            crv+=along[:,None,:]*(rng.uniform(.048,.194,(n,1,1))*t**1.36)
            crv+=support[:,None,:]*(.003*t+.027*np.sin(2.74*t))
            qx,qy,qz=crv.transpose(2,0,1)
            safe=~(((np.abs(qx)<.95)&(qz>-.49)&(qy<.42))|((np.abs(qx)>1.21)&(qy<.17)&(qz<-.69))).any(1)
            if np.any(safe):
                tone=_swatch(role,pigment[idx0[safe]])[:,None,:]*1.034
                axes=np.repeat(support[safe,None,:],9,axis=1)
                comb(crv[safe],axes,tone,(.00092,.00246),.21)
    xyz=np.concatenate(pos);normal=np.concatenate(ns);rgb=np.concatenate(cols);tri=np.concatenate(faces)
    # Compress exceptionally bright tips to keep rolled highlights in gamut
    # without changing their chroma. Strongest on the short, light crop.
    peak=rgb.max(1,keepdims=True)
    shoulder={'paul':.419,'maria':.138,'luke':.135,'luna':.32,'lyla':.32}[role]
    high=np.maximum(peak-shoulder,0.)
    rgb*=1-(high-high/(1.+high/shoulder*2.))/np.maximum(peak,1.e-7)
    assert np.isfinite(xyz).all() and np.isfinite(normal).all() and np.isfinite(rgb).all()
    assert tri.min()==0 and tri.max()==len(xyz)-1 and np.min(np.linalg.norm(normal,axis=1))>.99
    xyz,normal=_shape(d,b,hp,head,faces,role,xyz,normal,origin,scale)
    pr['attributes']={k:g.put(d,b,'VEC3',arr) for k,arr in [('POSITION',xyz),('NORMAL',normal),('COLOR_0',rgb)]}
    pr['indices']=g.put(d,b,'SCALAR',tri)
    m=d['materials'][pr['material']]
    m.update(name='Combed fibers',doubleSided=True,pbrMetallicRoughness=dict(roughnessFactor=.55,metallicFactor=0.))
    d['buffers'][0]['byteLength']=len(b)
    return count


def _shape(d,b,hp,head,faces,role,xyz,normal,origin,scale):
    """Move the original compact mass and loose fibers together. A smooth
    invertible cross-section keeps roots buried and seams coincident."""
    def modify(v):
        x,y,z=v.T
        a=np.abs(x)
        side=np.sign(x)
        out=v.copy()
        if role=='lyla':
            # Balance volume around each tie without duplicating the two tails.
            # Ease the heavier outer profile inward and draw out tapered ends.
            weight=smooth((a-1.554)/.23)*smooth((1.65-y)/.76)
            low=smooth((.66-y)/1.89)
            center=2.055-.062*low+.02*np.cos(4.65*y)
            taper=.235+.132*low
            wave=.027*np.sin(4.23*y+.35*side)*low
            out[:,0]+=side*weight*((center-a)*taper-.042-.019*(side<0)+wave)
            out[:,2]+=weight*((-2.187-z)*(.191+.117*low)+.059*(side<0)-.043*(side>0))
            out[:,1]+=weight*(-.035*low+.013*side+.009*np.sin(4.7*x))
        if role=='luke':
            # Break the broad lower edge of the forelock. A different height
            # is used for the solid center and for the much finer outer ends.
            fall=smooth((1.23-y)/.62)*smooth((y-.345)/.159)
            peak=smooth((x+.40)/.24)*smooth((.714-x)/.245)
            thick=peak*fall*smooth((z-.078)/.142)
            lift=.116+.040*np.sin(15*x+.61)+.018*np.sin(27.6*x-1.)
            out[:,1]+=lift*thick
            out[:,0]-=.068*thick
            out[:,2]-=.021*thick
        return out
    def adjust(v,n):
        # Inverse-transpose via the cofactor matrix, including wet comb bends.
        hv=modify(v)
        ex,ey,ez=[(modify(v+.0002*ax)-hv)/.0002 for ax in np.eye(3)]
        norm=unit(np.cross(ey,ez)*n[:,0,None]+np.cross(ez,ex)*n[:,1,None]+np.cross(ex,ey)*n[:,2,None])
        return hv*scale+origin,norm
    if role not in ('lyla','luke'):return xyz,normal
    v=(head['POSITION']-origin)/scale
    q,pose=adjust(v,head['NORMAL'])
    hp['attributes']['POSITION']=g.put(d,b,'VEC3',q)
    hp['attributes']['NORMAL']=g.put(d,b,'VEC3',pose)
    return adjust((xyz-origin)/scale,normal)

def finish(d,b):
    """Install after outfit transfer. Tangent +U runs along every filament.
    The embedded coverage map is generated in the glTF itself. No raster
    reference inputs, runtime scripts or external textures are needed.
    """
    import io
    from PIL import Image
    i=next(k for k,mesh in enumerate(d['meshes']) if mesh.get('name')=='Fine strands')
    p,a,t=g.mesh(d,b,i)
    # Each two-vertex ring has a unique successor except at feathered tips.
    half=a['POSITION'].reshape(-1,2,3)
    center=half.mean(1)
    nxt=np.zeros(len(center),dtype=bool)
    nxt[t[::2,0]//2]=True
    roots=np.r_[True,~nxt[:-1]]
    seq=np.arange(len(center))
    begin=np.maximum.accumulate(np.where(roots,seq,0))
    end=np.minimum.accumulate(np.where(nxt,len(center),seq)[::-1])[::-1]
    assert (end>begin).all() and not nxt[-1]
    # Retain the true tangent after pressure-seal fit and tail deformation.
    direction=unit(center[seq+nxt]-center[seq-~roots])
    normal=a['NORMAL']
    tan=unit(tangent(np.repeat(direction,2,axis=0),normal))
    side=np.repeat(half[:,1]-half[:,0],2,axis=0)
    sign=np.where(dot(np.cross(normal,tan),side)<0.,-1.,1.)
    assert np.linalg.norm(tan,axis=1).min()>.998
    p['attributes']['TANGENT']=g.put(d,b,'VEC4',np.column_stack([tan,sign]))
    # Normalized unsigned short UVs keep these dense review meshes compact.
    uv=np.empty((len(normal),2),dtype='<u2')
    uv[:,0]=np.round(np.repeat((seq-begin)/(end-begin),2)*65535).astype('<u2')
    uv[::2,1]=0
    uv[1::2,1]=65535
    offset=len(b)
    b.extend(uv.tobytes())
    d['bufferViews'].append(dict(buffer=0,byteOffset=offset,byteLength=uv.nbytes,target=34962))
    p['attributes']['TEXCOORD_0']=len(d['accessors'])
    d['accessors'].append(dict(bufferView=len(d['bufferViews'])-1,componentType=5123,type='VEC2',
                               count=len(uv),normalized=True))
    # Fine feather at both edges. The reduced mip remains above cutoff through
    # the center of a lock, avoiding a solid square bill or far-view dropout.
    width,height=256,32
    v,u=np.mgrid[0:height,0:width]
    u=(u+.5)/width
    v=(v+.5)/height
    edge=np.abs(2*v-1+.043*np.sin(12.6*u)+.029*np.sin(24.1*u))
    feather=smooth((1.-edge)/.31)
    endfade=smooth((1.-u)/.174)
    fade=smooth(u/.108)*endfade
    cover=feather*(.137+.86*fade)
    tint=.83+.17*np.cos((v-.5)*2.9)**2
    texels=np.uint8(255*np.stack([tint,tint,tint,cover],2))
    stream=io.BytesIO()
    Image.fromarray(texels).save(stream,format='PNG')
    image=stream.getvalue()
    d['bufferViews'].append(dict(buffer=0,byteOffset=len(b),byteLength=len(image)))
    b.extend(image)
    b.extend(bytes(-len(b)%4))
    d.setdefault('images',[]).append(dict(name='Fiber coverage',bufferView=len(d['bufferViews'])-1,mimeType='image/png'))
    d.setdefault('samplers',[]).append(dict(magFilter=9729,minFilter=9987,wrapS=33071,wrapT=33071))
    d.setdefault('textures',[]).append(dict(sampler=len(d['samplers'])-1,source=len(d['images'])-1))
    mat=d['materials'][p['material']]
    mat.update(name='Combed fibers',alphaMode='MASK',alphaCutoff=.29,doubleSided=True)
    mat['pbrMetallicRoughness'].update(baseColorTexture=dict(index=len(d['textures'])-1),roughnessFactor=.495)
    ext='KHR_materials_anisotropy'
    if ext not in d.setdefault('extensionsUsed',[]):d['extensionsUsed'].append(ext)
    mat.setdefault('extensions',{})[ext]=dict(anisotropyStrength=.71,anisotropyRotation=0.)
    d['buffers'][0]['byteLength']=len(b)
