"""Retarget the local pedestrian's walk rhythm to an offline Ty study."""
from pathlib import Path
import hashlib
import json
import sys
import numpy as np
from scipy.spatial.transform import Rotation, Slerp


def source(path, phase):
    raw = path.read_bytes()
    assert hashlib.sha256(raw).hexdigest() == '12929a45957d2a106f73ce0779c95b1697fb2b4cc0df4e7d53e25bdf9a5ca670'
    end = 20 + int.from_bytes(raw[12:16], 'little')
    gltf = json.loads(raw[20:end])

    def read(idx):
        acc = gltf['accessors'][idx]
        view = gltf['bufferViews'][acc['bufferView']]
        assert acc['componentType'] == 5126 and not view.get('byteStride')
        offset = end + 8 + view.get('byteOffset',0) + acc.get('byteOffset',0)
        size = dict(VEC3=3,VEC4=4,SCALAR=1)[acc['type']]
        return np.frombuffer(raw,'<f4',acc['count']*size,offset=offset).reshape(-1,size).astype(float)

    anim, = gltf['animations']
    channels = {}
    for c in anim['channels']:
        s = anim['samplers'][c['sampler']]
        t,v = read(s['input']).ravel(), read(s['output'])
        assert s.get('interpolation','LINEAR') == 'LINEAR'
        prop = c['target']['path']
        clock = t[-1] * np.asarray(phase)
        if prop == 'rotation':
            sample = Slerp(t, Rotation.from_quat(v))(clock).as_matrix()
        else:
            assert prop == 'translation'
            sample = np.column_stack([np.interp(clock,t,x) for x in v.T])
        channels[c['target']['node'],prop] = sample

    positions = {}
    def visit(i,xyz,mat):
        n = gltf['nodes'][i]
        vec = channels.get((i,'translation'),n.get('translation',[0,0,0]))
        xyz = xyz + (mat @ np.asarray(vec)[...,None])[...,0]
        mat = mat @ channels.get((i,'rotation'),
                Rotation.from_quat(n.get('rotation',[0,0,0,1])).as_matrix())
        positions[n['name'].replace('Bip01 ','')] = xyz
        for j in n.get('children',[]):
            visit(j,xyz,mat)
    visit(0,np.zeros((len(phase),3)),np.eye(3))
    return positions


def sample(src, dst):
    phase = np.arange(26)/26
    data = source(src,phase)
    def angle(pair):
        d = data['L '+pair] - data['R '+pair]
        yaw = np.arctan2(-d[:,2], d[:,0])
        return yaw - yaw.mean()

    keys = {'pelvis': angle('Thigh')*1.5, 'shoulders': angle('UpperArm')*2.,
            'rise': data['Bip01'][:,1]-data['Bip01'][:,1].max(),
            'balance': data['Head'][:,0]-data['Head'][:,0].mean()}
    for suffix, prefix in (('L ','l_'),('R ','r_')):
        def limb(a,b):
            vec = data[suffix+b]-data[suffix+a]
            return vec[:,[0,2,1]]*[1,-1,1]
        keys[prefix+'upperarm'] = limb('UpperArm','Forearm')
        keys[prefix+'forearm'] = limb('Forearm','Hand')
        keys[prefix+'swing'] = data[suffix+'Foot'][:,1]
    assert not dst.exists()
    dst.write_text(json.dumps([{k: v[i].tolist() for k,v in keys.items()}
                               for i in range(26)], indent=1))


if __name__ == '__main__':
    sample(*map(Path,sys.argv[1:]))
