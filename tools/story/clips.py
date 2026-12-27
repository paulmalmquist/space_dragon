# Samples Rocketbox motion (MIT) at 30 frames a second into one small file.
# blender -b --factory-startup -P clips.py -- <list.txt> <folder of fbx> <out.sda>
import bpy, sys, struct, os, re
import numpy as np
from mathutils import Matrix
lst,src,out=sys.argv[sys.argv.index('--')+1:]
FLIP=np.array([[-1,0,0,0],[0,0,1,0],[0,-1,0,0],[0,0,0,1]],float); INV=np.linalg.inv(FLIP)
SKIP=('Jaw','Lip','Tongue','Mouth','Masseter','Caninus','EyeBlink','Cheek','Eyebrow','MNose')
FPS=30
def quats(R):
    # batch of rotation matrices to xyzw
    m=R; t=np.trace(m,axis1=-2,axis2=-1); q=np.empty(m.shape[:-2]+(4,))
    xx,yy,zz=m[...,0,0],m[...,1,1],m[...,2,2]
    k=np.stack([xx-yy-zz,yy-xx-zz,zz-xx-yy,t],-1); i=k.argmax(-1)
    def put(c,a): q[c]=a[c]
    w=np.sqrt(np.maximum(0,1+t))/2; x=np.sqrt(np.maximum(0,1+xx-yy-zz))/2; y=np.sqrt(np.maximum(0,1-xx+yy-zz))/2; z=np.sqrt(np.maximum(0,1-xx-yy+zz))/2
    s=lambda v: np.maximum(v,1e-9)*4
    A=np.stack([x,(m[...,0,1]+m[...,1,0])/s(x),(m[...,0,2]+m[...,2,0])/s(x),(m[...,2,1]-m[...,1,2])/s(x)],-1)
    B=np.stack([(m[...,0,1]+m[...,1,0])/s(y),y,(m[...,1,2]+m[...,2,1])/s(y),(m[...,0,2]-m[...,2,0])/s(y)],-1)
    C=np.stack([(m[...,0,2]+m[...,2,0])/s(z),(m[...,1,2]+m[...,2,1])/s(z),z,(m[...,1,0]-m[...,0,1])/s(z)],-1)
    D=np.stack([(m[...,2,1]-m[...,1,2])/s(w),(m[...,0,2]-m[...,2,0])/s(w),(m[...,1,0]-m[...,0,1])/s(w),w],-1)
    for j,a in enumerate((A,B,C,D)): put(i==j,a)
    return q/np.linalg.norm(q,axis=-1,keepdims=True)
blocks=[]; bones=None
for line in open(lst):
    line=line.split('#')[0].strip()
    if not line: continue
    short,name=line.split()[:2]; opts=line.split()[2:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sys.stdout.flush(); bpy.ops.import_scene.fbx(filepath=os.path.join(src,name+'.fbx'))
    arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
    sc=bpy.context.scene; fps=sc.render.fps/sc.render.fps_base
    acts=[a for a in bpy.data.actions]; lo=min(a.frame_range[0] for a in acts); hi=max(a.frame_range[1] for a in acts)
    secs=(hi-lo)/fps; n=max(2,int(round(secs*FPS))+1)
    order=[]
    def walk(b): order.append(b.name); [walk(c) for c in b.children]
    [walk(b) for b in arm.data.bones if b.parent is None]
    use=[b for b in order if not any(k in b for k in SKIP)]
    if bones is None: bones=use
    par=[bones.index(arm.data.bones[b].parent.name) if arm.data.bones[b].parent else -1 for b in bones]
    G=np.empty((n,len(bones),4,4))
    for f in range(n):
        t=lo+secs*fps*f/(n-1); sc.frame_set(int(t),subframe=t-int(t))
        mw=np.array(arm.matrix_world)
        for i,b in enumerate(bones): G[f,i]=mw@np.array(arm.pose.bones[b].matrix)
    G=FLIP@G@INV; G[...,:3,:3]/=np.linalg.norm(G[...,:3,:3],axis=-2,keepdims=True)
    L=G.copy()
    for i,p in enumerate(par):
        if p>=0: L[:,i]=np.linalg.inv(G[:,p])@G[:,i]
    Q=quats(L[...,:3,:3])
    for f in range(1,n): Q[f]*=np.sign((Q[f]*Q[f-1]).sum(-1,keepdims=True)+1e-12)
    root=G[:,0,:3,3].copy(); toe=G[...,1,3]
    rest=np.linalg.norm([0,0,1]) 
    leg=np.linalg.norm(G[0,bones.index('Bip01 L Calf'),:3,3]-G[0,bones.index('Bip01 L Thigh'),:3,3])+np.linalg.norm(G[0,bones.index('Bip01 L Foot'),:3,3]-G[0,bones.index('Bip01 L Calf'),:3,3])
    drift=(root[-1]-root[0])/secs
    foot=min(G[:,bones.index('Bip01 L Toe0'),1,3].min(),G[:,bones.index('Bip01 R Toe0'),1,3].min())
    b=[struct.pack('<B',len(short))+short.encode(),struct.pack('<iff',n,FPS,leg)]
    b.append(root.astype('<f4').tobytes()); b.append(np.round(Q*32767).astype('<i2').tobytes())
    blocks.append(b''.join(b))
    print('CLIP',short,name,'frames',n,'secs',round(secs,2),'drift',np.round(drift,3),'root0',np.round(root[0],3),'leg',round(leg,3),'toe',round(foot,3)); sys.stdout.flush()
h=[b'SDA2',struct.pack('<i',len(bones))]
for b in bones: h.append(struct.pack('<B',len(b))+b.encode())
h.append(struct.pack('<i',len(blocks)))
data=b''.join(h+blocks); open(out,'wb').write(data); print('WROTE',out,len(data),'clips',len(blocks))
