"""Fit the private static review on a continuous quad cage, without portrait maps."""
import gzip,sys,json,zipfile,hashlib
from pathlib import Path
from functools import lru_cache
import numpy as np
import groom as gl
from quad_io import assemble,fitted,split,smooth,vertex_normals
import humans
from features import FEATURES as K,ARCS
import wear

FOLDER=Path(__file__).resolve().parents[2]/'artifacts/approval'
CORE=FOLDER/'BaseCore'
DELTAS=CORE/'deltas'
LABELS={'paul':'Photo 4','maria':'Photo 3','luke':'Photo 5','luna':'Ponytail','lyla':'Pigtails'}


@lru_cache(None)
def target(label):
    files=list(DELTAS.rglob(label+'.target.gz'))
    assert len(files) in (1,3),label
    out=np.zeros((19158,3))
    for path in files:
        r=np.fromstring(gzip.decompress(path.read_bytes()).decode('ascii'),sep=' ').reshape(-1,4)
        out[r[:,0].astype(int)] += r[:,1:]/len(files)
    return out


def fit_landmarks(slot,v):
    # Only distances on a locally marked reference. No image or photo UVs.
    import portrait
    entry=json.loads((FOLDER/'local-fit.json').read_text(encoding='utf8'))[slot]
    ref=portrait.frame(np.load(entry['points'],allow_pickle=False))[0]
    mid=v[13606:13622].mean(axis=0)
    span=2*v[13606:13614,0].mean()
    p=(v-mid)/span
    x,y,z=p.T
    face=gl.smooth((z+1.14)/.78)*gl.smooth((y+2.24)/.52)*gl.smooth((1.06-y)/.56)
    def patch(cx,cy,rx,ry):
        return face*np.exp(-((np.abs(x)-cx)/rx)**2-((y-cy)/ry)**2)
    def half(a,b):return .5*abs(ref[a,0]-ref[b,0])
    def steer(dx,limit=.127):return np.clip(dx,-limit,limit)
    a=p[K['l_mouth_corner']]
    b=p[K['l_nose_wing']]
    shift=(ref[[61,291],1].mean()-a[1])*.65
    d=np.zeros_like(v)
    # Balance reference widths against age-specific frame. Keep the orbital
    # and dental helper groups in this same continuous deformation.
    d[:,0]+=steer(half(61,291)-a[0])*.74*patch(a[0],a[1],.287,.255)*np.tanh(x/.26)
    d[:,1]+=steer(shift)*patch(0,a[1],.595,.243)
    d[:,0]+=steer(half(98,327)-b[0])*.85*patch(b[0],b[1],.162,.164)*np.tanh(x/.137)
    d[:,1]+=steer(ref[2,1]-p[317,1])*.66*patch(0,b[1],.31,.193)
    d[:,1]+=steer(ref[152,1]-p[747,1],.16)*.71*patch(0,p[5162,1],.723,.286)
    lateral=steer(half(234,454)-np.max(x[(abs(y+.404)<.059)&(z>-.45)]))
    d[:,0]+=.71*lateral*patch(1.07,-.45,.307,.77)*np.sign(x)
    d[:,0]+=dict(luke=-.106,maria=-.041,paul=.039,luna=-.092,lyla=-.092)[slot]*patch(.845,-1.106,.441,.552)*np.tanh(x/.288)
    d[:,0]+=.012*patch(.52,-.914,.29,.257)
    d[:,1]+=dict(paul=.024,maria=.033,luke=.028,luna=.016,lyla=.010)[slot]*patch(.414,a[1],.198,.178)
    # Smoothly taper the central lip mass while preserving the inner loops.
    lower=patch(0,p[495,1],.312,.147)*gl.smooth((z-.23)/.21)
    upper=patch(0,p[466,1],.29,.093)*gl.smooth((z-.25)/.22)
    d[:,1]+=(.047 if slot in ('luna','lyla','luke') else .030)*lower
    d[:,2]-=.035*upper+.016*lower
    d[:,0]+=.022*np.tanh(x/.125)*patch(.31,a[1],.236,.202)
    d[:,1]-=.029*patch(.502,.329,.351,.118)
    d[:,1]+=.011*patch(.515,-.122,.196,.102)
    v+=span*d


