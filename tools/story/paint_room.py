# The rug and the labels on the moving boxes.
import os, math, numpy as np, cv2
W='/home/claude/story/work/'; os.makedirs(W,exist_ok=True)
def paint_rug():
    """The playroom rug: a faded grey-blue vintage pattern, worn pale in places."""
    d=W+'rug/'; os.makedirs(d,exist_ok=True); w,h=2048,1024; rng=np.random.default_rng(4)
    im=np.zeros((h,w,3),np.float32); im[:]=(150,132,112)       # BGR grey-blue field
    def rect(m,c,t=-1): cv2.rectangle(im,(m,m),(w-1-m,h-1-m),c,t)
    rect(0,(104,84,66)); rect(40,(196,190,182)); rect(58,(118,98,78)); rect(118,(150,132,112))
    cv2.ellipse(im,(w//2,h//2),(330,230),0,0,360,(118,98,78),-1); cv2.ellipse(im,(w//2,h//2),(250,165),0,0,360,(200,192,182),-1); cv2.ellipse(im,(w//2,h//2),(160,100),0,0,360,(132,112,92),-1)
    for cx in (220,w-220):
        for cy in (220,h-220): cv2.circle(im,(cx,cy),70,(196,190,182),14)
    for i in range(36):
        a=i/36*2*math.pi; x=int(w/2+math.cos(a)*420); y=int(h/2+math.sin(a)*300); cv2.circle(im,(x,y),18,(186,178,168),-1)
    wear=cv2.GaussianBlur(rng.random((h//16,w//16)).astype(np.float32),(0,0),1.5); wear=cv2.resize(wear,(w,h)); wear=np.clip((wear-.48)*3.5,0,1)
    fleck=(rng.random((h,w))>.82).astype(np.float32)*cv2.GaussianBlur(rng.random((h,w)).astype(np.float32),(0,0),.8)
    pale=np.array([214,210,204],np.float32); k=np.clip(wear*.65+fleck*.35,0,.85)[...,None]
    im=im*(1-k)+pale*k
    g=rng.normal(1,.06,(h,w)).astype(np.float32); im=np.clip(im*cv2.GaussianBlur(g,(0,0),1.0)[...,None],0,255); cv2.imwrite(d+'color.jpg',im.astype(np.uint8),[1,95])
    x=np.arange(w); y=np.arange(h); knit=(np.sin(x/3.1)[None]*.5+.5)*(np.sin(y/4.2)[:,None]*.5+.5); H=np.clip((knit*.5+.5*cv2.GaussianBlur(rng.random((h,w)).astype(np.float32),(0,0),1.2))*255,0,255); cv2.imwrite(d+'height.jpg',H.astype(np.uint8)); cv2.imwrite(d+'rough.jpg',np.full((64,64),235,np.uint8)); return d
def paint_check():
    """The playroom's accent wall: big painted squares, pale grey and white, 0.4 m each (two per 0.8 m repeat)."""
    d=W+'check/'; os.makedirs(d,exist_ok=True); n=1024; rng=np.random.default_rng(5); s=n//2
    x=(np.arange(n)//s)%2; grey=(x[None,:]^x[:,None]).astype(np.float32)
    edge=np.minimum(np.abs((np.arange(n)%s)-s/2),s/2); soft=np.clip((s/2-np.minimum(edge[None,:],edge[:,None]))/1.5,0,1)   # a slightly soft painted line
    grey=cv2.GaussianBlur(grey,(0,0),.9)
    white=np.array([236,237,236],np.float32); pale=np.array([200,201,199],np.float32)                 # BGR
    im=white*(1-grey)[...,None]+pale*grey[...,None]
    roll=cv2.GaussianBlur(rng.normal(0,1,(n//4,n//4)).astype(np.float32),(0,0),2.0); roll=cv2.resize(roll,(n,n))*2.2+rng.normal(0,1.0,(n,n))
    im=np.clip(im+roll[...,None],0,255); cv2.imwrite(d+'color.jpg',im.astype(np.uint8),[1,95])
    cv2.imwrite(d+'rough.jpg',np.full((64,64),225,np.uint8)); return d
def paint_label(name,word,sub=None):
    from PIL import Image, ImageDraw, ImageFont
    im=Image.new('RGB',(512,256),(244,240,230)); d=ImageDraw.Draw(im); f=ImageFont.truetype('/home/claude/story/fonts/PermanentMarker-Regular.ttf',92 if len(word)<8 else 74)
    b=d.textbbox((0,0),word,font=f); d.text(((512-b[2]+b[0])/2-b[0],(150-b[3]+b[1])/2-b[1]+(12 if sub else 50)),word,font=f,fill=(32,34,58))
    if sub: f2=ImageFont.truetype('/home/claude/story/fonts/PermanentMarker-Regular.ttf',46); b=d.textbbox((0,0),sub,font=f2); d.text(((512-b[2]+b[0])/2-b[0],176),sub,font=f2,fill=(170,50,60))
    p=W+f'label-{name}.png'; im.save(p); return p

paint_rug(); paint_check()
for k,v in dict(kitchen=('KITCHEN',),books=('BOOKS','heavy!'),luke=("LUKE'S","ROOM"),girls=('GIRLS','toys'),photos=('PHOTOS','careful'),misc=('MISC',)).items(): paint_label(k,*v)
