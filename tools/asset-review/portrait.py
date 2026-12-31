"""Private static head studies. Inputs are local 3D point sets and transient material samples.
Never send the inputs, models, or study cache to a remote build or package them with gameplay.
"""
import numpy as np
from scipy.spatial import Delaunay, cKDTree
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.sparse import coo_matrix,diags
import groom as g
import surface
import expression
import anatomy
from PIL import Image,ImageOps
import io

def frame(p):
    p=p.copy()
    p[:,1]*=-1.
    right=g.unit(p[263]-p[33])
    forward=g.unit(np.cross(right,p[10]-p[152]))
    up=g.unit(np.cross(forward,right))
    basis=np.stack((right,up,forward))
    offset=p[[33,133,263,362]].mean(0)
    span=np.linalg.norm(p[[263,362]].mean(0)-p[[33,133]].mean(0))
    return ((p-offset)@basis.T/span,basis,offset,span)

def sample(tex,xy):
    return np.column_stack([map_coordinates(tex[:,:,i],xy[:,::-1].T,order=1,mode='nearest',output=float) for i in range(3)])/255.

def make_surface(samples):
    # Densify an oriented 3D feature net in the head frame. Use local smoothing
    # to remove triangular creases while retaining the lip margin and lids.
    uv=samples[:468,:2];z=samples[:468,2]
    tri=Delaunay(uv)
    n=320
    xx,yy=np.meshgrid(np.linspace(-1.38,1.38,n),np.linspace(-2.1,1.05,n))
    plane=np.column_stack((xx.ravel(),yy.ravel()))
    i=tri.find_simplex(plane)
    T=tri.transform[i]
    ab=np.einsum('ijk,ik->ij',T[:,:2],plane-T[:,2])
    out=(np.column_stack((ab,1-ab.sum(1)))*z[tri.simplices[i]]).sum(1)
    miss=i<0
    out[miss]=z[cKDTree(uv).query(plane[miss])[1]]
    out=out.reshape(xx.shape)
    weight=1.*(i>=0).reshape(xx.shape)
    def value(a,xy):
        q=((xy-[-1.38,-2.1])/[2.76,3.15]*(n-1))[:,::-1]
        return map_coordinates(a,q.T,order=1,mode='nearest')
    depth=.73*gaussian_filter(out,2.85)+.27*gaussian_filter(out,6.6)
    mask=gaussian_filter(weight,6.)
    def query(xy):
        return value(depth,xy),value(mask,xy)
    return query


def stitch(a, t):
    # Match a long directed boundary P→Q only against an actual Q→M→P
    # boundary. A nearest-point search crosses adjacent eyelid and lip charts.
    a = np.asarray(a)
    t = np.array(t, copy=True)
    for _ in range(4):
        p, rev = np.unique(a[:, :3], axis=0, return_inverse=True)
        rev = rev.reshape(-1)
        edges = rev[t[:, [[0, 1], [1, 2], [2, 0]]]].reshape(-1, 2)
        key = edges.min(axis=1).astype(np.int64)*len(p) + edges.max(axis=1)
        keys, idx, counts = np.unique(key, return_index=True, return_counts=True)
        existing = set(keys)
        boundary = idx[counts == 1]
        arrows = {}
        for i in boundary:
            x, y = edges[i]
            arrows.setdefault(x, {})[y] = i

        new_rows, new_tri = [], []
        used, done = set(), set()
        for i in boundary:
            x, y = edges[i]
            for m, j in arrows.get(y, {}).items():
                k = arrows.get(m, {}).get(x)
                if k is None or (i in used or j in used or k in used):
                    continue
                v = p[y] - p[x]
                u = (p[m] - p[x]) @ v / max(v @ v, 1.e-18)
                err = np.linalg.norm(p[m] - p[x] - u*v)
                # Softening first can bend a triangle at the corner of a lip.
                # Fix the longest edge of that closed three-edge circuit.
                length = np.linalg.norm(v)
                if length < max(np.linalg.norm(p[m]-p[x]),np.linalg.norm(p[m]-p[y])):
                    continue
                if not .00001 < u < .99999 or err > min(.04, .45*length):
                    continue
                face, corner = divmod(i, 3)
                if face in done:
                    continue
                left, right, third = np.roll(t[face], -corner)
                other = rev[third]
                diagonal = min(m, other)*len(p) + max(m, other)
                if other == m or diagonal in existing:
                    continue
                # Keep the UV, tint and normal of this side of the seam.
                row = a[left] + u*(a[right]-a[left])
                row[:3] = p[m]
                new_id = len(a) + len(new_rows)
                t[face] = left, new_id, third
                new_tri.append((new_id, right, third))
                new_rows.append(row)
                existing.add(diagonal)
                used.update((i, j, k))
                done.add(face)
                break
        if not new_rows:
            break
        t = np.vstack((t, np.asarray(new_tri, dtype=t.dtype)))
        a = np.vstack((a, np.asarray(new_rows, dtype=a.dtype)))
    return a, t


