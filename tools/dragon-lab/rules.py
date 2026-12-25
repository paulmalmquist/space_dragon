"""Only the wing finish and the two visible propulsion casings are eligible."""
import hashlib, math, struct, json
from pathlib import Path

FILES={'dragon-oscar-v001.glb':'7c9ed83fef05fc1d2b3bf868e44f5893742dad1682d2368c78ca24acd1ed3292',
       'dragon-oscar-mechanical-v004.glb':'b0600d36229760bc7a044c48a658c68a34efa701f2264b684d22cb08a88199e0'}
BASE={'plates':False,'vanes':0}
LIMITS={'sweep':(.05,.45), 'pitch':(.85,2.7), 'gap':(.0015,.008),
        'rough':(.21,.49), 'grain':(.03,.21), 'metal':(.56,.89),
        'stripe':(1.95,3.8), 'trim':(.009,.067)}
def require(condition,reason):
    if not condition:
        raise ValueError(reason)
def verify(src):
    for name,want in FILES.items():
        if hashlib.sha256((src/name).read_bytes()).hexdigest()!=want:
            raise ValueError('Wrong source or LFS pointer: '+name)
def validate(recipe):
    require(type(recipe) is dict and type(recipe.get('plates')) is bool
            and type(recipe.get('vanes')) is int,'invalid recipe')
    if recipe==BASE:
        return recipe
    require(set(recipe)==set(LIMITS)|{'plates','vanes'} and recipe['plates']
            and recipe['vanes'] in (12,14,16,18,20),'scope or vane limit')
    for k,(lo,hi) in LIMITS.items():
        require(type(recipe[k]) in (float,int) and lo<=recipe[k]<=hi,'unsafe '+k)
    return recipe

def inspect_glb(path,mounts):
    """Verify actual triangles, extents and anchors in the stand-alone GLB."""
    data=path.read_bytes()
    header=struct.unpack_from('<4sIIII',data)
    require(header[:3]==(b'glTF',2,len(data)) and header[4]==0x4E4F534A and len(data)<800000,'bad GLB')
    doc=json.loads(data[20:20+header[3]])
    idx=20+header[3]
    require(struct.unpack_from('<II',data,idx)==(len(data)-idx-8,0x004E4942),'missing BIN')
    buf=memoryview(data)[idx+8:]
    require(not any(k in doc for k in ('skins','animations','images','cameras','textures'))
            and len(doc['buffers'])==1 and 'uri' not in doc['buffers'][0],'unexpected dependencies')
    def items(accessor,typ):
        a=doc['accessors'][accessor]
        view=doc['bufferViews'][a['bufferView']]
        fmt={5126:'<3f',5123:'<H',5125:'<I',5121:'<B'}[a['componentType']]
        start=view.get('byteOffset',0)+a.get('byteOffset',0)
        width=struct.calcsize(fmt)
        require(a['type']==typ and ('f' in fmt)==(typ=='VEC3') and not a.get('sparse')
                and view.get('byteStride',width)==width and view['buffer']==0,'unexpected array')
        return [struct.unpack_from(fmt,buf,start+i*width) for i in range(a['count'])]
    anchors=[[x,z,-y] for x,y,z in mounts]
    counts=[0,0]
    require(sorted(doc['scenes'][doc.get('scene',0)]['nodes'])==list(range(len(doc['nodes']))),'incomplete scene')
    for node in doc['nodes']:
        require(set(node)<={'name','mesh','translation'},'unexpected transforms')
        d=[math.dist(node['translation'],a) for a in anchors]
        require(min(d)<.0001,'wrong mount')
        for prim in doc['meshes'][node['mesh']]['primitives']:
            require(prim.get('mode',4)==4,'not triangles')
            pos=items(prim['attributes']['POSITION'],'VEC3')
            indices=items(prim['indices'],'SCALAR')
            require(len(indices)%3==0 and max(i for i, in indices)<len(pos),'bad indices')
            for x,y,z in pos:
                require(math.hypot(x,y)<=.246 and -.652<=z<=.661,'engine envelope')
            counts[d.index(min(d))]+=len(indices)//3
    require(0<counts[0]==counts[1]<=6250,'engine triangle budget')
    return sum(counts)
