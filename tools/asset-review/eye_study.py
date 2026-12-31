"""Photo 5 only. Rebuild the anterior eye and soften the posed lower face."""
import numpy as np
from scipy.interpolate import LinearNDInterpolator, CubicSpline
from pathlib import Path
from zipfile import ZipFile
import sys
import human_review as h
from features import ARCS
import groom as g
from quad_io import assemble,vertex_normals
import style
import wear


def expression(v):
    # Couple cheek and lid compression to the lifted corner. Make the
    # two sides differ slightly and reduce lower lip projection.
    o=v[13606:13622].mean(0)
    x,y,z=((v-o)*1000).T
    def patch(cx,cy,w,dy):
        return np.exp(-((abs(x)-cx)/w)**2-((y-cy)/dy)**2)*g.smooth((z+2)/15)
    right=np.tanh(x/16)
    cheek=patch(32,-19,16,14)*(1-.147*right)
    lower=patch(26,-6,11,4.2)
    corner=patch(19,-53,11,8)
    delta=np.zeros_like(v)
    delta[:,0]+=right*(cheek*1.16+corner*.87)
    delta[:,1]+=.21*lower+1.62*cheek+(.19-.72*right)*corner
    delta[:,2]+=cheek*1.54+.24*lower-.55*corner
    lip=patch(0,-63,15,6)
    delta[:,2]-=lip*1.21
    delta[:,1]+=.76*lip-.52*patch(0,-53,16,4)
    jaw=patch(0,-78,28,13)
    delta[:,1]+=3.93*jaw
    delta[:,0]+=right*1.62*patch(41,-21,11,22)
    delta[:,1]+=.64*patch(31,-13,16,9)
    delta[:,2]-=1.37*patch(4,-27,14,10)
    # Open the central smile just enough to separate teeth from the wet lip.
    delta[:,1]+=.72*patch(1,-53,19,4)-1.45*patch(1,-60,18,3.1)
    delta[:,0]+=1.086*right*patch(20,-54,11,9)
    delta[:,1]+=.59*patch(4,-59,44,22)
    delta[:,2]+=.36*patch(16,-45,11,10)
    delta[:,0]+=1.27*patch(41,-54,16,24)*right
    delta[:,1]-=1.29*patch(27,15,16,8)
    delta[:,2]-=.55*patch(0,-26,8,17)
    delta[:,1]+=.66*patch(24,4,11,3)
    delta[:,1]-=.97*patch(27,-4,12,3.2)
    v+=delta*.001
    # Bring lower teeth out of occlusion without touching either lip.
    v[14992:15060,1]+=.0011
    v[15060:15128,2]+=.0035
    v[15060:15128,1]-=.00032


def iris(optical,v):
    old=next(p for p in optical if p['name']=='Sclera and iris')
    # Use the underlying eye surface as a support for a shallow anterior
    # insert. The sclera is retained and moved clear of the pigmented area.
    side=old['v']
    ox=np.abs(side[:,0])-.0264
    oy=side[:,1]-1.01966
    d=np.hypot(ox,oy)
    depth=side[:,2]
    front=depth>.102
    support=LinearNDInterpolator(np.c_[ox[front],oy[front]],depth[front])
    side[:,2]-=.0017*g.smooth((.0089-d)/.0025)*front
    old['col']=(.35+.53*g.smooth((.004-oy)/.007))[:,None]*np.array([.244,.212,.186])
    old.pop('texture')
    old.pop('uv')
    old.pop('rgb')
    old.pop('coat')
    old['rough']=.477
    verts=[];colors=[];faces=[]
    n=144
    rng=np.random.default_rng(843)
    for sign in (-1,1):
        a=2*np.pi*np.arange(n)/n
        spoke=np.sin(a*33)*.29+np.sin(a*17)*.23+rng.uniform(-.26,.37,n)
        # Inner collarette, iris crypts and slightly irregular limbal border.
        radii=np.r_[.00001,.00155,.00232,.00248,np.linspace(.00258,.00521,12),.00544,.00576,.00603,.00629,.00669,.00728]
        for k,r in enumerate(radii):
            theta=a+.026*np.cos(r*1234+3*a)
            rr=r*(1+spoke*.018)
            x=rr*np.cos(theta)+.00119
            y=rr*np.sin(theta)-.00012
            z=support(x,y)+.00012-.00044*(1-g.smooth((rr-.00224)/.0038))
            assert np.isfinite(z).all()
            pos=np.c_[sign*(x+.0264),y+1.01966,z]
            base=g.smooth((rr-.00234)/.0003)
            ring=g.smooth((.00572-rr)/.00068)
            sclera=g.smooth((rr-.00554)/.00064)
            pigment=(.59+.50*spoke+.15*np.cos(7*a+r*4310)+rng.random(n)*.182)
            hue=np.array([.068,.028,.012])*pigment[:,None]
            hue*=((1-.46*g.smooth((y+.001)/.004))*base*ring)[:,None]
            hue+=np.array([.003,.002,.002])+(base*.012)[:,None]
            rgb=hue*(1-sclera[:,None])+sclera[:,None]*np.array([.208,.19,.17])
            offset=len(verts)*n
            if k:
                i=np.arange(n)+offset
                j=(i-offset+1)%n+offset
                t=np.vstack([np.stack([i-n,i,j],1),np.stack([i-n,j,j-n],1)])
                faces.append(t if sign>0 else t[:,::-1])
            verts.append(pos);colors.append(rgb)
    optical.append(dict(name='Iris fibers',v=np.vstack(verts),col=np.vstack(colors),
                        f=np.vstack(faces),rough=.565))
    # The reflective outer shell is separate from both sclera and iris.
    lens=next(p for p in optical if p['name']=='Corneal lens')
    lens.update(opacity=.037,rough=.032)