def densify(arr,t):
    # Conforming bisections on shared edges. Refine eye and mouth contours most.
    for level in range(5):
        v=arr[:,:3]
        edges,inverse=np.unique(np.sort(t[:,[[0,1],[1,2],[2,0]]],axis=2).reshape(-1,2),axis=0,return_inverse=True)
        mid=v[edges].mean(1)
        x,y,z=mid.T
        fine=(abs(x)<.83)&(y> -1.35)&(y<.36)&(z>-.2)
        front=(abs(x)<1.16)&(y> -1.94)&(y<.92)&(z>-.69)
        cut=np.linalg.norm(v[edges[:,0]]-v[edges[:,1]],axis=1)>np.where(fine,.0095,np.where(front,.024,.118))
        if not cut.any():break
        m=np.full(len(edges),-1)
        m[cut]=len(arr)+np.arange(cut.sum())
        arr=np.vstack((arr,arr[edges[cut]].mean(1)))
        mids=m[inverse].reshape(-1,3)
        number=(mids>=0).sum(1)
        groups=[t[number==0]]
        full=number==3
        groups.append(mids[full])
        for l in range(3):
            a,b,c=np.roll(t,-l,axis=1).T
            ab,bc,ca=np.roll(mids,-l,axis=1).T
            one=(number==1)&(ab>=0)
            two=(number==2)&(ab>=0)&(ca>=0)
            def add(mask,*cols):
                groups.append(np.column_stack([v[mask] for v in cols]))
            add(full|two,a,ab,ca)
            add(two,ab,b,c);add(two,c,ca,ab)
            add(one,a,ab,c);add(one,ab,b,c)
        t=np.concatenate(groups)
    return arr,t

