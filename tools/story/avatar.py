# Turns one Microsoft Rocketbox avatar (MIT) into the story's own small format.
# blender -b --factory-startup -P avatar.py -- <config.json> <out folder>
import bpy, sys, json, struct, math, os
import numpy as np
from mathutils import Matrix, Vector
args=sys.argv[sys.argv.index('--')+1:]
cfg=json.load(open(args[0])); out=args[1]
FLIP=np.array([[-1,0,0,0],[0,0,1,0],[0,-1,0,0],[0,0,0,1]],float)   # Blender -> Unity
INV=np.linalg.inv(FLIP)
def uni(m): return FLIP@np.array(m)@INV
def quat(r):
    r=r[:3,:3]; r=r/np.linalg.norm(r,axis=0)
    q=Matrix(r.tolist()).to_quaternion(); return (q.x,q.y,q.z,q.w)
def text(b,s): e=s.encode(); b.append(struct.pack('<B',len(e))+e)

def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]; body=[o for o in bpy.data.objects if o.type=='MESH'][0]
    return arm,body

KEEP=lambda n: not any(k in n for k in ('Jaw','Lip','Tongue','Mouth','Masseter','Caninus','EyeBlink','Cheek','Eyebrow','MNose'))
# Shapes the story uses. Pairs are summed into one.
SHAPES={
 'PP':['AA_VI_01_PP'],'FF':['AA_VI_02_FF'],'TH':['AA_VI_03_TH'],'DD':['AA_VI_04_DD'],'KK':['AA_VI_05_KK'],'CH':['AA_VI_06_CH'],'SS':['AA_VI_07_SS'],
 'NN':['AA_VI_08_nn'],'RR':['AA_VI_09_RR'],'aa':['AA_VI_10_aa'],'E':['AA_VI_11_E'],'I':['AA_VI_12_I'],'O':['AA_VI_13_O'],'U':['AA_VI_14_U'],
 'blinkL':['AK_09_EyeBlinkLeft'],'blinkR':['AK_10_EyeBlinkRight'],'browDown':['AK_01_BrowDownLeft','AK_02_BrowDownRight'],'browUp':['AK_03_BrowInnerUp','AK_04_BrowOuterUpLeft','AK_05_BrowOuterUpRight'],
 'browSad':['AK_03_BrowInnerUp'],'wide':['AK_21_EyeWideLeft','AK_22_EyeWideRight'],'squint':['AK_19_EyeSquintLeft','AK_20_EyeSquintRight','AK_07_CheekSquintLeft','AK_08_CheekSquintRight'],
 'smile':['AK_44_MouthSmileLeft','AK_45_MouthSmileRight'],'frown':['AK_30_MouthFrownLeft','AK_31_MouthFrownRight'],'jaw':['AK_25_JawOpen'],'funnel':['AK_32_MouthFunnel'],
}

