# Clothes and skin for the story's five: recolored from Rocketbox (MIT) textures.
import numpy as np, cv2, os, math
S='/home/claude/story/src/Avatars/'; O='/home/claude/story/out/'
from PIL import Image
def rd(p):
    a=np.array(Image.open(S+p)); return np.ascontiguousarray(a[...,[2,1,0]+([3] if a.shape[2]==4 else [])])
def save(n,im,q=92): cv2.imwrite(O+n,im,[cv2.IMWRITE_JPEG_QUALITY,q,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444 if q>93 else cv2.IMWRITE_JPEG_SAMPLING_FACTOR_420])
def lum(im): return im[...,:3].astype(np.float32)@np.array([.114,.587,.299],np.float32)/255
def dye(im,mask,bgr,gain=1.0,keep=.0,mid=None):
    """Repaint cloth: keep the folds, change the color."""
    l=lum(im); m=mask.astype(np.float32)
    if m.ndim==2: m=cv2.GaussianBlur(m,(0,0),1.2)
    base=np.median(l[mask]) if mid is None else mid
    shade=np.clip(l/base,0,1.8)**gain
    new=shade[...,None]*np.array(bgr,np.float32)
    new=new*(1-keep)+im[...,:3]*keep
    out=im[...,:3].astype(np.float32); out=out*(1-m[...,None])+np.clip(new,0,255)*m[...,None]
    im[...,:3]=out.astype(np.uint8); return im
def star(sz,rot=0,k=.45,n=5):
    c=sz/2; pts=[]
    for i in range(n*2):
        r=c*(1 if i%2==0 else k); a=rot+math.pi*i/n-math.pi/2; pts.append((c+r*math.cos(a),c+r*math.sin(a)))
    im=np.zeros((sz*4,sz*4),np.uint8); cv2.fillPoly(im,[np.round(np.array(pts)*4).astype(np.int32)],255,cv2.LINE_AA); return cv2.resize(im,(sz,sz),interpolation=cv2.INTER_AREA)
def moon(sz):
    im=np.zeros((sz*4,sz*4),np.uint8); c=sz*2; cv2.circle(im,(c,c),int(sz*1.8),255,-1,cv2.LINE_AA); cv2.circle(im,(int(c+sz*.9),int(c-sz*.3)),int(sz*1.5),0,-1,cv2.LINE_AA); return cv2.resize(im,(sz,sz),interpolation=cv2.INTER_AREA)
def dot(sz):
    im=np.zeros((sz*4,sz*4),np.uint8); cv2.circle(im,(sz*2,sz*2),int(sz*1.7),255,-1,cv2.LINE_AA); return cv2.resize(im,(sz,sz),interpolation=cv2.INTER_AREA)
