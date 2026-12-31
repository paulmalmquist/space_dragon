"""Cross-outfit checks on the privately fitted MakeHuman review models."""
from pathlib import Path
import json
import sys
import numpy as np
import groom
from human_review import LABELS, form
from features import ARCS, FEATURES


def mesh_index(doc):
    return {m['name']:i for i,m in enumerate(doc['meshes'])}


def check(folder):
    for slot,title in LABELS.items():
        v,q,uv=form(slot)
        height=v[:13380,1].max()
        head=height-v[FEATURES['chin_base'],1]
        assert len(q)==13378 and q.shape[1]==4
        assert uv.shape==(len(q),4,2)
        edges=np.sort(np.stack((q,np.roll(q,1,axis=1)),axis=2).reshape(-1,2),axis=1)
        distinct,counts=np.unique(edges,return_counts=True,axis=0)
        assert counts.max()==2
        links={tuple(e) for e in distinct}
        for chain in ARCS.values():
            for a,b in zip(chain,chain[1:]):
                assert (min(a,b),max(a,b)) in links
        print(title, 'stature/head height',round(height/head,2),
              'cage boundary edges',np.count_nonzero(counts==1))
        measured={}
        for look in ('everyday','suit'):
            path=folder/(title.replace(' ','-').lower()+'-'+look+'.glb')
            d,blob=groom.read(path)
            assert not d.get('animations') and not d.get('skins')
            table=mesh_index(d)
            assert ('Ceramic plates' in table)==(look=='suit')
            assert ('Flight boots' if look=='suit' else 'Lace ups') in table
            cage=d['nodes'][table['Head']]['extras']
            corners=np.asarray(cage['quads']).reshape(-1,4)
            coords=np.asarray(cage['cageMM']).reshape(-1,3)
            assert len(corners)>1700 and corners.max()<len(coords)
            assert np.all(np.diff(np.sort(corners,axis=1),axis=1)>0)
            assert 'Combed fibers' in table and 'Brow fibers' in table
            for name in ('Head','Enamel','Tongue','Lashes','Corneal lens','Sclera and iris'):
                prim,attrs,f=groom.mesh(d,blob,table[name])
                pos=attrs['POSITION']
                assert len(pos)>50 and np.isfinite(pos).all()
                assert f.min()>=0 and f.max()<len(pos)
                if name=='Corneal lens':
                    mat=d['materials'][prim['material']]
                    assert mat['alphaMode']=='BLEND'
                    assert mat['extensions']['KHR_materials_ior']['ior']==1.376
                if name=='Head':
                    assert '_SCATTER' in attrs
                    assert np.all(pos[:,1]>v[FEATURES['chin_base'],1]-.026)
                    # Collar-adjacent faces may be masked in only one outfit.
                    # Compare the entire rendered surface above the chin.
                    top=pos[:,1]>v[FEATURES['chin_base'],1]
                    actual=f[top[f].all(1)]
                    selected,tri=np.unique(actual,return_inverse=True)
                    pos,f=pos[selected],tri.reshape(-1,3)
                if look=='everyday':
                    measured[name]=(pos,f)
                else:
                    for a,b in zip((pos,f),measured[name],strict=True):
                        np.testing.assert_array_equal(a,b)
            print(path.name,'control quads',len(corners),'matched parts',len(measured),flush=True)
    print('PASS: both outfits per study, face cage and separate optical and oral parts')


if __name__=='__main__':
    check(Path(sys.argv[1])/'Anatomy')
