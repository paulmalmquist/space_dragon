"""Material and fibre pass for static private portrait meshes. All calculations
use the character's local coordinate frame. No camera-facing overlays.
"""
from pathlib import Path
import io
import os
from functools import lru_cache
import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates, gaussian_filter
from scipy.spatial import cKDTree
from scipy.interpolate import PchipInterpolator
import groom as g
from eyes import Fibers

ramp = g.smooth
CHILD = ('luna', 'luke')
IRIS = {'paul': [.329,.354,.326], 'maria': [.394,.273,.165],
        'luke': [.333,.227,.148], 'luna': [.358,.235,.145]}


def arc(anchors, ids, x):
    line = anchors[ids, :2]
    line = line[line[:,0].argsort()]
    return PchipInterpolator(*line.T)(np.clip(x, line[0,0], line[-1,0]))


def smile(coords, anchors, rgb, role):
    """Preserve the measured open smile and tooth gaps. Sculpt two lip rolls
    around a recessed arch, giving each corner its own cheek crease."""
    x,y = coords.T
    a = anchors
    u0 = arc(a,[61,185,40,39,37,0,267,269,270,409,291], x)
    u1 = arc(a,[78,191,80,81,82,13,312,311,310,415,308], x)
    l1 = arc(a,[78,95,88,178,87,14,317,402,318,324,308], x)
    l0 = arc(a,[61,146,91,181,84,17,314,405,321,375,291], x)
    center = a[[78,308],0].mean()
    u = (x-center) / ((a[308,0]-a[78,0])*.5)
    mask = ramp((1.06-abs(u))/.16)
    inside = mask*ramp((u1-y+.018)/.04)*ramp((y-l1+.019)/.041)
    top = mask*np.exp(-((y-.46*u0-.54*u1)/(.024+.39*abs(u0-u1)))**2)
    bottom = mask*np.exp(-((y-.50*l0-.50*l1)/(.029+.36*abs(l1-l0)))**2)
    lip = (top+bottom)*(1-inside)
    value = rgb @ [.28,.58,.14]
    enamel = ramp((value-.31)/.33)*ramp((.285-rgb[:,0]+rgb[:,2])/.165)
    tooth = inside * enamel
    recess = .015 + .011*np.minimum(1,u*u)
    dz = .012*top+.018*bottom - recess*inside + .007*tooth
    dz -= .008*mask*np.exp(-((y-l0+.060)/.043)**2)
    rgb += (lip*.13)[:,None]*([.7,.284,.24]-rgb)
    rgb -= (inside*(1-enamel))[:,None]*rgb*.074
    rgb += tooth[:,None]*([.882,.821,.731]-rgb)*.16
    if role=='luke':
        # Indirect light in the shadow below the upper teeth.
        rgb += (inside*(1-enamel))[:,None]*([.422,.189,.158]-rgb)*.27
    if role=='maria':
        falloff = tooth*(.056+.131*np.minimum(1,u*u))
        rgb -= falloff[:,None]*rgb
    rgb -= ((.055+.09*np.minimum(1,u*u))*tooth*np.exp(-((u1-y)/.059)**2))[:,None]
    rgb += (.044*bottom*np.exp(-((y-.43*l0-.57*l1)/.026)**2))[:,None]
    # Incisor edges are specific to each study. The two children already
    # have visible gaps. Keep the natural variation in the source enamel.
    if role not in CHILD:
        mid,half,bottom_y = ((.026,.139,-1.134) if role=='paul' else (-.006,.130,-1.130))
        arch = x-mid+(y+1.05)*.063
        fade = ramp((.369-abs(arch))/.108)
        ridge = bottom_y + .058*(arch/.32)**2+.005*np.sin(44*arch+.6)
        band = ramp((u1-y+.012)/.026)*ramp((y-ridge+.008)/.021)*fade
        wet = ramp((value-.275)/.19)*band
        seam = np.zeros_like(x)
        for i in (0,1,-1,2,-2):
            distance = abs(arch-i*half*(1-.065*int(abs(i)>1)))
            seam += np.exp(-(distance/(.008+.009*ramp((ridge+.031-y)/.027)))**2)
        tint = np.array([.868,.800,.725]) if role=='paul' else np.array([.923,.855,.764])
        amount = .35 if role=='maria' else .26
        rgb += (wet*amount)[:,None]*(tint-rgb)
        rgb *= 1-(wet*(.146*seam+.17*np.exp(-((y-u1)/.033)**2)))[:,None]
        dz += wet*(.006-.005*seam)
        rgb *= 1-(.19*fade*inside*np.exp(-((y-ridge+.013)/.019)**2))[:,None]
    # Muscle volume from mouth corner toward the outer orbit.
    for k,sign in ((61,-1),(291,1)):
        cx,cy = a[k,:2]
        d = sign*(x-cx)
        v = y-cy
        pocket = np.exp(-((d-.014)/.055)**2-((v+.009)/.063)**2)
        fold = np.exp(-((d+.74*v*v-.016)/.039)**2-((v-.122)/.179)**2)
        lift = np.exp(-((d-.103)/.189)**2-((v-.292)/.262)**2)
        dz += .014*lift - .010*pocket - (.003 if role in CHILD else .006)*fold
        rgb *= (1-.053*pocket-.027*fold)[:,None]
    # Paired alar depressions sit at different heights. A half-shadow
    # under each nostril restores definition lost in the lower-res studies.
    for ext,inner,sign in ((98,97,-1),(327,326,1)):
        px,py = a[inner,:2]*.77+a[ext,:2]*.23
        q = (x-px)*sign
        line = y-py-.010-.088*q+.92*q*q
        shade = np.exp(-(q/.072)**2-(line/.031)**2)
        ala = np.exp(-((q-.074)/.061)**2-((line-.071)/.063)**2)
        dz += (.009*ala-.012*shade)
        rgb *= 1-(shade*(.19 if role=='luke' else .54))[:,None]
    return dz, np.minimum(1,lip+inside)