def map_head(doc,blob,role,reference,study,slot):
    prim,attrs,t=g.mesh(doc,blob,0)
    _,e,_=g.mesh(doc,blob,1)
    eye=e['POSITION'].reshape(2,-1,3)
    center=eye.mean((0,1));span=np.diff(eye.mean(1)[:,0])[0]
    v=(attrs["POSITION"]-center)/span
    tex_id=doc["materials"][prim["material"]]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    image=doc["images"][doc["textures"][tex_id]["source"]]
    view=doc["bufferViews"][image["bufferView"]]
    start=view.get("byteOffset",0)
    tex=np.asarray(Image.open(io.BytesIO(blob[start:start+view["byteLength"]])).convert("RGB"))
    body=np.column_stack((v,attrs['TEXCOORD_0'],attrs['NORMAL'],attrs['COLOR_0'][:,:3]))
    body,t=stitch(body,t)
    body,t=densify(body,t)
    v=body[:,:3].copy(); uv=body[:,3:5]; n=g.unit(body[:,5:8]);tints=body[:,8:11]
    base=sample(tex,(uv%1)*tex.shape[1::-1]-.5)
    old=g.color_linear(base)*tints
    x,y,z=v.T
    ax=np.abs(x)
    ramp=g.smooth
    def ellipse(cx,cy,w,h):return np.exp(-((ax-cx)/w)**2-((y-cy)/h)**2)
    paul=role=='paul';maria=role=='maria';luke=role=='luke';girls=role=='luna'
    # Precondition the mesh by smoothing adjacent coincident UV seams together.
    welded,first,rev=np.unique(v,axis=0,return_index=True,return_inverse=True)
    rev=rev.reshape(-1)
    edge=rev[t[:,[[0,1],[1,2],[2,0]]]].reshape(-1,2)
    links=coo_matrix((np.ones(len(edge)),(edge[:,0],edge[:,1])),shape=(len(first),len(first))).tocsr()
    links=links+links.T;links.data[:]=1
    avg=diags(1/np.maximum(1,np.asarray(links.sum(axis=1)).ravel()))@links
    # Exclude the original fringe, ears, scalp, clothing and the nape.
    light=base@np.array([.23,.66,.11])
    height={'luke':.63,'luna':.65,'paul':1.00,'maria':.85}[role]
    reach=ramp((1.09-ax)/.27)*ramp((z+.52)/.45)*ramp((height-y)/.29)*ramp((y+1.91)/.34)
    roots=ramp((y-.27)/.13)*ramp((.59-light)/.19)
    if maria:roots=np.maximum(roots,ramp((ax-.68)/.22)*ramp((.47-light)/.17)*ramp((z-.045)/.1))
    if luke:roots=np.maximum(roots,ramp((y-.24)/.17)*ramp((z-.225)/.08))
    if girls:roots=np.maximum(roots,ramp((y-.39)/.15)*ramp((z-.195)/.11))
    reach*=1-roots
    influence=np.zeros(len(first))
    np.maximum.at(influence,rev,reach)
    for _ in range(4): influence=.4*influence+.6*(avg@influence)
    reach=influence[rev]
    # Estimate depth in local eye-distance units, blend additional neutral
    # measurements into the cranial volume without copying someone else's expression.
    anchor,axes,origin,px=frame(np.load(study,allow_pickle=False))
    px_map=make_surface(anchor)
    chin={'luke':1.48,'luna':1.58,'paul':1.72,'maria':1.65}[role]
    ratio=np.clip(-anchor[152,1]/chin,.85,1.17)
    xx=x*(1.026 if maria else 1.055 if luke else 1.031 if not paul else 1.07)
    yy=y*ratio-.021
    if luke:yy=y*1.15-.009
    coords=np.column_stack((xx,yy))
    depth,mask=px_map(coords)
    eyelid,lens=blink_surface(coords,anchor,role)
    orbit=ellipse(.48,0,.4,.21)*ramp((z+.23)/.2)
    reach=np.maximum(reach,orbit)
    blend=reach*ramp((mask-.06)/.84)
    # Less protrusion than unscaled single-image landmark depth. Preserve the
    # rounded cheek, orbital rim and real mouth curvature under side lighting.
    feature=ramp((.86-ax)/.23)*ramp((y+1.49)/.24)*ramp((.41-y)/.14)
    strength=.63+.33*feature
    goal=.68*depth+.006+.025*ellipse(.56,-.37,.24,.25)
    # Ease the falloff around the philtrum and bring out relief at the lips.
    goal+=.020*ellipse(.0,-.97,.32,.16)
    goal+=eyelid
    if maria:
        shield=ramp((-x-.566)/.105)*ramp((z-.026)/.11)*ramp((.38-light)/.15)*ramp((y+.9)/.53)
        blend*=1-shield
        reach*=1-shield
    offset=(goal-z)*strength*blend
    off=np.zeros(len(first))
    np.add.at(off,rev,offset)
    off/=np.bincount(rev)
    updated=welded.copy()
    updated[:,2]+=off
    for _ in range(4):
        updated+=influence[:,None]*.36*(avg@updated-updated)
    dz=(updated-welded)[rev]
    # Carry the softened cheek into the lower jaw. Ease the join at the
    # forehead under the part, keeping the fringe and front facial plane.
    border=ramp((ax-.51)/.335)*ramp((1.197-ax)/.229)*ramp((z+.80)/.664)
    edge=border*ramp((.17-y)/.344)*ramp((y+1.56)/.405)
    if maria:
        edge*=1-shield
        edge+=ramp((y-.316)/.098)*ramp((.689-y)/.134)*ramp((.736-ax)/.181)*ramp((z+.11)/.124)*(1-roots)
    soft=np.bincount(rev,weights=edge)/np.bincount(rev)
    for _ in range(9):
        updated+=soft[:,None]*.426*(avg@updated-updated)
    new=updated[rev]
    if paul:new[:,2]-=.035*ellipse(.0,-.46,.146,.23)*reach
    if maria or luke:
        jaw=ellipse(.504,-1.103,.387,.409)*ramp((z+.868)/.648)
        new[:,0]*=1+(.048 if maria else .044)*jaw
    # Round a hard jaw and give the children's cheek plane a gentler outward turn.
    side=ramp((z+1.08)/.86)*ramp((1.24-ax)/.25)
    new[:,0]*=1+side*({'paul':.079,'luke':.045,'luna':.021,'maria':.018}[role]*ellipse(.67,-.4,.66,.94))
    # Sample material attributes onto the new dense 3D vertex layout. No reference
    # raster or original UVs enter the new face material. Preserve its own sidewalls.
    with Image.open(reference) as im:
        source=np.asarray(ImageOps.exif_transpose(im).convert('RGB'))
    sensor=np.column_stack((coords,depth))@axes*px+origin
    color=sample(source,sensor[:,:2]*[1,-1])
    skin=np.array({'luke':[.768,.551,.443],'paul':[.812,.601,.516],
                   'luna':[.83,.626,.51],'maria':[.771,.545,.437]}[role])
    cheek=((abs(y+.39)<.14)&(abs(ax-.5)<.16)&(blend>.87))
    mid=np.median(color[cheek],axis=0)
    gradient=np.clip(np.median(color[cheek&(x>0)],axis=0)-np.median(color[cheek&(x<0)],axis=0),-.24,.24)
    color=color-.72*xx[:,None]*gradient
    neutral=skin+(color-mid)*np.clip(skin/mid,.89,1.21)
    chroma=(np.maximum(color,0)/(mid+.003))**1.06*skin
    color=(.3*neutral+.7*chroma) if not maria else (.18*neutral+.82*chroma)
    if maria:color=skin+(color-skin)*.83
    if luke:color*=np.array([.975,.977,.962])
    color*=np.array([1.,.97,.974])
    # Keep the pupil dark in the presence of an outdoor blue cast.
    eyezone=ellipse(.47,.01,.226,.109)
    color-=eyezone[:,None]*.055
    if luke:color+=eyezone[:,None]*.012
    if maria:
        color+=eyezone[:,None]*[.04,.023,.012]
    warm=ellipse(.50,-.44,.34,.25)
    color+=warm[:,None]*[.015,-.004,-.003]
    skinzone=ramp((1.3-ax)/.25)*ramp((z+.94)/.73)*ramp((height-y)/.28)*ramp((y+2.19)/.40)*(1-roots)
    if paul:
        # Clean jaw, lighter cropped hair, wider temples and a soft beard shadow.
        scalp=np.maximum(ramp((y-.77)/.31),ramp((ax-.7)/.29)*ramp((y+.07)/.35))
        scalp=np.maximum(scalp,ramp((-z-.88)/.41)*ramp((y+.58)/.51))
        factor=(scalp*ramp((.54-light)/.22))[:,None]
        strand=np.clip([.24,.20,.151]+base*[1.19,1.38,1.53],0,1)
        old=old*(1-factor)+g.color_linear(strand)*factor
        skinzone*=1-scalp*ramp((.54-light)/.25)
        clean=ramp((-y-.23)/.49)*skinzone
        old=old*(1-clean[:,None]*.94)+g.color_linear(skin*.925)*clean[:,None]*.94
    old=old*(1-.28*skinzone[:,None])+.28*skinzone[:,None]*g.color_linear(skin)
    # Suppress vestiges of the stock character's eyelids and brow beneath the new skin.
    inner=ramp((.96-ax)/.21)*ramp((z+.3)/.23)*ramp((.38-y)/.12)*ramp((y+.54)/.23)
    if maria:inner*=1-ramp((z-.07)/.12)*ramp((ax-.58)/.16)
    old=old*(1-inner[:,None])+inner[:,None]*g.color_linear(skin*.915)
    if paul:
        side_beard=ramp((-y-.18)/.62)*ramp((z+1.47)/.7)*ramp((y+2.12)/.4)*ramp((.59-light)/.25)
        old=old*(1-side_beard[:,None])+side_beard[:,None]*g.color_linear(skin*.88)
    if maria:old=old*(1-shield[:,None])+g.color_linear(base)*shield[:,None]
    if luke:
        # Reduce the strong cool window rim on the reference's left cheek.
        side=ramp((ax-.61)/.32)*ramp((-y+.06)/.16)
        color=color*(1-side[:,None])+np.array([.746,.513,.412])*side[:,None]
        streak=ramp((y-.237)/.193)*ramp((z-.171)/.12)*ramp((.71-ax)/.16)*ramp((.72-light)/.29)
        old=old*(1-streak[:,None])+(g.color_linear(base)*.25+[.046,.017,.008])*streak[:,None]
        # The fringe on the original model contains a very pale UV island.
        lock=ramp((x-.22)/.09)*ramp((.69-x)/.16)*ramp((y-.28)/.14)*ramp((1.02-y)/.26)*ramp((z-.115)/.074)
        old+=lock[:,None]*([.060,.022,.012]-old)*.89
        blend*=1-lock
        tip=ramp((y-.34)/.14)*ramp((.92-y)/.17)*ramp((z-.074)/.11)*ramp((x-.148)/.09)*ramp((.69-x)/.11)
        old=old*(1-.93*tip[:,None])+(.13*g.color_linear(base)+[.036,.015,.008])*.93*tip[:,None]
        blend*=1-tip
        brow=ramp((ax-.53)/.20)*ramp((y+.096)/.23)*ramp((z+.29)/.16)
        color+=(skin-color)*.64*brow[:,None]
        sky=ramp((ax-.515)/.24)*ramp((y+.20)/.23)*ramp((z+.27)/.17)*ramp((.50-y)/.24)
        old+=sky[:,None]*.54*(g.color_linear(skin*.918)-old)
    if maria:
        curtain=ramp((-x-.57)/.10)*ramp((z-.026)/.09)*ramp((.44-light)/.14)*ramp((y+.75)/.25)
        old+=curtain[:,None]*(g.color_linear(base)*.89-old)
        blend*=1-curtain
    if paul or maria:
        # Lift lighting already baked into the cheeks so it can respond to the key light.
        pore=ellipse(.44,-.71,.187,.23)+.32*ellipse(.07,.36,.45,.11)
        color+=(skin-color)*(.24*pore[:,None])
    if luke:
        # Desaturate stray blue skylight near the left cheek and jaw.
        edge=ramp((-x-.59)/.23)*ramp((1.1+x)/.15)*ramp((-y+.19)/.26)*ramp((z+.49)/.26)
        old+=(g.color_linear(skin*.925)-old)*edge[:,None]*.61
    if girls:color+=np.array([.015,-.004,-.008])*np.tanh(x*4)[:,None]
    if luke:
        # Bring a bright streak at the centre of the fringe into the brown roots.
        fore=ramp((y-.411)/.12)*ramp((.96-y)/.12)*ramp((z-.124)/.066)
        fore*=ramp((x+.256)/.19)*ramp((.58-x)/.11)
        fore=np.maximum(fore,ramp((x-.218)/.1)*ramp((.657-x)/.124)*ramp((y-.416)/.092)*ramp((.96-y)/.14)*ramp((z-.039)/.076))
        tip=ramp((x-.366)/.101)*ramp((.69-x)/.127)*ramp((y-.444)/.094)*ramp((.86-y)/.125)*ramp((z-.024)/.057)
        fore=np.maximum(fore,tip)
        old+=fore[:,None]*([.069,.027,.014]+.071*g.color_linear(base)-old)
        blend*=1-fore
        cool=ellipse(.767,-.425,.133,.475)*ramp((-x-.41)/.2)
        color+=cool[:,None]*(skin-color)*.62
    # Moderate the especially hard creases in the two smaller source studies.
    if maria or paul:
        fold=ellipse(.428,-.729,.146,.175)
        band=ellipse(.076,.353,.52,.083)
        color+=(skin-color)*(.29*fold+.15*band)[:,None]
    if paul:
        crease=np.exp(-((x-.437+.67*(y+.666))/.087)**2-((y+.666)/.265)**2)
        color+=(skin-color)*(.49*crease[:,None])
        line=ramp((x-.231)/.103)*ramp((.672-x)/.11)*np.exp(-((y+.598+1.09*(x-.406))/.113)**2)
        color+=(skin-color)*(.47*line[:,None])
    if girls:
        tint=ramp((x+.185)/.88)*ramp((y+1.6)/.28)
        color+=tint[:,None]*[.010,-.019,-.018]
    color=expression.complexion(coords,color,skin,anchor,role)
    anatomy.delight(coords,anchor,color,skin,role,blend)
    delta=expression.rest(coords,anchor,role,color,skin,blend,1.15 if luke else ratio)
    delta+=anatomy.expression_delta(coords,anchor,slot,color,blend)
    relief,lips=surface.smile(coords,anchor,color,role)
    expression.lip_contact(coords,anchor,role,color,relief)
    # A single displacement per welded vertex, including both sides of a UV split.
    detail=np.bincount(rev,weights=relief*blend)/np.bincount(rev)
    for _ in range(2):detail=.58*detail+.42*(avg@detail)
    new[:,2]+=detail[rev]
    # Preserve UV seams through the repose. Every copy of a spatial point
    # receives identical displacement, including at hair occlusion borders.
    delta=np.column_stack([np.bincount(rev,weights=d)/np.bincount(rev) for d in delta.T])
    for _ in range(3):delta=.58*delta+.42*(avg@delta)
    new+=delta[rev]
    # Recess actual oral and orbital surfaces, sharing displacement across
    # UV boundaries. Keep the inner wall continuous with both lip margins.
    original=new.copy()
    edges=anatomy.dentition(coords,anchor,role,blend,new,color)
    anatomy.eye_socket(coords,role,blend,new,lens)
    shift=np.bincount(rev,weights=new[:,2]-original[:,2])/np.bincount(rev)
    new[:,2]=original[:,2]+shift[rev]
    iris,wet=surface.eyes(color,lens,role)
    # Average face normals on the actual welded geometry, not UV seams.
    p=new[t]
    area=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
    normal=np.zeros_like(welded)
    for col_id in range(3):np.add.at(normal,rev[t[:,col_id]],area)
    normal=g.unit(normal)
    for _ in range(4):normal=g.unit(.37*normal+.63*(avg@normal))
    # Filter the broad plane over the orbital rim and cheek in the welded
    # domain. Retain the fine shading of the eyelids and lips independently.
    flow=ellipse(.359,.501,.424,.23)+ellipse(.697,-.562,.275,.491)
    flow=np.minimum(1,flow+.68*ellipse(.23,-.524,.285,.113))*reach
    flux=np.bincount(rev,weights=flow)/np.bincount(rev)
    for _ in range(14):
        normal=g.unit(normal+.58*flux[:,None]*(avg@normal-normal))
    out=g.unit(n*(1-reach[:,None])+normal[rev]*reach[:,None])
    out=np.where(np.linalg.norm(out,axis=1,keepdims=True)<.9,n,out)
    out,st,tangent,roughness=surface.skin(role,new,span,uv,lens,blend,lips,color,out)
    col=old*(1-blend[:,None])+g.color_linear(np.clip(color,.018,1.0))*blend[:,None]
    if girls:
        # The bridge between ear charts crosses unrelated cloth texels. Transfer
        # the continuous skin field from the opposite helix in 3D instead.
        for_side=(x<-.85)&(z>-2.12)&(z<-.47)&(y<.34)&(y>-.89)
        from_side=(x>.82)&(z>-2.21)&(z<-.35)&(y<.38)&(y>-.99)
        dist,idx=cKDTree(new[from_side]).query(new[for_side]*[-1,1,1],k=5)
        weight=1/(dist+.004)**2
        tone=np.sum(col[from_side][idx]*weight[:,:,None],axis=1)/weight.sum(1)[:,None]
        col[for_side]=tone
        cheek_shift=ellipse(.469,-.617,.168,.291)*ramp((x-.24)/.181)*ramp((y+.878)/.20)*blend
        col+=cheek_shift[:,None]*.46*(g.color_linear(skin)-col)
    if paul:
        # Blend the base of the hair into the light crown. The former beard
        # mask only covered the face, leaving a dark band at the nape.
        nape=ramp((-z-1.64)/.57)*ramp((y+1.33)/.68)*ramp((.41-light)/.24)
        col+=nape[:,None]*([.141,.074,.033]-col)*.79
        smile_axis=.845*x+y+.056
        line=ramp((x-.267)/.18)*ramp((.888-x)/.174)*ramp((y+.928)/.24)
        line*=np.exp(-(smile_axis/.125)**2)*blend
        col+=line[:,None]*.56*(g.color_linear(skin*.965)-col)
    if luke:
        under=ramp((-y-1.029)/.292)*ramp((y+1.69)/.22)*ramp((z+.546)/.342)
        col+=under[:,None]*.51*(g.color_linear(skin*.941)-col)
    expression.neck_and_ear(new,col,skin)
    # Leave the exposed edge on the same Tripo albedo as the body. The join
    # follows an irregular line of shared vertices, not a fixed height.
    if doc['meshes'][2].get('name','').lower().endswith('everyday'):
        body_pos=(g.mesh(doc,blob,2)[1]['POSITION']-center)/span
        collar=body_pos[body_pos[:,1]>-5.4]
        distance=cKDTree(collar).query(v)[0]
        join=ramp((.493-distance)/.46)*ramp((-y-1.32)/.425)
        col+=join[:,None]*(g.color_linear(base)*tints-col)
    pos=new*span+center
    assert np.isfinite(pos).all() and np.isfinite(col).all()
    print(role,len(pos),len(t),np.round(mid,3),'ratio',round(ratio,3),'max relief mm',np.round(np.max(np.abs(dz))*span*1000,2),flush=True)
    doc['materials'][0]=dict(name="Portrait | skin and hair",pbrMetallicRoughness=dict(metallicFactor=0,roughnessFactor=.604))
    doc['materials'][0]['doubleSided']=True
    prim.update(attributes=dict(POSITION=g.put(doc,blob,'VEC3',pos),NORMAL=g.put(doc,blob,'VEC3',out),COLOR_0=g.put(doc,blob,'VEC3',np.clip(col,0,1))),indices=g.put(doc,blob,'SCALAR',t))
    # Retire the stock eye patches. Iris detail follows the fitted lid surface.
    for item in doc['nodes']:
        if item.get('mesh')==1:del item['mesh']
    # Separate the surface inside each lid so the cornea responds to viewing angle.
    sheen=wet*blend
    eye_tri=sheen[t].mean(1)>.53
    if not eye_tri.any():raise ValueError('No exposed eye surface')
    prim['indices']=g.put(doc,blob,'SCALAR',t[~eye_tri])
    layer=dict(attributes=prim['attributes'].copy(),indices=g.put(doc,blob,'SCALAR',t[eye_tri]),material=len(doc['materials']))
    doc['materials'].append(dict(name='Iris and sclera',doubleSided=True,
        extensions={'KHR_materials_ior':dict(ior=1.045)},
        pbrMetallicRoughness=dict(metallicFactor=0,roughnessFactor=.324)))
    doc['meshes'][0]['primitives'].append(layer)
    scattering=anatomy.transport(new,out,avg,rev,span,col,blend)
    return (st,tangent,iris,surface.fibers(role,coords,pos,blend,anchor),roughness,
            scattering,edges,center,span,new,t[eye_tri],lens)

