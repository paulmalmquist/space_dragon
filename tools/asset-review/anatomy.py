"""Geometry and surface treatment for the private static family studies.

Input space is the fitted landmark plane. The stored mesh is in meters.
The socket lining and inside of the mouth are continuous with the face.
"""
import numpy as np
from scipy.ndimage import gaussian_filter, gaussian_filter1d
from scipy.spatial import cKDTree
import groom as g
import surface

ramp = g.smooth
UP = [78,191,80,81,82,13,312,311,310,415,308]
LO = [78,95,88,178,87,14,317,402,318,324,308]


def delight(xy, a, col, skin, role, blend):
    """Estimate smooth spatial illumination on the visible facial chart.
    Reconstruct skin reflectance separately from lip, brow and eye pigments.
    Both the sampling mask and low frequency fit are local to this person.
    """
    x,y = xy.T
    ax = abs(x)
    def oval(u,v,w,h):
        return np.exp(-((ax-u)/w)**2-((y-v)/h)**2)
    brow = oval(.497,.237,.315,.085)
    orbit = oval(.496,.018,.32,.117)
    nose = oval(.144,a[2,1]+.037,.21,.069)
    mouth = oval(.15,a[[13,14],1].mean(),.34,.175)
    feature = np.clip(np.maximum.reduce((1.64*brow,1.6*orbit,1.52*nose,1.8*mouth)),0,1)
    weight = blend*(1-feature)
    luma = col @ [.25,.64,.11]
    weight *= ramp((luma-.19)/.18)*ramp((.977-luma)/.12)
    n=256
    ix=np.clip(np.rint((x+1.25)*97),0,n-1).astype(int)
    iy=np.clip(np.rint((y+1.8)*97),0,n-1).astype(int)
    def blur(q,sigma):
        im=np.bincount(iy*n+ix,weights=q*weight,minlength=n*n)
        return gaussian_filter(im.reshape(n,n),sigma)[iy,ix]
    def estimate(sigma):
        gain=blur(1.,sigma)
        return np.column_stack([(blur(channel,sigma)+.006*ref)/(gain+.006)
                                 for channel,ref in zip(col.T,skin)])
    low=estimate(10.6)
    middle=estimate(4.7)
    # Remove the broad key, single-sided colour cast and isolated bright
    # specular peaks. Preserve the measured fine detail in diffuse regions.
    delta=np.clip(.63*(low-skin)+.37*(middle-skin),-.332,.23)
    highlight=ramp((luma-(middle@[.25,.64,.11])-.068)/.14)
    adult=role in ('paul','maria')
    detail=(col-middle)*(1-.72*highlight[:,None])
    diffuse=skin+.211*(low-skin)+.43*(middle-low)+.70*detail
    corrected=.82*diffuse+.18*(col-.8*delta)
    face=ramp((1.07-ax)/.18)*ramp((y+1.78)/.223)*ramp((.908-y)/.272)
    col += (face*(1-feature)*(.96 if adult else .86))[:,None]*(corrected-col)
    # Retain the brow shape but clear the hard horizontal cast underneath.
    arc=oval(.498,.142,.382,.214)*ramp((y-.046)/.060)
    col += (face*arc*(1-.90*brow))[:,None]*.52*(skin*.963-col)
    # Ease hard side-lit socket borders while retaining lashes.
    under=oval(.587,.227,.435,.15)*face
    col += (under*(1-.639*brow))[:,None]*.21*(skin-col)
    col += (nose*face)[:,None]*.40*(skin*.78-col)
    col += (brow*face)[:,None]*.15*(skin*.83-col)
    col += (face*oval(.57,-.396,.23,.175))[:,None]*[.021,-.011,-.009]


