# Flat art: the title, the picture prompts, the launch on the computer, the strange signal, the map.
import numpy as np, cv2, math, sys, os, struct
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0,'/home/claude/story/tools')
O='/home/claude/story/out/'; W='/home/claude/story/work/'; FN='/home/claude/story/fonts/'; rng=np.random.default_rng(7)
def font(n,s,w=None):
    f=ImageFont.truetype(FN+n,s)
    if w:
        try: f.set_variation_by_axes([w] if 'Fredoka' not in n else [100,w])
        except Exception as e: print(e)
    return f
def text(im,xy,s,f,fill,anchor='mm',**k): ImageDraw.Draw(im).text(xy,s,font=f,fill=fill,anchor=anchor,**k)
def enc(x): x=np.clip(x,0,1); return np.where(x<=.0031308,x*12.92,1.055*np.power(x,1/2.4)-.055)
def mark(size,r=.27,w=.075,color=(255,255,255),grow=1.0):
    """The sign: a small ring and a line that curves back to it."""
    S=size*4; im=Image.new('L',(S,S)); d=ImageDraw.Draw(im); c=S/2; R=S*r*.60; lw=S*w*.62; d.ellipse([c-R-lw/2,c-R-lw/2,c+R+lw/2,c+R+lw/2],outline=255,width=int(lw)); pts=[]
    for t in np.linspace(0,1,60): a=-.35+3.85*t; k=S*r*1.28*(1-.08*t); pts.append((c+k*math.cos(a),c-k*math.sin(a)+S*r*.05))
    d.line(pts,fill=255,width=int(lw),joint='curve'); [d.ellipse([x-lw/2,y-lw/2,x+lw/2,y+lw/2],fill=255) for x,y in (pts[0],pts[-1])]; a=im.resize((size,size),Image.LANCZOS); out=Image.new('RGBA',(size,size),color+(0,)); out.putalpha(a); return out
def glow(im,rad,tint,strength=1.0):
    a=im.getchannel('A'); g=Image.new('RGBA',im.size,tint+(0,)); g.putalpha(a.filter(ImageFilter.GaussianBlur(rad)).point(lambda v:min(255,int(v*strength)))); return Image.alpha_composite(g,im)
# --- title
im=Image.new('RGBA',(2048,640)); f=font('Baloo2.ttf',300,800); f2=font('Baloo2.ttf',300,800)
def big(s,y,f,sp=10):
    w=sum(f.getlength(c)+sp for c in s)-sp; x=1024-w/2; L=Image.new('L',im.size); d=ImageDraw.Draw(L)
    for c in s: d.text((x,y),c,font=f,fill=255,anchor='lm'); x+=f.getlength(c)+sp
    return L
A=big('SPACE',178,font('Baloo2.ttf',250,800),34); B=big('DRAGON',430,font('Baloo2.ttf',330,800),18); L=Image.fromarray(np.maximum(np.array(A),np.array(B))); y=np.linspace(0,1,640)[:,None]; c=np.stack([255-60*y,250-20*y,255-4*y*0],-1)*np.ones((1,2048,1)); g=np.dstack([c,np.array(L)[...,None]]).astype(np.uint8); t=Image.fromarray(g,'RGBA'); sh=Image.new('RGBA',im.size,(8,16,34,0)); sh.putalpha(L.filter(ImageFilter.GaussianBlur(9)).point(lambda v:int(v*.9))); t=Image.alpha_composite(sh,t); t=glow(t,26,(84,190,255),.75); m=mark(210,color=(255,214,128)); t.alpha_composite(glow(m,10,(255,150,40),.9),(1024+520,70)); t.save(O+'ui_title.png')
im=Image.new('RGBA',(1024,256)); text(im,(512,84),'The Hum',font('Caveat.ttf',150,700),(255,236,205,255)); text(im,(512,196),'CHAPTER ONE',font('Nunito.ttf',44,800),(150,215,255,235)); glow(im,12,(20,30,50),.9).save(O+'ui_chapter.png')
im=Image.new('RGBA',(1024,256)); text(im,(512,96),'Tomorrow, the preschool',font('Caveat.ttf',110,700),(255,236,205,255)); glow(im,12,(20,30,50),.9).save(O+'ui_next.png')
# --- picture prompts, 256 square, drawn at four times size
def key(name,draw,w=256,h=256):
    S=4; im=Image.new('RGBA',(w*S,h*S)); draw(ImageDraw.Draw(im),S,im); im=im.resize((w,h),Image.LANCZOS); im=glow(im,7,(6,12,24),.8); im.save(O+f'ui_{name}.png')