def soften(doc,blob,role):
    p,a,t=g.mesh(doc,blob,0)
    _,e,_=g.mesh(doc,blob,1)
    eye=e['POSITION'].reshape(2,-1,3)
    center=eye.mean((0,1));span=np.diff(eye.mean(1)[:,0])[0]
    v=(a['POSITION']-center)/span
    weld,first,ids=np.unique(v,axis=0,return_index=True,return_inverse=True)
    ids=ids.reshape(-1)
    e=ids[t[:,[[0,1],[1,2],[2,0]]]].reshape(-1,2)
    links=coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(len(weld),)*2).tocsr()
    links=links+links.T;links.data[:]=1
    avg=diags(1/np.maximum(1,np.asarray(links.sum(axis=1)).ravel()))@links
    x,y,z=weld.copy().T
    ramp=g.smooth
    front=ramp((z+1.12)/.71)*ramp((1.23-abs(x))/.32)
    jaw=front*ramp((-y-.49)/.61)*ramp((y+1.96)/.38)*ramp((abs(x)-.14)/.39)
    if role=='maria':
        weld[:,0]*=1-.063*jaw
        weld[:,0]*=1+.106*ramp((-y-1.12)/.49)*front
        weld[:,1]-=.053*ramp((-y-.9)/.5)*front
    if role=='paul':
        weld[:,0]*=1-.060*jaw
        weld[:,1]-=.38*np.maximum(y-.76,0)**1.17
        weld[:,0]*=1+.084*ramp((z+1.74)/1.25)*ramp((y+1.56)/.86)*ramp((1.96-y)/.9)
    if role=='luke':
        weld[:,1]-=.12*ramp((-y-.33)/.95)*front
        weld[:,1]-=.27*np.maximum(y-.86,0)**1.12
        # Lift heavy bangs and relax triangular clumps at the temples.
        weld[:,1]+=.19*ramp((z-.18)/.22)*ramp((y-.22)/.29)*ramp((1.45-y)/.76)
        weld[:,0]*=1-.053*ramp((y-.18)/.61)
    gain=.61*jaw
    if role in ('luke','paul'):gain+=.53*ramp((y-.20)/.37)
    if role=='luna':gain+=.19*ramp((y-.4)/.36)
    for _ in range(11):
        weld+=gain[:,None]*(avg@weld-weld)
    # A cut head and torso share a neck seam. Keep that entire ring stationary.
    low={'luke':-1.89, 'maria':-2.08, 'paul':-2.09, 'luna':-2.0}[role]
    keep=g.smooth((v[:,1]-low)/.32)[:,None] if role in ('luke','maria') else 1.0
    a['POSITION']=center+span*(v+(weld[ids]-v)*keep)
    p['attributes']['POSITION']=g.put(doc,blob,'VEC3',a['POSITION'])

