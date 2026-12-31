"""Draft offline geometry for artist review. Preserves the input meshes and texture images."""
from pathlib import Path
import struct, json, io, sys
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix, diags

def read(f):
    raw = f.read_bytes()
    n = struct.unpack_from("<I", raw, 12)[0]
    doc = json.loads(raw[20:20+n])
    return doc, bytearray(raw[28+n:])

def write(f, doc, blob):
    doc["buffers"][0]["byteLength"] = len(blob)
    text = json.dumps(doc, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    f.write_bytes(struct.pack("<4sIII4s", b"glTF", 2, 28+len(text)+len(blob), len(text), b"JSON") +
                  text + struct.pack("<I4s", len(blob), b"BIN\0") + blob)

def unit(v):
    return v / np.maximum(np.linalg.norm(v,axis=-1,keepdims=True), 1e-9)

def color_linear(c):
    return np.where(c<.04045,c/12.92,((c+.055)/1.055)**2.4)

def smooth(x):
    t=np.clip(x,0,1)
    return t*t*(3-2*t)

def mesh(doc, blob, i):
    def array(index):
        acc=doc["accessors"][index]
        view=doc["bufferViews"][acc["bufferView"]]
        width={"VEC2":2,"VEC3":3,"VEC4":4,"SCALAR":1}[acc["type"]]
        dt={5121:"u1",5123:"<u2",5125:"<u4",5126:"<f4"}[acc["componentType"]]
        x=np.frombuffer(blob,dt,count=acc["count"]*width,offset=view.get("byteOffset",0)+acc.get("byteOffset",0)).reshape(-1,width).astype(float)
        if acc.get("normalized"): x/=np.iinfo(dt).max
        return x
    prim=doc["meshes"][i]["primitives"][0]
    return prim,{k:array(v) for k,v in prim["attributes"].items()},array(prim["indices"]).reshape(-1,3).astype(int)

def put(doc,blob,kind,x):
    a=np.ascontiguousarray(x.astype("<u4" if kind=="SCALAR" else "<f4"))
    v=len(doc["bufferViews"])
    doc["bufferViews"].append(dict(buffer=0,byteOffset=len(blob),byteLength=a.nbytes,target=34963 if kind=="SCALAR" else 34962))
    blob.extend(a.tobytes())
    acc=dict(bufferView=v,componentType=5125 if kind=="SCALAR" else 5126,type=kind,count=a.size if kind=="SCALAR" else len(a))
    if kind=="VEC3":
        acc.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
    doc["accessors"].append(acc)
    return len(doc["accessors"])-1

def enhance(doc,blob,person):
    prim,attrs,tri=mesh(doc,blob,0)
    _,eyes,_=mesh(doc,blob,1)
    v=attrs["POSITION"]
    normals=attrs["NORMAL"]
    mat=doc["materials"][prim["material"]]
    image=doc["images"][doc["textures"][mat["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]
    view=doc["bufferViews"][image["bufferView"]]
    start=view.get("byteOffset",0)
    tex=np.asarray(Image.open(io.BytesIO(blob[start:start+view["byteLength"]])).convert("RGB"))
    tx,ty=np.floor((attrs["TEXCOORD_0"]%1)*tex.shape[1::-1]).astype(int).T
    rgb=tex[ty,tx]/255.
    center=eyes["POSITION"].mean(0)
    span=np.ptp(eyes["POSITION"][:,0])
    x,y,z=((v-center)/span).T
    # Isolate dark, warm hair areas above and around the eyes. Avoid the ears and eyebrows.
    lum=rgb@np.array([.24,.65,.11])
    field=((y>.29)&(z>-.64)) | ((z<-.54)&(y>-.84)) | ((abs(x)>.75)&(y>-.35))
    if person in ["maria","luna","lyla"]:
        field|=((abs(x)>.88)|(z<-.86))&(y>-2.9)
    field &= ~((y<.36)&(y>-.48)&(abs(x)<1.25)&(z>-.96))
    field &= ~((abs(x)<.7)&(z>-.45)&(y<.42))
    field &= ~((abs(x)<.72)&(y<0))
    hair=field&(lum<{"paul":.32,"maria":.36,"luke":.445,"lyla":.515,"luna":.495}[person])
    hair&=(rgb[:,0]>rgb[:,2]*.85)&(abs(x)<2.3)
    # Relax small angular locks on a welded cage, preserving UV seams and keeping
    # the eye, nose, mouth, neck join and outfit attachment positions fixed.
    weld,first,rev=np.unique(np.round(v,6),axis=0,return_index=True,return_inverse=True)
    rev=rev.reshape(-1)
    ids=rev[tri]
    e=np.concatenate([ids[:,[0,1]],ids[:,[1,2]],ids[:,[2,0]]])
    adj=coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(len(weld),len(weld))).tocsr()
    adj=adj+adj.T
    adj.data[:]=1
    avg=diags(1/np.maximum(1,np.asarray(adj.sum(axis=1)).ravel()))@adj
    hair_weight=np.zeros(len(weld))
    np.maximum.at(hair_weight,rev,hair.astype(float))
    high=smooth((y-.24)/.23)
    back=smooth((-z-.65)/.7)
    ratio=.76 if person=='luke' else .34
    w=ratio*hair_weight*np.maximum(high,back)[first]
    jaw=smooth((-y-.28)/.32)*smooth((y+1.21)/.29)*smooth((abs(x)-.33)/.2)*smooth((z+.43)/.4)
    w=np.maximum(w,jaw[first]*(.21 if person in ('maria','paul') else .105))
    w[smooth((v[first,1]-v[:,1].min())/.016)<1]=0
    xyz=v[first].copy()
    for _ in range(6):
        xyz+=w[:,None]*(avg@xyz-xyz)
    delta=xyz-v[first]
    delta*=np.minimum(1,.005/np.maximum(1.e-9,np.linalg.norm(delta,axis=1,keepdims=True)))
    v+=delta[rev]
    v=v.astype('<f4')
    def update(sem,val):
        acc=doc['accessors'][prim['attributes'][sem]]
        bv=doc['bufferViews'][acc['bufferView']]
        off=bv.get('byteOffset',0)+acc.get('byteOffset',0)
        assert acc['componentType']==5126 and 'byteStride' not in bv
        blob[off:off+val.nbytes]=val.tobytes()
        if 'min' in acc:acc.update(min=val.min(axis=0).tolist(),max=val.max(axis=0).tolist())
    update('POSITION',v)
    gate=(w[rev]*.6)[:,None]
    nearby=cKDTree(v).query(v,k=11)[1]
    normals=unit(normals*(1-gate)+gate*normals[nearby].mean(1))
    update('NORMAL',normals.astype('<f4'))
    if 'TANGENT' in attrs:
        tg=attrs['TANGENT']
        tg[:,:3]=unit(tg[:,:3]-normals*(normals*tg[:,:3]).sum(axis=1,keepdims=True))
        update('TANGENT',tg.astype('<f4'))
    # Broad color response belongs to vertex colors. Keep the artist's maps untouched.
    tints=np.ones((len(v),3))
    def fall(x0,w,y0,h):
        return np.exp(-((abs(x)-x0)/w)**2-((y-y0)/h)**2)*smooth((z+.35)/.4)*(~hair)
    warm=fall(.49,.24,-.29,.22)
    lip=fall(0,.28,-.58,.09)
    eye=fall(.32,.20,.012,.091)
    tints*=1-warm[:,None]*[.01,.082,.071]-eye[:,None]*[.1,.13,.115]-lip[:,None]*[0,.084,.058]
    tints[hair]*=[.87,.86,.85]
    if "COLOR_0" in attrs:tints*=attrs["COLOR_0"][:,:3]
    if "COLOR_0" in attrs:
        col=attrs["COLOR_0"]
        col[:,:3]=np.clip(tints,0,1)
        update("COLOR_0",col.astype("<f4"))
    else:
        prim["attributes"]["COLOR_0"]=put(doc,blob,"VEC3",np.clip(tints,0,1))
    sel=tri[hair[tri].all(axis=1)]
    points=v[sel]
    area=np.linalg.norm(np.cross(points[:,1]-points[:,0],points[:,2]-points[:,0]),axis=1)
    count=int(np.clip(area.sum()*97000,5200,14800))
    rng=np.random.default_rng(sum(map(ord,person)))
    ts=sel[rng.choice(len(sel),count,p=area/area.sum())]
    bary=rng.dirichlet([1.25]*3,size=count)[:,None,:]
    def at(arr):return (bary@arr[ts])[:,0,:]
    base=at(v)
    n0=unit(at(normals))
    ids=cKDTree(v).query(base,k=12)[1]
    normal=unit(n0*.6+.4*unit(normals[ids].mean(1)))
    x,y,z=((base-center)/span).T
    if person=="paul":
        flow=np.stack([.74+np.sin(3.1*y)*.22,-.62+1.75*smooth((z+.45)*1.6),-.76-.4*y],axis=1)
    elif person=="luke":
        flow=np.stack([-.48+.49*np.sin(4*y+1.5*z)+x*.58,-.76+.86*smooth(y-0.54),.58+z*.95],axis=1)
    elif person=="lyla":
        flow=np.stack([x*.55-.14,-.77-.52*abs(x),.36+.58*z],axis=1)
    elif person=="maria":
        flow=np.stack([np.tanh(7*(x-.17))*.89*smooth(y+.98),-1.04+.51*y,.12+.44*z],axis=1)
    else:
        flow=np.stack([.35+x*.53,-.56+.45*y,-.73+.17*z],axis=1)
    flow+=rng.normal(0,.105,flow.shape)
    dirn=unit(flow-normal*np.sum(flow*normal,axis=1,keepdims=True))
    cross=unit(np.cross(dirn,normal))
    length=rng.uniform(.052,.167,(count,1))*span
    if person=="paul":length*=.71
    lift=span*rng.uniform(.005,.019,(count,1))
    fan=rng.normal(0,.009,(count,1))*span
    width=rng.uniform(.0011,.00242,(count,1))*span
    paint=color_linear(at(rgb))*rng.lognormal(-.025,.205,(count,1))
    paint*=np.array([.87,.84,.83])
    positions=[];norm=[];cols=[]
    for t in np.linspace(0,1,6):
        arc=4*t*(1-t)
        p=base+dirn*(t*length)+cross*(arc*fan)+normal*(-.00028*(1-t)+lift*arc-.035*length*t*t)
        for sign in (-1,1):
            positions.append(p+cross*(sign*width*(1-.942*t)))
            norm.append(unit(normal+.14*sign*cross+.09*(t-.5)*dirn))
            cols.append(np.clip(paint*(.79+.29*arc+.1*t),0,1))
    q=np.arange(count)[:,None]*12+2*np.arange(5)
    idx=np.stack([q,q+1,q+2,q+1,q+3,q+2],axis=2).reshape(-1,3)
    def pack(a):return put(doc,blob,"VEC3",np.stack(a,axis=1).reshape(-1,3))
    shader=len(doc["materials"])
    doc["materials"].append(dict(name="Brushed hair",doubleSided=True,pbrMetallicRoughness=dict(roughnessFactor=.68,metallicFactor=0)))
    block=dict(attributes=dict(POSITION=pack(positions),NORMAL=pack(norm),COLOR_0=pack(cols)),material=shader,indices=put(doc,blob,"SCALAR",idx))
    doc["nodes"].append(dict(name="Fine strands",mesh=len(doc["meshes"])))
    doc["scenes"][doc.get("scene",0)]["nodes"].append(len(doc["nodes"])-1)
    doc["meshes"].append(dict(name="Fine strands",primitives=[block]))
    return count

def make(root,out,person,look,detail):
    name=person+"-"+look+".glb"
    f=root/("Everyday" if look=="everyday" else "Suits")/name
    doc,blob=read(f)
    count=enhance(doc,blob,person)
    if detail:
        import eyes
        eyes.enrich(doc,blob,person)
    doc["asset"]["extras"]=dict(status="Unapproved local material and grooming study",strandCount=count)
    write(out/name,doc,blob)
    print(name,count,flush=True)

if __name__=="__main__":
    root=Path(sys.argv[1])
    out=root/"Studies"
    out.mkdir(exist_ok=True)
    for p in ["luke","paul","maria","lyla","luna"]:
        for k in ["everyday","suit"]:
            make(root,out,p,k,"--eyes" in sys.argv)
