# The neighborhood from the air at night. Streets, water and roof positions come from
# OpenStreetMap (ODbL). Buildings are generic; the school, preschool and stores are made up.
import numpy as np, cv2, math, struct, sys
sys.path.insert(0,'/home/claude/story/tools'); import osm
O='/home/claude/story/out/'; rng=np.random.default_rng(21); ways=osm.load()
def enc(x): x=np.clip(x,0,1); return np.where(x<=.0031308,x*12.92,1.055*np.power(x,1/2.4)-.055)
def lin(h): h=h.lstrip('#'); c=np.array([int(h[i:i+2],16)/255 for i in (0,2,4)]); return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4).astype(np.float32)
MOON=np.array([.86,.30,-.41]); MOON/=np.linalg.norm(MOON); NIGHT=np.array([.085,.120,.215],np.float32)*.62; MOONL=np.array([.30,.40,.62],np.float32)*.42
# --- places the story needs
SCHOOL=(150,-118); PRE=(128,-42); SHOPS=(20,-318)
def keepout(x,z,r=0): return (92-r<x<212+r and -178-r<z<-14+r) or (-62-r<x<110+r and -372-r<z<-284+r)
def athome(x,z): return -20<x<13.5 and -12<z<11.5
WIDTH={'primary':10.5,'secondary':10.5,'tertiary':8.5,'residential':7.2,'secondary_link':5,'primary_link':5,'service':4.6,'unclassified':6.5}
class Map:
    def __init__(s,cx,cz,half,n): s.cx,s.cz,s.h,s.n=cx,cz,half,n; s.k=n/(2*half)
    def px(s,p): p=np.asarray(p,float).reshape(-1,2); return np.stack([(p[:,0]-s.cx+s.h)*s.k,(p[:,1]-s.cz+s.h)*s.k],1)
    def poly(s,im,p,v): cv2.fillPoly(im,[np.round(s.px(p)*16).astype(np.int32)],v,cv2.LINE_AA,4)
    def line(s,im,p,w,v): cv2.polylines(im,[np.round(s.px(p)*16).astype(np.int32)],False,v,max(1,int(round(w*s.k))),cv2.LINE_AA,4)
roads=[(t['highway'],p,t) for i,p,t in ways if t.get('highway') in WIDTH and len(p)>1]
water=[p for i,p,t in ways if t.get('natural')=='water' and len(p)>3]; canal=[p for i,p,t in ways if t.get('waterway')=='canal']
# buildings as turned rectangles
homes=[]
for i,p,t in ways:
    if 'building' not in t or len(p)<4: continue
    r=cv2.minAreaRect(np.array(p,np.float32)); (cx,cz),(a,b),ang=r
    if a<4 or b<4 or max(abs(cx),abs(cz))>1500 or keepout(cx,cz,6) or athome(cx,cz): continue
    if a<b: a,b=b,a; ang+=90
    homes.append((cx,cz,a,b,math.radians(ang)))
def along(p,step,off):
    out=[]; acc=step*.4
    for (x0,z0),(x1,z1) in zip(p,p[1:]):
        L=math.hypot(x1-x0,z1-z0)
        while acc<L: t=acc/L; nx,nz=-(z1-z0)/L,(x1-x0)/L; out.append((x0+(x1-x0)*t+nx*off,z0+(z1-z0)*t+nz*off,nx*math.copysign(1,off),nz*math.copysign(1,off))); acc+=step
        acc-=L
    return out
lamps=[]
for k,p,t in roads:
    if k in('residential','tertiary'): lamps+=[(x,z,nx,nz,0) for j,(x,z,nx,nz) in enumerate(along(p,34,5.4))]
    elif k in('primary','secondary'): lamps+=[(x,z,nx,nz,1) for x,z,nx,nz in along(p,42,7.5)]
kept=[]
for l in lamps:
    if all((l[0]-m[0])**2+(l[1]-m[1])**2>19**2 for m in kept[-60:]) and not athome(l[0],l[1]) : kept.append(l)
