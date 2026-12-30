"""Project broad faces onto a shared sheet and bake local contact shade in game metres."""
import math
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SIZE = 2048
PAD = 7

def bake(out, points, faces, charts, uv, colors):
    # UVs reserve the lower two rows for small hardware swatches.
    scene = BVHTree.FromPolygons(points, [t for fs in faces for t in fs], all_triangles=True)
    items=[]
    for key,ids in charts.items():
        name,axis,sign,color=key
        a,b=[i for i in range(3) if i!=axis]
        positions=points[ids]
        lo,hi=positions.min(0),positions.max(0)
        if (hi[a]-lo[a])*(hi[b]-lo[b]) < .012 or hi[axis]-lo[axis]>.2: continue
        items.append((key,ids,lo,hi,a,b))
    for density in range(186,66,-8):
        row=0
        x,y=0,144
        packed=[]
        for key,ids,lo,hi,a,b in sorted(items,key=lambda t:t[3][t[5]]-t[2][t[5]],reverse=True):
            r=density*(1.75 if key[0]=='play.rug' else 1)
            w,h=[max(6,round((hi[i]-lo[i])*r)) for i in (a,b)]
            if x+w+2*PAD>SIZE:
                x=0
                y+=row
                row=0
            if y+h+2*PAD>SIZE: break
            packed.append((key,ids,lo,hi,a,b,x+PAD,y+PAD,w,h))
            x+=w+2*PAD
            row=max(row,h+2*PAD)
        else: break
    assert len(packed)==len(items)
    print('Furniture sheets',len(packed),density,'px/m')
    # Deterministic cosine-weighted probes. Interpolate the shade, never the fabric details.
    normals=[]
    for i in range(18):
        angle=2.399963*i
        r=math.sqrt((i+.5)/18)
        normals.append((math.cos(angle)*r,math.sin(angle)*r,math.sqrt(1-r*r)))
    records={}
    for index,((name,axis,sign,color),ids,lo,hi,a,b,x,y,w,h) in enumerate(packed):
        for k,axis2,start,dim in [(0,a,x,w),(1,b,y,h)]:
            u=(points[ids,axis2]-lo[axis2])/(hi[axis2]-lo[axis2])
            uv[ids,k]=(start+.5+(dim-1)*u)/SIZE
        nw,nh=max(2,1+w//6),max(2,1+h//6)
        shade=np.empty((nh,nw),dtype='f')
        v=Vector(lo)
        v[axis]=(hi[axis] if sign==1 else lo[axis])+sign*.003
        rays=[]
        for da,db,dn in normals:
            ray=Vector()
            ray[a],ray[b],ray[axis]=da,db,dn*sign
            rays.append(ray)
        for j in range(nh):
            v[b]=lo[b]+(hi[b]-lo[b])*(j+.5)/nh
            for i in range(nw):
                v[a]=lo[a]+(hi[a]-lo[a])*(i+.5)/nw
                weight=0
                for ray in rays:
                    d=scene.ray_cast(v,ray,.58)[3]
                    if d is not None: weight+=(1-d/.58)**2
                shade[j,i]=1-.78*weight/len(rays)
        records[str(index)]=shade
        records['chart'+str(index)]=[name,color,x,y,w,h,axis,sign,*lo,*hi]
    np.savez(out/'shade.npz',**records)