def cap(d,S,x,y,w,h,r=16,face=(244,246,250),side=(150,160,178)):
    d.rounded_rectangle([x*S,(y+9)*S,(x+w)*S,(y+h+9)*S],r*S,fill=side+(255,)); d.rounded_rectangle([x*S,y*S,(x+w)*S,(y+h)*S],r*S,fill=face+(255,)); d.rounded_rectangle([(x+5)*S,(y+4)*S,(x+w-5)*S,(y+h-8)*S],(r-4)*S,outline=(255,255,255,255),width=2*S)
def tri(d,S,cx,cy,r,a,c): d.polygon([((cx+r*math.cos(a+k))*S,(cy+r*math.sin(a+k))*S) for k in (0,2.35,-2.35)],fill=c)
def space(d,S,im): cap(d,S,16,92,224,64,18); d.line([(66*S,120*S),(66*S,132*S),(190*S,132*S),(190*S,120*S)],fill=(60,72,96,255),width=7*S,joint='curve')
def arrows(d,S,im):
    for x,y,a in ((98,52,-math.pi/2),(34,120,math.pi),(98,120,math.pi/2),(162,120,0)): cap(d,S,x,y,60,60,14); tri(d,S,x+30,y+30,17,a,(60,72,96,255))
def forward(d,S,im): cap(d,S,83,76,90,90,20); tri(d,S,128,120,26,-math.pi/2,(60,72,96,255))
def padA(d,S,im): d.ellipse([58*S,66*S,198*S,206*S],fill=(28,34,46,255)); d.ellipse([64*S,60*S,192*S,188*S],fill=(70,190,110,255)); f=font('Baloo2.ttf',104*S,800); d.text((128*S,124*S),'A',font=f,fill=(255,255,255,255),anchor='mm')
def stick(d,S,im): d.ellipse([48*S,48*S,208*S,208*S],fill=(28,34,46,255)); d.ellipse([78*S,78*S,178*S,178*S],fill=(96,108,128,255)); d.ellipse([92*S,86*S,164*S,158*S],fill=(140,152,172,255)); [tri(d,S,128+94*math.cos(a),128+94*math.sin(a),13,a,(255,255,255,255)) for a in (0,math.pi/2,math.pi,-math.pi/2)]
for n,fn in (('space',space),('arrows',arrows),('forward',forward),('a',padA),('stick',stick)): key(n,fn)
im=Image.new('RGBA',(256,256),(255,255,255,0)); yy,xx=np.mgrid[0:256,0:256]; r=np.hypot(xx-127.5,yy-127.5); a=(np.clip((r-100)/1.5,0,1)*np.clip((118-r)/1.5,0,1)*255).astype(np.uint8); im.putalpha(Image.fromarray(a)); im.save(O+'ui_ring.png')
im=Image.new('RGBA',(64,64),(255,255,255,0)); d=ImageDraw.Draw(im); a=np.clip((30-np.hypot(*(np.mgrid[0:64,0:64]-31.5)))/1.5,0,1)*255; im.putalpha(Image.fromarray(a.astype(np.uint8))); im.save(O+'ui_dot.png')
g=np.zeros((128,512),np.float32); g[24:104,40:472]=1; g=cv2.GaussianBlur(g,(0,0),18); im=Image.new('RGBA',(512,128),(4,8,16,0)); im.putalpha(Image.fromarray((g*200).astype(np.uint8))); im.save(O+'ui_plate.png')
mark(256).save(O+'ui_mark.png')
# --- the launch, ten frames a second
def jpg(a,q=80): return cv2.imencode('.jpg',a[...,::-1],[1,q])[1].tobytes()
def reel(name,frames,fps): d=b'REEL'+struct.pack('<ii',len(frames),fps)+b''.join(struct.pack('<i',len(f))+f for f in frames); open(O+name,'wb').write(d); print(name,len(frames),len(d))
base=np.array(Image.open(W+'rocket.png').convert('RGB').resize((640,360),Image.LANCZOS)).astype(np.float32)/255; base=np.clip((base-.5)*.93+.47,0,1)
def cloud(w,h,s,seed): r=np.random.default_rng(seed); o=np.zeros((h,w),np.float32); k=1
for_n=[]
N1=[cv2.resize(np.random.default_rng(50+i).random((9*2**i,26*2**i)).astype(np.float32),(2000,720),interpolation=cv2.INTER_CUBIC) for i in range(5)]
yy,xx=np.mgrid[0:360,0:640].astype(np.float32)
def steam(t):
    n=np.zeros((360,640),np.float32)
    for i,L in enumerate(N1): sx,sy=int(t*(9+i*7))%1300,int((t*(5+i*6))%300); n+=L[sy:sy+360,sx:sx+640]*.55**i
    n/=1.9; s=np.zeros_like(n)
    for cx,cy,sx,sy,g in ((318,318,120,26,1.0),(270,290,60,34,.55),(385,296,80,30,.6),(338,222,38,16,.40),(336,130,34,13,.30)): s+=g*np.exp(-((xx-cx-6*np.sin(t+cy))/sx)**2-((yy-cy)/sy)**2)
    return np.clip((n-.40)*2.5,0,1)*np.clip(s,0,1)
