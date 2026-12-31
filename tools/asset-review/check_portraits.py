"""Read-only seam count for the exported static head assets. Coordinates in mm."""
from pathlib import Path
import sys
import numpy as np
import json
import groom as g
# Approximate eye centres and interpupillary distances from the source meshes.
FRAME = {'luke':(1039,68,51),'luna':(801,38,48),'lyla':(801,38,48),
         'paul':(1687,96,64),'maria':(1588,33,59)}

def verify(path,role):
    d,b=g.read(path)
    p,a,t=g.mesh(d,b,0)
    from eyes import accessor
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
    return gap+excess


if __name__ == '__main__':
    dest = Path(sys.argv[1]) / 'Portraits'
    labels = json.loads(Path(sys.argv[2]).read_text(encoding='utf8'))
    assert len(labels) == 5
    total = sum(verify(dest / (title.lower().replace(' ', '-') + '-' + k + '.glb'), name)
                for name, title in labels.items() for k in ('everyday','suit'))
    sys.exit(1 if total else 0)