def swap_clothes(doc,blob,other):
    # Carry just the new vertex-painted head and groom to the other fitted outfit.
    d,b=other
    for i,j in [(0,0),(len(doc['meshes'])-1,len(d['meshes']))]:
        p,a,t=g.mesh(doc,blob,i)
        block=dict(attributes={k:g.put(d,b,'VEC3',v) for k,v in a.items()},indices=g.put(d,b,'SCALAR',t))
        mat=doc['materials'][p['material']]
        if i==0:
            d['materials'][0]=mat
            block['material']=0
            second=doc['meshes'][0]['primitives'][1]
            acc=doc['accessors'][second['indices']]
            view=doc['bufferViews'][acc['bufferView']]
            eye_i=np.frombuffer(blob,dtype='<u4',offset=view['byteOffset'],count=acc['count']).copy()
            lens=dict(attributes=block['attributes'].copy(),material=len(d['materials']),indices=g.put(d,b,'SCALAR',eye_i))
            d['materials'].append(doc['materials'][second['material']])
            d['meshes'][0]['primitives']=[block,lens]
        else:
            block['material']=len(d['materials'])
            d['materials'].append(mat)
            d['nodes'].append(dict(name='Fine strands',mesh=j))
            d['scenes'][0]['nodes'].append(len(d['nodes'])-1)
            d['meshes'].append(dict(name='Fine strands',primitives=[block]))
    for item in d['nodes']:
        if item.get('mesh')==1:del item['mesh']
    doc.clear();doc.update(d);blob[:]=b

