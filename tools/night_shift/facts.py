"""Read actual exported arrays, never the maker's triangle or bounds claims."""
import json
import re
from pathlib import Path

import numpy as np
from PIL import Image

from judge import BRIEFS, ROOT, digest, stamp, write

GAME = ROOT/'assets/game/night-shift'
SOURCE = ROOT/'assets/source/night-shift/v1'
MATERIALS = ROOT/'public/assets/drive/materials'
STREET = frozenset(('street.mailbox','street.bin','street.pole','street.fence','garden.fence'))      # switched by street.json
ALLOWED = STREET | frozenset(('home.sofa','home.tv','home.desk','home.shelves','traffic.suv',
                              'dogfight.fighter','traffic.sedan','traffic.van'))
MASTERS = {'sofa':'sofa', 'traffic':'traffic', 'fighter':'fighter', 'sedan':'cars', 'van':'cars',
           'mailbox':'street', 'bin':'street', 'pole':'street', 'fence':'street', 'pickets':'street'}      # the rest are furniture


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def brief_for(slot):
    require(slot in ALLOWED, 'protected or unlisted slot')
    return BRIEFS[slot]


def inside(folder, name):
    require(re.fullmatch(r'[A-Za-z0-9_-]+\.(bin|png|jpg|jpeg|gltf)', name), 'external or invalid file')
    path = folder/name
    require(not path.is_symlink() and path.is_file(), 'missing or linked file: ' + name)
    return path


def limits(brief):
    return (25000, 2048) if brief['close'] else (10000, 1024)


def image_size(path, limit):
    with Image.open(path) as im:
        require(im.format in ('PNG','JPEG') and max(im.size) <= limit, 'texture limit')
        im.load()
        return list(im.size)


def array(doc, blob, index, shape):
    require(type(index) is int and 0 <= index < len(doc['accessors']), 'bad accessor')
    a = doc['accessors'][index]
    require(a['type'] == shape and 'sparse' not in a and not a.get('normalized'), 'bad array type')
    view = doc['bufferViews'][a['bufferView']]
    require(view['buffer'] == 0 and 'byteStride' not in view, 'not a packed buffer')
    dtype = {5121:'u1', 5123:'<u2', 5125:'<u4'}[a['componentType']] if shape == 'SCALAR' else '<f4'
    require(shape == 'SCALAR' or a['componentType'] == 5126, 'bad vertex type')
    count, width = a['count'], {'SCALAR':1, 'VEC3':3, 'VEC2':2}[shape]
    start, offset = view.get('byteOffset',0), a.get('byteOffset',0)
    size = count * width * np.dtype(dtype).itemsize
    require(count > 0 and min(offset,start)>=0 and offset+size <= view['byteLength']
            and start+view['byteLength'] <= len(blob), 'truncated buffer')
    result = np.frombuffer(blob, dtype=dtype, offset=start+offset, count=count*width)
    require(np.isfinite(result).all(), 'non-finite coordinates')
    return result.reshape(count, width)


def shells(points, faces):
    # Seam vertices split at UV islands and hard edges. Weld exact positions
    # within each mesh (including material boundaries), never across touching pieces of furniture.
    coords, weld = np.unique(points, axis=0, return_inverse=True)
    tri = weld.reshape(-1)[faces]
    edges = np.concatenate((tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]))
    code = edges[:,0] * len(coords) + edges[:,1]
    reverse = edges[:,1] * len(coords) + edges[:,0]
    require(len(np.unique(code)) == len(code) and np.array_equal(np.sort(code),np.sort(reverse)),
            'hole or non-manifold edge')
    a, b, c = coords[tri].astype(float).transpose(1,0,2)
    norm = np.cross(b-a,c-a)
    require(np.all(np.linalg.norm(norm,axis=1)>1.e-13), 'degenerate face')
    parent = list(range(len(coords)))
    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for i,j in edges.tolist():
        parent[root(i)] = root(j)
    labels = np.array([root(i) for i in range(len(coords))])
    for label in set(labels):
        mask = labels[tri[:,0]] == label
        require(np.sum((a[mask]-a[mask][0])*norm[mask]) > 0, 'inverted or empty shell')
        piece = coords[labels == label]
        yield (piece.min(0), piece.max(0))


