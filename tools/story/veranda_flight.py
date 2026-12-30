"""Build local story pages from the licensed VERANDA player. Never distribute pages separately."""
from io import BytesIO
from pathlib import Path
import struct
import sys
import numpy as np
from PIL import Image
from flight_homes import groups, write, nearby, DATA


def designs(f, out):
    def count():
        return struct.unpack('<I', f.read(4))[0]

    def model():
        parts = count()
        for _ in range(2):
            v = np.fromfile(f, '<f4', count()*8).reshape(-1,8)
            faces = [np.fromfile(f, '<u2', count()).reshape(-1,3) for _ in range(parts)]
        return v, faces

    assert f.read(4) == b'ASD3'
    atlas = Image.new('RGB', (2048,1024))
    for i in range(3):
        color, normal, ao, finish = [f.read(count()) for _ in range(4)]
        if i < 2:
            atlas.paste(Image.open(BytesIO(color)).convert('RGB').resize((1024,1024)), (i*1024,0))
    atlas.save(out/'town_residence_c.jpg', quality=93)
    rgb = np.asarray(atlas, dtype=np.float32)
    lit = rgb*[.28,.32,.41]+np.sqrt(rgb)*[.74,.5,.26]
    Image.fromarray(lit.clip(0,255).astype('uint8')).save(out/'town_residence_l.jpg',quality=93)
    model()  # hydrant
    for _ in range(count()):
        f.read(24)
        v, faces = model()
        print(len(v),v[:,6:].min(0),v[:,6:].max(0))
        yield v, faces


def bake(src, out):
    assert out.resolve() != DATA.resolve()
    out.mkdir(exist_ok=True, parents=True)
    with src.open('rb') as f:
        models = list(designs(f, out))
    parts = [x for x in groups(DATA/'town.sds') if x[0]!='district']
    _,p,_,_,fs = next(x for x in parts if x[0]=='homes')
    keep = np.ones(len(p),bool)
    points, normals, coords, faces = [],[],[],[]
    base = 0
    lots = nearby(p)[:64]
    for i,(_,start,end,center,corners) in enumerate(lots):
        keep[start:end] = False
        v, batches = models[i%len(models)]
        low, high = v[:,:3].min(0), v[:,:3].max(0)
        origin = (low+high)/2
        origin[1] = low[1]
        width,_,depth = high-low
        a,b = corners[1]-corners[0], corners[2]-corners[1]
        if (width>depth) != (np.linalg.norm(a)>np.linalg.norm(b)):
            a,b = b,-a
        scale = min(np.linalg.norm(a)/width,np.linalg.norm(b)/depth,1.16)
        x,z = a/np.linalg.norm(a)*(-1 if i%2 else 1)
        rot = np.array([[x,0,z],[0,1,0],[-z,0,x]])
        for page, batch in enumerate(batches):
            idx, remap = np.unique(batch.ravel(),return_inverse=True)
            points.append((v[idx,:3]-origin)@rot*scale+[center[0],-.04,center[1]])
            normals.append(np.column_stack([v[idx,3:6]@rot*127,np.zeros(len(idx))]))
            coords.append(((v[idx,6:].clip(0,1)+[page,0])*[.5,1])*65535)
            faces.append(base+remap.reshape(-1,3))
            base += len(idx)
    fs[0] = fs[0][keep[fs[0][:,0]]]
    parts.append(('residence',np.concatenate(points),np.rint(np.concatenate(normals)),
                  np.rint(np.concatenate(coords)),[np.concatenate(faces)]))
    write(parts,out/'town.sds')
    print(len(models),len(lots),base,len(parts[-1][-1][0]))


if __name__ == '__main__':
    bake(*map(Path,sys.argv[1:]))
