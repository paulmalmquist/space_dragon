"""Make the downsample-safe palette and woven rug for pack_playroom.py."""
from pathlib import Path
from PIL import Image, ImageDraw
import numpy as np
root=Path(__file__).resolve().parents[2]
data=root/'unity/SpaceDragon/StoryData'
im=Image.new('RGB',(1024,1024),'#6a6c75')
d=ImageDraw.Draw(im)
for i,c in enumerate((root/'artifacts/seated/palette.txt').read_text().splitlines()):
    x,y=i%16*64,1024-i//16*64
    d.rectangle((x,y-64,x+63,y-1),'#'+c)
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
a=np.array(im,dtype='f')
a[:810]+=np.random.default_rng(7).normal(0,15,(810,1024,1))
for key,factor in [('c',1),('l',.226)]:
    Image.fromarray(np.clip(a*factor,0,255).astype('uint8')).save(data/f'room_play_{key}.jpg',quality=93,subsampling=0)