def form(slot):
    v,quads,uv=humans.load(slot)
    heights=v[:13380,1].max()
    neutral=v.copy()
    role='luna' if slot=='lyla' else slot
    # Template deltas use decimetres. Scale them by the width of the orbital frame.
    scale=(v[13606:13614,0].mean()-v[13614:13622,0].mean())/.608
    shapes={
      'paul':{'head-square':.29,'chin-width-incr':.23,'head-fat-incr':.24,'head-age-incr':.22,
              'nose-point-width-incr':.21,'mouth-scale-horiz-incr':.082},
      'maria':{'head-oval':.22,'chin-triangle':.12,'head-age-incr':.13,'mouth-scale-horiz-incr':.26,
               'mouth-dimples-in':.25,'nose-width2-incr':.087},
      'luke':{'head-round':.21,'head-fat-incr':.13,'chin-triangle':.18,'nose-scale-depth-decr':.16,
              'mouth-scale-horiz-incr':.21,'nose-point-width-incr':.19},
      'luna':{'head-round':.22,'head-fat-incr':.17,'nose-scale-vert-decr':.17,
              'nose-scale-depth-decr':.15,'mouth-scale-horiz-incr':.09}}
    for key,weight in shapes[role].items():v+=scale*weight*target(key)
    for side in ('l','r'):
        v+=scale*target(side+'-cheek-volume-incr')*dict(paul=.18,maria=.09,luke=.19,luna=.18)[role]
    # Vary mouth opening, recruitment of the cheeks and the stronger side.
    lift,show,part,wide,squint,tilt={
      'paul':(.276,.056,.04,.116,.147,-.13),
      'maria':(.396,.264,.097,.249,.15,.082),
      'luke':(.421,.266,.112,.245,.19,-.125),
      'luna':(.342,.19,.091,.17,.16,.17),
      'lyla':(.321,.102,.046,.141,.124,-.132)}[slot]
    for key,weight in [('mouth-corner-puller',lift),('mouth-elevation',show),
                       ('mouth-part-later',part),('mouth-upward-retraction',wide)]:
        v+=scale*target(key)*weight*(1+tilt*np.tanh(neutral[:,0:1]/.024))
    for side,m in [('left',1),('right',-1)]:
        v+=scale*target('eye-'+side+'-slit')*squint*(1+tilt*m)
        v+=scale*target('eyebrows-'+side+'-up')*(.053+.32*m*tilt)
        d=(neutral-neutral[K[('l' if m==1 else 'r')+'_cheek']])/scale
        v[:,1]+=scale*.049*lift*(1+tilt*m)*np.exp(-np.sum((d/[.285,.177,.188])**2,axis=1))
    fit_landmarks(slot,v)
    open_gap = max(0.,v[474,1]-v[493,1])
    v[14992:15060,1]-=.76*open_gap+.0021
    v[15060:15128,1]-=.302*open_gap+.00072
    return v,np.array(quads),uv


def dress_skin(slot,v,q,u,hidden,package):
    # Subdivide prior to removing geometry hidden by the current clothing.
    keep=~np.isin(q,hidden).any(axis=1)
    assert 1000<len(hidden) and keep.sum()>1000
    vs,qs,uv=smooth(v,q,u)
    keep=keep.repeat(4)
    height=max(v[:13380,1])
    y=vs[qs,1].mean(axis=1)
    cutoff=vs[K['chin_base'],1]-.021
    face=y>cutoff
    # Only the face, exposed neck and hands enter the viewer.
    valid=(y>height*.74)|(np.abs(vs[qs,0].mean(axis=1))>.18*height)
    keep &= valid
    stem='male' if slot in ('paul','luke') else 'female'
    png=package.read('skins/young_caucasian_'+stem+'/young_lightskinned_'+stem+'_diffuse.png')
    base={'paul':(1.,.926,.88),'maria':(.913,.815,.769),'luke':(1.,.914,.878),
          'luna':(1.,.981,.962),'lyla':(1.,.981,.962)}[slot]
    shared=vertex_normals(vs,qs[:,[0,1,2,0,2,3]].reshape(-1,3))
    parts=[]
    for region,name in ((face,'Head'),(~face,'Neck and hands')):
        sel=region & keep
        if not sel.any():continue
        m=split(name,vs,qs[sel],uv[sel],texture=png,rough=.512,material='Dermis',rgb=base,double=False)
        m['n']=shared[m.pop('ids')]
        points=m['v']
        n=m['n']
        # Warm scattering response on the ears and nose, soft shadow under the chin.
        eyes=v[13606:13622].mean(axis=0)
        span=v[13606:13614,0].mean()*2
        x,h,z=((points-eyes)/span).T
        tissue=np.clip(.25+.51*gl.smooth((np.abs(x)-1.02)/.25)+.45*gl.smooth((z-.32)/.23),0,1)
        m['scatter']=np.column_stack((n*.987,tissue))
        dark=np.exp(-((h+2.001)/.41)**2)*gl.smooth((z+.88)/.65)
        hue=np.repeat((1-.23*dark)[:,None],3,axis=1)
        cheek=np.exp(-((abs(x)-.72)/.34)**2-((h+.41)/.243)**2)*gl.smooth((z+.29)/.44)
        hue+=cheek[:,None]*[.046,-.14,-.12]
        under=np.exp(-((abs(x)-.52)/.237)**2-((h-.047)/.16)**2)*gl.smooth((z+.25)/.35)
        hue-=under[:,None]*[.15,.182,.153]
        if slot=='paul':
            shade=gl.smooth((-h-.69)/.59)*(1.-np.exp(-(x/.533)**2-((h+1.23)/.194)**2))
            hue-=shade[:,None]*[.095,.069,.046]
        warm=np.exp(-((abs(x)-.657)/.28)**2-((h+.37)/.213)**2)
        hue-=warm[:,None]*np.array([.022,.055,.032])
        # Preserve skin continuity through the split used for framing.
        lip=v[K['lower_lip']]
        fall=np.exp(-((points[:,1]-lip[1])/(span*.085))**2-(x/.29)**2)
        hue+=fall[:,None]*[-.084,.057,.066]
        m['col']=hue
        if name=='Head':
            cage=q[(v[q,1].min(1)>cutoff-.005)&keep.reshape(-1,4).any(1)]
            idx,loop=np.unique(cage,return_inverse=True)
            # The original unclipped order of each quad remains available
            # for topology inspection, separately from the rendered triangles.
            m['extras']=dict(cageMM=np.round(v[idx]*1000.,3).ravel().tolist(),
                             quads=loop.ravel().tolist())
        parts.append(m)
    return parts