def lid_lift(x,sign,role):
    gain={'luke':.014,'paul':.011,'maria':.018,'luna':.015}[role]
    return (gain+.002*sign)*np.exp(-((x-.551*sign)/.169)**2)


def eyes(rgb, lens, role):
    # The spherical film uses a separate UV set and a real specular lobe.
    # Variable scleral warmth, shadow from the lid and the tear meniscus
    # are registered in the same coordinate system as the fitted aperture.
    coords = np.zeros((len(rgb),2))
    wet = np.zeros(len(rgb))
    for r,dx,dy,seg,gap,upper,lower in lens:
        use = (np.abs(dx)<.45)
        radius = {'luna':.113,'luke':.112,'paul':.101,'maria':.106}[role]
        coords[use] = .5 + np.column_stack((dx[use],-dy[use])) / (radius*8)
        shade = (.40 + .60*ramp((upper+.006)/.067))*(.79+.21*seg)
        shade *= 1-.14*np.minimum(1,abs(dx)*6)
        # Keep specular response independent of painted highlights.
        rgb += gap[:,None]*(shade[:,None]-rgb)
        rgb *= 1-.10*np.exp(-((lower+.006)/.014)**2)[:,None]*seg[:,None]
        base = seg*np.exp(-((upper+.005)/.012)**2)
        rim = seg*np.exp(-((lower+.009)/.008)**2)
        rgb *= 1-.27*base[:,None]
        rgb += .087*rim[:,None]*([.95,.75,.654]-rgb)
        wet = np.maximum(wet, gap)
    return coords,wet


