"""Procedural hair and brows for a fully shaped, upright HM08 body.
Input v is the 19,158 original vertices, including helpers, in meters.
Each trajectory produces a real tapered ribbon, independent of scalp UVs.
"""
from pathlib import Path
import os
import numpy as np
from scipy.spatial import ConvexHull
from scipy.interpolate import CubicSpline, RectBivariateSpline, LinearNDInterpolator
from scipy.ndimage import gaussian_filter

_MASK=Path(os.environ.get('SD_HUMAN_HAIR') or Path(__file__).resolve().parents[2]/'artifacts/approval/BaseHair/fibers.png').resolve()
if _MASK.is_dir():_MASK=_MASK/'fibers.png'
_PI=np.pi
def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1.e-12)

def smooth(t):
    t=np.clip(t,0,1)
    return t*t*(3-2*t)

def dot(a,b):
    return np.sum(a*b,axis=-1,keepdims=True)

def splat(*arrays):
    return np.stack(np.broadcast_arrays(*arrays),axis=-1)

def polar(theta,phi):
    return splat(np.sin(theta)*np.sin(phi),np.cos(theta),np.sin(theta)*np.cos(phi))

def arc(a,b,t):
    angle=np.arccos(np.clip(dot(a,b),-.99999,.99999))
    return unit(a*np.sin((1-t)*angle)+b*np.sin(t*angle))

# Short, medium, and long tones in linear light.
_PALETTE={'paul':(.224,.126,.056),'maria':(.044,.0144,.0068),
          'luke':(.056,.023,.011),'luna':(.143,.063,.024),'lyla':(.143,.063,.024)}