def connected(boxes, wall_tv):
    # Conservative contact test on individual shell bounds. The wall-mounted
    # TV and floor stand are separate support groups. Never require a wire.
    lo, hi = np.array(boxes).transpose(1,0,2)
    touching = (lo[:,None,:] <= hi[None,:,:]+.005).all(axis=2)
    touching &= touching.T.copy()
    reached = lo[:,1] <= .005
    if wall_tv:
        reached |= (lo[:,2] < -.14) & (lo[:,1] > .8)
    while True:
        more = np.any(touching[reached], axis=0)
        if np.array_equal(more, reached):
            break
        reached = more
    require(reached.all(), 'loose component at ' + str(lo[~reached][:2]))


def top(skin, x, z):
    """Height of the highest surface at this spot, or None."""
    a, b, c = skin.astype(float).transpose(1,0,2)
    area = (b[:,2]-c[:,2])*(a[:,0]-c[:,0])+(c[:,0]-b[:,0])*(a[:,2]-c[:,2])
    flat = np.abs(area) > 1.e-12
    a, b, c, area = a[flat], b[flat], c[flat], area[flat]
    u = ((b[:,2]-c[:,2])*(x-c[:,0])+(c[:,0]-b[:,0])*(z-c[:,2]))/area
    v = ((c[:,2]-a[:,2])*(x-c[:,0])+(a[:,0]-c[:,0])*(z-c[:,2]))/area
    under = (u>=0)&(v>=0)&(u+v<=1)
    return float((u*a[:,1]+v*b[:,1]+(1-u-v)*c[:,1])[under].max()) if under.any() else None


def fits(skin, mounts):
    # The game adds racks and spoilers at fixed spots. The model has to reach them without swallowing them.
    for mount in mounts:
        low, high = mount['y']
        for x in (mount['x'], -mount['x']):
            for z in mount['z']:
                height = top(skin, x, z)
                require(height is not None and low <= height <= high,
                        f"{mount['what']} would not sit on the model: {height and round(height,3)}, wanted {low} to {high}")


def inspect(path, brief):
    budget, pixels = limits(brief)
    try:
        doc = json.loads(path.read_bytes())
    except (UnicodeError, json.JSONDecodeError) as error:
        raise ValueError('unreadable model') from error
    require(doc['asset']['version']=='2.0' and len(doc['buffers'])==1, 'unreadable model')
    require(not any(k in doc for k in ('animations','skins','cameras','extensionsRequired','extensions'))
            and set(doc.get('extensionsUsed',[])) <= {'KHR_materials_clearcoat','KHR_materials_emissive_strength'},
            'nonvisual or unsupported data')
    require(doc['scene']==0 and len(doc['scenes'])==1 and
            sorted(doc['scenes'][0]['nodes']) == list(range(len(doc['nodes']))) and
            sorted(n['mesh'] for n in doc['nodes']) == list(range(len(doc['meshes']))) and
            all(set(n) <= {'name','mesh'} for n in doc['nodes']), 'non-static node or transform')
    buf = doc['buffers'][0]
    blob = inside(path.parent,buf['uri']).read_bytes()
    require(len(blob) == buf['byteLength'], 'truncated buffer')
    textures = {im['uri']:image_size(inside(path.parent,im['uri']),pixels) for im in doc.get('images',[])}
    declared = sum(doc['accessors'][p['indices']]['count'] for m in doc['meshes'] for p in m['primitives'])
    require(declared <= 3*budget, 'triangle limit')
    require(len(textures) <= 4 and len(blob) <= 8*1024*1024, 'memory budget')
    for tex in doc.get('textures',[]):
        require(0 <= tex['source'] < len(textures), 'missing texture')
    names = {m['name'] for m in doc['materials']}
    if brief['id']=='fighter':
        require('Amber reactor' in names, 'engine glow channel')
    if brief['id'] in ('traffic','sedan','van'):
        require(all('drive.traffic.'+part in names for part in ('paint','brake','alloy')), 'traffic channels')
    boxes, total, skin = [], 0, []
    for mesh in doc['meshes']:
        points, faces, offset = [], [], 0
        for p in mesh['primitives']:
            require(p.get('mode',4) == 4 and 'targets' not in p and 'extensions' not in p
                    and 0<=p['material']<len(doc['materials']), 'unsupported primitive')
            attr = p['attributes']
            verts = array(doc, blob, attr['POSITION'], 'VEC3')
            normals = array(doc, blob, attr['NORMAL'], 'VEC3')
            require(len(normals)==len(verts) and np.allclose(np.linalg.norm(normals, axis=1),1,atol=.005),
                    'invalid normals')
            mat = doc['materials'][p['material']]
            pbr = mat.get('pbrMetallicRoughness', {})
            for block in (mat, pbr):
                for field, value in block.items():
                    if field.endswith('Texture'):
                        require(0<=value['index']<len(doc.get('textures',[])) and
                                value.get('texCoord',0)==0 and 'TEXCOORD_0' in attr, 'missing texture or UVs')
            if 'TEXCOORD_0' in attr:
                require(len(array(doc,blob,attr['TEXCOORD_0'],'VEC2'))==len(verts),'invalid UVs')
            indices = array(doc,blob,p['indices'],'SCALAR').reshape(-1,3)
            total += len(indices)
            require(total <= budget, 'triangle limit')
            require(indices.max()<len(verts) and len(np.unique(indices))==len(verts), 'loose or invalid vertex')
            points.append(verts)
            skin.append(verts[indices])
            faces.append(indices.astype(np.int64)+offset)
            offset += len(verts)
        boxes.extend(shells(np.concatenate(points), np.concatenate(faces)))
    require(total>0, 'empty model')
    low, high = np.min([b[0] for b in boxes],0), np.max([b[1] for b in boxes],0)
    require(np.allclose((high-low)[[0,2,1]], brief['size'],atol=.001), 'wrong size')
    require(max(abs(low[1]),abs(low[0]+high[0]),abs(low[2]+high[2])) <= .001, 'wrong pivot')
    connected(boxes, brief['id']=='tv')
    if brief['id'] in ('traffic','sedan','van'):
        lights = [m for m in doc['meshes'] if any(doc['materials'][p['material']]['name']=='drive.traffic.brake' for p in m['primitives'])]
        require(all(len(m['primitives'])==1 for m in lights), 'brake lights share a part, so the game cannot switch them')
    fits(np.concatenate(skin), brief.get('mounts',[]))
    return dict(triangles=total, textures=textures, shells=len(boxes), geometryBytes=len(blob))