def lashes(v):
    # Individual tapered arcs rooted along the upper lid instead of a
    # patterned lash texture. Keep the medial corner almost bare.
    rng=np.random.default_rng(421)
    points=[];faces=[]
    for label,sign in (('r',-1),('l',1)):
        root=v[ARCS[label+'_upper_lid']]
        path=CubicSpline(np.linspace(0,1,len(root)),root)
        for i,j in enumerate(np.linspace(.136,.978,74)):
            t=j+rng.uniform(-.004,.004)
            p=path(t)
            length=.0033*(.47+.43*np.sin(t*2.43))*rng.uniform(.71,1.15)
            slope=rng.uniform(-.14,.29)
            dr=rng.uniform(-.12,.14)+.48*t
            width=rng.uniform(.000046,.000084)
            start=len(points)
            for k,q in enumerate(np.linspace(0,1,4)):
                center=p+[sign*length*q*dr,length*(slope*q+.58*q*q)-.00008,length*q+.00018]
                for s in [-1,1]:points.append(center+[s*width*(1-.96*q),0,0])
                if k:
                    a=start+k*2
                    faces.extend([[a-2,a-1,a],[a-1,a+1,a]])
    return dict(name='Lash arcs',v=np.asarray(points),f=np.asarray(faces),rgb=(.058,.029,.019),rough=.68)


def run(dest,look):
    v,q,u=h.form('luke')
    expression(v)
    with ZipFile(h.CORE/'system.zip') as pkg:
        clothes,hidden=wear.cloth('luke',look,v)
        skin=h.dress_skin('luke',v,q,u,hidden,pkg)
        for m in skin:
            p=m['v']
            hue=m['col']
            x,y,z=((p-v[13606:13622].mean(0))*1000).T
            cheek=np.exp(-((abs(x)-31)/17)**2-((y+19)/11)**2)
            hue*=np.array([.995,.937,.889])
            hue+=cheek[:,None]*[.027,-.056,-.04]
            hue-=np.exp(-((abs(x)-26)/11)**2-((y-1)/6)**2)[:,None]*[.103,.082,.076]
            m['rough']=.521
        optical=[p for p in h.optics('luke',v,pkg) if p['name']!='Lashes']
        iris(optical,v)
        optical.append(lashes(v))
        for p in optical:
            if p['name']=='Enamel':
                p['rgb']=(.99,.956,.876)
                p['col']=np.minimum(1.,p['col']*1.48)
        hair=style.hair('luke',v,clothes)
        parts=skin+optical+hair+clothes
        dest.mkdir(parents=True,exist_ok=True)
        assemble(dest/('photo-5-'+look+'.glb'),parts)


if __name__=='__main__':
    for look in ('everyday','suit'):run(Path(sys.argv[1]),look)
