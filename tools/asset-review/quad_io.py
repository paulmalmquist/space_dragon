"""Private, data-only HM08 intake. OBJ face corners retain independent UVs."""
from pathlib import Path
import numpy as np
import groom as gl



def average(a,key,n):
    flat=key.ravel()
    val=a.reshape(-1,3)
    return np.column_stack([np.bincount(flat,x,minlength=n) for x in val.T])/np.bincount(flat,minlength=n).clip(1)[:,None]


def smooth(v,q,uv):
    """One Catmull-Clark step on the uncut cage, before splitting UV seams."""
    n=len(v)
    centers=v[q].mean(axis=1)
    edge=np.stack([q,np.roll(q,-1,axis=1)],axis=2)
    ij,inverse,count=np.unique(np.sort(edge.reshape(-1,2),axis=1),axis=0,
                               return_inverse=True,return_counts=True)
    idx=inverse.reshape(q.shape)
    mp=v[ij].mean(axis=1)
    edgecenters=average(centers.repeat(4,axis=0),idx,len(ij))
    epoint=np.where(count[:,None]==2,.5*(mp+edgecenters),mp)
    valence=np.bincount(q.ravel(),minlength=n).clip(1)[:,None]
    far=average(centers.repeat(4,axis=0),q,n)
    near=average(mp.repeat(2,axis=0),ij,n)
    moved=v+(far+2*near-3*v)/valence
    rim=ij[count==1]
    if len(rim):
        ids=np.unique(rim)
        ends=average(v[rim[:,::-1]],rim,n)
        moved[ids]=.75*v[ids]+.25*ends[ids]
    mask=np.bincount(q.ravel(),minlength=n)==0
    moved[mask]=v[mask]
    poles=np.arange(len(q))[:,None]*np.ones((1,4),int)+n+len(mp)
    eq=idx+n
    faces=np.stack([q,eq,poles,np.roll(eq,1,1)],axis=-1).reshape(-1,4)
    ut=(uv+np.roll(uv,-1,1))*.5
    st=np.stack([uv,ut,uv.mean(axis=1,keepdims=True).repeat(4,1),np.roll(ut,1,1)],axis=2)
    return np.vstack([moved,epoint,centers]),faces,st.reshape(-1,4,2)


def vertex_normals(v,f):
    a,b,c=v[f].transpose(1,0,2)
    n=average(np.cross(b-a,c-a).repeat(3,axis=0),f,len(v))
    n[np.linalg.norm(n,axis=1)<1.e-12]=[0,1,0]
    return gl.unit(n)


def split(name,v,q,uv,**kw):
    # Retain smooth normals across texture chart boundaries.
    tri=np.array([0,1,2,0,2,3]) if q.shape[1]==4 else np.arange(3)
    normal=vertex_normals(v,q[:,tri].reshape(-1,3))
    vert=np.column_stack((q.flatten(),uv.reshape(-1,2)))
    unique,rev=np.unique(vert,axis=0,return_inverse=True)
    ids=unique[:,0].astype(int)
    faces=rev.reshape(q.shape)[:,tri].reshape(-1,3)
    return dict(name=name,ids=ids,v=v[ids],f=faces,n=normal[ids],uv=unique[:,1:],**kw)


def fitted(z,stem,v):
    """Read MakeHuman's directed barycentric offset cage without an importer."""
    text=z.read(stem+'.mhclo').decode('utf8',errors='replace')
    xyz=np.zeros(3)
    points=[]
    active=False
    for line in text.splitlines():
        vals=line.split()
        if not vals or vals[0].startswith('#'):continue
        kind=vals[0]
        if kind in ('x_scale','y_scale','z_scale'):
            axis='xyz'.index(kind[0])
            xyz[axis]=abs(v[int(vals[1]),axis]-v[int(vals[2]),axis])/float(vals[3])
        if kind=='verts':
            active=True
        elif active and kind.isdigit():
            if len(vals)==1:
                points.append(v[int(kind)])
            else:
                refs=np.array(vals[:3],int)
                weights=np.array(vals[3:6],float)
                points.append(weights@v[refs]/weights.sum()+xyz*np.array(vals[6:9],float))
        elif active:
            break
    st=[];q=[];uv=[]
    for line in z.read(stem+'.obj').decode('utf8',errors='replace').splitlines():
        if line.startswith('vt '):st.append([float(x) for x in line.split()[1:3]])
        if line.startswith('f '):
            face=[t.split('/') for t in line.split()[1:]]
            for i in range(1,len(face)-1):
                sub=[face[j] for j in (0,i,i+1)]
                q.append([int(t[0])-1 for t in sub])
                uv.append([int(t[1])-1 for t in sub])
    return np.array(points),np.array(q),np.array(st)[np.array(uv)]


