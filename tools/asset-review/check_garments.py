"""No scene writes. Intersection counts are BVH surface pairs, hand depth is lateral clearance."""
import csv
import sys
from pathlib import Path
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree


src,dest,count,start=sys.argv[sys.argv.index('--')+1:]
src=Path(src).resolve()
assert bpy.app.background and not bpy.app.online_access
bpy.ops.wm.open_mainfile(filepath=str(src),load_ui=False,use_scripts=False)
scene=bpy.context.scene
rig,skin,tee,sh=[scene.objects[k] for k in ('Ty for Genesis 9','Ty for Genesis 9 Mesh','G9 Base Shirt Mesh','Track shorts')]
unit=rig.matrix_world.to_scale().x*1000
for ob in (skin,tee,sh):
    assert np.allclose(np.array(ob.matrix_local),np.eye(4),atol=1e-5)
    for mod in ob.modifiers:
        if mod.type=='SUBSURF':mod.levels=mod.render_levels
def xyz(seq,attr='co'):
    arr=np.empty(len(seq)*3,dtype='f')
    seq.foreach_get(attr,arr)
    return arr.reshape(-1,3)
def get(ob):return ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
rig.data.pose_position='REST'
bpy.context.view_layer.update()
p=xyz(get(skin).polygons,'center')
v=xyz(get(skin).vertices)
tag=np.select([p[:,0]>.483,p[:,0]<-.483,p[:,2]<.66],[1,2,3],0)
hidx=np.flatnonzero(np.abs(v[:,0])>.483)
rig.data.pose_position='POSE'
bpy.context.view_layer.update()
def lateral(tree,verts):
    # Outside-to-inside first surface at the hand's actual y/z.
    peak=-999
    for x,y,z in verts.tolist():
        sign=1 if x>0 else -1
        hit,_,_,_=tree.ray_cast((sign*.5,y,z),(-sign,0.,0.),.5)
        if hit is not None:peak=max(peak,unit*(hit.x-x)*sign)
    return round(peak,2) if peak>-999 else None
out=Path(dest).resolve()
assert not out.exists()
keys=['frame','shirt_shorts','leg_shorts','other_shorts','L_shorts','R_shorts','L_shirt','R_shirt','L_shorts_mm','R_shorts_mm','L_shirt_mm','R_shirt_mm']
rows=[]
with out.open('w',newline='') as f:
    wr=csv.writer(f)
    wr.writerow(keys)
    for frame in range(int(start),int(start)+int(count)):
        scene.frame_set(frame)
        dg=bpy.context.evaluated_depsgraph_get()
        S,T,B=[BVHTree.FromObject(o,dg) for o in (sh,tee,skin)]
        assert len(get(skin).vertices)==len(v)
        def hits(tree):
            idx=np.array([j for i,j in tree.overlap(B)],dtype=int)
            return np.bincount(tag[idx],minlength=4).tolist()
        sc=hits(S)
        tc=hits(T)
        row=[frame,len(S.overlap(T)),sc[3],sc[0],*sc[1:3],*tc[1:3]]
        hand=xyz(get(skin).vertices)[hidx]
        for tree in [S,T]:
            for side in [1,-1]:
                pts=hand[(side*hand[:,0]>0)&(np.abs(hand[:,0])<.245)&(hand[:,2]<1.02)&(np.abs(hand[:,1])<.30)]
                row.append(lateral(tree,pts))
        if any(row[1:8]):print('Hit',row,flush=True)
        rows.append(row)
        wr.writerow(row)
        if frame%10==0:
            f.flush()
            print('Frame',frame,flush=True)
print('RESULTS',src.name,len(rows),out)
for i,k in enumerate(keys[1:],1):
    a=[(row[i],row[0]) for row in rows if row[i] is not None]
    if a:print(k,'positive frames',sum(x>0 for x,f in a),'max,frame',max(a))
assert not any(any(row[1:8]) for row in rows), "Visible garment intersection"