def provenance(brief):
    if not brief['scan']:
        return []
    registry = json.loads((MATERIALS/'PROVENANCE.json').read_text())
    scan = next(a for a in registry['assets'] if a['id']==brief['scan'])
    maps = ('albedo','normal') if brief['id']=='sofa' else ('albedo',)
    files = [f for f in registry['files'] if f['asset']==brief['scan'] and f['map'] in maps]
    require(len(files)==len(maps) and registry['license']=='CC0-1.0', 'missing scan license')
    for f in files:
        require(digest(ROOT/'public'/f['path'])==f['sha256'], 'scan digest mismatch')
    return [dict(scan, license=registry['license'], files={f['path']:f['sha256'] for f in files})]


def inventory(folder):
    return {f.name:digest(f) for f in sorted(folder.iterdir()) if f.name!='license.json' and inside(folder,f.name)}


def license_card(slot, folder, scan=None):
    brief = brief_for(slot)
    name = brief['id']
    master = SOURCE/(MASTERS.get(name,'furniture')+'.py')
    maker = 'Claude' if 'report' in brief else 'Codex'
    shared = SOURCE/'forge.py'
    helpers = {'helpers':[{'path':shared.relative_to(ROOT).as_posix(),'sha256':digest(shared)}]} if 'report' in brief and not scan else {}
    return dict(helpers, slot=slot, version=1, route='find' if scan else 'build', costUSD=0,
                author=scan['authors'] if scan else f'Space Dragon project, {maker} procedural source',
                license='CC0-1.0' if scan else 'Original project work for Space Dragon. No third-party model.',
                source=scan if scan else {'path':master.relative_to(ROOT).as_posix(),'sha256':digest(master)},
                reference=brief['source'], materials=[] if scan else provenance(brief),
                conversion='Static glTF 2.0, right-handed Y up, meters, centered at floor. Three independent levels.',
                briefHash=stamp(brief), files=inventory(folder))


def check(slot, folder, create=False, scan=None):
    brief = brief_for(slot)
    card = folder/'license.json'
    require(create or (card.is_file() and not card.is_symlink()),'missing license record')
    if not create:
        actual = json.loads(card.read_text(encoding='utf-8'))
        require(actual.get('license') and actual.get('author') and actual.get('costUSD')==0, 'invalid license')
    levels = [inspect(inside(folder, f'lod{i}.gltf'), brief) for i in range(3)]
    require(all(a['triangles']>b['triangles'] for a,b in zip(levels,levels[1:])), 'distance levels not lighter')
    require(len(set(level['shells'] for level in levels))==1,'part lost at distance')
    expected = dict(license_card(slot, folder, scan), levels=levels)
    if create:
        require(not card.exists(), 'existing card')
        write(card,expected)
    else:
        require(expected==actual, 'license, source or content mismatch')
    return expected