@lru_cache(None)
def iris_tile(role):
    """Photometric iris, pupil, limbal ring and sclera, no fixed catchlight."""
    v,u = (np.mgrid[0:512,0:512]+.5-256)/64
    angle = np.arctan2(v,u)
    r = np.hypot(u,v)
    rng = np.random.default_rng(345+ord(role[0]))
    streak = np.zeros_like(r)
    for _ in range(25):
        streak += np.sin(angle*rng.integers(21,132)+r*rng.uniform(-4,6)+rng.uniform(0,6.28))*.031
    pupil = ramp((.495-r-.005*np.sin(11*angle))/.037)
    band = np.exp(-((r-.565+.023*np.sin(14*angle))/.12)**2)
    edge = ramp((r-.781)/.188)
    rad = np.array(IRIS[role])*(1.03+.22*v+streak-.52*edge)[:,:,None]
    rad += band[:,:,None]*[.077,.031,-.006]
    rad += pupil[:,:,None]*([.044,.032,.028]-rad)
    sclera = np.array([.695,.661,.628]) - np.minimum(1,abs(u)/2.4)[:,:,None]*[.105,.153,.17]
    rad += ramp((r-.94)/.113)[:,:,None]*(sclera-rad)
    return png(rad)


def png(data):
    buf = io.BytesIO()
    Image.fromarray(np.rint(np.clip(data,0,1)*255).astype('uint8')).save(buf,format='PNG')
    return buf.getvalue()


@lru_cache(None)
def grain():
    path = Path(os.environ.get('SD_PORTRAIT_DETAIL',
                Path(__file__).resolve().parents[2]/'artifacts/shoot/VeilDetail'))/'hair_weave.png'
    with Image.open(path) as source:
        samples = np.asarray(source).astype(float)/255 - .5
    return samples


@lru_cache(None)
def pore_tile():
    # Periodic 36 mm tangent field for the close-up. Smooth the smallest
    # frequencies before mip filtering. Direction follows the head tangents.
    xy = grain()[:,:,:2]
    xy = .88*xy+.12*gaussian_filter(xy,(1.1,1.1,0),mode='wrap')
    return png(.5+.5*g.unit(np.dstack((xy,np.ones(xy.shape[:2])))))


def channels(uv, atlas, channels):
    xy = ((uv * atlas.shape[1::-1]-.5)[:,::-1]).T
    return np.column_stack([map_coordinates(atlas[:,:,k],xy,order=1,
                            output=float,mode='grid-wrap') for k in channels])


