"""Patch the SD-190 room from 2308aa38. Run in Blender with a pristine room.sds argument."""
import sys, hashlib, struct
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
from seated import DATA, OUT, read
from clear_yard import components
from playroom import furnish
from setlib import bpy, clean, np

def revise(key,p,n,u,fs):
    keep=np.ones(len(p),bool)
    for part in components(list(map(tuple,p)),fs):
        x,y,z=p[part].min(0)
        X,Y,Z=p[part].max(0)
        if x>-1.30 and X<-.74 and z>1.055 and Z<2.87 and Y<1.069:
            if key=='props' and z>2.25 and y>.58:
                p[part,0]-=.39
                p[part,2]+=.165
            else:
                keep[part]=False
        if key=='props' and x>-.99 and X<-.78 and z>2 and Z<2.35 and y>.57 and Y<1.16:
            keep[part]=False  # original cable
        if key=='floor' and x>-5.81 and X<-2.19 and Y<.11 and z>-1.33 and Z<.49:
            keep[part]=False
        if key=='props' and x>-4.85 and X<-2.1 and z>1.22 and Z<3.3 and Y<2.28:
            keep[part]=False
    index=keep.cumsum()-1
    return key,p[keep],n[keep],u[keep],[index[f[keep[f].all(1)]] for f in fs]

def furniture():
    clean()
    furnish()
    bpy.context.view_layer.update()
    charts={}
    points=[]; normals=[]; uv=[]; faces=[[],[],[]]; palette=[]
    for o in sorted(bpy.context.scene.objects,key=lambda o:o.name):
        me=o.data
        color=me.materials[0].name.split('.')[1]
        if color not in palette: palette.append(color)
        k=palette.index(color)
        me.calc_loop_triangles()
        indices={}
        for tri in me.loop_triangles:
            face=o.matrix_world.to_3x3() @ tri.normal
            unit=(-face.x,face.z,-face.y)
            axis=max(range(3),key=lambda j: abs(unit[j]))
            chart=(o.name,axis,1 if unit[axis]>0 else -1,color)
            for i in tri.loops:
                v=me.loops[i].vertex_index
                normal=o.matrix_world.to_3x3() @ me.corner_normals[i].vector
                norm=tuple(round(t*127) for t in (-normal.x,normal.z,-normal.y,0))
                if (v,norm,chart) not in indices:
                    indices[v,norm]=len(points)
                    a,b,c=o.matrix_world @ me.vertices[v].co
                    points.append((-a,c,-b))
                    normals.append(norm)
                    charts.setdefault(chart,[]).append(len(points)-1)
                    uv.append(((k%32+.5)/32,(k//32+.5)/32))
                faces[1 if color in ('a9adb2','242332') else 0].append(indices[v,norm])
    assert len(palette)<=64
    from playroom_shade import bake
    uv=np.array(uv)
    bake(OUT,np.array(points),[np.array(f).reshape(-1,3) for f in faces],charts,uv,palette)
    (OUT/'palette.txt').write_text('\n'.join(palette))
    return 'play',np.array(points),np.array(normals),np.round(np.array(uv)*65535),[np.array(f).reshape(-1,3)[:,::-1] for f in faces[:2]]

def write(parts):
    result=bytearray(b'SDT1'+struct.pack('<I',len(parts)))
    for key,p,n,u,fs in parts:
        print(key,len(p),sum(map(len,fs)))
        assert len(n)==len(u)==len(p) and np.isfinite(p).all() and u.min()>=0 and u.max()<=65535
        result.extend(bytes([len(key)])+key.encode()+struct.pack('<II',len(p),len(fs)))
        for arr,dtype in [(p,'<f4'),(n,'i1'),(u,'<u2')]:
            result.extend(arr.astype(dtype).tobytes())
        for f in fs:
            assert not f.size or (f.max()<len(p) and f.min()>=0)
            result.extend(struct.pack('<I',f.size)+f.astype('<u4').tobytes())
    (DATA/'room.sds').write_bytes(result)

source=Path(sys.argv[-1]).resolve()
assert hashlib.sha256(source.read_bytes()).hexdigest()=='e65954fbefaeae9451963a7ad74788e299a6591422ab2c182d351416b08f351f'
write([revise(*part) for part in read(source)]+[furniture()])