lamps=kept
for x in range(100,212,26): lamps+=[(x,-168,0,1,2),(x,-96,0,1,2)]
for x in range(-56,110,27): lamps+=[(x,-298,0,1,2),(x,-312,0,-1,2)]
WARM=np.array([1.0,.66,.34],np.float32); COOL=np.array([.92,.95,1.0],np.float32)
def paint(m,fine):
    n=m.n; grass=np.zeros((n,n,3),np.float32); g=lin('#3f5a2c'); noise=cv2.resize(rng.normal(0,1,(n//4,n//4)).astype(np.float32),(n,n),interpolation=cv2.INTER_CUBIC)*.10+cv2.resize(rng.normal(0,1,(n//48,n//48)).astype(np.float32),(n,n),interpolation=cv2.INTER_CUBIC)*.16+rng.normal(0,.09,(n,n)).astype(np.float32); alb=g[None,None]*(1+noise)[...,None]
    mk=lambda:np.zeros((n,n),np.uint8)
    def lay(mask,c,nz=.06): 
        nonlocal alb; a=(mask.astype(np.float32)/255)[...,None]; alb=alb*(1-a)+c[None,None]*(1+rng.normal(0,nz,(n,n)).astype(np.float32))[...,None]*a
    side=mk(); [m.line(side,p,WIDTH[k]+4.6,255) for k,p,t in roads if k in('residential','tertiary')]; gap=mk(); [m.line(gap,p,WIDTH[k]+2.2,255) for k,p,t in roads if k in('residential','tertiary')]; side[gap>0]=0; lay(side,lin('#8d8a82'))
    drive=mk(); 
    for cx,cz,a,b,an in homes:
        # a driveway toward the nearest street
        best=None
        for q in LAMPNEAR(cx,cz): best=q
        if best is not None: m.line(drive,[(cx,cz),best],4.4,255)
    lay(drive,lin('#77726a'))
    lot=mk(); cv2.rectangle(lot,tuple(np.round(m.px([(98,-176)])[0]).astype(int).tolist()),tuple(np.round(m.px([(206,-152)])[0]).astype(int).tolist()),255,-1); a,b_=m.px([(-60,-316)])[0],m.px([(108,-292)])[0]; cv2.rectangle(lot,(int(a[0]),int(a[1])),(int(b_[0]),int(b_[1])),255,-1); m.line(lot,[(100,-90),(206,-90)],9,255); m.line(lot,[(100,-90),(100,-170)],7,255); m.line(lot,[(100,-160),(100,-262)],7,255); m.line(lot,[(20,-292),(20,-268)],9,255); lay(lot,lin('#33353a'))
    road=mk(); [m.line(road,p,WIDTH[k],255) for k,p,t in roads if not (k=='service' and keepout(*p[len(p)//2]))]; lay(road,lin('#2b2d31'),.07)
    if fine:
        mark=mk(); 
        for k,p,t in roads:
            if k in('primary','secondary'):
                for off in (-1.75,1.75):
                    for x,z,nx,nz in along(p,9,abs(off)): s=math.copysign(1,off); q=(x+(-nx+nx*s)*abs(off)*1.0*(0 if s>0 else 1),z+(-nz+nz*s)*abs(off)*(0 if s>0 else 1)); m.line(mark,[(q[0]-nz*1.5,q[1]+nx*1.5),(q[0]+nz*1.5,q[1]-nx*1.5)],.18,255)
        for i in range(17): x=-58+i*9.9; [m.line(mark,[(x+d,-316),(x+d,-311)],.14,255) for d in (0,3.3,6.6)]
        for i in range(26): m.line(mark,[(104+i*3.9,-176),(104+i*3.9,-171)],.14,255)
        lay(mark,lin('#c9c6ba'),0)
    sand=mk(); 
    for p in water: m.line(sand,p+[p[0]],5,255)
    lay(sand,lin('#6f6648'))
    roof=mk(); 
    for cx,cz,a,b,an in homes: c,s=math.cos(an),math.sin(an); m.poly(roof,[(cx+c*u-s*v,cz+s*u+c*v) for u,v in ((-a/2,-b/2),(a/2,-b/2),(a/2,b/2),(-a/2,b/2))],255)
    pool=mk()
    for cx,cz,a,b,an in homes:
        r=np.random.default_rng(int(abs(cx*131+cz*17))%100000)
        if r.random()<.30: c,s=math.cos(an),math.sin(an); q=(b/2+5.5)*(1 if r.random()<.5 else -1); x,z=cx-s*q,cz+c*q; m.poly(pool,[(x+c*u*3.6-s*v*1.9,z+s*u*3.6+c*v*1.9) for u,v in [(math.cos(t),math.sin(t)) for t in np.linspace(0,6.28,18)]],255)
    pool[(road>0)|(roof>0)]=0
    light=np.zeros((n,n,3),np.float32)+NIGHT+MOONL*MOON[1]; occ=cv2.GaussianBlur(roof,(0,0),max(.6,2.2*m.k/2)).astype(np.float32)/255; light*=(1-.55*occ)[...,None]
    def splat(x,z,col,r0,reach,g):
        q=m.px([(x,z)])[0]; R=int(reach*m.k)+1; ix,iy=int(q[0]),int(q[1]); 
        if ix+R<0 or iy+R<0 or ix-R>=n or iy-R>=n: return
        x0,x1,y0,y1=max(0,ix-R),min(n,ix+R),max(0,iy-R),min(n,iy+R); yy,xx=np.mgrid[y0:y1,x0:x1]; d=np.hypot(xx-q[0],yy-q[1])/m.k; f=np.clip(1-d/reach,0,1)**1.5/(1+(d/r0)**2)**1.1; light[y0:y1,x0:x1]+=(f*g)[...,None]*col
    for x,z,nx,nz,k in lamps: splat(x-nx*1.8,z-nz*1.8,WARM if k!=1 else WARM*.55+COOL*.45,6.5 if k!=1 else 9,26 if k!=1 else 34,(2.5,3.2,2.7)[k])
    for cx,cz,a,b,an in homes:
        r=np.random.default_rng(int(abs(cx*77+cz*91))%100000); c,s=math.cos(an),math.sin(an)
        for sg in (-1,1):
            if r.random()<.62: u=(r.random()-.5)*a*.6; splat(cx+c*u-s*sg*(b/2+1.6),cz+s*u+c*sg*(b/2+1.6),WARM,2.6,9,.55*r.uniform(.5,1.4))
    for q in range(12): splat(-52+q*13,-321.5,WARM*.6+COOL*.4,5,15,1.1)
    splat(128,-54,WARM,7,22,1.4); splat(150,-100,WARM*.5+COOL*.5,8,26,1.3)
    out=alb*light; pw=(pool.astype(np.float32)/255)[...,None]; out=out*(1-pw)+pw*np.array([.05,.42,.46],np.float32)*.85
    return out,alb
near_r=[(np.array(p),k) for k,p,t in roads if k in('residential','tertiary')]
pts=np.concatenate([np.array(along(p.tolist(),4,.01))[:,:2] for p,k in near_r if len(along(p.tolist(),4,.01))]) 
def LAMPNEAR(x,z):
    d=((pts-np.array([x,z]))**2).sum(1); i=d.argmin(); return [tuple(pts[i])] if d[i]<34**2 else []
near=Map(75,-85,430,4096); wide=Map(75,-85,1700,2048); RANGE=3.
a,al=paint(near,True); G=1.55; cv2.imwrite(O+'town_near_l.jpg',(enc(a*G/RANGE)*255+.5).astype(np.uint8)[::-1,:,::-1],[1,92]); cv2.imwrite(O+'town_near_c.jpg',(enc(cv2.resize(al,(1024,1024),interpolation=cv2.INTER_AREA))*255+.5).astype(np.uint8)[::-1,:,::-1],[1,85])
b,bl=paint(wide,False); cv2.imwrite(O+'town_wide_l.jpg',(enc(b*G/RANGE)*255+.5).astype(np.uint8)[::-1,:,::-1],[1,92]); cv2.imwrite(O+'town_wide_c.jpg',(enc(cv2.resize(bl,(512,512),interpolation=cv2.INTER_AREA))*255+.5).astype(np.uint8)[::-1,:,::-1],[1,85])
cv2.imwrite('/tmp/near.jpg',(enc(cv2.resize(a,(1400,1400),interpolation=cv2.INTER_AREA)*G)*255).astype(np.uint8)[::-1,:,::-1])
np.savez('/home/claude/story/work/town2d.npz',homes=np.array(homes),lamps=np.array(lamps))
print('homes',len(homes),'lamps',len(lamps),'water',len(water))
# ===================== the parts that stand up ==============================
class Mesh:
    out=None
    def __init__(s): s.v=[];s.n=[];s.u=[];s.f=[]
    def quad(s,a,b,c,d,ua,ub,uc,ud,n=None):
        a,b,c,d=[np.array(q,float) for q in (a,b,c,d)]
        if n is None:
            n=np.cross(b-a,c-a); n=n/max(1e-9,np.linalg.norm(n)); o=s.out
            if o is not None and (n[1]<0 if o=='up' else n@((a+b+c+d)/4-np.array(o))<0): a,b,c,d,ua,ub,uc,ud,n=a,d,c,b,ua,ud,uc,ub,-n
        k=len(s.v); s.v+=[a,b,c,d]; s.n+=[n]*4; s.u+=[ua,ub,uc,ud]; s.f+=[(k,k+1,k+2),(k,k+2,k+3)]
    def tri(s,a,b,c,ua,ub,uc):
        a,b,c=[np.array(q,float) for q in (a,b,c)]; n=np.cross(b-a,c-a); n=n/max(1e-9,np.linalg.norm(n))
        if s.out=='up' and n[1]<0: b,c,ub,uc,n=c,b,uc,ub,-n
        k=len(s.v); s.v+=[a,b,c]; s.n+=[n]*3; s.u+=[ua,ub,uc]; s.f+=[(k,k+1,k+2)]
    def block(s,name): 
        v=np.array(s.v,np.float32);n=np.clip(np.round(np.array(s.n)*127),-127,127).astype(np.int8);u=np.clip(np.round(np.array(s.u)*65535),0,65535).astype('<u2');f=np.array(s.f,'<u4')
        out=[struct.pack('<B',len(name))+name.encode(),struct.pack('<ii',len(v),3),v.astype('<f4').tobytes(),np.concatenate([n,np.zeros((len(n),1),np.int8)],1).tobytes(),u.tobytes(),struct.pack('<i',f.size),f.tobytes(),struct.pack('<i',0),struct.pack('<i',0)]; print('  ',name,'verts',len(v),'tris',len(f)); return b''.join(out)
# --- one sheet for every building: 2048 x 2048. rows of facades, then roofs, then plain paint
A=2048; col=np.zeros((A,A,3),np.float32); lit=np.zeros((A,A,3),np.float32); SW,SH=512,128      # one strip is 16 m of wall
STUCCO=[lin(c) for c in ('#d9cdb6','#cfc3b0','#e0d6c4','#c9b79c','#bfc3bd','#d8c0a0','#c7cfd0','#e4dccd')]
ambient=NIGHT*1.25+MOONL*.30
STRIPS=[]
for s_ in range(48):
    r=np.random.default_rng(900+s_); x0,y0=(s_%4)*SW,(s_//4)*SH; c=STUCCO[s_%8]*(1+r.normal(0,.04)); tile=np.tile(c,(SH,SW,1))*(1+r.normal(0,.03,(SH,SW)))[...,None]; em=np.zeros((SH,SW,3)); hgt=lambda y:int(SH*(1-y/3.0))
    def rect(x,y,w,h,cc,e=None):
        a,b_=int((x-w/2)/16*SW),int((x+w/2)/16*SW); t,d=hgt(y+h/2),hgt(y-h/2); tile[t:d,a:b_]=cc
        if e is not None: em[t:d,a:b_]=e
    kind=s_%4; xs=[2.2,5.6,9.8,13.4]
    if kind==0: rect(4.0,1.15,5.0,2.3,lin('#e9e6de')*.9); [rect(4.0,.45+i*.55,4.9,.03,lin('#a8a49a')) for i in range(4)]; rect(9.2,1.1,1.15,2.2,lin(('#7a2f2a','#2f5a63','#3d4b34')[s_%3])); xs=[12.8]
    for x in xs:
        on_=r.random()<.52; w,h=(1.9,1.35) if r.random()<.7 else (1.2,1.4); rect(x,1.65,w+.24,h+.24,lin('#efeae0')); e=WARM*r.uniform(.8,1.9) if on_ else None
        if on_ and r.random()<.22: e=np.array([.45,.62,1.0])*r.uniform(.6,1.1)
        rect(x,1.65,w,h,lin('#10141a'),e); rect(x,1.65,.05,h,lin('#efeae0')); rect(x,1.65,w,.05,lin('#efeae0'))
        if on_ and r.random()<.5: rect(x,1.65+h*.3,w,h*.38,lin('#d8c8a8'),e*.62)
    y,x=np.mgrid[0:SH,0:SW]; glow=np.zeros((SH,SW))
    if kind==0 or r.random()<.4: px=(7.9 if kind==0 else r.uniform(3,13))/16*SW; glow+=1.4*np.exp(-(((x-px)/26)**2+((y-hgt(2.2))/42)**2)); em[hgt(2.35):hgt(2.1),int(px)-3:int(px)+3]=WARM*2.6
    base=(ambient*(.75+.45*(1-y/SH))[...,None]+WARM*glow[...,None]); col[y0:y0+SH,x0:x0+SW]=tile; lit[y0:y0+SH,x0:x0+SW]=np.maximum(tile*base,em); STRIPS.append((x0,y0))
RY=12*SH; ROOFS=[]                                            # y 1536.. : roofs, three tiles by five slants
for i,c in enumerate(('#a8583c','#7c7f80','#8d6a4e')):
    for j in range(5):
        x0,y0=j*200,RY+i*100; h,w=100,200; y,x=np.mgrid[0:h,0:w]; t=.80+.20*np.cos((x%10-5)/5*1.5)-.22*((y%12)<2); q=lin(c)[None,None]*t[...,None]*(1+rng.normal(0,.05,(h,w)))[...,None]; col[y0:y0+h,x0:x0+w]=q; lit[y0:y0+h,x0:x0+w]=q*(ambient*1.1+MOONL*(j/4)*1.15); ROOFS.append((x0+2,y0+2,w-4,h-4))
PAL={}; 
def swatch(name,c,e=None,i=[0]):
    x0=1040+(i[0]%30)*32; y0=RY+(i[0]//30)*32; i[0]+=1; col[y0:y0+32,x0:x0+32]=lin(c); lit[y0:y0+32,x0:x0+32]=lin(c)*ambient*1.2 if e is None else e; PAL[name]=((x0+16)/A,(y0+16)/A)
for n,c,e in (('pole','#4a4e52',None),('head','#ffffff',WARM*5.5),('headcool','#ffffff',(WARM*.55+COOL*.45)*5.5),('white','#e8e4da',None),('dark','#15181c',None),('bus','#f0b21c',lin('#f0b21c')*.42),('busdark','#1a1a1c',None),('glass','#0c1218',None),('shop','#cbbfa8',lin('#cbbfa8')*.34),('win','#ffffff',(WARM*.45+COOL*.55)*2.3),('winwarm','#ffffff',WARM*1.9),('red','#c8382c',np.array([1.6,.16,.10])),('green','#2f9a5a',np.array([.12,1.1,.42])),('blue','#2f62c8',np.array([.14,.42,1.7])),('yellow','#f0c02c',np.array([1.6,1.0,.14])),('pink','#e86aa0',np.array([1.6,.36,.80])),('brick','#a8553e',lin('#a8553e')*.30),('teal','#3aa89a',lin('#3aa89a')*.42),('swing','#d8553e',lin('#d8553e')*.6),('chain','#8a9094',lin('#8a9094')*.4),('mulch','#5a4030',lin('#5a4030')*.35),('car1','#8a1f1c',None),('car2','#c9ccd0',None),('car3','#2a3a5a',None),('car4','#3a3d40',None),('tail','#ff2010',np.array([2.6,.10,.04])),('fence','#e6e2d6',lin('#e6e2d6')*.35)): swatch(n,c,e)
H_=Mesh()
def P2(cx,cz,an,u,v,y): c,s=math.cos(an),math.sin(an); return (cx+c*u-s*v,y,cz+s*u+c*v)
def uvr(R,a,b): x0,y0,w,h=R; return ((x0+a*w)/A,(y0+b*h)/A)
def boxm(M,cx,cy,cz,w,h,d,paint,an=0.0,top=None):
    M.out=(cx,cy,cz); u=PAL[paint]; ut=PAL[top or paint]; q=lambda a,b,y:P2(cx,cz,an,a*w/2,b*d/2,cy+y*h/2)
    for (a0,b0),(a1,b1) in (((-1,-1),(1,-1)),((1,-1),(1,1)),((1,1),(-1,1)),((-1,1),(-1,-1))): M.quad(q(a0,b0,-1),q(a0,b0,1),q(a1,b1,1),q(a1,b1,-1),u,u,u,u)
    M.quad(q(-1,-1,1),q(-1,1,1),q(1,1,1),q(1,-1,1),ut,ut,ut,ut); M.out=None
def house(cx,cz,a,b,an,two,seed):
    r=np.random.default_rng(seed); floors=2 if two else 1; hw=2.95*floors; cor=[(-a/2,-b/2),(a/2,-b/2),(a/2,b/2),(-a/2,b/2)]; H_.out=(cx,hw/2,cz)
    for i in range(4):
        (u0,v0),(u1,v1)=cor[i],cor[(i+1)%4]; L=math.hypot(u1-u0,v1-v0)
        for f in range(floors):
            sx,sy=STRIPS[int(r.integers(0,48)) if i in(0,2) and f==0 else int(r.integers(0,12))*4+int(r.integers(1,4))]; sty=(sx,sy); o=r.uniform(0,max(0,16-L)) if L<16 else 0; e=min(16,o+L); x0,x1=(sx+o/16*SW+1)/A,(sx+e/16*SW-1)/A; y0,y1=(sy+SH-1)/A,(sy+1)/A
            H_.quad(P2(cx,cz,an,u0,v0,f*2.95-.3*(f==0)),P2(cx,cz,an,u0,v0,(f+1)*2.95),P2(cx,cz,an,u1,v1,(f+1)*2.95),P2(cx,cz,an,u1,v1,f*2.95-.3*(f==0)),(x0,y0),(x0,y1),(x1,y1),(x1,y0))
    H_.out='up'; ov=.55; A2,B2=a/2+ov,b/2+ov; rise=B2*.46; rl=max(.2,A2-B2); kind=int(r.integers(0,3)) if r.random()<.75 else 0; y0,y1=hw-.12,hw-.12+rise; E=[P2(cx,cz,an,u,v,y0) for u,v in ((-A2,-B2),(A2,-B2),(A2,B2),(-A2,B2))]; R0,R1=P2(cx,cz,an,-rl,0,y1),P2(cx,cz,an,rl,0,y1)
    def shade(p,q,s): n=np.cross(np.array(q)-p,np.array(s)-p); n=n/np.linalg.norm(n); n=n if n[1]>0 else -n; return ROOFS[kind*5+int(np.clip(round(max(0,n@MOON)*4.6),0,4))]
    for f in ((E[0],R0,R1,E[1]),(E[2],R1,R0,E[3])): R=shade(*f[:3]); H_.quad(*f,uvr(R,0,1),uvr(R,.15,0),uvr(R,.85,0),uvr(R,1,1))
    for f in ((E[1],R1,E[2]),(E[3],R0,E[0])): R=shade(*f); H_.tri(*f,uvr(R,.2,1),uvr(R,.5,0),uvr(R,.8,1))
    H_.out=None
for i,(cx,cz,a,b,an) in enumerate(homes):
    far=max(abs(cx-75),abs(cz+85)); 
    house(cx,cz,a,b,an,(i*7919)%100<26,i)
for x,z,nx,nz,k in lamps:
    if max(abs(x-75),abs(z+85))>620: continue
    hh=(5.2,8.6,6.4)[k]; boxm(H_,x,hh/2,z,.14,hh,.14,'pole'); an=math.atan2(-nz,-nx); d=1.5 if k!=1 else 2.6; boxm(H_,x-nx*d/2,hh,z-nz*d/2,d,.10,.10,'pole',an); boxm(H_,x-nx*d,hh-.06,z-nz*d,.62,.12,.30,'headcool' if k==1 else 'head',an)
# the school
def swings(cx,cz,an,n=3,s=1.0):
    w=2.3*n*s; [boxm(H_,*P2(cx,cz,an,sg*w/2,v*1.0*s,1.35*s),.12,2.8*s,.12,'swing',an) for sg in(-1,1) for v in(-1,1)]; boxm(H_,cx,2.75*s,cz,w+.2,.13,.13,'swing',an)
    for i in range(n):
        u=(i-(n-1)/2)*2.2*s
        for d in(-.25,.25): boxm(H_,*P2(cx,cz,an,u+d*s,0,1.6*s),.03,2.2*s,.03,'chain',an)
        boxm(H_,*P2(cx,cz,an,u,0,.52*s),.6*s,.05,.24*s,'blue',an)
sx,sz=SCHOOL; boxm(H_,sx,2.2,sz,72,4.6,17,'brick',0,'white'); boxm(H_,sx+24,3.9,sz-4,24,7.8,20,'brick',0,'white'); boxm(H_,sx-8,3.0,sz+10,13,6.0,6,'teal',0,'white')
for i in range(16): x=sx-33+i*4.1; boxm(H_,x,2.4,sz+8.56,2.6,1.7,.12,'winwarm' if (i*5)%7 in(1,3,4) else 'glass') if abs(x-(sx-8))>7 else None; boxm(H_,x,2.4,sz-8.56,2.6,1.7,.12,'win' if (i*3)%8 in(2,5) else 'glass')
for d in(-2,2): boxm(H_,sx-8+d,1.5,sz+13.06,2.4,2.6,.12,'winwarm')
boxm(H_,sx-8,4.7,sz+13.08,7,.9,.14,'yellow'); boxm(H_,sx+44,5,sz+12,.12,10,.12,'white'); boxm(H_,sx+45,9.2,sz+12,1.9,1.1,.05,'red')
for i in range(3): x=sx-26+i*13.5; z=-90; boxm(H_,x,1.75,z,10.6,2.3,2.5,'bus',0,'white'); boxm(H_,x,2.15,z,9.6,.75,2.54,'busdark'); boxm(H_,x+5.9,1.15,z,1.5,1.2,2.2,'bus'); [boxm(H_,x+d,.5,z+e*1.05,1.0,1.0,.4,'dark') for d in(-3.4,3.6) for e in(-1,1)]
swings(sx+16,sz+24,0,4,1.1); swings(sx-22,sz-24,.1,3)
# the preschool, with a swing out front
bx,bz=PRE; boxm(H_,bx,1.7,bz,19,3.6,11,'teal',0,'white'); H_.out='up'
R=ROOFS[4]; E=[(bx-10.2,3.45,bz-6.2),(bx+10.2,3.45,bz-6.2),(bx+10.2,3.45,bz+6.2),(bx-10.2,3.45,bz+6.2)]; R0,R1=(bx-5,6.2,bz),(bx+5,6.2,bz); H_.quad(E[0],R0,R1,E[1],uvr(R,0,1),uvr(R,.2,0),uvr(R,.8,0),uvr(R,1,1)); H_.quad(E[2],R1,R0,E[3],uvr(R,0,1),uvr(R,.2,0),uvr(R,.8,0),uvr(R,1,1)); H_.tri(E[1],R1,E[2],uvr(R,0,1),uvr(R,.5,0),uvr(R,1,1)); H_.tri(E[3],R0,E[0],uvr(R,0,1),uvr(R,.5,0),uvr(R,1,1))
H_.out=None
for i,x in enumerate((-7,-3.6,3.6,7)): boxm(H_,bx+x,1.8,bz-5.56,2.0,1.5,.12,'winwarm'); boxm(H_,bx+x,2.75,bz-5.62,2.3,.22,.2,('red','yellow','green','blue')[i])
boxm(H_,bx,1.3,bz-5.58,1.6,2.5,.14,'yellow'); swings(bx-2,bz-14.5,0,3,1.15); boxm(H_,bx+9,.9,bz-15,1.4,1.6,1.4,'red'); boxm(H_,bx+7.4,.8,bz-15,2.4,.14,.8,'yellow',.0)
for i in range(22): boxm(H_,bx-13+i*1.24,.5,bz-20,.10,1.0,.06,'fence')
boxm(H_,bx,.75,bz-20,26.4,.08,.05,'fence')
# the stores
hx,hz=SHOPS[0]+4,SHOPS[1]-19; boxm(H_,hx,2.9,hz,156,5.8,17,'shop',0,'white')
for i in range(12): x=hx-71.5+i*13; boxm(H_,x,1.75,hz+8.58,10.4,3.0,.14,'win' if i%3 else 'winwarm'); boxm(H_,x,4.3,hz+8.64,7.4,1.0,.16,('red','green','blue','yellow','pink','white')[i%6]); boxm(H_,x+6.4,2.8,hz+8.7,.5,5.8,.4,'white')
boxm(H_,hx-20,6.9,hz+2,30,2.4,13,'shop',0,'white'); boxm(H_,hx-20,6.9,hz+8.6,13,1.5,.16,'red'); boxm(H_,-56,3.6,-290,.5,7.2,.5,'pole'); boxm(H_,-56,7.0,-290,5,2.6,.5,'yellow')
r=np.random.default_rng(6)
def car(x,z,an,p): boxm(H_,x,.62,z,4.4,.75,1.8,p,an); q=P2(x,z,an,-.2,0,0); boxm(H_,q[0],1.2,q[2],2.3,.62,1.55,'glass',an,p); [boxm(H_,*P2(x,z,an,-2.2,e*.62,.72),.06,.14,.34,'tail',an) for e in(-1,1)] if r.random()<.05 else None
for i in range(17):
    if r.random()<.62: car(-56.3+i*9.9+3.3*int(r.integers(0,3)),-314,math.pi/2,'car%d'%r.integers(1,5))
for i in range(26):
    if r.random()<.4: car(106+i*3.9,-173.5,math.pi/2,'car%d'%r.integers(1,5))
for cx,cz,a,b,an in homes:
    if max(abs(cx-75),abs(cz+85))<430 and r.random()<.7:
        q=LAMPNEAR(cx,cz)
        if q: dx,dz=q[0][0]-cx,q[0][1]-cz; L=math.hypot(dx,dz); t=(b/2+3.2)/max(L,1); (car(cx+dx*t,cz+dz*t,math.atan2(dz,dx),'car%d'%r.integers(1,5)) if L>b/2+7 else None)
# --- trees
occ=near.n and np.zeros((2048,2048),np.uint8); mm=Map(75,-85,620,2048)
[mm.line(occ,p,WIDTH[k]+3.4,255) for k,p,t in roads]; [mm.poly(occ,p,255) for p in water]; [mm.line(occ,p,16,255) for p in canal]
for cx,cz,a,b,an in homes: mm.poly(occ,[P2(cx,cz,an,u,v,0)[::2] for u,v in ((-a/2-1.6,-b/2-1.6),(a/2+1.6,-b/2-1.6),(a/2+1.6,b/2+1.6),(-a/2-1.6,b/2+1.6))],255)
for x0,z0,x1,z1 in ((106,-140,196,-104),(112,-66,146,-32),(-62,-350,112,-286),(96,-180,210,-150),(98,-262,104,-86),(-24,-14,15,14),(98,-94,208,-86)): mm.poly(occ,[(x0,z0),(x1,z0),(x1,z1),(x0,z1)],255)
TREE=Mesh(); TA=256; tc=np.zeros((TA,TA,3),np.float32); kinds=[lin(c) for c in ('#2f5530','#3d6636','#486b34','#355c42','#5a7a3c','#6a5a44')]
for i in range(6): tc[:,i*42:(i+1)*42]=kinds[i]
yy=np.linspace(0,1,TA)[:,None,None]; tl=tc*(NIGHT*1.0*(1-.55*yy)+MOONL*1.7*(1-yy)**2+WARM*.10*yy**3)
def tuv(k,v): return ((k*42+21)/TA,min(max(v,.01),.99))
import itertools
t_=(1+5**.5)/2; ico=np.array([(-1,t_,0),(1,t_,0),(-1,-t_,0),(1,-t_,0),(0,-1,t_),(0,1,t_),(0,-1,-t_),(0,1,-t_),(t_,0,-1),(t_,0,1),(-t_,0,-1),(-t_,0,1)]); ico/=np.linalg.norm(ico[0]); icf=[(0,11,5),(0,5,1),(0,1,7),(0,7,10),(0,10,11),(1,5,9),(5,11,4),(11,10,2),(10,7,6),(7,1,8),(3,9,4),(3,4,2),(3,2,6),(3,6,8),(3,8,9),(4,9,5),(2,4,11),(6,2,10),(8,6,7),(9,8,1)]
def sub(V,F):
    V=[tuple(v) for v in V]; c={}; out=[]
    def m(a,b):
        k=(min(a,b),max(a,b))
        if k not in c: q=np.array(V[a])+V[b]; c[k]=len(V); V.append(tuple(q/np.linalg.norm(q)))
        return c[k]
    for a,b,d in F: x,y,z=m(a,b),m(b,d),m(d,a); out+=[(a,x,z),(b,y,x),(d,z,y),(x,y,z)]
    return np.array(V),out
sv,sf_=sub(ico,icf); face_=lambda V,F:[(a,b,c) if np.cross(V[b]-V[a],V[c]-V[a])@V[a]>0 else (a,c,b) for a,b,c in F]; sf_=face_(sv,sf_); icf=face_(ico,icf)
def raw(M,V,N,K,F,k): base=len(M.v); M.v+=list(V); M.n+=list(N); M.u+=[tuv(k,q) for q in K]; M.f+=[(a+base,b+base,c+base) for a,b,c in F]
def oak(x,z,s,k,r):
    for j in range(int(r.integers(2,4))):
        o=np.array([r.normal(0,.55),r.uniform(.9,1.5),r.normal(0,.55)])*s; nr_=max(abs(x-75),abs(z+85))<300 and j<2; sv2,sf2=(sv,sf_) if nr_ else (ico,icf); q=sv2*(1+r.normal(0,.13,(len(sv2),1)))*np.array([1,.78,1])*s*r.uniform(.75,1.1); V=q+o+np.array([x,s*.5,z]); N=sv2; K=.55-.42*(N@MOON)-.18*N[:,1]; raw(TREE,V,N,K,sf2,k)
    boxt(x,z,.16*s,s*1.1)
def boxt(x,z,w,h,k=5):
    c=[(-1,-1),(1,-1),(1,1),(-1,1)]; TREE.out=(x,h/2,z)
    for i in range(4): (a,b),(d,e)=c[i],c[(i+1)%4]; TREE.quad((x+a*w,-.2,z+b*w),(x+a*w*.7,h,z+b*w*.7),(x+d*w*.7,h,z+e*w*.7),(x+d*w,-.2,z+e*w),tuv(k,.9),tuv(k,.45),tuv(k,.45),tuv(k,.9))
def ptree(x,z,h,k,r):
    boxt(x,z,.17,h); top=np.array([x,h,z])
    for i in range(11):
        a=i*2.4+r.uniform(0,.4); d=np.array([math.cos(a),0,math.sin(a)]); s=np.array([-math.sin(a),0,math.cos(a)]); L=r.uniform(2.1,2.8); up=r.uniform(.15,.75); p0,p1,p2=top,top+d*L*.5+np.array([0,up,0]),top+d*L+np.array([0,up-1.35,0]); w=.42; n=np.cross(p1-p0,s); n/=np.linalg.norm(n); n=n if n[1]>0 else -n; q=.42-.36*max(0,n@MOON)
        for A_,B_,wa,wb in ((p0,p1,.10,w),(p1,p2,w,.05)):
            for sg in (1,-1): b0=len(TREE.v); TREE.v+=[A_-s*wa,A_+s*wa,B_+s*wb,B_-s*wb]; TREE.n+=[n*sg]*4; TREE.u+=[tuv(k,q),tuv(k,q),tuv(k,q+.15),tuv(k,q+.15)]; TREE.f+=[(b0,b0+1,b0+2),(b0,b0+2,b0+3)] if sg>0 else [(b0,b0+2,b0+1),(b0,b0+3,b0+2)]
r=np.random.default_rng(8); made=0; tries=0
while made<2300 and tries<60000:
    tries+=1; x,z=75+r.uniform(-600,600),-85+r.uniform(-600,600); q=mm.px([(x,z)])[0].astype(int); w=max(abs(x-75),abs(z+85))
    if not(0<=q[0]<2048 and 0<=q[1]<2048) or occ[q[1],q[0]] or r.random()<max(0,(w-250)/600): continue
    d=((pts-np.array([x,z]))**2).sum(1).min()**.5
    if d>62 and r.random()<.72: continue
    if r.random()<.46: ptree(x,z,r.uniform(5,10.5),int(r.integers(0,5)),r)
    else: oak(x,z,r.uniform(1.4,3.4),int(r.integers(0,5)),r)
    made+=1; cv2.circle(occ,(int(q[0]),int(q[1])),4,255,-1)
print('trees',made)
# --- ground sheets, with a hole in the far one, and one under our own yard
GN=Mesh(); 
def sheet(M,m,y,hole=None,n=24):
    e=np.linspace(-m.h,m.h,n+1)
    for i in range(n):
        for j in range(n):
            x0,x1,z0,z1=m.cx+e[i],m.cx+e[i+1],m.cz+e[j],m.cz+e[j+1]
            if hole and x0>=hole[0]-1e-3 and x1<=hole[1]+1e-3 and z0>=hole[2]-1e-3 and z1<=hole[3]+1e-3: continue
            u=lambda x,z:((x-m.cx+m.h)/(2*m.h),(z-m.cz+m.h)/(2*m.h)); M.quad((x0,y,z0),(x0,y,z1),(x1,y,z1),(x1,y,z0),u(x0,z0),u(x0,z1),u(x1,z1),u(x1,z0),np.array([0,1.,0]))
# the game's pictures start at the bottom; these sheets were written with north up
sheet(GN,near,-.22,n=8); WD=Mesh(); sheet(WD,wide,-1.1,n=2)
def ear(p):
    p=[np.array(q,float) for q in p]; 
    if np.hypot(*(p[0]-p[-1]))<.01: p=p[:-1]
    idx=list(range(len(p))); area=sum(p[i][0]*p[(i+1)%len(p)][1]-p[(i+1)%len(p)][0]*p[i][1] for i in range(len(p))); idx=idx if area>0 else idx[::-1]; T=[]; cr=lambda a,b,c:(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]); guard=0
    while len(idx)>3 and guard<20000:
        ok=False
        for i in range(len(idx)):
            guard+=1; a,b,c=idx[i-1],idx[i],idx[(i+1)%len(idx)]
            if cr(p[a],p[b],p[c])<=1e-9: continue
            if any(cr(p[a],p[b],p[k])>=0 and cr(p[b],p[c],p[k])>=0 and cr(p[c],p[a],p[k])>=0 for k in idx if k not in(a,b,c)): continue
            T.append((a,b,c)); idx.pop(i); ok=True; break
        if not ok: idx.pop(0)
    if len(idx)==3: T.append(tuple(idx))
    return p,T
WT=Mesh()
for p in water:
    q,T=ear(p); b0=len(WT.v); WT.v+=[np.array([x,-.12,z]) for x,z in q]; WT.n+=[np.array([0,1.,0])]*len(q); WT.u+=[(.5,.5)]*len(q); WT.f+=[(a+b0,c+b0,b+b0) for a,b,c in T]
for p in canal:
    for (x0,z0),(x1,z1) in zip(p,p[1:]):
        L=math.hypot(x1-x0,z1-z0); 
        if L<.1: continue
        nx,nz=-(z1-z0)/L*6.5,(x1-x0)/L*6.5; a,b_,c,d=[np.array([x,-.11,z]) for x,z in ((x0-nx,z0-nz),(x0+nx,z0+nz),(x1+nx,z1+nz),(x1-nx,z1-nz))]; n=np.cross(b_-a,c-a); WT.quad(*( (a,b_,c,d) if n[1]>0 else (a,d,c,b_)),(.5,.5),(.5,.5),(.5,.5),(.5,.5),np.array([0,1.,0]))
# lights all the way out
FAR=Mesh(); r=np.random.default_rng(31)
for i in range(5200):
    a=r.uniform(0,6.283); d=620+2700*r.random()**.8; x,z=75+d*math.cos(a),-85+d*math.sin(a); s=.35+d*.00065; y=r.uniform(3,9); p=('head','head','headcool','win','head','red')[int(r.integers(0,6))]; u=PAL[p]; t=np.array([-math.sin(a),0,math.cos(a)])*s; n=np.array([-math.cos(a),0,-math.sin(a)]); q=np.array([x,y,z]); FAR.quad(q-t-[0,s,0],q-t+[0,s,0],q+t+[0,s,0],q+t-[0,s,0],u,u,u,u,n)
def fixwind(M):
    v=np.array(M.v); f=np.array(M.f); n=np.array(M.n); g=np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]]); bad=(g*n[f[:,0]]).sum(1)<0; f[bad]=f[bad][:,[0,2,1]]; M.f=[tuple(x) for x in f]
# walls and boxes were drawn outward by hand; make every face agree with an outside
def outward(M): pass
save=lambda n,x,q=92: cv2.imwrite(O+n,(np.clip(x,0,1)*255+.5).astype(np.uint8)[...,::-1],[1,q])
save('town_homes_l.jpg',enc(lit*G/RANGE),93); save('town_homes_c.jpg',enc(cv2.resize(col,(1024,1024),interpolation=cv2.INTER_AREA)),88); save('town_trees_l.jpg',enc(tl*G/RANGE),95); save('town_trees_c.jpg',enc(tc),95); save('town_far_l.jpg',enc(cv2.resize(lit,(1024,1024),interpolation=cv2.INTER_AREA)*G/RANGE),90); save('town_far_c.jpg',np.zeros((16,16,3)))
for M in (H_,TREE,FAR): M.u=[(u,1-v) for u,v in M.u]
blocks=[GN.block('near'),WD.block('wide'),H_.block('homes'),TREE.block('trees'),FAR.block('far')]
open(O+'town.sds','wb').write(b'SDT1'+struct.pack('<i',len(blocks))+b''.join(blocks)); open(O+'town_water.sds','wb').write(b'SDT1'+struct.pack('<i',1)+WT.block('water'))
# a small map of where water is, for moonlight on it, and every lamp for its glow
wm=Map(75,-85,430,512); im=np.zeros((512,512),np.uint8); [wm.poly(im,p,255) for p in water]; [wm.line(im,p,13,255) for p in canal]; L_=[(x-nx*(1.5 if k!=1 else 2.6),(5.2,8.6,6.4)[k],z-nz*(1.5 if k!=1 else 2.6),k) for x,z,nx,nz,k in lamps if max(abs(x-75),abs(z+85))<620]
open(O+'town.dat','wb').write(b'SDW1'+struct.pack('<4f',75,-85,430,512)+np.packbits(im>127).tobytes()+struct.pack('<i',len(L_))+np.array(L_,'<f4').tobytes()); main=[p for k,p,t in roads if k in('primary','secondary') and max(abs(np.array(p)[:,0]-75).min(),abs(np.array(p)[:,1]+85).min())<700]; print('main roads',len(main),'lamps',len(L_))