def compact(d,b):
    # Prune retired face and eye resources. Old vertices are never part of the review export.
    def keep(kind,refs):
        used=sorted({obj[k] for obj,k in refs if k in obj})
        remap={old:i for i,old in enumerate(used)}
        d[kind]=[d[kind][j] for j in used]
        for obj,k in refs:
            if k in obj:obj[k]=remap[obj[k]]
    keep('meshes',[(v,'mesh') for v in d['nodes']])
    prims=[p for m in d['meshes'] for p in m['primitives']]
    keep('materials',[(p,'material') for p in prims])
    keep('accessors',[(p,'indices') for p in prims]+[(p['attributes'],k) for p in prims for k in p['attributes']])
    refs=[]
    for mat in d['materials']:
        for obj in (mat,mat.get('pbrMetallicRoughness',{}),*mat.get('extensions',{}).values()):
            refs.extend((v,'index') for k,v in obj.items() if k.endswith('Texture'))
    keep('textures',refs)
    keep('images',[(v,'source') for v in d['textures']])
    if 'samplers' in d:keep('samplers',[(v,'sampler') for v in d['textures']])
    keep('bufferViews',[(v,'bufferView') for v in d['images']+d['accessors']])
    packed=bytearray()
    for v in d['bufferViews']:
        off=v.get('byteOffset',0);v['byteOffset']=len(packed)
        packed.extend(b[off:off+v['byteLength']])
        packed.extend(bytes(-len(packed)%4))
    return packed