def expression_delta(xy, a, slot, rgb, blend):
    """Small asymmetric pose changes applied after fitting a common basis."""
    x,y=xy.T
    offset=np.zeros((len(x),3))
    # Preserve the philtrum and shallow M contour of the upper lip. The
    # cheek pulls the mouth in slightly different directions on either side.
    cx=a[[78,308],0].mean()
    scale=(a[308,0]-a[78,0])*.5
    u=(x-cx)/scale
    cupid=np.exp(-((y-a[13,1])/.077)**2)*blend
    ridge=np.exp(-((abs(u)-.222)/.134)**2)
    offset[:,1]+=cupid*(.015*ridge-.013*np.exp(-(u/.132)**2))
    offset[:,2]+=.004*ridge*cupid
    if slot!='paul':
        lipmid = .5*(a[13,1]+a[14,1])
        outer = np.exp(-((abs(u)-.904)/.411)**2-((y-lipmid)/.21)**2)
        offset[:,1] -= .021*outer*blend
        offset[:,0] -= .024*u*outer*blend
    if slot=='maria':
        offset[:,1]+=.018*blend*np.exp(-((x+.41)/.207)**2-((y+.96)/.132)**2)
        offset[:,0]-=.014*blend*np.exp(-((x-.386)/.21)**2-((y+.969)/.214)**2)
    if slot=='luke':
        offset[:,1]+=.021*blend*np.exp(-((x+.34)/.21)**2-((y+1.078)/.19)**2)
    if slot=='paul':
        offset[:,2]-=.009*blend*np.exp(-(x/.375)**2-((y+1.184)/.119)**2)
    if slot not in ('luna','lyla'):
        return offset
    side=1 if slot=='lyla' else -1
    def spot(cx,cy,w,h):
        return np.exp(-((x-cx)/w)**2-((y-cy)/h)**2)*blend
    brow=spot(.48*side,.226,.23,.132)
    cheek=spot(.475*side,-.511,.26,.246)
    lift=spot(.342*side,-.831,.193,.166)
    lower=spot(-.38*side,-.843,.18,.15)
    offset[:,1]+=.037*brow+.022*cheek+.036*lift-.009*lower
    offset[:,2]+=.012*cheek+.003*lift
    offset[:,0]=side*(.007*cheek+.013*lift)
    if slot=='lyla':
        offset[:,1]+=.028*spot(-.02,-1.001,.276,.117)
    rgb += cheek[:,None]*[.012,-.006,-.005]
    return offset


def dentition(xy,a,role,blend,point,rgb):
    """Draw the lip edge into a recessed, warm, occluded oral vault.
    Compute each crown from the posed top and bottom vermilion contours.
    """
    if role=='paul':
        return None
    x,y=xy.T
    left,right=a[[78,308],0]
    cx,half=(left+right)/2,(right-left)/2
    u=(x-cx)/half
    hi=surface.arc(a,UP,x)
    lo=surface.arc(a,LO,x)
    gap=np.minimum(hi-y,y-lo)
    reach=blend*ramp((1.063-abs(u))/.112)
    recess=ramp((gap+.004)/.036)*reach
    line=ramp((gap+.016)/.018)*reach
    # Remove the old photographic dental strip and both corner shadows.
    erase=ramp((gap+.079)/.05)*reach
    tissue=np.where((y>(hi+lo)*.5)[:,None],[.565,.278,.242],[.707,.371,.331])
    rgb += (tissue-rgb)*erase[:,None]*.88
    lining=np.array([.284,.111,.092])*(1-.393*np.clip(abs(u),0,1)**2)[:,None]
    rgb += (lining-rgb)*line[:,None]
    lipwarm=np.exp(-((gap+.071)/.045)**2)*reach
    rgb+=lipwarm[:,None]*(tissue-rgb)*.22
    inner=np.exp(-((gap+.014)/.021)**2)*reach
    # Sample the undistorted lip margins first, then push the inner tissue
    # behind the incisal arch. The open mouth stays closed at the back.
    sel=(blend>.73)&(abs(u)<1.105)&(gap>-.129)
    p=point[sel].copy()
    tree=cKDTree(xy[sel])
    def rim(ids):
        samples=np.linspace(-.963,.963,171)
        probe=cx+samples*half
        dist,index=tree.query(np.column_stack((probe,surface.arc(a,ids,probe))),k=10)
        weights=1/(dist+.001)**2
        ring=(weights[:,:,None]*p[index]).sum(1)/weights.sum(1)[:,None]
        return gaussian_filter1d(ring,2.45,axis=0)
    edges=np.stack((rim(UP),rim(LO)))
    point[:,2] += .005*inner - (.237-.052*np.minimum(1,u*u))*recess
    return edges


