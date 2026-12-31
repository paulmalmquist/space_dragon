"""Render-free private asset generation. Provide a local recipe outside source control.
The recipe maps wardrobe slots to label, a local image path (reference) and an
Nx3 landmark file (points). No recognition, matching or remote requests.
"""
from pathlib import Path
import json
import sys
import groom
import portrait
import pigtails
import hair
import ear
import numpy as np
import surface
import pose
import neck


def split_collar(d, b):
    prim, attrs, t = groom.mesh(d, b, 0)
    n = len(attrs['POSITION']) - 1152
    assert n in (9895, 4616, 6225, 14414)
    assert not ((t.min(1)<n) & (t.max(1)>=n)).any()
    jacket = t[t.min(1)>=n] - n
    assert jacket.min() == 0 and jacket.max() == 1151
    prim['indices'] = groom.put(d,b,'SCALAR',t[t.max(1)<n])
    for name,v in attrs.items():
        prim['attributes'][name] = groom.put(d,b,'VEC'+str(v.shape[1]),v[:n])
    return (attrs['POSITION'][n:],attrs['NORMAL'][n:],attrs['COLOR_0'][n:],jacket)


def finish_collar(d, b, collar):
    v, normals, ao, t = collar
    # The pressure seal is folded graphite fabric, separate from the face shader.
    part = dict(attributes=dict(POSITION=groom.put(d,b,'VEC3',v),
                 NORMAL=groom.put(d,b,'VEC3',groom.unit(normals)),
                 COLOR_0=groom.put(d,b,'VEC3',ao)), indices=groom.put(d,b,'SCALAR',t),
                 material=len(d['materials']))
    d['materials'].append(dict(name='Woven seal',doubleSided=True,
        pbrMetallicRoughness=dict(baseColorFactor=[.029,.036,.048,1],roughnessFactor=.65,metallicFactor=.08)))
    d['scenes'][0]['nodes'].append(len(d['nodes']))
    d['nodes'].append(dict(name='Suit seal',mesh=len(d['meshes'])))
    d['meshes'].append(dict(name='Suit seal',primitives=[part]))


def build(root, dest, slot, look, ref):
    # Reuse the same face basis, cranium and expression in both hairstyles.
    base = 'luna' if slot == 'lyla' else slot
    folder = root / ('Everyday' if look == 'everyday' else 'Suits')
    source = folder / f'{base}-{look}.glb'
    d, b = groom.read(source)
    if look == "suit":
        collar = split_collar(d, b)
    if base == 'luna':
        ear.repair(d, b)
    if slot == 'lyla':
        pigtails.style(d, b)
    portrait.soften(d, b, base)
    if slot=='luke':
        # Fold a pointed tip of the original sculpt back into the fringe.
        prim,attrs,_ = groom.mesh(d,b,0)
        eye = groom.mesh(d,b,1)[1]['POSITION'].reshape(2,-1,3)
        span = eye[1,:,0].mean()-eye[0,:,0].mean()
        pos = attrs['POSITION']
        x,y,z = ((pos-eye.mean((0,1)))/span).T
        u = ((.681-y)/.216).clip(0,1)*((x>-.55)&(x<-.27)&(y>.44)&(z>.215))
        pos += span*np.column_stack((.060*u+.020*u*u,.147*u,-.024*u*u))
        prim['attributes']['POSITION'] = groom.put(d,b,'VEC3',pos)
    groom.enhance(d, b, base)
    strands = hair.refine(d, b, slot)
    details = portrait.map_head(d, b, base, ref['reference'], ref['points'], slot)
    if slot == 'lyla':
        if look == 'everyday':
            portrait.twin_color(d, b)
        else:
            portrait.swap_clothes(d, b, groom.read(folder / 'lyla-suit.glb'))
    if look == 'suit':
        finish_collar(d, b, collar)
    surface.finish(d, b, base, details)
    hair.finish(d, b)
    neck.apply(d,b,slot,look)
    pose.apply(d,b,slot,look)
    label = ref['label']
    assert label.replace(' ', '').isalnum()
    for collection in ('scenes', 'nodes', 'meshes', 'materials'):
        for item in d[collection]:
            if 'name' in item:
                for old in {slot, base}:
                    item['name'] = item['name'].replace(old.title(), label).replace(old, label)
            item.pop('extras', None)
    d['asset']['extras'] = dict(status='Private static study. HOLD for review.', strandCount=strands)
    b = portrait.compact(d, b)
    filename = label.lower().replace(' ', '-') + '-' + look + '.glb'
    groom.write(dest / filename, d, b)


if __name__ == '__main__':
    root = Path(sys.argv[1]).resolve(strict=True)
    recipe = json.loads(Path(sys.argv[2]).read_text(encoding='utf8'))
    assert set(recipe) == {'luke', 'paul', 'maria', 'luna', 'lyla'}
    assert len({v['label'].lower() for v in recipe.values()}) == len(recipe)
    for k in ('reference', 'points'):
        assert recipe['luna'][k] == recipe['lyla'][k]
    dest = root / 'Life'
    dest.mkdir(exist_ok=True)
    for slot in sys.argv[3:] or recipe:
        for look in ('everyday', 'suit'):
            build(root, dest, slot, look, recipe[slot])
