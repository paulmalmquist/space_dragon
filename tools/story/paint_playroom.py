"""Make the downsample-safe palette and woven rug for pack_playroom.py."""
from pathlib import Path
from PIL import Image, ImageDraw
import numpy as np
root=Path(__file__).resolve().parents[2]
data=root/'unity/SpaceDragon/StoryData'
im=Image.new('RGB',(1024,1024),'#6a6c75')
d=ImageDraw.Draw(im)
for m,c,w in [(26,'#e2ddd3',5),(36,'#b7b6b2',3),(69,'#d7d4ce',6),(80,'#a3a4a4',3)]:
    d.rectangle((m,m,1024-m,818-m),outline=c,width=w)
def flower(x,y,r):
    d.polygon([(x-r,y),(x,y-r),(x+r,y),(x,y+r)],outline='#aaa8a5',width=2)
    for i,j in [(0,1),(1,0),(0,-1),(-1,0)]:
        a,b=x+i*r*.5,y+j*r*.5
        d.ellipse((a-3,b-3,a+3,b+3),'#b4b5b7')
    d.ellipse((x-2,y-2,x+2,y+2),'#f7e9d3')
for i in range(23):
    for j in range(17):
        x,y=116+i*36,121+j*36
        flower(x,y,23 if (i+j)%2 else 11)
for x in range(52,980,23):
    for y in [52,766]: flower(x,y,10)
for y in range(75,760,23):
    for x in [52,972]: flower(x,y,10)
from PIL import ImageFilter, ImageColor
out=root/'artifacts/seated'
pages=[Image.new('RGB',(2048,2048)) for _ in range(2)]
rng=np.random.default_rng(7)
for i,c in enumerate((out/'palette.txt').read_text().splitlines()):
    x,y=i%32*64,2048-i//32*64
    for j,factor in enumerate([1,.225]):
        color=tuple(round(v*factor) for v in ImageColor.getrgb('#'+c))
        pages[j].paste(color,(x,y-64,x+64,y))
bake=np.load(out/'shade.npz')
# A close weave, edge wear and broad indirect light, separate from the live TV and lamps.
for index in range(len(bake.files)//2):
    name,color,*values=bake['chart'+str(index)]
    x,y,w,h,axis,sign=map(int,values[:6])
    lo,hi=np.array(values[6:],float).reshape(2,3)
    a,b=[i for i in range(3) if i!=axis]
    size=(w,h)
    shade=Image.fromarray((255*bake[str(index)]).astype('uint8')).resize(size,Image.Resampling.BICUBIC)
    ao=np.asarray(shade.filter(ImageFilter.GaussianBlur(1.45)),float)/255
    sy,sx=np.mgrid[:h,:w]
    u=(sx+.5)/w
    v=(sy+.5)/h
    if name=='play.rug':
        base=np.array(im.crop((20,20,1004,798)).resize(size,Image.Resampling.LANCZOS),float)
    else:
        base=np.empty((h,w,3));base[:]=ImageColor.getrgb('#'+color)
    kind=name.split('.')[1]
    textile=kind in ('base','seat','pillow','throw','arm','chaise','rug','blind','roman')
    noise=rng.normal(0,.067 if textile else .015,(h,w))
    if textile:
        noise+=.037*np.cos(sx*2.65+np.sin(sy*.18))+.026*np.cos(sy*2.7)
        noise+=.045*np.cos(4*u+np.sin(16*v))+.044*np.sin(12*v+2*np.cos(6*u))
        if kind in ('roman','blind'): noise+=.09*(v-.5)-.13*np.exp(-v*25)
        elif kind!='rug':
            edge=np.minimum.reduce([u,v,1-u,1-v])
            noise+=.085*np.sin(75*u+v*8)*np.exp(-edge*8)-.22*np.exp(-((edge-.046)/.012)**2)
    if kind=='stone': noise+=rng.normal(0,.092,(h,w))
    # The room lamps sit to the right and overhead. Keep the wall continuous across checks.
    coords=[None]*3
    coords[axis]=hi[axis] if sign>0 else lo[axis]
    coords[a]=lo[a]+u*(hi[a]-lo[a])
    coords[b]=lo[b]+v*(hi[b]-lo[b])
    X,Y,Z=coords
    fill=.76+.24*np.exp(-.48*((X+1.75)**2+(Y-1.7)**2+(Z-1.5)**2))
    if axis==1: fill*=1.17 if sign==1 else .60
    if kind in ('blind','roman'): fill*=1.13
    if kind=='rug':
        for tx,tz,rx,rz in [(-1.52,1.36,.22,.22),(-2.08,1.04,.16,.15),(-2.87,1.37,.58,.32)]:
            ao*=1-.37*np.exp(-((X-tx)/rx)**2-((Z-tz)/rz)**2)
    base*=np.clip((1+noise)*ao**.45,.17,1.3)[...,None]
    glow=(ao**.72*fill)[...,None]*base*[.285,.239,.202]
    if kind in ('seat','pillow','base','chaise','throw','arm','rug','return','bin'):
        glow*=np.array([1.66,1.91,2.31])
    elif kind in ('blind','roman','fridge','splash','microwave','cabinet','door','tile','window'):
        glow*=np.array([1.36,1.45,1.55])
    for page,data_ in zip(pages,[base,glow]):
        tile=np.pad(np.clip(data_,0,255).astype('uint8'),((7,7),(7,7),(0,0)),mode='edge')
        page.paste(Image.fromarray(tile[::-1]),(x-7,2048-y-h-7))
for page,key in zip(pages,['c','l']):
    page.save(data/f'room_play_{key}.jpg',quality=94,subsampling=0)