def tangent_frame(v,f,n,st):
    a,b,c=v[f].transpose(1,0,2)
    r,s,t=st[f].transpose(1,0,2)
    ds,dt=s-r,t-r
    sign=np.where(ds[:,0]*dt[:,1]-ds[:,1]*dt[:,0]<0,-1.,1.)[:,None]
    raw=((b-a)*dt[:,1:2]-(c-a)*ds[:,1:2])*sign
    bit=((c-a)*ds[:,:1]-(b-a)*dt[:,:1])*sign
    tx=average(gl.unit(raw).repeat(3,0),f,len(v))
    tx-=np.sum(n*tx,1,keepdims=True)*n
    bad=np.linalg.norm(tx,axis=1)<1.e-8
    tx[bad]=np.cross(n[bad],np.eye(3)[np.argmin(abs(n[bad]),axis=1)])
    tx=gl.unit(tx)
    bi=average(gl.unit(bit).repeat(3,0),f,len(v))
    return np.column_stack([tx,np.where((np.cross(n,tx)*bi).sum(1)<0,-1.,1.)])


def assemble(path,parts):
    doc=dict(asset=dict(version='2.0',generator='Space Dragon / HM08 private static review'),
             scene=0,scenes=[dict(nodes=[])],buffers=[{}],nodes=[],accessors=[],
             meshes=[],materials=[],images=[],textures=[],bufferViews=[])
    blob=bytearray()
    tex={}
    extensions=set()
    def texture(source):
        if source not in tex:
            data=source if isinstance(source,bytes) else Path(source).read_bytes()
            mime='image/png' if data.startswith(b'\x89PNG') else 'image/jpeg'
            doc['images'].append(dict(mimeType=mime,bufferView=len(doc['bufferViews'])))
            doc['bufferViews'].append(dict(buffer=0,byteOffset=len(blob),byteLength=len(data)))
            blob.extend(data)
            blob.extend(bytes(-len(blob)%4))
            tex[source]=len(doc['textures'])
            doc['textures'].append(dict(source=len(doc['images'])-1))
        return dict(index=tex[source])
    for i,part in enumerate(parts):
        v=np.asarray(part['v'])
        f=np.asarray(part['f'])
        assert np.isfinite(v).all() and f.shape[1]==3 and f.min()>=0 and f.max()<len(v)
        name=part['name']
        n=gl.unit(part['n']) if 'n' in part else vertex_normals(v,f)
        attr=dict(POSITION=v,NORMAL=n)
        pbr=dict(roughnessFactor=part.get('rough',.58),metallicFactor=part.get('metal',0.),
                 baseColorFactor=[*map(float,part.get('rgb',(1,1,1))),1.])
        mat=dict(name=part.get('material',name),pbrMetallicRoughness=pbr,
                 doubleSided=part.get('double',True))
        if part.get('texture') is not None:
            pbr['baseColorTexture']=texture(part['texture'])
        if part.get('normalmap') is not None:
            mat['normalTexture']=dict(**texture(part['normalmap']),scale=part.get('scale',.5))
        if 'cutoff' in part:mat.update(alphaMode='MASK',alphaCutoff=part['cutoff'])
        if 'opacity' in part:
            mat.update(alphaMode='BLEND')
            pbr['baseColorFactor'][3]=part['opacity']
            mat.setdefault('extensions',{})['KHR_materials_ior']=dict(ior=1.376)
        if 'col' in part:attr['COLOR_0']=np.clip(part['col'],0.,1.)
        if 'scatter' in part:attr['_SCATTER']=part['scatter']
        if 'uv' in part and ('normalTexture' in mat or 'baseColorTexture' in pbr):
            attr['TEXCOORD_0']=part['uv']*[1,-1]+[0,1]
        if 'normalTexture' in mat and 'tangent' not in part:
            attr['TANGENT']=tangent_frame(v,f,n,attr['TEXCOORD_0'])
        if 'tangent' in part:
            attr['TANGENT']=part['tangent']*[1,1,1,-1]
            mat.setdefault('extensions',{})['KHR_materials_anisotropy']=dict(anisotropyStrength=.63)
        if 'coat' in part:
            mat.setdefault('extensions',{})['KHR_materials_clearcoat']=dict(
                 clearcoatFactor=part['coat'],clearcoatRoughnessFactor=part.get('finish',.12))
        extensions.update(mat.get('extensions',{}))
        for k,val in attr.items():
            assert len(val)==len(v) and np.isfinite(val).all(),(name,k)
        att={k:gl.put(doc,blob,'VEC'+str(val.shape[1]),val) for k,val in attr.items()}
        prim=dict(attributes=att,indices=gl.put(doc,blob,'SCALAR',f),material=i)
        doc['materials'].append(mat)
        doc['nodes'].append(dict(name=name,mesh=i))
        if 'extras' in part:doc['nodes'][-1]['extras']=part['extras']
        doc['meshes'].append(dict(name=name,primitives=[prim]))
        doc['scenes'][0]['nodes'].append(i)
    if extensions:doc['extensionsUsed']=sorted(extensions)
    gl.write(path,doc,blob)