def scatter(im,mask,stamps,colors,step,seed=1,strength=.85):
    rng=np.random.default_rng(seed); h,w=mask.shape; l=lum(im); base=np.median(l[mask])
    layer=np.zeros((h,w),np.float32); tint=np.zeros((h,w,3),np.float32); k=0
    for j,y in enumerate(range(step//2,h,step)):
        for x in range(step//2+(step//2 if j%2 else 0),w,step):
            s=stamps[k%len(stamps)]; c=colors[k%len(colors)]; k+=1; n=s.shape[0]
            X=int(x+rng.uniform(-.12,.12)*step)-n//2; Y=int(y+rng.uniform(-.12,.12)*step)-n//2
            if X<0 or Y<0 or X+n>w or Y+n>h or not mask[Y+n//2,X+n//2]: continue
            a=s.astype(np.float32)/255; sl=(slice(Y,Y+n),slice(X,X+n)); layer[sl]=np.maximum(layer[sl],a); tint[sl]=np.where(a[...,None]>.02,np.array(c,np.float32),tint[sl])
    a=(layer*mask*strength)[...,None]; shade=np.clip(l/base,0,1.5)[...,None]
    im[...,:3]=np.clip(im[...,:3]*(1-a)+tint*shade*a,0,255).astype(np.uint8); return im
def box(shape,x0,y0,x1,y1): m=np.zeros(shape[:2],bool); m[int(y0):int(y1),int(x0):int(x1)]=True; return m
k=2048/480
def normal(src,name,size): save(name,cv2.resize(rd(src)[...,:3],(size,size),interpolation=cv2.INTER_AREA),95)
def gloss(src,name,size,lo=.12,hi=.62,extra=None):
    """Rocketbox stores how shiny a surface is in a picture. The engine wants metal in red, shine in alpha."""
    s=cv2.resize(rd(src)[...,:3],(size,size),interpolation=cv2.INTER_AREA).max(-1).astype(np.float32)/255
    a=np.clip(lo+(hi-lo)*np.sqrt(s),0,1)
    if extra is not None: a=extra(a)
    im=np.zeros((size,size,4),np.uint8); im[...,3]=(a*255).astype(np.uint8); cv2.imwrite(O+name,im)
def head(folder,code,name,hair=None,size=2048):
    im=rd(f'{folder}/Textures/{code}_head_color.tga')[...,:3].copy()
    if hair is not None: im=hair(im)
    save(name+'_head.jpg',cv2.resize(im,(size,size),interpolation=cv2.INTER_AREA) if size!=2048 else im)
    normal(f'{folder}/Textures/{code}_head_normal.tga',name+'_head_n.jpg',1024); gloss(f'{folder}/Textures/{code}_head_specular.tga',name+'_head_m.png',1024,.18,.66)
def body(folder,code,name,im):
    save(name+'_body.jpg',im); normal(f'{folder}/Textures/{code}_body_normal.tga',name+'_body_n.jpg',1024); gloss(f'{folder}/Textures/{code}_body_specular.tga',name+'_body_m.png',512,.10,.45)
def hsv(im): return cv2.cvtColor(im[...,:3],cv2.COLOR_BGR2HSV)

# Paul: a soft charcoal sweater, dark trousers.
f='Adults/Male_Adult_02'; im=rd(f+'/Textures/m003_body_color.tga')[...,:3].copy(); cv2.imwrite('/tmp/m003.jpg',cv2.resize(im,(700,700)))
body(f,'m003','paul',im); head(f,'m003','paul')
# Maria
f='Adults/Female_Adult_08'; im=rd(f+'/Textures/f008_body_color.tga')[...,:3].copy(); body(f,'f008','maria',im); head(f,'f008','maria')
# Luke: rocket pajamas.
f='Children/Male_Child_01'; im=rd(f+'/Textures/cm001_body_color.tga')[...,:3].copy(); H=hsv(im)
shirt=(H[...,0]>98)&(H[...,0]<118)&(H[...,1]>140)&(H[...,2]>40)
top=box(im.shape,150*k,0,330*k,425*k)|box(im.shape,0,208*k,148*k,418*k)|box(im.shape,332*k,208*k,480*k,418*k)
logo=box(im.shape,210*k,259*k,273*k,349*k)
small=cv2.resize(im,(1024,1024),interpolation=cv2.INTER_AREA); hole=cv2.resize(logo.astype(np.uint8)*255,(1024,1024),interpolation=cv2.INTER_NEAREST)
fill=cv2.resize(cv2.inpaint(small,hole,9,cv2.INPAINT_TELEA),(2048,2048),interpolation=cv2.INTER_CUBIC); grain=im[int(120*k):int(120*k)+2048//4].copy()
edge=cv2.GaussianBlur(logo.astype(np.float32),(0,0),4)[...,None]; im=np.clip(im*(1-edge)+fill*edge,0,255).astype(np.uint8)
cloth=top&(lum(im)>.04)
im=dye(im,cloth,(118,66,38),.8)
legs=box(im.shape,0,12*k,146*k,236*k)|box(im.shape,334*k,12*k,480*k,236*k); legs&=lum(im)>.03
im=dye(im,legs,(110,62,36),.55); im=scatter(im,legs,[star(52),star(34,.4),dot(16)],[(150,215,245),(235,235,235),(200,225,240)],118,3)
im=scatter(im,box(im.shape,0,208*k,148*k,418*k)|box(im.shape,332*k,208*k,480*k,418*k),[star(44),dot(15)],[(150,215,245),(235,235,235)],128,5)
# a rocket on the chest
cx,cy=242*k,312*k; r=np.zeros((2048*1,2048*1,4),np.uint8)
def poly(p,c): cv2.fillPoly(im,[np.round(np.array([(cx+x,cy+y) for x,y in p])*16).astype(np.int32)],c,cv2.LINE_AA,4)
def curve(w,h,top): return [(w*math.sin(t)*(1 if t<math.pi/2 else 1),0) for t in np.linspace(0,1,3)]
s=1.0
fin=(60,92,226); white=(236,238,240)
poly([(-62,34),(-26,-6),(-26,56)],fin); poly([(62,34),(26,-6),(26,56)],fin)
hull=[(0,-118)]+[(34*math.sin(t),-118+66*(1-math.cos(t))) for t in np.linspace(.35,math.pi/2,8)]+[(34,40),(22,62),(-22,62),(-34,40)]+[(-34*math.sin(t),-118+66*(1-math.cos(t))) for t in np.linspace(math.pi/2,.35,8)]
poly(hull,white); nose=[(0,-118)]+[(34*math.sin(t),-118+66*(1-math.cos(t))) for t in np.linspace(.35,1.05,6)]+[(-34*math.sin(t),-118+66*(1-math.cos(t))) for t in np.linspace(1.05,.35,6)]
poly(nose,fin); cv2.circle(im,(int(cx),int(cy-22)),17,(150,96,40),-1,cv2.LINE_AA); cv2.circle(im,(int(cx),int(cy-22)),11,(250,214,150),-1,cv2.LINE_AA)
poly([(-20,66),(20,66),(9,104),(0,138),(-9,104)],(52,170,250)); poly([(-10,66),(10,66),(0,104)],(140,232,255))
body(f,'cm001','luke',im); head(f,'cm001','luke')
# Luna and Lyla: the same soft pajamas, two colors.
f='Children/Female_Child_01'; src=rd(f+'/Textures/cf001_body_color.tga')[...,:3]
def girl(name,shirt,arm,pants,stamp,ink,seed):
    im=src.copy(); mid=box(im.shape,1121*k-960*k,26*k,1279*k-960*k,418*k); H=hsv(im)
    pink=mid&(H[...,1]>60); im=dye(im,pink,shirt,.55); edge=mid&~pink&(lum(im)>.05); im=dye(im,edge,arm,.5)
    sl=box(im.shape,0,138*k,162*k,262*k)|box(im.shape,320*k,138*k,480*k,262*k); sl&=lum(im)>.03; im=dye(im,sl,arm,.6)
    lg=box(im.shape,0,262*k,160*k,480*k)|box(im.shape,320*k,262*k,480*k,480*k); lg&=lum(im)>.03; im=dye(im,lg,pants,.45,mid=.62)
    tag=box(im.shape,274*k,340*k,292*k,356*k); im[tag]=np.array(shirt)*.98
    im=scatter(im,pink|(mid&(H[...,1]>40)),stamp,ink,104,seed); im=scatter(im,lg,stamp,ink,112,seed+1); im=scatter(im,sl,stamp[1:],ink,120,seed+2,.6)
    shoe=box(im.shape,60*k,0,160*k,134*k)|box(im.shape,320*k,0,420*k,134*k); H2=hsv(im); skin=(H2[...,0]<22)&(H2[...,1]>40)&(H2[...,1]<190)&(lum(im)>.25)
    shoe&=~skin&(lum(im)>.03); im=dye(im,shoe,tuple(np.array(pants)*.92),.35,mid=.7)
    body(f,'cf001',name,im)
brown=(44,64,96)
def area(*polys):
    m=np.zeros((2048,2048),np.uint8)
    for p in polys: cv2.fillPoly(m,[np.round(np.array(p,float)*k).astype(np.int32)],255)
    return m
def hair(im):
    crown=[(0,0),(480,0),(480,204),(450,197),(425,182),(400,170),(385,156),(370,147),(352,148),(340,139),(328,125),(314,110),(300,96),(288,83),(272,71),(258,65),(240,61),(222,67),(205,77),(190,89),(172,103),(160,119),(152,136),(140,149),(128,149),(112,147),(100,151),(95,162),(70,178),(45,189),(20,199),(0,204)]
    tails=[[(262,441),(262,395),(285,355),(310,325),(340,316),(392,318),(406,345),(400,380),(386,399),(369,400),(349,423),(338,441)],[(398,440),(404,360),(418,305),(450,296),(480,296),(480,420),(455,448),(426,462)]]
    m=area(crown,*tails); ties=area([(6,80),(30,84),(34,104),(26,120),(0,120),(0,80)],[(450,84),(480,78),(480,120),(454,120)]); m[ties>0]=0
    l=lum(im); soft=cv2.GaussianBlur(m.astype(np.float32)/255,(0,0),9)
    # let single strands cross the edge
    fine=l-cv2.GaussianBlur(l,(0,0),7); soft=np.clip(soft+fine*3.0*(4*soft*(1-soft)),0,1)[...,None]
    new=np.clip((l/.52)[...,None]**1.2,0,1.75)*np.array(brown,np.float32)
    return np.clip(im*(1-soft)+new*soft,0,255).astype(np.uint8)
girl('luna',(182,150,246),(206,186,250),(190,160,244),[dot(30),dot(18)],[(250,245,255),(235,225,255)],11)
girl('lyla',(128,206,250),(180,226,250),(134,206,248),[moon(40),star(24),dot(12)],[(255,250,248),(240,248,255),(255,255,255)],21)
head(f,'cf001','girl',hair)