class Groom:
    def __init__(self,slot,v):
        self.slot=slot
        self.rng=np.random.default_rng(dict(luke=1809,paul=766,maria=364,luna=165,lyla=590)[slot])
        eyes=v[13606:13622].reshape(2,8,3).mean(1)
        self.center=eyes.mean(0)
        self.scale=np.ptp(eyes[:,0])
        assert .03<self.scale<.11
        self.color=np.array(_PALETTE[slot])
        self.p=(v[:13380]-self.center)/self.scale
        x,y,z=self.p.T
        # Fit a radial surface to the actual cranial envelope. Nose, ears,
        # jaw, lashes and mouth must not affect the projected hairline.
        front=z[(y>.40)&(y<.98)&(abs(x)<.38)].max()
        back=z[(y>.1)&(y<1.12)].min()
        width=abs(x[(y>.34)&(y<.98)]).max()
        self.o=np.array([0.,.302,(front+back)/2])
        self.r=np.array([width,y.max()-.302,(front-back)/2])
        self.face=front
        pt=(self.p-self.o)/self.r
        ok=(y>-1.44)&~((y<.25)&(abs(x)>.93*width)&(abs(z-self.o[2])<.72))
        ok&=~((y<.1)&(z>front-.17))
        hull=ConvexHull(pt[ok])
        plane=hull.equations
        # Divide into small slabs to keep peak memory bounded. Values
        # are reciprocal support planes and can be sampled at any azimuth.
        az=np.linspace(-_PI,_PI,181)
        elev=np.linspace(0,_PI,111)
        rays=polar(elev[:,None],az[None,:]).reshape(-1,3)
        eq=plane[:,:3]/(-plane[:,3:4])
        rad=np.concatenate([1./(a@eq.T).max(1) for a in np.array_split(rays,26)])
        rad=gaussian_filter(rad.reshape(len(elev),len(az)),(.82,1.04),mode=('nearest','wrap'))
        rad[:,[0,-1]]=rad[:,[0,-1]].mean(1,keepdims=True)
        self.spline=RectBivariateSpline(elev,az,rad)
        self.blocks=[]

    def scalp(self,d):
        phi=np.arctan2(d[...,0],d[...,2])
        th=np.arccos(np.clip(d[...,1],-1,1))
        radius=self.spline.ev(th,phi)[...,None]
        return self.o+self.r*d*radius,unit(d/self.r)

    def line(self,phi):
        # Temporal points curve over the ear before dropping behind it.
        u=np.abs(phi)
        front={'paul':1.09,'luke':1.118,'maria':1.086,'luna':1.024,'lyla':1.024}[self.slot]
        depth=.095 if self.slot=='paul' else .046
        angle=np.interp(u,[0,.22,.42,.62,.76,.944,1.08,1.185,1.315,1.435,1.585,1.725,1.88,2.05,2.31,2.73,_PI],
              [front+.021,front,front+.01,front+.045,front+.083,1.31,1.44,1.621,1.78+depth,1.667,1.585,1.65,1.846,2.125,2.29,2.406,2.45])
        edge=smooth((1.27-u)/.57)
        wave=.068*np.sin(5.47*phi+.37)+.036*np.sin(13.*phi)+.033*np.sin(19.1*phi+.13)
        if self.slot=='luke':
            angle=angle-.089*smooth((u-.86)/.457)+.092*edge
        noise=.022*np.sin(13*phi+.27)+.017*np.sin(6*phi+.33)+.011*np.sin(29*phi)
        if self.slot=='luke':
            return angle+noise+edge*wave
        # A shallow, lateral change of direction at the forehead instead of
        # the deep V suited to the uneven short fringe. The guide's free tips
        # cross the part while the roots still touch the fitted skin.
        lift=.049*np.exp(-((phi-.093)/.218)**2)
        line=angle+noise*(1.-.62*edge)+.176*edge*wave-lift
        if self.slot=='maria':line+=.023*np.sin(3.08*phi-.32)*edge
        return line

    def ribbons(self,P,N,width,hue,tip=.075,root=.73,twist=.20):
        # One continuous indexed strip per hair. UV +U is the actual tangent.
        count,steps=P.shape[:2]
        u=np.linspace(0,1,steps)[None,:,None]
        run=unit(np.gradient(P,axis=1))
        side=unit(np.cross(run,N))
        normal=unit(np.cross(side,run))
        phase=self.rng.uniform(-_PI,_PI,(count,1,1))
        tilt=twist*np.sin(phase+4.26*u+.51*np.sin(5*u))
        cross=unit(side+tilt*normal)
        half=width*(root+(1.-root)*smooth(u/.15))*(1.-(1.-tip)*u**2.16)
        w=cross*half
        xyz=np.stack([P-w,P+w],axis=2).reshape(-1,3)
        normal=unit(np.cross(cross,run))
        normal=unit(np.stack([normal-.225*cross,normal+.225*cross],axis=2)).reshape(-1,3)
        value=(.733+.33*smooth(u/.29))*(1.+.104*np.sin(phase+u*4.7))
        val=value*hue
        rgb=np.stack([val*.90,val*1.065],axis=2).reshape(-1,3)
        self.blocks.append((xyz,normal,np.repeat(run.reshape(-1,3),2,axis=0),rgb,count,steps))

    def flush(self,name,rough):
        pos=[];ns=[];col=[];uv=[];ts=[];fs=[]
        start=0
        for xyz,n,run,rgb,count,steps in self.blocks:
            pos.append(xyz*self.scale+self.center)
            ns.append(n)
            col.append(np.clip(rgb,.001,.776))
            ts.append(np.column_stack((run,-np.ones(len(xyz)))))
            u=np.tile(np.repeat(np.linspace(0.,1.,steps),2),count)
            uv.append(np.column_stack((u,np.arange(len(u))%2)))
            i=(start+2*np.arange(count*steps).reshape(count,steps)[:,:-1]).ravel()
            fs.append(np.column_stack((i,i+1,i+2,i+1,i+3,i+2)).reshape(-1,3))
            start+=len(xyz)
        self.blocks.clear()
        def pack(a):return np.concatenate(a).astype(np.float32)
        return dict(name=name,v=pack(pos),n=pack(ns),col=pack(col),uv=pack(uv),
            tangent=pack(ts),f=np.concatenate(fs).astype(np.int32),rough=rough,
            texture=str(_MASK),cutoff=.29)

    def coat(self):
        rng=self.rng
        slot=self.slot
        sweep={'paul':-.39,'luke':.22,'maria':.202,'luna':.03,'lyla':0.}[slot]
        meet={'paul':-.20,'luke':-.11,'maria':-.075,'luna':-.59,'lyla':-.40}[slot]
        knot=unit(np.array([sweep,1.,meet]))
        self.knot=knot
        # Overlapping layers from the hairline to the whorl. The lowest
        # layer is a dense set of separate broad locks, never a closed shell.
        for layer,qty,steps in [(0,842,16),(1,936,15),(2,1092,13),(3,476,8)]:
            u=np.linspace(0,1,steps)[None,:,None]
            shape=(qty,1,1)
            phi=(-_PI+(np.arange(qty)[:,None,None]+.45*layer+rng.uniform(-.22,.22,shape))*2*_PI/qty)
            initial=self.line(phi)
            front=smooth((1.72-abs(phi))/1.15)
            line=initial+rng.normal(0,[.021,.043,.055,.049][layer],shape)
            # Hairline wisps taper outward; a flyaway follows the same
            # physical curve as the supporting lock with a higher free end.
            if layer==0:t=u*1.012
            if layer==1:t=-.026+u*rng.uniform(.946,1.031,shape)
            if layer==2:t=1.01-u*rng.uniform(.604,1.047,shape)
            if layer==3:t=.164-u*rng.uniform(.15,.231,shape)
            flow=(.19 if slot=='paul' else -.124 if slot=='luke' else -.085 if slot=='maria' else .043)
            bend=(flow+.062*np.sin(4*phi+.5)+.013*np.sin(17*phi))*np.sin(_PI*t)
            if slot!='luke':
                bias=.153 if slot=='paul' else -.219 if slot=='maria' else -.117
                bend+=bias*front*np.sin(4.78*t)*(1.-t)
                if layer==2:
                    bend+=.053*front*np.sin(6.37*t+phi*2.1)*u
            if layer>0:bend+=rng.normal(0,.028,shape)*np.sin(t*4.26)
            if layer==3:bend+=rng.uniform(-.06,.06,shape)*u*u
            root=polar(line[...,0],(phi+bend)[...,0])
            direction=arc(root,knot,t)
            target,n=self.scalp(direction)
            lock=.018*np.sin(15*phi+4*t)+.010*np.sin(29*phi-3*t)
            cap=[.058,.097,.109,.027][layer]
            crown=cap+lock+rng.uniform(.0,[.015,.036,.065,.023][layer],shape)
            crown+=front*({'paul':.109,'luke':.079,'maria':.097,'luna':.018,'lyla':.022}[slot])*np.sin(2.92*t).clip(0,1)
            if layer<2:
                lift=-.013+(crown+.013)*smooth((t+.012)/.164)
                lift*=1.-.36*smooth((t-.75)/.26)
            elif layer==2:
                lift=(crown+.055*np.sin(_PI*u))*smooth((t+.07)/.33)*smooth(u/.21)
                lift+=rng.uniform(.003,.029,shape)*u**4-.007*(1-u)**3
            else:
                lift=-.014+.061*np.sin(u*2.74)+.021*u
            if layer==2:
                lift+=(rng.random(shape)<.13)*rng.uniform(.031,.115,shape)*np.sin(u*_PI)
            # Feather the dense layer at its entry, leaving the finer baby
            # hairs in front. Use an even whorl height to avoid a spiked tip.
            lift=lift*(1.-.38*smooth((t-.813)/.19))
            if slot=='luke':
                lift*=.47+.53*smooth((target[:,:,1,None]-.29)/.78)
            p=target+n*lift
            width=rng.uniform(*[(.0104,.0164),(.0058,.0109),(.00205,.0067),(.0011,.0032)][layer],shape)
            tone=self.color*rng.lognormal(-.023,.247,shape)*[.597,.949,1.164,.981][layer]
            tone*=1.+.166*np.sin(18*phi+1.8)+.086*np.cos(9*phi-.41)
            edge=smooth((t+.042)/(.196+.093*front))
            if layer<2:
                width=width*(.128+.872*edge)
                tone=tone+(.036+.052*front)*(1.-edge)*np.array([1.,.58,.34])
            self.ribbons(p,n,width,tone,tip=[.26,.068,.042,.041][layer])

    def fringe(self):
        slot=self.slot
        rng=self.rng
        if slot=='maria':return
        if slot=='luke':
            # Varied length forelocks sweep to the left in wavy sections.
            # Negative and positive azimuth are viewer left and right.
            locks=[(-.37,-1.03,1.267),(-.29,-.816,1.21),(-.162,-.665,1.365),
                   (-.088,-.539,1.28),(-.021,-.406,1.404),(.065,-.477,1.344),
                   (.12,-.214,1.356),(.201,-.095,1.474),(.224,.04,1.358),
                   (.267,.125,1.276),(.308,.245,1.431),(.355,.397,1.37),
                   (.416,.562,1.243),(.49,.741,1.32),(.572,.89,1.29)]
            locks.extend([(-.24,-1.081,1.323),(-.117,-.874,1.312),(.114,-.727,1.343),
                          (.192,-.592,1.374),(.278,-.321,1.287),(.319,-.231,1.435),
                          (.406,-.089,1.283),(.473,.28,1.369),(.461,.582,1.321),(.492,.89,1.367)])
            qty=66
        elif slot=='paul':
            locks=[(-.98,-.481,.61),(-.837,-.225,.662),(-.772,.055,.548),
                   (-.643,.209,.527),(-.537,.301,.562),(-.354,.536,.51),
                   (-.20,.76,.66),(-.06,.93,.628),(.006,1.12,.736),
                   (.072,1.26,.842),(.271,1.531,.798),(.493,1.706,.94),
                   (.661,1.785,1.014)]
            qty=49
        else:
            locks=[(-.10,-.984,1.293),(.049,-.862,1.19),(.092,-.755,1.241),
                   (.20,-.592,1.22),(.323,-.378,1.168),(.394,-.208,1.13),
                   (.478,.007,1.172),(.48,.238,1.096),(.529,.814,1.258),
                   (.612,1.076,1.321)]
            qty=38
        for j,(start,end,low) in enumerate(locks):
            shape=(qty,1,1)
            u=np.linspace(0.,1.,13)[None,:,None]
            if slot=='paul':
                a=self.line(np.asarray(start))-.085
                offset=.069
                lift=.142+.121*np.sin(2.67*u)
                # Tuck the back end into the denser comb.
                lift=lift*(1-.834*smooth((u-.54)/.40))
            else:
                a=(.448+.105*np.sin(1.73*j)) if slot=='luke' else .642
                offset=.147*np.sin(j*1.6)+.056 if slot=='luke' else .082
                lift=.149+.171*np.sin(_PI*u)+.047*np.cos(j*2.4) if slot=='luke' else .109+.095*np.sin(_PI*u)
                lift=lift*(1-.54*smooth((u-.65)/.37))
            jitter=rng.normal(0,.052,shape)
            theta=a+(low-a+rng.normal(0,.032,shape))*u
            if slot!='paul':theta=theta.clip(0.,1.478)
            phi=start+(end-start)*u+offset*np.sin(3.65*u)
            if slot=='luke':
                phi+=.127*np.sin(4.17*u)*np.cos(1.73*j)+.101*np.sin(5.11*u+1.5*j)
                theta+=.052*np.sin(8*u+2.46*j)
            if slot=='paul':phi-=.232*u
            phi=phi+jitter*(1.64-1.12*u)+rng.normal(0,.028,shape)*u**4
            if slot=='paul':theta=theta+.061*np.sin(6*u+j*.38)
            else:theta+=.033*np.sin(4.1*u+j*.7)*np.sin(_PI*u)
            p,n=self.scalp(polar(theta[...,0],phi[...,0]))
            halo=(rng.random(shape)<.093)*rng.uniform(.012,.081,shape)*np.sin(_PI*u)
            height=(lift+.027*np.sin(6*u+2.3*j)+rng.normal(0,.022,shape)+halo)*smooth(u/.249)
            height-=.017*(1-u)**4
            if slot=='paul':height*=1.-.22*smooth((u-.37)/.42)
            width=rng.uniform(.00229,.00851,shape) if slot=='luke' else rng.uniform(.00169,.00674,shape)
            tone=self.color*rng.lognormal(.053,.26,shape)*rng.uniform(.715,1.31)
            self.ribbons(p+n*height,n,width,tone,tip=.045)

    def tail(self,sign):
        """A bounded circular knot and a bundle of separately released fibers."""
        rng=self.rng
        pair=sign!=0
        if pair:
            target=unit(np.array([sign*.763,.387,-.54]))
            hue=(.308,.026,.062)
            knot=np.array([sign*.191,.063,-.104])
            total=531
            ring=.128
        else:
            target=self.knot
            hue=(.419,.046,.102)
            knot=np.array([.012,.182,-.116])
            total=773
            ring=.144
        anchor,n=self.scalp(target[None,:])
        root=anchor[0]+n[0]*.044
        axis=unit(knot)
        W=unit(np.cross(axis,[0.,1.,0.]))
        V=unit(np.cross(axis,W))
        if pair:
            # Hair combed from a central part to the tie on its own side.
            qty=298
            u=np.linspace(0.,1.,14)[None,:,None]
            phi=np.linspace(-1.282,.931,qty)[:,None,None]+rng.normal(0,.021,(qty,1,1))
            part=unit(splat(np.full_like(phi[...,0],.016*sign),np.cos(phi[...,0]),np.sin(phi[...,0])))
            through=arc(part,target,u)
            p,n=self.scalp(through)
            w=.093*np.sin(2.9*u)+.022*u
            puff=rng.normal(0.,.016,(qty,1,1))
            p+=n*(w+.057+puff)
            taper=smooth((u-.83)/.17)
            incoming=root[None,None,:]+W*.079*np.sin(phi*3)+V*.08*np.cos(phi*3)
            p+=taper*(incoming-p)
            self.ribbons(p,n,rng.uniform(.0024,.0082,(qty,1,1)),self.color*rng.lognormal(.012,.21,(qty,1,1)))
        # Circular cross-section transported along a clamped ponytail guide.
        if pair:
            side=float(sign)
            path=np.array([[0.,0.,0.],knot,[side*.408,.207,-.223],
                        [side*.708,.15,-.263],[side*.879,-.158,-.291],
                        [side*.96,-.752,-.305],[side*.922,-1.403,-.192],
                        [side*.803,-1.929,-.031],[side*.868,-2.303,.109]])
            path[:,1]*=1+.015*sign
            widths=[.121,.09,.16,.24,.289,.255,.212,.126,.072]
        else:
            path=np.array([[0.,0.,0.],knot,[.083,.478,-.379],[.219,.601,-.835],
                        [.422,.435,-1.181],[.571,.032,-1.372],[.661,-.628,-1.413],
                        [.747,-1.237,-1.345],[.681,-1.728,-1.309]])
            widths=[.147,.11,.184,.331,.396,.373,.277,.219,.137]
        knots=np.array([0,.072,.181,.311,.45,.608,.766,.89,1.])
        path[:,0]+=root[0];path[:,1]+=root[1];path[:,2]+=root[2]
        spline=CubicSpline(knots,path,axis=0)
        u=np.linspace(0,1,22)[None,:]
        phase=rng.uniform(0,2*_PI,(total,1))
        length=rng.normal(.984,.044,(total,1)).clip(.864,1.09)
        t=u+(length-1.)*u**2
        tangent=unit(spline(t,1))
        aux=np.array([0.,0.,1.]) if pair else np.array([1.,0.,0.])
        radial=unit(np.cross(tangent,aux));orth=unit(np.cross(tangent,radial))
        radius=np.interp(t,knots,widths)
        radius*=np.sqrt(rng.uniform(.053,1.,(total,1)))
        radius+=(rng.random((total,1))<.096)*np.sin(t*_PI)**2*rng.uniform(.035,.112,(total,1))
        angle=phase+.45*np.sin(5.1*t+phase*1.8)+.69*t
        outward=radial*np.sin(angle)[...,None]+orth*np.cos(angle)[...,None]
        p=spline(t)+outward*radius[...,None]
        p[:,:,0]+=.048*np.sin(9*t+phase*5)*smooth((t-.11)/.27)
        p[:,:,2]+=.053*np.sin(8*t+3*phase)*smooth((t-.14)/.36)
        tone=self.color*rng.lognormal(-.054,.27,(total,1,1))
        self.ribbons(p,outward,rng.uniform(.0022,.0087,(total,1,1)),tone,tip=.043)
        # A close elastic fits around the actual cross section at the knot.
        t0=.066
        a=unit(spline(t0,1))
        radial=unit(np.cross(a,aux));orth=unit(np.cross(a,radial))
        q,r=np.mgrid[0:30,0:10]
        angle=2*_PI*q/30
        phi=2*_PI*r/10
        R=radial*np.cos(angle)[...,None]+orth*np.sin(angle)[...,None]
        normal=R*np.cos(phi)[...,None]+a*np.sin(phi)[...,None]
        band=spline(t0)+R*ring+normal*.041
        i=(10*q+r).ravel()
        j=(10*((q+1)%30)+r).ravel()
        k=(10*q+(r+1)%10).ravel()
        l=(10*((q+1)%30)+(r+1)%10).ravel()
        faces=np.column_stack((i,j,k,j,l,k)).reshape(-1,3)
        return dict(name='Hair ties',v=(band.reshape(-1,3)*self.scale+self.center).astype(np.float32),
                    n=normal.reshape(-1,3).astype(np.float32),f=faces.astype(np.int32),rgb=hue,rough=.64)


    def _garment(self,outfit):
        if not outfit or self.slot!='maria':return
        from scipy.spatial import cKDTree
        tri=[]
        for obj in outfit:
            v=(np.asarray(obj['v'])-self.center)/self.scale
            t=v[np.asarray(obj['f'],dtype=int)]
            if t.shape[1]!=3:continue
            keep=(t[:,:,1].max(1)>-6.5)&(np.abs(t[:,:,0]).min(1)<2.55)&(t[:,:,1].min(1)<-.974)
            if np.any(keep):tri.append(t[keep])
        if not tri:return
        self.garment=np.concatenate(tri)
        self.tree=cKDTree(self.garment[:,:,:2].mean(1))

    def _drape(self,curve,side):
        if not hasattr(self,'tree'):return curve
        from scipy.ndimage import gaussian_filter1d,maximum_filter1d
        # Evaluate the outermost visible surface, including bindings, on a
        # parameter grid sampled twice per segment. Maintain a radial stand-off
        # so a curved guide cannot cut across a narrow raised shoulder seam.
        paths,steps,_=curve.shape
        samples=np.empty((paths,2*steps-1,3),float)
        samples[:,::2]=curve
        samples[:,1::2]=(curve[:,:-1]+curve[:,1:])*.5
        xyz=samples.reshape(-1,3)
        visible=np.flatnonzero(xyz[:,1]<-1.28)
        delta=np.zeros(len(xyz))
        tri=self.garment
        a=tri[:,0];e=tri[:,1]-a;f=tri[:,2]-a
        def cross(x,y):return x[...,0]*y[...,1]-x[...,1]*y[...,0]
        denom=cross(e,f)
        for start in range(0,len(visible),1800):
            idx=visible[start:start+1800]
            q=xyz[idx]
            _,hit=self.tree.query(q[:,:2],k=min(len(tri),60))
            det=denom[hit];det=np.where(abs(det)>1.e-11,det,1.e-11)
            rel=q[:,None,:2]-a[hit,:2]
            u=cross(rel,f[hit])/det
            w=cross(e[hit],rel)/det
            z=(a[hit,2]+e[hit,2]*u+f[hit,2]*w)*side
            depth=np.max(np.where((u>=0)&(w>=0)&(u+w<=1.),z,-999),axis=1)
            delta[idx]=np.maximum(0.,depth-q[:,2]*side+.089)
        delta=delta.reshape(paths,-1)
        # Smooth over knots to avoid collapsing every fiber onto the same plane.
        guide=gaussian_filter1d(maximum_filter1d(delta,3,axis=1),1.17,axis=1)
        guide=np.maximum(guide,delta)
        puff=self.rng.uniform(.024,.186,(paths,1))
        curve[:,:,2]+=side*(guide[:,::2]+puff*smooth(guide[:,::2]/.18))
        curve[:,1:-1]=.086*curve[:,:-2]+.828*curve[:,1:-1]+.086*curve[:,2:]
        return curve

    def curtains(self):
        rng=self.rng
        # Brown hair continuing over both shoulders. The loose sections
        # behind the neck settle along the back instead of ending at the ear.
        for sign in [-1,1]:
            qty=535
            q=(np.arange(qty)[:,None]+rng.uniform(0,1,(qty,1)))/qty
            u=np.linspace(0.,1.,21)[None,:]
            h=u*rng.normal(1.,.032,(qty,1))
            w=smooth((h-.24)/.265)
            spread=.86+.14*np.sin(q*6.92+1.1)
            fall=np.clip((h-.34)/.66,0,1.15)
            az=sign*(1.088+2.115*q)+.042*np.sin(10*u+17*q)
            th=np.minimum(1.806,.584+2.75*h)
            start=unit(splat(.229+q*.014,.79,.636-1.642*q))
            aim=polar(th,az)
            guide=arc(start,aim,smooth(h/.392)[...,None])
            p,n=self.scalp(guide)
            depth=.187+.028*np.sin(37*q+6*u)+rng.normal(0,.039,(qty,1))
            p+=n*((depth+.035*np.sin(4.81*u))*smooth(h/.19))[...,None]
            angle=(1.012+2.166*q)
            width=1.52+.10*np.sin(2.76*fall)+rng.normal(0,.092,(qty,1))
            x=sign*width*np.sin(angle)
            x+=.049*np.sin(12.7*u+q*18)+sign*.158*smooth((fall-.296)/.38)*np.sin(angle)
            y=.398-5.73*fall*spread+rng.normal(0,.136,(qty,1))*fall
            z=-1.37+1.616*np.cos(angle)-1.174*smooth((fall-.164)/.42)
            z+=rng.normal(.0,.083,(qty,1))+.069*np.cos(u*9.87-22*q)
            # Fold around the outside of the shoulder. At the middle back
            # the shoulder blade is shallower than the collar fold.
            z-=.66*smooth((1.87-angle)/.689)*smooth((fall-.33)/.313)
            z+=.481*smooth((fall-.63)/.35)
            end=splat(x,y,z)
            ext=unit(splat(sign*np.sin(angle),.115*np.sin(3.*fall),np.cos(angle)))
            p=p*(1-w[...,None])+end*w[...,None]
            n=unit(n*(1-w[...,None])+ext*w[...,None])
            shade=self.color*(1+.224*np.sin(q[...,None]*59))*rng.lognormal(-.173,.241,(qty,1,1))
            p=self._drape(p,-1.)
            self.ribbons(p,n,rng.uniform(.0053,.0143,(qty,1,1)),shade,tip=.107)
        # One longer section follows the cheek, shoulder and chest.
        total=617
        q=rng.uniform(-1,1,(total,1))
        u=np.linspace(0.,1.,23)[None,:]
        knots=[0,.109,.21,.322,.478,.634,.776,.889,1.]
        center=CubicSpline(knots,[[.182,1.425,-.041],[-.52,1.472,.244],
            [-1.019,.823,.257],[-1.21,.185,.103],[-1.374,-1.077,-.026],
            [-1.388,-2.364,-.042],[-1.529,-3.687,.169],[-1.659,-4.657,.611],
            [-1.717,-5.508,.926]],axis=0)
        u=u+rng.normal(-.006,.024,(total,1))*u**3
        p=center(u)
        breadth=.072+.319*smooth((u-.13)/.39)+.033*np.sin(9*u)
        p[:,:,0]+=breadth*q+.059*np.sin(8.43*u+2.79*q)+rng.normal(0,.033,(total,1))*u
        p[:,:,1]+=.085*np.cos(q*5.12+4*u)*u+.316*np.abs(q)*u**4
        p[:,:,2]+=.145*q-.087*q*q+.095*np.sin(5*u+q*2)+rng.normal(0,.067,(total,1))
        # Keep the parted crown and temple section just clear of the skull.
        d=unit((p-self.o)/self.r)
        surface,n=self.scalp(d)
        gap=dot(p-surface,n)
        taper=(1-smooth((u-.328)/.126))[...,None]
        lift=(.17+.034*np.sin(q*18+4*u))*smooth(u/.113)
        p+=n*(lift[...,None]-gap)*taper
        facing=unit(splat(.76*q-.16,.28*u,np.ones_like(q)))
        n=unit(taper*n+(1.-taper)*facing)
        tone=self.color*(1+.235*np.sin(q[...,None]*26))*rng.lognormal(.019,.284,(total,1,1))
        p=self._drape(p,1.)
        self.ribbons(p,n,rng.uniform(.00282,.0084,(total,1,1)),tone,tip=.055)

    def brows(self):
        # HM08 geometry landmarks, independent of the original UV islands.
        # Deposit short angled hairs on the measured left and right ridges.
        rng=self.rng
        for sign,ids in [(1,[6983,6980,6979,6981,6982,6987]),(-1,[208,205,204,206,207,212])]:
            v=self.p[ids]
            x,y,z=self.p.T
            take=(x*sign>.063)&(x*sign<1.104)&(y>.043)&(y<.68)&(z>-.18)
            take&=z>np.interp(x*sign,v[:,0]*sign,v[:,2])-.067
            surf=LinearNDInterpolator(self.p[take,:2],z[take])
            amount={'paul':198,'maria':189,'luke':162,'luna':138,'lyla':138}[self.slot]
            t=rng.uniform(-.03,.92,(amount,1))
            u=np.linspace(0.,1.,6)[None,:]
            arch=CubicSpline(np.linspace(0,1,len(v)),v)
            end=t+rng.uniform(.101,.215,(amount,1))*(.45+.56*smooth(t/.28))
            length=t+(end-t)*u
            curve=arch(length)
            x=curve[:,:,0]
            taper=.97-.67*smooth((length-.537)/.496)
            brow_depth={'paul':.042,'maria':.033,'luke':.028,'luna':.023,'lyla':.023}[self.slot]
            strand=rng.uniform(-1.,1.,(amount,1))*brow_depth
            raise_y=-.030+.037*np.sin(_PI*length)
            y=curve[:,:,1]+raise_y+(strand+.026*(u-.48)*(1.-t))*taper
            y+=.008*np.sin(_PI*u)-.010*smooth((length-.57)/.284)
            z=surf(x,y)
            z=np.where(np.isfinite(z),z,curve[:,:,2])
            z+=.006+.008*np.sin(2.98*u)-.008*(1.-u)**5
            z+=rng.uniform(-.002,.004,(amount,1))
            axes=unit(splat(x*.93,np.zeros_like(y),np.ones_like(x)))
            base=self.color if self.slot!='paul' else np.array([.097,.046,.021])
            if self.slot in ('lyla','luna'):base=self.color*.654
            tone=(base+.038)*rng.lognormal(-.023,.223,(amount,1,1))
            self.ribbons(splat(x,y,z),axes,rng.uniform(.00114,.00276,(amount,1,1)),tone,tip=.052,twist=.113)

def hair(slot,v,outfit=None):
    groom=Groom(slot.lower(),np.asarray(v,dtype=float))
    groom._garment(outfit)
    groom.coat()
    groom.fringe()
    if groom.slot=='maria':groom.curtains()
    ties=[]
    if groom.slot=='luna':ties.append(groom.tail(0))
    if groom.slot=='lyla':ties.extend([groom.tail(-1),groom.tail(1)])
    fibers=groom.flush('Combed fibers',.49)
    groom.brows()
    return [fibers,groom.flush('Brow fibers',.625),*ties]
