# Six pictures of the night sky, from a CC0 moonrise (Poly Haven), with a clean moon and stars.
import numpy as np, cv2, sys
O='/home/claude/story/out/'; N=1024
src=cv2.imread('/home/claude/ph/hdris/qwantani_moonrise_puresky.hdr',cv2.IMREAD_UNCHANGED)[...,::-1].astype(np.float32); h,w=src.shape[:2]
MOON=np.array([.86,.30,-.41]); MOON/=np.linalg.norm(MOON)       # toward the moon, game axes
src=np.minimum(src,30); az=36.0
faces={'px':(( 1,0,0),(0,1,0)),'nx':((-1,0,0),(0,1,0)),'py':((0,1,0),(0,0,-1)),'ny':((0,-1,0),(0,0,1)),'pz':((0,0,1),(0,1,0)),'nz':((0,0,-1),(0,1,0))}
rng=np.random.default_rng(12); st=rng.normal(size=(5200,3)); st/=np.linalg.norm(st,axis=1,keepdims=True); st[:,1]=np.abs(st[:,1]); mag=rng.pareto(1.9,len(st))*.5+.12; tint=1+rng.normal(0,.10,(len(st),3))*np.array([1,.3,1])
moonaz=np.degrees(np.arctan2(MOON[2],MOON[0]))
for n,(fw,up) in faces.items():
    fw=np.array(fw,float); up=np.array(up,float); rt=np.cross(up,fw)                 # left-handed: right = up x forward
    s=(np.arange(N)+.5)/N*2-1; X,Y=np.meshgrid(s,-s); d=fw+X[...,None]*rt+Y[...,None]*up; d/=np.linalg.norm(d,axis=-1,keepdims=True)
    # the picture's own moon sits at 36 degrees clockwise from its middle, 14 up; ours a little higher
    a=np.degrees(np.arctan2(d[...,2],d[...,0]))-moonaz; el=np.degrees(np.arcsin(np.clip(d[...,1],-1,1)))
    u=((-a+az)/360+.5)%1*w-.5; v=np.clip((90-np.maximum(el*.93-1.0,-1.5))/180*h-.5,0,h-1)
    c=cv2.remap(src,u.astype(np.float32),v.astype(np.float32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_WRAP)
    l=c@np.array([.2,.7,.1],np.float32); c=(c*.55+l[...,None]*.45)*np.array([.46,.66,1.0],np.float32)
    ang=np.degrees(np.arccos(np.clip(d@MOON,-1,1)))
    k=c/(1+.9*(c@np.array([.2,.7,.1],np.float32))[...,None])*.105*np.array([.80,.95,1.12]); k*=np.clip(1.12-.0050*np.maximum(el,0),.55,1.2)[...,None]*np.clip(1+(el+1)/14,.30,1)[...,None]        # night exposure
    k+=np.exp(-(ang/9)**1.1)[...,None]*np.array([.10,.13,.18]); k+=np.exp(-(ang/2.6)**1.4)[...,None]*np.array([.30,.33,.36])
    stars=np.zeros_like(k)
    p=st@np.stack([rt,up,fw],1); ok=p[:,2]>.3; px=(p[ok,0]/p[ok,2]+1)/2*N; py=(1-p[ok,1]/p[ok,2])/2*N
    for x,y,m,t in zip(px,py,mag[ok],tint[ok]):
        xi,yi=int(x),int(y)
        if 1<=xi<N-2 and 1<=yi<N-2:
            fx,fy=x-xi,y-yi; b=min(m,2.6)*.16
            for dx,wx in ((0,1-fx),(1,fx)):
                for dy,wy in ((0,1-fy),(1,fy)): stars[yi+dy,xi+dx]+=b*wx*wy*t
    k+=stars*np.clip((ang-6)/20,0,1)[...,None]*np.clip(el/14,0,1)[...,None]
    # the moon itself: a disc with soft seas
    disc=np.clip((1.05-ang)/.05,0,1); rx=np.cross(np.array([0,1,0]),MOON); rx/=np.linalg.norm(rx); ry=np.cross(MOON,rx); mx,my=np.degrees(d@rx),np.degrees(d@ry); sea=.80+.10*np.sin(mx*5.1+1.3)*np.cos(my*4.3+.4)+.10*np.sin(mx*9.2+my*7.7)
    k=k*(1-disc[...,None])+disc[...,None]*sea[...,None]*np.array([2.6,2.55,2.4])
    k+=rng.normal(0,.0016,k.shape)
    e=np.clip(k/3.0,0,1); e=np.where(e<=.0031308,e*12.92,1.055*e**(1/2.4)-.055); cv2.imwrite(O+f'sky_{n}.png',(e*255+.5).astype(np.uint8)[...,::-1])
print('moon',MOON.round(3))