def skin(role, new, span, atlas_uv, lens, mask, lips, rgb, out):
    """Transfer fine residuals from the matched Tripo material atlas.
    Suppress low-frequency features of the old sculpt around the eyes and lips.
    Use physical spacing for diffuse grain across UV islands."""
    path = Path(os.environ['SD_TRIPO_TEXTURES'])
    x,y,z = new.T
    adult = role not in CHILD
    mm = new*span*1000
    st = (mm[:,:2]+mm[:,2:]*[.13,.18])*[1,-1]/36
    broad = channels(st*.32,grain(),[2])[:,0]
    micro = channels(st,grain(),[2])[:,0]
    def transfer(layer, ids, scale):
        with Image.open(path/(role+'_'+layer+'.jpg')) as im:
            atlas = np.asarray(im)
        sam = channels(atlas_uv,atlas,ids)
        low = sum(channels(atlas_uv+np.array(v)*scale,atlas,ids)
                  for v in [(1,0),(-1,0),(0,1),(0,-1)])*.25
        return (sam-low)/255
    slope = transfer('normal',[0,1],.0028)
    rough = transfer('rm',[1],.005)[:,0]
    area = mask*(1-lips*.81)
    for r,dx,dy,seg,gap,upper,lower in lens:
        area *= 1-np.exp(-(dx/.248)**4-(dy/.129)**4)
        # Corneal curvature stays smooth across the original orbital topology.
        sphere = g.unit(np.column_stack((dx*5.9,dy*5.9,np.ones_like(dx))))
        out += (.93*gap*mask)[:,None]*(sphere-out)
    strength = (1 if adult else .62)*area
    out[:,:2] += strength[:,None]*np.clip(slope,-.085,.085)*.55
    out = g.unit(out)
    detail = (.075*broad+.092*micro-.19*np.clip(rough,-.13,.13))*strength
    rgb += detail[:,None]*[1.0,.86,.75]
    # Subtle, sparse sun marks in a repeatable pattern on high planes.
    rng = np.random.default_rng(ord(role[0])*41)
    count = {'luke':70,'luna':19,'maria':90,'paul':153}[role]
    centres = rng.normal([.435,-.342],[.249,.158],(count,2))
    centres[:,0] *= rng.choice([-1,1],size=count)
    d,i = cKDTree(centres).query(new[:,:2])
    size = rng.uniform(.005,.013,count)
    amount = rng.uniform(.015,.076,count)
    spots = np.exp(-(d/size[i])**2)*amount[i]*strength
    rgb -= spots[:,None]*[.84,1.,.86]
    # Subtle capillary warmth at the cheek and a broken, cool stubble tone
    # in the adult jaw. This variation stays attached when turning the head.
    flush=np.exp(-((abs(x)-.526)/.345)**2-((y+.342)/.271)**2)
    field=channels(st*.155+[.38,.92],grain(),[2])[:,0]
    rgb += (strength*flush*(.52+field))[:,None]*[.018,-.015,-.012]
    if role=='paul':
        jaw=ramp((-y-.716)/.44)*area
        rgb += (jaw*(.52+1.38*micro))[:,None]*[-.028,-.009,.005]
    axis = np.array([1.,0.,-.090])
    tangent = g.unit(axis-(out@axis)[:,None]*out)
    # Route the measured roughness as another set of coordinates. A small
    # linear ramp gives each texel the barycentric interpolation of the three
    # per-vertex values and avoids a new seam at the old Tripo chart borders.
    tzone = np.exp(-(x/.234)**2-((y+.272)/.498)**2)
    tzone += .61*np.exp(-(x/.578)**2-((y-.449)/.346)**2)
    cheek = np.exp(-((abs(x)-.493)/.316)**2-((y+.378)/.264)**2)
    field = .671-.094*mask
    field -= (.103*tzone+.043*cheek+.129*lips)*mask
    field += strength*(np.clip(rough,-.081,.081)*.72+micro*.126+broad*.073)
    field = np.clip(field,.384,.728)
    # Texture coordinates point at texel centres. Blue is metalness (zero).
    uv = np.column_stack(((.5+255*field)/256,np.full_like(field,.5)))
    return out,st,np.column_stack((tangent,-np.ones(len(y)))),uv


def add_image(d,b,raw):
    b.extend(bytes(-len(b)%4))
    view = len(d['bufferViews'])
    d['bufferViews'].append(dict(buffer=0,byteOffset=len(b),byteLength=len(raw)))
    b.extend(raw)
    b.extend(bytes(-len(b)%4))
    d['images'].append(dict(bufferView=view,mimeType='image/png'))
    d['textures'].append(dict(source=len(d['images'])-1))
    return dict(index=len(d['textures'])-1)


def finish(d,b,role,details):
    import anatomy
    st,tangent,iris,fibers,roughness,scattering,edges,center,span,new,exposed,lens = details
    p,q = d['meshes'][0]['primitives']
    p['attributes'].update(TEXCOORD_0=g.put(d,b,'VEC2',st),TANGENT=g.put(d,b,'VEC4',tangent))
    q['attributes'].update(TEXCOORD_0=g.put(d,b,'VEC2',iris))
    mat = d['materials'][p['material']]
    p['attributes']['_SCATTER']=g.put(d,b,'VEC4',scattering)
    p['attributes']['TEXCOORD_1']=g.put(d,b,'VEC2',roughness)
    ramp_tex = np.zeros((1,256,3))
    ramp_tex[:,:,0] = 1
    ramp_tex[:,:,1] = np.linspace(0,1,256)
    mr=mat['pbrMetallicRoughness']
    mr['roughnessFactor']=1
    mr['metallicRoughnessTexture']=dict(**add_image(d,b,png(ramp_tex)),texCoord=1)
    mat['normalTexture'] = dict(**add_image(d,b,pore_tile()),scale=.355 if role in CHILD else .492)
    d['materials'][q['material']]['pbrMetallicRoughness']['baseColorTexture'] = add_image(d,b,iris_tile(role))
    for groom, name, tone in fibers:
        groom.attach(d,b,name,tone)
    anatomy.teeth(d,b,edges,center,span,role)
    anatomy.eyes(d,b,role,new,exposed,lens,center,span)