def optics(slot,v,package):
    parts=[]
    for name,stem,img,rough in [
       ('Corneal surface','eyes/high-poly/high-poly','eyes/materials/'+('grey' if slot=='paul' else 'brown')+'_eye.png',.21),
       ('Enamel','teeth/teeth_base/teeth_base','teeth/teeth_base/teeth.png',.343),
       ('Tongue','tongue/tongue01/tongue01','tongue/tongue01/tongue01_diffuse.png',.63),
       ('Lashes','eyelashes/eyelashes01/eyelashes01','eyelashes/eyelashes01/eyelashes01.png',.62)]:
        points,faces,uv=fitted(package,stem,v)
        if name=='Corneal surface':
            # The HM08 high-poly eye has two spheres per orbit. Its small
            # lower-right texture island identifies the transparent layer.
            outer=(uv[:,:,0].min(1)>.875)&(uv[:,:,1].max(1)<.13)
            assert 0<outer.sum()<len(faces)
            lens=split('Corneal lens',points,faces[outer],uv[outer],
                       rough=.05,opacity=.058,double=False,coat=1.,finish=.048)
            parts.append(lens)
            faces=faces[~outer]
            uv=uv[~outer]
            name='Sclera and iris'
        m=split(name,points,faces,uv,texture=package.read(img),rough=rough)
        if name=='Lashes':
            # Retain upper lashes. The dense lower fringe reads like a row
            # of disconnected opaque dots when seen at portrait resolution.
            lower=m['v'][m['f'],1].mean(1)<v[13606:13622,1].mean()-.001
            ids,rev=np.unique(m['f'][~lower],return_inverse=True)
            for k in ['v','uv','n']:m[k]=m[k][ids]
            m['f']=rev.reshape(-1,3)
            m.update(cutoff=.4,rgb=(.55,.42,.32))
        elif name=='Sclera and iris':
            m.update(coat=.39,finish=.079,rgb=(.28,.27,.254) if slot=='paul' else (.56,.557,.515))
            xyz=m['v']
            eye=v[13606:13622].mean(0)
            dx=(abs(xyz[:,0])-v[13606:13614,0].mean())/.013
            dy=(xyz[:,1]-eye[1])/.011
            wet=.90-.43*gl.smooth((dy+.28)/.612)-.16*gl.smooth(abs(dx))
            m['col']=wet[:,None]*np.ones(3)
        elif name=='Enamel':
            m.update(coat=.19,rgb=(.84,.768,.651))
            x,y,z=m['v'].T
            strength=(1.16-.872*gl.smooth(abs(x)/.026))*(.13+.87*gl.smooth((y-v[15010,1]-.001)/.0028))
            m['col']=strength[:,None]*np.ones(3)
        else:m.update(rgb=(.32,.18,.17))
        parts.append(m)
    return parts


def build(slot,dest,looks,test):
    v,q,uv=form(slot)
    # Keep edits on an indexed quad cage with intact helper IDs and UV corners.
    if not test:
        import style
    with zipfile.ZipFile(CORE/'system.zip') as pkg:
        optical=optics(slot,v,pkg)
        for look in looks:
            wardrobe,hidden=wear.cloth(slot,look,v)
            skin=dress_skin(slot,v,q,uv,hidden,pkg)
            hair=[] if test else style.hair(slot,v,wardrobe)
            parts=skin+optical+hair+wardrobe
            path=dest/(LABELS[slot].lower().replace(' ','-')+'-'+look+'.glb')
            assemble(path,parts)
            print(slot,look,len(parts),sum(len(p['f']) for p in parts),path.stat().st_size,flush=True)


if __name__=='__main__':
    path=Path(sys.argv[1])
    path.mkdir(parents=True,exist_ok=True)
    for slot in [k for k in sys.argv[2:] if not k.startswith('--')] or LABELS:
        build(slot,path,['everyday'] if '--one' in sys.argv else ['everyday','suit'],'--test' in sys.argv)