def main():
    arm,body=load(cfg['fbx'])
    names=[b.name for b in arm.data.bones]
    world={b.name:uni(arm.matrix_world@b.matrix_local) for b in arm.data.bones}
    # Child proportions: an overall size, then a bigger head and shorter limbs.
    size=cfg.get('size',1); grow=cfg.get('grow',{}); reach=cfg.get('reach',{})
    order=[]
    def walk(b):
        order.append(b.name); [walk(c) for c in b.children]
    [walk(b) for b in arm.data.bones if b.parent is None]
    parent={b.name:(b.parent.name if b.parent else None) for b in arm.data.bones}
    def pick(table,n,default=1.0):
        for k,v in table.items():
            if n.replace('Bip01 ','').replace('L ','').replace('R ','').startswith(k): return v
        return default
    scale={}; pos={}
    for n in order:
        p=parent[n]
        inherit=scale[p] if p else 1.0
        own=pick(grow,n,None)
        # A grown head carries its eyes and hair with it. Limbs set their own size.
        scale[n]=own*size if own is not None else (inherit if p else size)
        if p is None: pos[n]=world[n][:3,3]*size
        else: pos[n]=pos[p]+(world[n][:3,3]-world[p][:3,3])*scale[p]*pick(reach,n)
    # stand on the floor
    new={}
    for n in order:
        m=world[n].copy(); m[:3,:3]=m[:3,:3]/np.linalg.norm(m[:3,:3],axis=0); m[:3,3]=pos[n]; new[n]=m
    old={n:world[n].copy() for n in order}
    for n in order: old[n][:3,:3]=old[n][:3,:3]/np.linalg.norm(old[n][:3,:3],axis=0)
    shift={n:new[n]@np.diag([scale[n]]*3+[1])@np.linalg.inv(old[n]) for n in order}

    me=body.data; mw=np.array(body.matrix_world); nv=len(me.vertices)
    co=np.empty(nv*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
    M=FLIP@mw; V=co@M[:3,:3].T+M[:3,3]
    groups=[g.name for g in body.vertex_groups]
    W=np.zeros((nv,len(order)))
    idx={n:i for i,n in enumerate(order)}
    for v in me.vertices:
        for g in v.groups: W[v.index,idx[groups[g.group]]]+=g.weight
    # Face bones follow the head, because the shapes do that work.
    for n in order:
        if not KEEP(n): W[:,idx['Bip01 Head']]+=W[:,idx[n]]; W[:,idx[n]]=0
    W/=W.sum(1,keepdims=True)
    T=np.stack([shift[n] for n in order])              # bones,4,4
    blend=np.einsum('vb,bij->vij',W,T)
    P=np.einsum('vij,vj->vi',blend[:,:3,:3],V)+blend[:,:3,3]
    floor=P[:,1].min(); P[:,1]-=floor
    for n in order: new[n][1,3]-=floor
    # corners: position, normal, uv
    me.calc_loop_triangles()
    nl=len(me.loops); lv=np.empty(nl,int); me.loops.foreach_get('vertex_index',lv)
    uv=np.empty(nl*2); me.uv_layers[0].data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
    nor=np.empty(nl*3); me.corner_normals.foreach_get('vector',nor); nor=nor.reshape(-1,3)
    R=M[:3,:3]/np.linalg.norm(M[:3,:3],axis=0); nor=nor@R.T
    rot=blend[lv][:,:3,:3]; nor=np.einsum('lij,lj->li',rot,nor); nor/=np.linalg.norm(nor,axis=1,keepdims=True)
    tris=np.array([t.loops[:] for t in me.loop_triangles]); mat=np.array([t.material_index for t in me.loop_triangles])
    drop=[i for i,m in enumerate(me.materials) if any(k in m.name for k in cfg.get('drop',[]))]
    keep=~np.isin(mat,drop); tris=tris[keep]; mat=mat[keep]
    tris=tris[:,[0,2,1]]                                # mirrored axes, so turn the faces
    key=np.concatenate([lv[:,None],np.round(uv*8192).astype(int),np.round(nor*127).astype(int)],1)
    used=np.unique(tris); _,first,inverse=np.unique(key[used],axis=0,return_index=True,return_inverse=True)
    corner=used[first]; remap=np.full(nl,-1); remap[used]=inverse.reshape(-1); tris=remap[tris]
    src=lv[corner]; Pc=P[src]; Nc=nor[corner]; UVc=uv[corner]
    # tangents
    a,b,c=Pc[tris[:,0]],Pc[tris[:,1]],Pc[tris[:,2]]; ua,ub,uc=UVc[tris[:,0]],UVc[tris[:,1]],UVc[tris[:,2]]
    e1,e2=b-a,c-a; d1,d2=ub-ua,uc-ua; det=d1[:,0]*d2[:,1]-d2[:,0]*d1[:,1]; det=np.where(abs(det)<1e-12,1e-12,det)
    tx=(e1*d2[:,1:2]-e2*d1[:,1:2])/det[:,None]; ty=(e2*d1[:,0:1]-e1*d2[:,0:1])/det[:,None]
    tan=np.zeros_like(Pc); bit=np.zeros_like(Pc)
    for k in range(3): np.add.at(tan,tris[:,k],tx); np.add.at(bit,tris[:,k],ty)
    tan-=Nc*(tan*Nc).sum(1,keepdims=True); tan/=np.maximum(np.linalg.norm(tan,axis=1,keepdims=True),1e-9)
    sign=np.sign((np.cross(Nc,tan)*bit).sum(1)); sign[sign==0]=1
    bones=[n for n in order if KEEP(n)]; col=[idx[n] for n in bones]
    Wc=W[src][:,col]; top=np.argsort(-Wc,1)[:,:4]; tw=np.take_along_axis(Wc,top,1); tw/=tw.sum(1,keepdims=True)
    q=np.round(tw*255).astype(int); q[:,0]+=255-q.sum(1)
    b=[b'SDM3']
    b.append(struct.pack('<i',len(bones)))
    for n in bones:
        p=parent[n]
        L=new[n] if p is None else np.linalg.inv(new[p])@new[n]
        text(b,n); b.append(struct.pack('<h7f',-1 if p is None else bones.index(p),*L[:3,3],*quat(L)))
    n=len(corner); mats=[i for i in range(len(me.materials)) if (mat==i).any()]
    b.append(struct.pack('<ii',n,len(mats)))
    f8=lambda x: np.clip(np.round(x*127),-127,127).astype(np.int8)
    b.append(Pc.astype('<f4').tobytes()); b.append(np.concatenate([f8(Nc),np.zeros((n,1),np.int8)],1).tobytes())
    b.append(np.concatenate([f8(tan),f8(sign)[:,None]],1).tobytes()); b.append(UVc.astype('<f4').tobytes())
    b.append(top.astype(np.uint8).tobytes()); b.append(q.astype(np.uint8).tobytes())
    for m in mats:
        t=tris[mat==m]; text(b,me.materials[m].name.split('_',1)[1]); b.append(struct.pack('<i',t.size)); b.append(t.astype('<u2').tobytes())
    # shapes
    keys=me.shape_keys.key_blocks if me.shape_keys else {}
    recs=[]
    for label,parts in SHAPES.items():
        d=np.zeros((nv,3))
        for s in parts:
            k=np.empty(nv*3); keys[s].data.foreach_get('co',k); d+=k.reshape(-1,3)-co
        d=d@M[:3,:3].T; d=np.einsum('vij,vj->vi',blend[:,:3,:3],d)[src]
        hit=np.where(np.linalg.norm(d,axis=1)>2e-5)[0]; recs.append((label,hit,d[hit]))
    b.append(struct.pack('<i',len(recs)))
    for label,hit,d in recs:
        text(b,label); b.append(struct.pack('<i',len(hit))); b.append(hit.astype('<u2').tobytes()); b.append(d.astype('<f4').tobytes())
    data=b''.join(b); open(os.path.join(out,cfg['name']+'.sdm'),'wb').write(data)
    print('AVATAR',cfg['name'],'verts',n,'tris',len(tris),'height',round(float(Pc[:,1].max()),3),'bones',len(bones),'bytes',len(data),
        'pelvis',np.round(new['Bip01 Pelvis'][:3,3],3),'head',np.round(new['Bip01 Head'][:3,3],3),'materials',[me.materials[m].name for m in mats])
main()