def stream(t,num,froz=0):
    a=steam(t)[...,None]*.85; im=base*(1-a)+a*np.array([.86,.90,1.0]); im=np.clip(im,0,1); p=Image.fromarray((im*255).astype(np.uint8)); d=ImageDraw.Draw(p,'RGBA'); d.rounded_rectangle([22,20,94,46],8,fill=(214,48,44,235)); d.ellipse([31,28,41,38],fill=(255,255,255,255)); d.text((66,33),'LIVE',font=font('Nunito.ttf',17,900),fill=(255,255,255,255),anchor='mm'); d.rounded_rectangle([20,262,166,342],14,fill=(8,14,26,170)); d.text((42,302),'T-',font=font('Nunito.ttf',34,800),fill=(150,205,255,255),anchor='lm'); d.text((122,300),str(num),font=font('Nunito.ttf',62,900),fill=(255,255,255,255),anchor='mm'); return np.array(p)
S=[jpg(stream(i/10,'10' if i<14 else str(10-(i-14)//13-1) if i<14+13*7 else '3'),78) for i in range(14+13*7)]; reel('stream.reel',S,10)
# --- the signal: another sky, two moons, the sign, and somebody who can't be heard
def alien(t):
    k=yy/360; sky=np.stack([.10+.42*k**2.2,.05+.16*k,.24+.30*(1-k)],-1).astype(np.float32); sky+=np.exp(-((yy-226)/46)**2)[...,None]*np.array([.75,.34,.16],np.float32)*.8
    for cx,cy,r,c in ((470,92,44,(.95,.86,.70)),(536,138,17,(.62,.82,.95))):
        d=np.hypot(xx-cx,yy-cy); m=np.clip(r-d,0,1)[...,None]; sh=np.clip(.35+.75*((xx-cx)*-.6+(yy-cy)*-.5)/r+.35,0.06,1)[...,None]; sky=sky*(1-m)+m*sh*np.array(c,np.float32); sky+=np.exp(-np.maximum(d-r,0)/16)[...,None]*np.array(c,np.float32)*.10
    d=np.abs(np.hypot((xx-470)/1.0,(yy-92-(xx-470)*.32)*4.2)-86); sky+=np.exp(-(d/5)**2)[...,None]*np.array([.7,.6,.5],np.float32)*.35
    hz=232+14*np.sin(xx/57)+9*np.sin(xx/23+1)+5*np.sin(xx/11); land=np.clip((yy-hz)/1.5,0,1)[...,None]; sky=sky*(1-land)+land*np.stack([.045+0*k,.03+0*k,.075+.02*k],-1)
    for x0,h in ((60,110),(118,70),(590,96),(212,46)):
        s=np.exp(-((xx-x0-12*np.sin((yy-240)/40))/(5+ (yy-(240-h))*.05))**2)*((yy>240-h)&(yy<262)); sky*=(1-.92*s)[...,None]; b=np.hypot((xx-x0-6),(yy-(240-h))*1.4); sky*=(1-.92*np.clip((h*.24-b)/2,0,1))[...,None]; sky+=np.exp(-(np.abs(b-h*.24)/2.2)**2)[...,None]*np.array([.1,.55,.6],np.float32)*.5
    # somebody: a shape with no edges
    q=np.exp(-((xx-330-8*np.sin(t*1.7))/34)**2-((yy-238)/70)**2)+np.exp(-((xx-330-10*np.sin(t*1.7+.3))/20)**2-((yy-158)/22)**2); sky=sky*(1-.62*np.clip(q,0,1)[...,None])+np.clip(q,0,1)[...,None]*np.array([.30,.42,.60],np.float32)*(.25+.10*math.sin(t*9))
    return np.clip(sky,0,1)
mk=np.array(mark(300,r=.30,w=.075).getchannel('A')).astype(np.float32)/255; mk=np.pad(mk,((30,30),(170,170)))
def signal(i):
    t=i/12; im=alien(t); r=np.random.default_rng(i); pul=.5+.5*math.sin(t*4.2); up=np.clip((t-1.0)/1.0,0,1); g=cv2.GaussianBlur(mk,(0,0),13); im=im*(1-.45*up*g[...,None])+ (mk[...,None]*(.75+.55*pul)+g[...,None]*(.5+.5*pul))*np.array([.45,.90,1.0],np.float32)*up
    dx=(np.sin(yy[:,0]/7+t*12)*2.2+ (np.interp(np.arange(360),np.arange(0,361,24),r.normal(0,1,16))**3)*3.0); im=np.stack([np.roll(im[y],int(dx[y]),0) for y in range(360)])
    for _ in range(int(r.integers(1,4))): y=int(r.integers(0,330)); h=int(r.integers(4,26)); im[y:y+h]=np.roll(im[y:y+h],int(r.integers(-70,70)),1)*r.uniform(.7,1.5)
    im[...,0]=np.roll(im[...,0],3,1); im[...,2]=np.roll(im[...,2],-3,1); im*=(.86+.14*np.sin(yy*math.pi/1.5+t*30))[...,None]; im+=cv2.resize(r.normal(0,.045,(120,213)).astype(np.float32),(640,360),interpolation=cv2.INTER_NEAREST)[...,None]; 
    if t<.5: a=1-t*2; im=im*(1-a)+a*np.repeat(r.random((90,160)).repeat(4,0).repeat(4,1)[...,None],3,2)
    return (np.clip(im,0,1)*255).astype(np.uint8)
reel('signal.reel',[jpg(signal(i),70) for i in range(96)],12)
# --- the map
import osm
ways=osm.load(); w,h=1280,720; cx,cz,half=70,-110,330; k=w/(2*half); px=lambda p:np.array([((x-cx)*k+w/2,h/2-(z-cz)*k) for x,z in p]); im=np.zeros((h,w,3),np.float32); im[:]=(.030,.052,.105); im+=np.random.default_rng(2).normal(0,.004,(h,w))[...,None]
def ln(p,wd,c,al=1.0): l=np.zeros((h,w),np.uint8); cv2.polylines(l,[np.round(px(p)*16).astype(np.int32)],False,255,wd,cv2.LINE_AA,4); a=l.astype(np.float32)[...,None]/255*al; return a,np.array(c,np.float32)
def fillp(p,c): 
    global im; l=np.zeros((h,w),np.uint8); cv2.fillPoly(l,[np.round(px(p)*16).astype(np.int32)],255,cv2.LINE_AA,4); a=l.astype(np.float32)[...,None]/255; im=im*(1-a)+a*np.array(c,np.float32)
for i,p,t in ways:
    if t.get('natural')=='water' and len(p)>3: fillp(p,(.045,.17,.30))
for i,p,t in ways:
    if t.get('waterway')=='canal': a,c=ln(p,18,(.045,.17,.30)); im=im*(1-a)+a*c
for i,p,t in ways:
    if 'building' in t and len(p)>3: fillp(p,(.075,.115,.19))
for wd,ks,c in ((5,('service',),(.09,.14,.22)),(10,('residential','tertiary'),(.16,.28,.42)),(22,('primary','secondary'),(.30,.44,.58))):
    for i,p,t in ways:
        if t.get('highway') in ks: a,q=ln(p,wd,c); im=im*(1-a)+a*q
glo=cv2.GaussianBlur(im,(0,0),9); im=np.clip(im+glo*.35,0,1); P=Image.fromarray((enc(im*.9)*255).astype(np.uint8)).convert('RGBA')
def icon(kind,s=150):
    S=4; i=Image.new('RGBA',(s*S,s*S)); d=ImageDraw.Draw(i); u=s*S/100; R=lambda *q,**z:d.rounded_rectangle([v*u for v in q],z.pop('r',3)*u,**z); L=lambda p,w_,c:d.line([(a*u,b*u) for a,b in p],fill=c,width=int(w_*u),joint='curve'); poly=lambda p,c:d.polygon([(a*u,b*u) for a,b in p],fill=c); d.ellipse([3*u,3*u,97*u,97*u],fill=(16,34,62,240),outline=(120,214,255,255),width=int(3*u))
    if kind=='home': poly([(18,50),(50,22),(82,50)],(230,120,84,255)); R(27,48,73,78,fill=(246,232,206,255)); R(44,58,57,78,fill=(120,72,48,255),r=2); R(31,54,41,64,fill=(255,206,110,255),r=1); R(60,54,70,64,fill=(255,206,110,255),r=1)
    if kind=='pre': R(14,44,56,74,fill=(70,190,176,255)); poly([(10,46),(35,26),(60,46)],(232,104,84,255)); R(30,56,41,74,fill=(255,214,92,255),r=2); L([(64,76),(70,40),(76,76)],3.2,(255,196,84,255)); L([(84,76),(88,40),(92,76)],3.2,(255,196,84,255)); L([(68,40),(90,40)],3.6,(255,196,84,255)); L([(75,41),(74,62)],1.6,(235,240,250,255)); L([(84,41),(83,62)],1.6,(235,240,250,255)); L([(72,63),(86,63)],4,(110,170,255,255))
    if kind=='school': R(12,46,88,76,fill=(206,98,74,255)); R(38,34,62,76,fill=(246,232,206,255)); poly([(36,36),(50,24),(64,36)],(70,96,130,255)); R(45,60,55,76,fill=(92,60,44,255),r=1); [R(x,54,x+9,63,fill=(255,214,120,255),r=1) for x in (17,28,65,76)]; L([(50,24),(50,10)],2,(230,235,245,255)); poly([(51,10),(64,14),(51,18)],(255,206,84,255)); d.ellipse([46*u,40*u,54*u,48*u],fill=(70,96,130,255))
    if kind=='shop': R(14,42,86,76,fill=(246,232,206,255)); [poly([(14+i*12,30),(26+i*12,30),(26+i*12,46),(14+i*12,46)],((232,92,84,255),(255,250,244,255))[i%2]) for i in range(6)]; R(20,52,48,70,fill=(150,220,255,255),r=1); R(56,50,72,76,fill=(110,150,190,255),r=1); 
    if kind=='lake': [L([(18+i*0,44+j*14),(34,38+j*14),(50,44+j*14),(66,38+j*14),(82,44+j*14)],5,(120,200,255,255)) for i in (0,) for j in range(3)]
    return i.resize((s,s),Image.LANCZOS)
places=dict(home=(-6,2),pre=(128,-42),school=(158,-128),shop=(24,-330),lake=(62,62)); order=[]
for n,(x,z) in places.items(): q=px([(x,z)])[0]; ic=icon(n,170 if n!='home' else 150); P.alpha_composite(ic,(int(q[0]-ic.width/2),int(q[1]-ic.height/2))); order.append((n,q[0]/w,1-q[1]/h))
P.convert('RGB').save(O+'map.jpg',quality=92); print('MAP',[(n,round(float(a),3),round(float(b),3)) for n,a,b in order])
# --- cards for the archive: a white border, and one picture
def card(name,inside):
    W_,H_=512,640; im=Image.new('RGB',(W_,H_),(236,244,250)); d=ImageDraw.Draw(im); im.paste(inside.resize((440,440),Image.LANCZOS),(36,36)); pts=[(70+i*3.1,556+24*math.sin(i*.42)*math.exp(-((i-60)/34)**2)) for i in range(121)]; d.line(pts,fill=(60,130,190),width=9,joint='curve'); im.save(O+name,quality=92)
a=Image.new('RGBA',(512,512),(12,30,56,255)); m=glow(mark(430,color=(150,232,255)),16,(60,170,255),1.0); a.alpha_composite(m,(41,41)); card('ui_card_sign.jpg',a.convert('RGB'))
if os.path.exists(W+'paul_portrait.jpg'): card('ui_card_paul.jpg',Image.open(W+'paul_portrait.jpg').convert('RGB'))
# --- wooden blocks, eight kinds
def blocks():
    import cairocffi as cairo, glob
    f=sorted(glob.glob('/home/claude/ph/textures/oak_veneer_01/*[dD]iff*')+glob.glob('/home/claude/ph/textures/oak_veneer_01/*col*')); wood=cv2.imread(f[0])[...,::-1] if f else np.full((1024,1024,3),190,np.uint8); wood=cv2.resize(wood,(1024,1024),interpolation=cv2.INTER_AREA).astype(np.float32)/255; g=wood.mean(-1,keepdims=True); wood=np.clip((wood*.55+g*.45)*np.array([1.62,1.36,1.02])+.10,0,1)
    S=1024; out=np.zeros((S,S*2,3),np.uint8); paints=[(.80,.20,.17),(.10,.42,.66),(.95,.68,.12),(.20,.56,.33),(.55,.28,.62),(.93,.44,.14),(.14,.55,.58),(.86,.33,.50)]; c=512
    for i in range(8):
        w=cv2.resize(np.roll(wood,(i*137,i*211),(0,1))[:560,:560],(c,c)); sf=cairo.ImageSurface(cairo.FORMAT_ARGB32,c,c); d=cairo.Context(sf); p=paints[i]; d.set_source_rgba(*p,1)
        d.set_line_width(34); r=46; x0,x1=44,c-44
        d.new_sub_path(); d.arc(x1-r,x0+r,r,-math.pi/2,0); d.arc(x1-r,x1-r,r,0,math.pi/2); d.arc(x0+r,x1-r,r,math.pi/2,math.pi); d.arc(x0+r,x0+r,r,math.pi,1.5*math.pi); d.close_path(); d.stroke()
        m=c/2
        if i==0: [d.line_to(m+(130 if k%2==0 else 56)*math.sin(k*math.pi/5),m+8-(130 if k%2==0 else 56)*math.cos(k*math.pi/5)) for k in range(10)]; d.close_path(); d.fill()
        elif i==1: d.arc(m-10,m,120,0,2*math.pi); d.fill(); d.set_operator(cairo.OPERATOR_CLEAR); d.arc(m+48,m-30,104,0,2*math.pi); d.fill()
        elif i==2: d.arc(m,m,66,0,2*math.pi); d.fill(); d.set_line_width(24); d.set_line_cap(cairo.LINE_CAP_ROUND); [(d.move_to(m+94*math.cos(k*math.pi/4),m+94*math.sin(k*math.pi/4)),d.line_to(m+132*math.cos(k*math.pi/4),m+132*math.sin(k*math.pi/4)),d.stroke()) for k in range(8)]
        elif i==3: d.move_to(m,m+128); d.curve_to(m-150,m+20,m-60,m-130,m,m-136); d.curve_to(m+60,m-130,m+150,m+20,m,m+128); d.fill(); d.set_operator(cairo.OPERATOR_CLEAR); d.set_line_width(14); d.move_to(m,m+110); d.line_to(m,m-60); d.stroke()
        elif i==4: d.arc(m,m,84,0,2*math.pi); d.fill(); d.set_line_width(22); d.save(); d.translate(m,m); d.rotate(-.35); d.scale(1,.30); d.arc(0,0,142,0,2*math.pi); d.restore(); d.stroke()
        elif i==5: d.move_to(m,m-140); d.curve_to(m+76,m-70,m+58,m+40,m+48,m+84); d.line_to(m-48,m+84); d.curve_to(m-58,m+40,m-76,m-70,m,m-140); d.fill(); d.move_to(m-52,m+20); d.line_to(m-104,m+104); d.line_to(m-44,m+84); d.close_path(); d.fill(); d.move_to(m+52,m+20); d.line_to(m+104,m+104); d.line_to(m+44,m+84); d.close_path(); d.fill(); d.move_to(m-24,m+96); d.line_to(m,m+146); d.line_to(m+24,m+96); d.close_path(); d.fill(); d.set_operator(cairo.OPERATOR_CLEAR); d.arc(m,m-26,24,0,2*math.pi); d.fill()
        elif i==6: d.move_to(m,m-140); d.curve_to(m+30,m-60,m+104,m-10,m+96,m+48); d.arc(m,m+44,96,0,math.pi); d.curve_to(m-104,m-10,m-30,m-60,m,m-140); d.fill()
        else: d.move_to(m,m+124); d.curve_to(m-190,m-10,m-110,m-150,m,m-62); d.curve_to(m+110,m-150,m+190,m-10,m,m+124); d.fill()
        a=np.ndarray((c,c,4),np.uint8,sf.get_data()).astype(np.float32)/255; al=a[...,3:4]; col=np.where(al>0,a[...,2::-1]/np.maximum(al,1e-3),0); grain=(w.mean(-1,keepdims=True)/w.mean()); q=w*(1-al*.93)+al*.93*np.clip(col*grain**.6,0,1); yy2,xx2=np.mgrid[0:c,0:c]; e=np.minimum(np.minimum(xx2,c-1-xx2),np.minimum(yy2,c-1-yy2)); q*=(.80+.20*np.clip(e/26,0,1))[...,None]
        y,x=(i//4)*c,(i%4)*c; out[y:y+c,x:x+c]=(np.clip(q,0,1)*255).astype(np.uint8)
    im=cv2.resize(out,(1024,512),interpolation=cv2.INTER_AREA); cv2.imwrite(O+'blocks.jpg',im[...,::-1],[1,92])
blocks()