def blink_surface(xy,anchor,role):
    # Two curved eyelid margins, one dark lash line, a soft wet rim under each iris.
    x,y=xy.T
    height=np.zeros(len(x))
    openings=[]
    for top,low,iris in (([33,246,161,160,159,158,157,173,133],[33,7,163,144,145,153,154,155,133],468),
                         ([362,398,384,385,386,387,388,466,263],[362,382,381,380,374,373,390,249,263],473)):
        def fit(ids):
            u,v=anchor[ids,:2].T
            return np.interp(x,u,v)
        U=fit(top);L=fit(low)
        cx,cy=anchor[iris,:2]
        radius={'luna':.102,'luke':.098,'paul':.082,'maria':.090}[role]
        if role in ('maria','paul'):
            U-=.010
            L+=.006
            cx-=.009*np.sign(cx)
        # Lift the lower lid into the smile. The outer third rises most.
        L+=surface.lid_lift(x,np.sign(cx),role)
        cy-=.0035
        if role=='luke':cx+=.023
        dx=x-cx;dy=y-cy
        r=np.sqrt((dx/radius)**2+(dy/radius)**2)
        seg=g.smooth((x-anchor[top[0],0])/.038)*g.smooth((anchor[top[-1],0]-x)/.038)
        aperture=seg*g.smooth((U-y+.002)/.018)*g.smooth((y-L+.005)/.019)
        bulge=np.exp(-((x-.5*np.sign(cx))/.159)**2-((y-.036)/.096)**2)
        height+=.019*bulge+.013*seg*np.exp(-((y-U)/.029)**2)-.009*seg*np.exp(-((y-U-.047)/.022)**2)
        height+=.014*np.exp(-r*r*1.3)
        height+=.009*seg*np.exp(-((y-L+.041)/.040)**2)
        height-=.005*seg*np.exp(-((y-L+.088)/.030)**2)
        openings.append((r,dx,dy,seg,aperture,U-y,y-L))
    return height,openings

def twin_color(doc,blob):
    # Keep the matched shoulder and neck seam and tint the second pajama set.
    p,a,t=g.mesh(doc,blob,2)
    ti=doc["materials"][p["material"]]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    image=doc["images"][doc["textures"][ti]["source"]]
    view=doc["bufferViews"][image["bufferView"]]
    start=view.get("byteOffset",0)
    tex=np.asarray(Image.open(io.BytesIO(blob[start:start+view["byteLength"]])).convert("RGB"))
    colors=sample(tex,(a["TEXCOORD_0"]%1)*tex.shape[1::-1]-.5)
    diff=colors[:,2]-colors[:,1]
    mask=g.smooth((diff-.01)/.12)*g.smooth((colors[:,0]-colors[:,1]-.04)/.13)
    p['attributes']['COLOR_0']=g.put(doc,blob,"VEC3",1-mask[:,None]*[.79,.17,.11])
    for part in ('nodes','scenes','meshes','materials'):
        for item in doc[part]:
            if 'name' in item:item["name"]=item["name"].replace('Luna','Lyla').replace('luna','lyla')