def eye_socket(xy, role, blend, point, lens):
    """Give the visible sclera a convex surface and the iris an inset bowl."""
    bowl=np.zeros(len(point))
    for _,dx,dy,seg,gap,upper,lower in lens:
        r=np.hypot(dx,dy)
        cornea=np.exp(-(r/.119)**4)
        fall=seg*blend*ramp((upper+.011)/.026)*ramp((lower+.009)/.024)
        # Recess the centre further into the underlying sclera. Keep the
        # transition tucked behind the lid where it will remain occluded.
        inset=(.008+.019*cornea)*fall
        bowl+=inset
    point[:,2]-=bowl


def material(name,roughness,color=(1.,1.,1.),**props):
    return dict(name=name,pbrMetallicRoughness=dict(baseColorFactor=[*color,1.],
                metallicFactor=0,roughnessFactor=roughness),**props)


def mesh(doc,blob,name,pos,normal,t,mat,col=None):
    def vec(x):
        return g.put(doc,blob,'VEC3',np.asarray(x).reshape(-1,3))
    att=dict(POSITION=vec(pos),NORMAL=vec(g.unit(normal)))
    if col is not None:
        att['COLOR_0']=vec(np.clip(col,0,1))
    prim=dict(attributes=att,indices=g.put(doc,blob,'SCALAR',t),material=len(doc['materials']))
    doc['materials'].append(mat)
    doc['nodes'].append(dict(name=name,mesh=len(doc['meshes'])))
    doc['meshes'].append(dict(name=name,primitives=[prim]))
    doc['scenes'][0]['nodes'].append(len(doc['nodes'])-1)
    for ext in mat.get('extensions',{}):
        if ext not in doc.setdefault('extensionsUsed',[]):
            doc['extensionsUsed'].append(ext)


def normals(v,t):
    a,b,c=v[t].transpose(1,0,2)
    face=np.cross(b-a,c-a)
    n=np.zeros_like(v)
    for idx in t.T:
        np.add.at(n,idx,face)
    return g.unit(n)


def crown():
    """Closed rounded incisor with a slightly flattened labial surface."""
    n=28
    angle=np.arange(n)*np.pi*2/n
    def shape(x):
        return np.sign(x)*abs(x)**.64
    rings=np.array([[.025,.56],[.066,.847],[.134,.958],[.28,1],[.56,.997],
                    [.795,.962],[.914,.902],[.968,.79]])
    x=rings[:,1:]*shape(np.cos(angle))
    z=rings[:,1:]*shape(np.sin(angle))
    v=np.broadcast_to(rings[:,0:1],x.shape)
    pts=np.stack((x,v,z),-1).reshape(-1,3)
    pts=np.vstack((pts,[0,0,0],[0,1,0]))
    tris=[]
    top=len(pts)-1
    for i in range(n):
        j=(i+1)%n
        tris.extend([[top-1,i,j],[top,j+top-1-n,i+top-1-n]])
        for k in range(len(rings)-1):
            lo=i+n*k;hi=j+n*k
            tris.extend([[lo,lo+n,hi],[hi,lo+n,hi+n]])
    return pts,np.asarray(tris,dtype=int)