def fibers(role, coords, pos, blend, a):
    # Project each root onto the final fitted skin. The distal lashes curl
    # outwards and the brow's grain turns toward the temporal end.
    area = (blend>.41)&(abs(coords[:,0])<1.04)&(coords[:,1]>-.27)&(coords[:,1]<.59)
    cloud = coords[area]
    tree = cKDTree(cloud)
    local = pos[area]*1000
    rng = np.random.default_rng(331+ord(role[0]))
    brows, lashes = Fibers(), Fibers()
    child = role in CHILD
    def project(x,y):
        dist,i = tree.query(np.column_stack((x,y)),k=6)
        w = 1/np.maximum(dist,.0001)**1.8
        pts = (local[i]*w[:,:,None]).sum(1)/w.sum(1)[:,None]
        return pts, dist[:,0]<.019
    for sign,high,low,b1,b2 in (
            (-1,[33,246,161,160,159,158,157,173,133],[33,7,163,144,145,153,154,155,133],
             [107,66,105,63,70],[55,65,52,53,46]),
            (1,[362,398,384,385,386,387,388,466,263],[362,382,381,380,374,373,390,249,263],
             [336,296,334,293,300],[285,295,282,283,276])):
        for lower,edge,n in ((False,high,73),(True,low,27)):
            t = np.clip(np.linspace(.071,.953,n)+rng.normal(0,.006,n),.05,.98)
            start,end = sorted(a[[edge[0],edge[-1]],0],reverse=bool(sign<0))
            x = start+t*(end-start)
            y = arc(a,edge,x) + (1 if not lower else -1)*(.001 if child else -.009)
            if lower:y+=lid_lift(x,sign,role)
            root,valid = project(x,y)
            f = np.broadcast_to(np.linspace(0,1,6),(n,6))
            length = (.6+.59*np.sin(2.51*t))*rng.uniform(2.2,4.15,n)
            length *= (.49 if lower else 1.) * (.84 if child else 1.)
            fan = (.18+.82*t**1.4+rng.normal(0,.12,n))[:,None]
            path = np.stack((sign*fan*f,(-1. if lower else 1.)*(.14*f+.62*f**2),
                             np.broadcast_to(1.35*f-.52*f*f,(n,6))),2)
            curve = root[:,None,:]+[0,0,-.13]+length[:,None,None]*path
            for c in curve[valid]:
                lashes.strand(c,rng.uniform(.086,.162)*(.71 if lower else 1.))
        n = 227 if child else 269
        t = rng.uniform(.012,.981,n)
        x = a[b2[0],0]+t*(a[b2[-1],0]-a[b2[0],0])
        # The landmark edge is higher than the visible brow on these meshes.
        h = rng.uniform(.08,.72,n)
        y = arc(a,b2,x)*(1-h)+arc(a,b1,x)*h-(.048 if role in CHILD else .028)
        root,valid = project(x,y)
        u = np.linspace(0,1,5)[None,:]
        dx = (.32+.77*ramp(t/.36))[:,None]*u*sign
        dy = (1.06-1.53*t-.43*h+rng.normal(0,.13,n))[:,None]*u-.18*u**2
        length = rng.uniform(1.5,3.7,n)*(.83 if child else 1.)
        end,ok = project(x+dx[:,-1]*length/60, y+dy[:,-1]*length/60)
        strand = (1-u[:,:,None])*root[:,None,:]+u[:,:,None]*end[:,None,:]
        strand[:,:,2] += -.067+.31*u+.37*np.sin(np.pi*u)
        strand[:,:,1] += .28*np.sin(np.pi*u)
        for c in strand[valid&ok]:
            brows.strand(c,rng.uniform(.105,.175)*(.85 if child else 1.))
    brow = {'luke':[.087,.042,.022],'paul':[.154,.082,.044],
            'luna':[.156,.081,.038],'maria':[.074,.033,.016]}[role]
    return [(brows,'Brow hairs',brow),(lashes,'Eyelashes',np.array(brow)*.28)]
