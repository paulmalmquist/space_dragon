"""Independent structure/geometry validation for a local SWF1 cache."""
from pathlib import Path
import hashlib
import json
import struct
import sys
import numpy as np


def check(path):
    data = path.read_bytes()
    offset = 0

    def read(size):
        nonlocal offset
        if not 0 < size <= len(data)-offset:
            raise ValueError('Unexpected end or size')
        offset += size
        return data[offset-size:offset]

    def number():
        return struct.unpack('<I',read(4))[0]

    def name():
        return read(number()).decode('ascii')

    assert read(4) == b'SWF1'
    palette = number()
    assert 0 < palette <= 256
    read(palette*3)
    maps = set()
    for _ in range(number()):
        material = name()
        assert material not in maps
        maps.add(material)
        b = read(number())
        assert b.startswith((b'\x89PNG\r\n\x1a\n', b'\xff\xd8\xff'))
    assert maps == {'tiles','normal','highlight','flower','bark','spray','trunk'}
    totals = {}
    for _ in range(number()):
        mesh = name()
        assert mesh not in totals
        n = number()
        assert 0 < n <= 65535
        a = np.frombuffer(read(n*32), '<f4').reshape(n,8)
        assert np.isfinite(a).all()
        assert abs(a[:,:3]).max() < 11
        assert np.abs(np.linalg.norm(a[:,3:6],axis=1)-1).max()<.005
        parts = {}
        for _ in range(number()):
            key = name()
            assert key not in parts
            faces = np.frombuffer(read(number()*4),'<u4').reshape(-1,3)
            assert faces.max() < n
            if key == 'trim':
                uv = a[faces,6:]
                assert np.allclose(uv[:,0,:],uv[:,1,:]) and np.allclose(uv[:,0,:],uv[:,2,:])
                assert np.max((uv[:,:,0]*16).astype(int)+16*(uv[:,:,1]*16).astype(int)) < palette
            parts[key] = len(faces)
        totals[mesh] = sum(parts.values())
        if mesh.startswith('house'):
            assert {'glass','trim'} <= set(parts)
            assert parts['glass']>0 and parts['trim']>0
        elif mesh.startswith('yard'):
            assert set(parts)=={'trim'}
        elif mesh.startswith('shrub'):
            assert totals[mesh] < 500
        elif mesh=='sedan':
            assert {'windscreen','trim'}==set(parts)
            assert abs(a[:,0]).max()<.85 and a[:,1].min()>.75 and a[:,2].min()>.05
    assert offset == len(data)
    assert {f'{name}{i}' for i in range(6) for name in ['house','yard']} <= totals.keys()
    assert len(totals)==24 and 0 < totals['treeFar'] < totals['tree'] <= 12000
    return dict(bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),triangles=totals)


if __name__ == '__main__':
    print(json.dumps(check(Path(sys.argv[1])),indent=2))