def teeth(doc,blob,edges,origin,span,role):
    if edges is None:
        return
    child=role in ('luke','luna')
    w=np.linspace(-.963,.963,edges.shape[1])
    def at(idx,u):
        return np.stack([np.interp(u,w,c) for c in edges[idx].T],-1)
    def depth(u):
        return np.minimum(at(0,u)[...,2],at(1,u)[...,2]+.016)
    pts,t=crown()
    X,Y,Z=pts.T
    # Y=0 at the incisal edge. Tooth-specific widths and rotations avoid a
    # regular row of identical teeth. Each crown has its own closed geometry.
    for bottom in (False,True):
        edge=np.array([0,.258,.48,.657,.795]) if child else np.array([0,.274,.488,.675,.827])
        if bottom:edge=np.array([0,.184,.378,.557,.714])
        shift={'luke':.024,'maria':-.022,'luna':.004}[role]
        if bottom:shift-=.028
        rng=np.random.default_rng(327+int(bottom)+ord(role[0]))
        positions=[];colors=[];triangles=[]
        for side in (-1,1):
            for i in range(4):
                u0=shift+side*.5*(edge[i]+edge[i+1])
                half=.5*(edge[i+1]-edge[i])*(1.049 if child else 1.077)
                u=u0+half*(X+(Y-.5)*rng.uniform(-.08,.08))
                top=at(0,u);low=at(1,u)
                ref=at(0,u0);lower=at(1,u0)
                gap=max(.032,ref[1]-lower[1])
                height=ref[1]-gap*(.633 if child else .752)
                height+=rng.uniform(-.006,.006)+i*.0056
                if bottom:height=lower[1]+gap*(.17 if child else .136)
                height=height+(.011 if bottom else .021)*side*half*X + .0031*X**2*(1 if not bottom else -1)
                length=max(.113, gap*1.01+.048)
                y=height+length*Y*(-1 if bottom else 1)
                # Gingival and posterior regions recede, picking up little light.
                x=(top[:,0]+low[:,0])*.5
                z=depth(u)-(.072 if bottom else .043)-.038*(1-Z)-.014*Y
                v=np.column_stack((x,y,z))
                tooth=np.array([.79,.696,.555]) if not child else np.array([.836,.759,.648])
                ao=(.91-.48*abs(u)**2)*(.97-.53*Y**1.5)*(.79+.21*Z)
                ao *= (.725 if not child else .676)*(.984-.48*abs(u)**1.29)
                # Fade into the upper lip and corners, with darker lower teeth.
                occlusion=ramp((top[:,1]-y+.016)/.075) if not bottom else ramp((y-low[:,1]+.009)/.058)
                ao*=.76+.24*occlusion
                if bottom:ao*=.335
                color=tooth*ao[:,None]*rng.uniform(.96,1.02)
                triangles.append((t if not bottom else t[:,::-1])+sum(map(len,positions)))
                colors.append(color)
                positions.append(v)
        m=material('Enamel',.28,extensions={'KHR_materials_clearcoat':dict(
            clearcoatFactor=.18,clearcoatRoughnessFactor=.146)})
        v=np.vstack(positions);faces=np.vstack(triangles)
        mesh(doc,blob,('Lower' if bottom else 'Upper')+' crowns',origin+v*span,
             normals(v,faces),faces,m,np.vstack(colors))


