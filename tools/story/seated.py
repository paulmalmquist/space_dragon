from pathlib import Path
import numpy as np, struct
ROOT=Path(__file__).resolve().parents[2]
DATA=ROOT/'unity/SpaceDragon/StoryData'
def read(name):
    with (name if isinstance(name,Path) else DATA/(name+'.sds')).open('rb') as f:
        assert f.read(4)==b'SDT1'
        def count(): return struct.unpack('<I',f.read(4))[0]
        for _ in range(count()):
            key=f.read(f.read(1)[0]).decode()
            n,k=count(),count()
            def arr(t,m): return np.fromfile(f,t,m)
            yield key,arr('<f4',3*n).reshape(-1,3),arr('i1',4*n).reshape(-1,4),arr('<u2',2*n).reshape(-1,2),[arr('<u4',count()).reshape(-1,3) for _ in range(k)]

import sys
sys.path.insert(0,str(Path(__file__).parent))
from setlib import *
OUT=ROOT/'artifacts/seated'
OUT.mkdir(parents=True,exist_ok=True)
def place(name,part):
    key,p,n,u,fs=part
    me=bpy.data.meshes.new(key)
    faces=np.concatenate(fs)[:,::-1]
    me.from_pydata((p[:,[0,2,1]]*[-1,-1,1]).tolist(),[],faces.tolist())
    me.update()
    uv=me.uv_layers.new()
    uv.data.foreach_set('uv',(u[faces.ravel()].astype('f')/65535).ravel())
    m=mat(key,rough=.72)
    nt=m.node_tree
    t=nt.nodes.new('ShaderNodeTexImage')
    t.image=image(str(DATA/f"{name}_{key.split('+')[0]}_c.jpg"))
    nt.links.new(t.outputs['Color'],nt.nodes['Principled BSDF'].inputs['Base Color'])
    obj(key,me,m)

def review(label,width,samples):
    s=clean()
    s.render.threads_mode='FIXED';s.render.threads=4
    for name in ['room','yard']:
        for part in read(OUT/'base.sds' if label=='base' and name=='room' else name): place(name,part)
    frame=mat('frame','#faf9f5')
    for z in [-2.85,-.97,.98]: box('frame',frame,-.702,1.29,z,.087,2.45,.052)
    for y in [.118,2.46]: box('rail',frame,-.70,y,-1.91,.08,.078,1.91)
    box('top',frame,-.69,2.54,0,.18,.10,5.72)
    box('handle',mat('grip','#ad966e'),-.795,1.09,-.996,.026,.40,.031)
    for y in [.912,1.268]: box('end',frame,-.76,y,-.996,.073,.025,.032)
    # Approximate the Unity LakeFence profile and keep the actual gap.
    for z0,z1 in [(-5.2,-.46),(1.26,5.2)]:
        box('vinyl',frame,10,.91,(z0+z1)/2,.064,1.8,z1-z0)
        for z in np.linspace(z0,z1,4): box('post',frame,10,.935,z,.12,1.87,.12)
        for y in [.165,1.695]: box('rail',frame,10,y,(z0+z1)/2,.1,.1,z1-z0)
    if label=='base':
        box('oak',mat('oak','#875634'),-.718,1.31,1.96,.115,2.56,1.87)
    bg=s.world.node_tree.nodes['Background']
    bg.inputs[0].default_value=(.64,.81,1,1);bg.inputs[1].default_value=1.1
    sun(-.65,-.83,.34,(1,.87,.7),3,6)
    area(-.85,1.6,0,-4,1,1,3,2,(.88,.94,1),130)
    area(-4.5,2.5,.3,-1,.6,1,3,2,(1,.89,.77),65)
    if label=='yard':
        bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'playroom.blend'))
    eye=(-4.48,1.24,.45)
    target=(-.70,1.01,.54)
    if label=='sofa':
        eye=(-3.98,1.21,2.04)
        target=(-.76,1.04,.43)
    shoot(str(OUT/(label+'.png')),eye,target,59,width,int(width*.6),samples)
    if label=='yard':
        shoot(str(OUT/'wide.png'),(-5.35,1.27,.72),(-.7,.94,-.10),74,width,int(width*.58),samples)
if __name__=='__main__':
    label,w,q=sys.argv[-3:]
    review(label,int(w),int(q))
