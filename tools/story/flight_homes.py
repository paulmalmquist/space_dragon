"""After town.py and lakeshore.py, substitute distant Tripo meshes along sky1.
The base bake keeps its original vertex ranges for repeatable repacking.
"""
from pathlib import Path
import struct
import numpy as np
from PIL import Image
from lakeshore import DATA

def groups(path):
    with path.open('rb') as f:
        assert f.read(4) == b'SDT1'
        def count():
            return struct.unpack('<I', f.read(4))[0]
        for _ in range(count()):
            name = f.read(f.read(1)[0]).decode()
            nv, ns = count(), count()
            p = np.fromfile(f, '<f4', nv*3).reshape(-1, 3)
            n = np.fromfile(f, 'i1', nv*4).reshape(-1, 4)
            uv = np.fromfile(f, '<u2', nv*2).reshape(-1, 2)
            faces = [np.fromfile(f, '<u4', count()).reshape(-1, 3) for _ in range(ns)]
            yield name, p, n, uv, faces
        assert not f.read()

def write(parts, path=DATA/'town.sds'):
    out = bytearray(b'SDT1' + struct.pack('<I',len(parts)))
    for name,p,n,uv,fs in parts:
        out.extend(bytes([len(name)])+name.encode()+struct.pack('<II',len(p),len(fs)))
        for a,dtype in [(p,'<f4'),(n,'i1'),(uv,'<u2')]:
            out.extend(a.astype(dtype).tobytes())
        for f in fs:
            assert not f.size or f.max()<len(p)
            out.extend(struct.pack('<I',f.size)+f.astype('<u4').tobytes())
    path.write_bytes(out)

def nearby(p):
    # Evaluate in the horizontal plane only. Leave the low pass over water clear.
    route = np.array([(5,1),(4,9),(-12,42),(-46,74),(-54,96),(-24,104),
        (14,84),(42,52),(64,18),(90,-5),(118,-31),(140,-78),(152,-122),
        (170,-180),(184,-236),(160,-274),(112,-281),(62,-288),(18,-290),
        (-28,-250),(-54,-188),(-46,-120),(-18,-60),(2,-20),(5,2)])
    delta = np.diff(route,axis=0)
    lots = []
    a = 0
    while p[a,1]<-.2 and abs(p[a+1,1]-2.95)<.01:
        floors = 2 if p[a+4,1]>2 else 1
        end = a+16*floors+14
        corners = p[a:a+16*floors:4*floors][:,[0,2]]
        center = corners.mean(0)
        disp = center-route[:-1]
        k = ((disp*delta).sum(1)/(delta*delta).sum(1)).clip(0,1)
        distance = np.linalg.norm(disp-k[:,None]*delta,axis=1).min()
        if 10<distance<62:
            lots.append((distance,a,end,center,corners))
        a = end
    assert a==140148, "unexpected town bake"
    return sorted(lots)

def pack():
    parts = [x for x in groups(DATA/'town.sds') if x[0]!='district']
    _,p,n,uv,fs = next(x for x in parts if x[0]=='homes')
    _,v,norm,tex,tri = next(x for x in groups(DATA/'yard.sds') if x[0]=='homes')
    # Use a bounded set, with no new renderer per roof.
    keep = np.ones(len(p),bool)
    points, normals, coords, faces = [],[],[],[]
    base = 0
    for i,(_,start,end,center,corners) in enumerate(nearby(p)[:42]):
        keep[start:end] = False
        model = (i*3)%5
        take = np.abs(v[:,2]-(-23+10*model))<5
        idx = np.full(len(v),-1)
        idx[take] = np.arange(take.sum())+base
        f = idx[tri[0]]
        faces.append(f[(f>=0).all(1)])
        base += take.sum()
        edge = corners[1]-corners[0]
        width,depth = np.linalg.norm(edge),np.linalg.norm(corners[2]-corners[1])
        axis = edge/width
        if depth>width:
            axis = np.array([-axis[1],axis[0]])
            width,depth = depth,width
        x,z = axis*(-1 if i%2 else 1)
        rot = np.array([[z,0,-x],[0,1,0],[x,0,z]])
        local = v[take].copy()
        local[:,0] -= 38.9
        local[:,2] -= -23+10*model
        local[:,1] -= .487
        scale = min(width/9.35, depth/7.65, 1.68)
        points.append(local@rot*scale+[center[0],-.04,center[1]])
        normals.append(np.column_stack([norm[take,:3]@rot,np.zeros(take.sum())]))
        coords.append(tex[take])
    fs[0] = fs[0][keep[fs[0][:,0]]]
    parts.append(('district',np.concatenate(points),np.rint(np.concatenate(normals)),
                  np.concatenate(coords),[np.concatenate(faces)]))
    print('Lots, triangles',len(points),len(parts[-1][-1][0]))
    # Cool roof light and a restrained warm return from the streetlamps.
    surface = Image.open(DATA/'yard_homes_c.jpg')
    rgb = np.asarray(surface).astype(float)
    lit = rgb*[.25,.29,.37]+np.sqrt(rgb)*[.73,.44,.20]
    Image.fromarray(lit.clip(0,255).astype('uint8')).save(DATA/'town_district_l.jpg',quality=92)
    (DATA/'town_district_c.jpg').write_bytes((DATA/'yard_homes_c.jpg').read_bytes())
    write(parts)

if __name__=='__main__':
    pack()
