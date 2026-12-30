"""Finish the shop row visible behind Luke. Run after flight_homes.py.
Use Pillow, NumPy and DejaVu Sans Bold / DejaVu Serif Bold or Windows fonts.
"""
import json
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from flight_homes import DATA, groups, write

SIZE = 2048
SOURCE = DATA.parents[2] / 'assets/game/cars/tripo-v1'
NAMES = ['F L O R A', 'THE BOOK NOOK', 'BAY   CAFE', 'KINETIC',
         'M A R K E T', 'LAKE BAKERY', 'GROVE', 'CYCLE WORKS',
         'PALM  &  PINE', 'TERRACE', 'STUDIO 12', 'S U N D A Y']
ACCENTS = [(255,177,109),(106,210,189),(251,226,187),(235,128,98),
           (144,204,225),(253,210,148),(171,211,141)]


def storefront(i):
    # Recessed shops are lit selectively. In closed bays a grille sits behind
    # the glass and the light comes from the soffit rather than the interior.
    rng = random.Random(i+728)
    shop = Image.new('RGB',(672,304),(58,58,61))
    d = ImageDraw.Draw(shop)
    trim = ACCENTS[i%len(ACCENTS)]
    opened = i in (0,2,4,5,8,11)
    for y in range(304):
        amount = .31+.64*np.exp(-((y-72)/85)**2)+.2*np.exp(-((y-192)/69)**2)
        d.line((0,y,672,y),tuple(round(c*amount) for c in (73,71,69)))
    for x in range(28,670,84):
        d.line((x,0,x,117),fill=(29,32,38))
    d.rectangle((44,114,628,303),fill=(10,15,21))
    for j in range(8):
        x=51+j*72
        lamp = opened and j not in (0,7)
        for y in range(125,290):
            k=.4+.49*np.exp(-((y-161)/46)**2)
            d.line((x,y,x+65,y),tuple(int(v*k) for v in ((153,111,69) if lamp else (38,51,71))))
        if lamp:
            d.rectangle((x+6,144,x+59,147),fill=(251,217,161))
            for sy in (194,224,254):
                d.rectangle((x,sy,x+65,sy+5),fill=(39,28,23))
                for dx in range(3,63,9):
                    d.rectangle((x+dx,sy-rng.randint(6,21),x+dx+6,sy-1),
                                fill=rng.choice([(49,47,39),(106,65,40),(81,59,50),(97,88,62)]))
        else:
            for y in range(151,282,7):
                d.line((x,y,x+65,y),fill=(23,30,45))
        d.polygon([(x,179),(x+65,147),(x+65,168),(x,203)], fill=(47,55,63) if not lamp else (117,95,72))
        d.line((x,125,x,289),fill=(79,92,100),width=2)
        d.rectangle((x,273,x+66,290),fill=(26,30,32))
    for x in (325,347):
        d.line((x,200,x,235),fill=(200,186,158),width=3)
    d.rectangle((32,103,640,112),fill=(14,18,25))
    d.line((32,114,640,114),fill=(202,173,129) if opened else (90,100,116),width=3)
    serif = i%3==1
    fontfile = Path('C:/Windows/Fonts')/('georgiab.ttf' if serif else 'arialbd.ttf')
    font = ImageFont.truetype(str(fontfile) if fontfile.exists() else
        ('DejaVuSerif-Bold.ttf' if serif else 'DejaVuSans-Bold.ttf'),46)
    title=Image.new('RGB',shop.size)
    colour = trim if opened or i%2 else tuple(v//2 for v in trim)
    ImageDraw.Draw(title).text((336,63),NAMES[i],anchor='mm',font=font,fill=colour)
    data=np.asarray(shop,dtype=float)+np.asarray(title)+np.asarray(title.filter(ImageFilter.GaussianBlur(10)))*.6
    data += np.random.default_rng(i).normal(0,2,(304,672,1))
    return Image.fromarray(data.clip(0,255).astype('uint8'))


class Row:
    def __init__(self):
        self.albedo = Image.new('RGB',(SIZE,SIZE),(67,67,68))
        self.light = Image.new('RGB',(SIZE,SIZE),(23,27,34))
        self.positions, self.normals, self.uv, self.faces = [], [], [], []
        self.swatches = {}

    def paint(self, rgb):
        if rgb not in self.swatches:
            x = len(self.swatches)*64
            assert x < SIZE
            self.light.paste(rgb,(x,1936,x+64,2000))
            self.swatches[rgb] = ((x+32)/SIZE,1-1968/SIZE)
        return self.swatches[rgb]

    def quad(self, a,b,c,d,shade):
        base = len(self.positions)
        normal = np.cross(np.subtract(b,a),np.subtract(c,a))
        normal = normal/np.linalg.norm(normal)
        self.positions.extend([a,b,c,d])
        self.normals.extend([(*normal,0)]*4)
        self.uv.extend([self.paint(shade)]*4 if isinstance(shade,tuple) else shade)
        self.faces.extend([(base,base+1,base+2),(base,base+2,base+3)])

    def box(self,x,y,z,w,h,depth,shade,top=None):
        x0,x1=x-w/2,x+w/2
        y0,y1=y-h/2,y+h/2
        z0,z1=z-depth/2,z+depth/2
        loop=[(x0,z1),(x1,z1),(x1,z0),(x0,z0)]
        for (a,b),(c,d) in zip(loop,loop[1:]+loop[:1]):
            self.quad((a,y0,b),(c,y0,d),(c,y1,d),(a,y1,b),shade)
        self.quad(*[(a,y1,b) for a,b in loop],top or shade)

    def shops(self):
        dark=(16,19,26)
        stone=(40,40,43)
        edge=(63,64,72)
        self.box(24,2.86,-337,156,5.82,17,stone,(35,40,50))
        self.box(24,.055,-327,156,.13,3,(54,51,49))
        self.box(24,5.86,-328.48,156,.32,.38,edge)
        self.box(24,5.93,-345.42,156,.44,.22,stone)
        for i in range(12):
            x=-47.5+i*13
            u=8+(i%3)*680
            v=8+(i//3)*320
            self.light.paste(storefront(i),(u,v))
            # Looking toward -Z from the street, screen-right is world -X.
            coords=[((u+dx)/SIZE,1-(v+dy)/SIZE) for dx,dy in ((670,302),(2,302),(2,2),(670,2))]
            self.quad((x-6.5,.12,-328.44),(x+6.5,.12,-328.44),
                      (x+6.5,5.78,-328.44),(x-6.5,5.78,-328.44),coords)
            self.box(x+6.35,2.93,-328.16,.42,5.85,.72,stone,edge)
            self.box(x,3.78,-327.93,11.9,.18,1.22,dark,(47,53,64))
            for dx in (-5.52,5.52):
                self.box(x+dx,1.92,-327.55,.19,3.72,.19,stone)
                self.box(x+dx,.43,-327.55,.41,.82,.41,dark)
            for dx in (-4,0,4):
                self.box(x+dx,3.65,-327.58,.56,.07,.17,(175,147,112))
            for dx in (-3,-1.5,0,1.5,3):
                self.box(x+dx,1.97,-328.35,.066,3.45,.12,dark)
            # Service equipment, parapets, expansion joints and shadowed curbs.
            self.box(x+6.4,5.84,-337,.16,.18,16.7,stone)
            if i%3!=2:
                z=-338+(i%4)
                self.box(x,5.82,z,4.1,.12,2.6,dark)
                self.box(x,6.29,z,3.6,.93,2.1,stone,edge)
                for dx in (-.85,.85):
                    self.box(x+dx,6.78,z,1.08,.09,1.08,dark)
            if i in (1,5,8):
                self.box(x,6.32,-328.82,12.5,1.12,1.3,stone,edge)
                self.box(x,6.86,-328.78,12.9,.18,1.6,edge)
        self.box(-53.82,2.93,-328.16,.42,5.85,.72,stone,edge)

    def cars(self, spaces):
        src=json.loads((SOURCE/'cars.gltf').read_text())
        raw=(SOURCE/'cars.bin').read_bytes()
        def read(index):
            a=src['accessors'][index]
            view=src['bufferViews'][a['bufferView']]
            t={5126:'<f4',5123:'<u2',5125:'<u4'}[a['componentType']]
            n={'VEC2':2,'VEC3':3,'SCALAR':1}[a['type']]
            start=view.get('byteOffset',0)+a.get('byteOffset',0)
            return np.frombuffer(raw,t,n*a['count'],start).reshape(-1,n)
        for i,x in enumerate(spaces):
            k=(2*i+1)%5
            obj,=src['meshes'][2*k+1]['primitives']
            attrs=obj['attributes']
            mat=src['materials'][obj['material']]['pbrMetallicRoughness']
            path=src['images'][src['textures'][mat['baseColorTexture']['index']]['source']]['uri']
            image=Image.open(SOURCE/path).convert('RGB').resize((384,384), Image.Resampling.LANCZOS)
            at=(k*400+8,1320)
            self.albedo.paste(image,at)
            light=np.asarray(image)*[.36,.39,.46]+[5,7,9]
            self.light.paste(Image.fromarray(light.clip(0,255).astype('uint8')),at)
            angle=(0,3.14,.025,-.04,3.12)[i%5]
            c,s=np.cos(angle),np.sin(angle)
            transform=np.array([[-c,0,s],[0,1,0],[s,0,c]])
            base=len(self.positions)
            pts=read(attrs['POSITION'])@transform
            self.positions.extend(pts+[x,.025-pts[:,1].min(),-314])
            self.normals.extend(np.column_stack([read(attrs['NORMAL'])@transform,np.zeros(len(pts))]))
            tex=(np.clip(read(attrs['TEXCOORD_0']),0,1)*383+np.array(at)+.5)/SIZE
            tex[:,1]=1-tex[:,1]
            self.uv.extend(tex)
            self.faces.extend(read(obj['indices']).astype(int).reshape(-1,3)[:,::-1]+base)

    def finish(self):
        self.albedo.save(DATA/'town_arcade_c.jpg',quality=91)
        self.light.save(DATA/'town_arcade_l.jpg',quality=94,subsampling=0)
        return ('arcade',np.array(self.positions),np.rint(np.array(self.normals)*127),
                np.rint(np.array(self.uv)*65535),[np.array(self.faces)])


def pack():
    parts=[a for a in groups(DATA/'town.sds') if a[0]!='arcade']
    _,p,_,_,fs=next(a for a in parts if a[0]=='homes')
    # Keep the roadside sign. Use the original stalls and avoid the streetlights.
    start=169442
    assert np.allclose(np.ptp(p[start:start+20],axis=0),[156,5.8,17])
    first=start+41*20
    end=first
    spaces=[]
    while True:
        pts=p[end:end+20]
        midpoint=(pts.max(0)+pts.min(0))*.5
        if abs(midpoint[2]+314)>3:
            break
        if abs(midpoint[1]-.62)<.01:
            spaces.append(midpoint[0])
        end+=20
    assert len(spaces)==13, spaces
    ix=fs[0][:,0]
    fs[0]=fs[0][~(((ix>=start)&(ix<start+39*20)) | ((ix>=first)&(ix<end)))]
    row=Row()
    row.shops()
    row.cars(spaces)
    parts.append(row.finish())
    print('Cars',len(spaces),'Triangles',len(row.faces),'Vertices',len(row.positions))
    write(parts)


if __name__=='__main__':
    pack()