def eyes(doc,blob,role,xyz,source,lenses,origin,span):
    # Use only the exposed lens triangles. The outer layer arches across
    # the iris and drops under each eyelid at the canthi.
    ids,local=np.unique(source.ravel(),return_inverse=True)
    tris=local.reshape(-1,3)
    shell=xyz[ids].copy()
    n=np.zeros_like(shell)
    ribbons=[]
    for _,dx,dy,seg,gap,upper,lower in lenses:
        x=dx[ids];y=dy[ids]
        region=abs(x)<.31
        r=np.hypot(x,y)
        fall=seg[ids]*ramp((upper[ids]+.011)/.026)*ramp((lower[ids]+.009)/.024)
        bulge=np.exp(-(r/.126)**2)
        shell[:,2]+=(.0035+(.009+.019*np.exp(-(r/.119)**4)+.019*bulge)*fall)*region
        radius=.234-.056*bulge
        n[region]=g.unit(np.column_stack((x,y,np.sqrt(np.maximum(.006,radius**2-r**2)))))[region]
        # Follow the lower limbus with a narrow curved bead. Fit against
        # visible vertices rather than spanning the lacrimal corners.
        select=(region&(seg[ids]>.89)&(lower[ids]<.028))
        edge=shell[select]
        if len(edge)<14:
            continue
        xs=np.linspace(np.percentile(edge[:,0],2),np.percentile(edge[:,0],98),78)
        pts=edge[np.argmin(abs(xs[:,None]-edge[:,0])+.46*lower[ids][select],axis=1)]
        pts=gaussian_filter1d(pts,2.12,axis=0)
        pts[:,0]=xs
        pts[:,2]+=.0031
        ribbons.append(pts)
    # Dielectric layer with a thin optical path through the aqueous film.
    mat=material('Corneal lens',.047,extensions={
        'KHR_materials_transmission':dict(transmissionFactor=1.),
        'KHR_materials_volume':dict(thicknessFactor=.00037),
        'KHR_materials_ior':dict(ior=1.376)})
    mesh(doc,blob,'Corneal lens',origin+shell*span,n,tris,mat)
    for i,path in enumerate(ribbons):
        theta=np.arange(8)*np.pi*.25
        normal=np.broadcast_to(np.stack((np.zeros(8),np.sin(theta),np.cos(theta)),1),(len(path),8,3))
        radius=.000118*np.sin(np.linspace(.03,np.pi-.03,len(path)))**.63
        p=origin+path[:,None,:]*span+normal*radius[:,None,None]
        a=np.arange((len(path)-1)*8)
        b=(a+1)%8+8*(a//8)
        faces=np.vstack((np.stack((a,a+8,b),1),np.stack((b,a+8,b+8),1)))
        mat=material('Lid moisture',.123,color=(.305,.144,.093),doubleSided=True,
                     extensions={'KHR_materials_clearcoat':dict(
                         clearcoatFactor=.85,clearcoatRoughnessFactor=.102)})
        mesh(doc,blob,'Tear meniscus '+str(i+1),p,normal,faces,mat)


def transport(pos,normal,avg,rev,span,skin,blend):
    """Diffusion approximation on the welded skin. Store the first moment
    of the local normal distribution and a thin-tissue transmission mask.
    The review shader integrates incident diffuse light at two radii.
    """
    def mean(attr):
        return np.stack([np.bincount(rev,weights=c)/np.bincount(rev) for c in attr.T],1)
    p=mean(pos)*span*1000
    broad=mean(normal)
    step=((avg@(p*p))-2*p*(avg@p)+p*p).sum(1)
    # A few mm of diffusion over a variable-density face. The smoother
    # norm tends to one on flat areas and drops across high curvature.
    alpha=np.clip((2.*2.4**2/36)/np.maximum(.02,step),0,.81)
    for _ in range(36):
        broad+=alpha[:,None]*(avg@broad-broad)
    x,y,z=pos.T
    ax=abs(x)
    ear=ramp((ax-.934)/.176)*ramp((y+.947)/.22)*ramp((.196-y)/.21)
    nose=np.exp(-((ax-.145)/.17)**2-((y+.515)/.119)**2)*blend
    cheek=np.exp(-((ax-.53)/.36)**2-((y+.428)/.31)**2)*blend
    dermis=ramp((skin[:,0]-.124)/.159)*ramp((skin[:,0]-skin[:,2]-.022)/.081)
    w=dermis*(.183+.176*cheek+.417*nose+.77*ear)
    return np.column_stack((broad[rev],np.clip(w,0,1)))
