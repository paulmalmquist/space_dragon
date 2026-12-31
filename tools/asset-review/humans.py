"""Offline MakeHuman HM08 data reader. No Blender or extension dependency.

Mesh and macro sources are pinned by URL and SHA-256 in sources.json.
Ranges use the MakeHuman 1/10/25 year anchors in apps/human.py.
Parameter values are design settings, not inferred measurements.
Set SD_HUMAN_BASE to the local numeric-data folder before importing.
SD_HUMAN_MANIFEST can point to a separately stored sources.json.
"""
from functools import lru_cache
from pathlib import Path
import hashlib
import gzip
import json
import os
import numpy as np


def _base_dir():
    setting = os.environ.get('SD_HUMAN_BASE')
    if setting:
        return Path(setting).expanduser().resolve()
    here = Path(__file__).resolve().parent
    candidates = [here, here / 'Base', here.parent / 'Base']
    if here.name == 'asset-review' and here.parent.name == 'tools':
        candidates.append(here.parent.parent / 'artifacts' / 'approval' / 'Base')
    return next((folder for folder in candidates if (folder / 'base.obj').is_file()),
                candidates[-1])


ROOT = _base_dir()
MANIFEST = Path(os.environ.get('SD_HUMAN_MANIFEST') or ROOT / 'sources.json').expanduser()
SLOTS={'luke':('male',5.5),'luna':('female',3.5),'lyla':('female',3.5),
       'maria':('female',25.),'paul':('male',25.)}
STATURE={'paul':1.790,'maria':1.690,'luke':1.12,'luna':.90,'lyla':.90}


@lru_cache(None)
def _sources():
    if not MANIFEST.is_file():
        raise FileNotFoundError(
            f'Missing {MANIFEST}. Set SD_HUMAN_BASE to the local HM08 data folder '
            'or SD_HUMAN_MANIFEST to its hash inventory before importing.')
    return json.loads(MANIFEST.read_text(encoding='utf-8-sig'))


def checked(key):
    if Path(key).name != key or key not in _sources():
        raise ValueError('Unknown HM08 asset: '+str(key))
    row = _sources()[key]
    raw=(ROOT/key).read_bytes()
    if len(raw) != row['size'] or hashlib.sha256(raw).hexdigest()!=row['sha256']:
        raise ValueError('Asset digest mismatch: '+key)
    return raw

@lru_cache(None)
def _obj():
    vs=[];tc=[];f=[];ft=[];members={}
    for raw in checked('base.obj').decode('utf-8').splitlines():
        parts=raw.split()
        if not parts:continue
        key,*row=parts
        if key=='v':vs.append(tuple(map(float,row)))
        elif key=='vt':tc.append(tuple(map(float,row)))
        elif key=='g':
            group=row[0];members.setdefault(group,set())
        elif key=='f':
            refs=[s.split('/') for s in row]
            vi=tuple(int(k[0])-1 for k in refs)
            members[group].update(vi)
            if group=='body':
                f.append(vi)
                ft.append(tuple(int(k[1])-1 for k in refs))
    if len(vs)!=19158 or len(f)!=13378 or any(len(face)!=4 for face in f):
        raise ValueError('Expected MakeHuman HM08 with helper geometry')
    return np.asarray(vs),f,np.asarray(tc)[np.asarray(ft)],{k:np.array(sorted(ids),dtype=np.int32) for k,ids in members.items()}

def groups():
    """All OBJ group names -> sorted unique zero-based vertex index arrays."""
    return {k:ids.copy() for k,ids in _obj()[3].items()}

@lru_cache(None)
def _macro(gender,anchor):
    # Use the neutral equal-weight macro basis for every slot, with no ethnicity
    # classification. At average muscle and weight no additional offsets apply.
    xyz=_obj()[0].copy()
    for basis in ('african','asian','caucasian'):
        raw=gzip.decompress(checked(f'{basis}-{gender}-{anchor}.target.gz'))
        rows=np.fromstring(raw.decode('ascii'),sep=' ').reshape(-1,4)
        idx=rows[:,0].astype(np.int32)
        if idx.min()<0 or idx.max()>=len(xyz) or not np.all(np.diff(idx)>0):
            raise ValueError('Invalid vertex references in macro')
        xyz[idx]+=rows[:,1:]/3.
    return xyz

def load(slot):
    """Return (positions, body quads, per-corner UV) as independent arrays/lists.
    positions: (19158,3), metres Y-up +Z forward, sole at Y=0. Preserves all
    helper vertices for mhclo and joint indices. Quads: list of zero-based
    tuples, body only. UV: (F,4,2), OBJ V-up. Flip V once for glTF.
    """
    sex,years=SLOTS[slot.lower()]
    _,faces,uv,ids=_obj()
    if years==25.:
        xyz=_macro(sex,'young').copy()
    else:
        child=(years-1.)/9.
        xyz=(1-child)*_macro(sex,'baby')+child*_macro(sex,'child')
    xyz[:,1]-=xyz[ids['body'],1].min()
    return xyz*(STATURE[slot.lower()]/xyz[ids['body'],1].max()),faces.copy(),uv.copy()
