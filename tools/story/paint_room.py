# The rug and the labels on the moving boxes.
import os, math, numpy as np, cv2
W='/home/claude/story/work/'; os.makedirs(W,exist_ok=True)
def paint_rug():
    d=W+'rug/'; os.makedirs(d,exist_ok=True); w,h=2048,1024; rng=np.random.default_rng(4)
    im=np.zeros((h,w,3),np.float32); im[:]=(98,72,44)        # BGR deep sea blue
    def rect(m,c): cv2.rectangle(im,(m,m),(w-1-m,h-1-m),c,-1)
    rect(0,(176,206,226)); rect(46,(98,72,44)); rect(86,(150,190,214)); rect(100,(104,78,48))
    n=9; cols=[(84,150,206),(82,104,190),(170,200,220)]
    for i in range(n):
        cx=int(200+(w-400)*i/(n-1)); 
        for j,s in enumerate((120,84,46)):
            c=[cols[(i)%2],(104,78,48),cols[2]][j]; cv2.fillPoly(im,[np.array([(cx,h//2-int(s*1.5)),(cx+s,h//2),(cx,h//2+int(s*1.5)),(cx-s,h//2)])],c)
    for y in (h//2-300,h//2+300):
        for i in range(27):
            cx=int(150+(w-300)*i/26); cv2.fillPoly(im,[np.array([(cx,y-26),(cx+24,y),(cx,y+26),(cx-24,y)])],cols[i%2] if i%3 else cols[2])
    g=rng.normal(1,.10,(h,w)).astype(np.float32); g=cv2.GaussianBlur(g,(0,0),1.0)*.6+.4*cv2.GaussianBlur(rng.normal(1,.3,(h//8,w//8)).astype(np.float32),(0,0),2).repeat(8,0).repeat(8,1)[:h,:w]
    im=np.clip(im*g[...,None],0,255); cv2.imwrite(d+'color.jpg',im.astype(np.uint8),[1,95])
    x=np.arange(w); y=np.arange(h); knit=(np.sin(x/3.1)[None]*.5+.5)*(np.sin(y/4.2)[:,None]*.5+.5); H=np.clip((knit*.5+.5*cv2.GaussianBlur(rng.random((h,w)).astype(np.float32),(0,0),1.2))*255,0,255); cv2.imwrite(d+'height.jpg',H.astype(np.uint8)); cv2.imwrite(d+'rough.jpg',np.full((64,64),235,np.uint8)); return d
def paint_label(name,word,sub=None):
    from PIL import Image, ImageDraw, ImageFont
    im=Image.new('RGB',(512,256),(244,240,230)); d=ImageDraw.Draw(im); f=ImageFont.truetype('/home/claude/story/fonts/PermanentMarker-Regular.ttf',92 if len(word)<8 else 74)
    b=d.textbbox((0,0),word,font=f); d.text(((512-b[2]+b[0])/2-b[0],(150-b[3]+b[1])/2-b[1]+(12 if sub else 50)),word,font=f,fill=(32,34,58))
    if sub: f2=ImageFont.truetype('/home/claude/story/fonts/PermanentMarker-Regular.ttf',46); b=d.textbbox((0,0),sub,font=f2); d.text(((512-b[2]+b[0])/2-b[0],176),sub,font=f2,fill=(170,50,60))
    p=W+f'label-{name}.png'; im.save(p); return p

paint_rug()
for k,v in dict(kitchen=('KITCHEN',),books=('BOOKS','heavy!'),luke=("LUKE'S","ROOM"),girls=('GIRLS','toys'),photos=('PHOTOS','careful'),misc=('MISC',)).items(): paint_label(k,*v)
