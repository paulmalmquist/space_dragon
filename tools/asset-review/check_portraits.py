"""Check static heads, surface maps and feature correspondence across outfits."""
from pathlib import Path
import sys
import numpy as np
import json
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import groom as g
from eyes import accessor
# Approximate eye centres and interpupillary distances from the source meshes.
FRAME = {'luke':(1039,68,51),'luna':(801,38,48),'lyla':(801,38,48),
         'paul':(1687,96,64),'maria':(1588,33,59)}

def verify(path,role):
    d,b=g.read(path)
    p,a,t=g.mesh(d,b,0)
    eye_idx=d['meshes'][0]['primitives'][1]['indices']
    t=np.vstack([t,accessor(d,b,eye_idx).reshape(-1,3)])
    y,z,span=FRAME[role.lower()]
    v=(a['POSITION']*1000-[0,y,z])/span
    # Equal *positions*, not necessarily equal indices or UV coordinates.
    _,first,rev=np.unique(v,axis=0,return_index=True,return_inverse=True)
    w=v[first]
    tri=rev.reshape(-1)[t]
    edges=tri[:,[[0,1],[1,2],[2,0]]].reshape(-1,2).astype(np.int64)
    key=edges.min(1)*len(w)+edges.max(1)
    _,i,count=np.unique(key,return_index=True,return_counts=True)
    edge=edges[i]
    x,y,z=w[edge].mean(1).T
    front=(abs(x)<1.06)&(y>-1.75)&(y<.79)&(z>-.49)
    gap=np.count_nonzero(front&(count==1))
    excess=np.count_nonzero(front&(count>2))
    print(path.name,len(v),len(t),'face openings',gap,'nonmanifold',excess,flush=True)
    # Compare only the referenced vertices of the film across both outfits.
    # Neck and scalp geometry legitimately change where the suit meets the head.
    eye = np.unique(accessor(d,b,eye_idx).ravel())
    def canonical(rows):
        return rows[np.lexsort(rows.T[::-1])]
    iris = canonical(a['POSITION'][eye])
    meshes = {m['name']: i for i,m in enumerate(d['meshes'])}
    transport = a['_SCATTER']
    assert transport.shape==(len(v),4) and np.isfinite(transport).all()
    assert 0 <= transport[:,3].min() < .05 and .4 < transport[:,3].max() <= 1
    part,lens,_ = g.mesh(d,b,meshes['Corneal lens'])
    ext = d['materials'][part['material']]['extensions']
    assert ext['KHR_materials_ior']['ior']==1.376
    assert ext['KHR_materials_transmission']['transmissionFactor']==1.
    offset = (lens['POSITION']-a['POSITION'][eye])*1000
    assert np.max(abs(offset[:,:2]))<.001 and 0<offset[:,2].min()<offset[:,2].max()<4
    assert {'Tear meniscus 1','Tear meniscus 2'} <= meshes.keys()
    for row in ('Upper crowns','Lower crowns'):
        if role.lower()=='paul':
            assert row not in meshes
            continue
        _,teeth,faces = g.mesh(d,b,meshes[row])
        nodes = len(teeth['POSITION'])
        arcs = np.stack((faces,faces[:,[1,2,0]]),axis=0).reshape(2,-1)
        graph = coo_matrix((np.ones(arcs.shape[1]),arcs),shape=(nodes,nodes))
        assert connected_components(graph,directed=False,return_labels=False)==8
    if path.name.endswith('-suit.glb'):
        assert 'Neck join' in meshes
    hair = [canonical(lens['POSITION'])]
    for name in ('Brow hairs','Eyelashes'):
        part, = [m for m in d['meshes'] if m['name']==name]
        att = part['primitives'][0]['attributes']
        hair.append(accessor(d,b,att['POSITION']).copy())
    face = None
    if role.lower() in ('luna','lyla'):
        x,y,z = v.T
        zone = (abs(x)<.91)&(y>-1.39)&(y<.50)&(z>-.35)
        assert zone.sum()>1000
        face = np.unique(a['POSITION'][zone],axis=0)*1000
    assert len(iris)>100 and all(len(item)>100 for item in hair)
    # Facial tessellation varies with the source outfit. Compare local
    # sampling distances in both directions, without assuming matching IDs.
    x,h,depth = v.T
    mouth = (abs(x)<.55)&(h>-1.28)&(h<-.71)&(depth>-.16)
    points = np.unique(v[mouth],axis=0)*span
    assert len(points)>1000 and np.isfinite(points).all()
    mr = d['materials'][p['material']]['pbrMetallicRoughness']
    assert mr['metallicRoughnessTexture']['texCoord']==1
    rough = a['TEXCOORD_1'][mouth,0]
    assert np.all((rough>0)&(rough<1)) and np.ptp(rough)>.05
    return gap+excess, [iris,*hair], face, points


if __name__ == '__main__':
    dest = Path(sys.argv[1]) / 'Life'
    labels = json.loads(Path(sys.argv[2]).read_text(encoding='utf8'))
    assert len(labels) == 5
    total = 0
    shared = {}
    for name,title in labels.items():
        first = None
        for k in ('everyday','suit'):
            path = dest / (title.lower().replace(' ', '-') + '-' + k + '.glb')
            errors,pair,face,points = verify(path,name)
            total += errors
            if first is None:
                first = pair
                daily = points
            else:
                for prev,new in zip(first,pair,strict=True):
                    np.testing.assert_allclose(prev,new,atol=1e-7,rtol=0)
                distances = np.concatenate([cKDTree(src).query(dst)[0]
                                            for src,dst in ((daily,points),(points,daily))])
                print(title,'mouth vertex distance in mm, p95 and max',
                      np.round(np.percentile(distances,[95,100]),4))
            if face is not None:
                if k in shared:
                    # Same underlying face with different brow and mouth poses.
                    variant = np.concatenate([cKDTree(src).query(dst)[0]
                                              for src,dst in ((shared[k],face),(face,shared[k]))])
                    print('Expression variation, mm, median / p95 / max',
                          np.round(np.percentile(variant,[50,95,100]),4))
                    assert np.median(variant)<.55 and np.percentile(variant,95)<1.8
                    assert .25<variant.max()<4.
                else:
                    shared[k] = face
    print('Checked paired irises, lenses, brows and lashes, oral geometry and expression variation.')
    sys.exit(1 if total else 0)
