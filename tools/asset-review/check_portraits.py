"""Check static heads, surface maps and feature correspondence across outfits."""
from pathlib import Path
import sys
import numpy as np
import json
from scipy.spatial import cKDTree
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
    hair = []
    for name in ('Brow hairs','Eyelashes'):
        part, = [m for m in d['meshes'] if m['name']==name]
        att = part['primitives'][0]['attributes']
        hair.append(accessor(d,b,att['POSITION']).copy())
    face = None
    if role.lower() in ('luna','lyla'):
        x,y,z = v.T
        zone = (abs(x)<.91)&(y>-1.39)&(y<.50)&(z>-.35)
        assert zone.sum()>1000
        face = canonical(np.column_stack([a[k][zone] for k in ('POSITION','COLOR_0')]))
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
    dest = Path(sys.argv[1]) / 'Natural'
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
                    np.testing.assert_allclose(shared[k],face,atol=1e-6,rtol=0)
                else:
                    shared[k] = face
    print('Checked cornea, brow and lash positions for both outfits and the shared central face.')
    sys.exit(1 if total else 0)
