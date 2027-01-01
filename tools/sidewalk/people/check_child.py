"""Check one or both private SDC1 files without Unity. Requires NumPy + SciPy.

Validates the geometry stream, weighted tread on the captured walk and exact
hierarchy. Interactive motion must be measured separately in the actual player.
"""
from pathlib import Path
import struct
import sys
import hashlib
import numpy as np
from scipy.spatial.transform import Rotation


def inspect(path):
    def read(fmt):
        return struct.unpack('<'+fmt, stream.read(struct.calcsize('<'+fmt)))
    def name():
        return stream.read(read('B')[0]).decode('ascii')
    def data(shape,dtype='<f4'):
        a = np.fromfile(stream,dtype,np.prod(shape)).reshape(shape)
        assert np.all(np.isfinite(a))
        return a
    with path.open('rb') as stream:
        assert stream.read(4)==b'SDC1'
        n = read('i')[0]
        assert 24<=n<=128
        names, parents, rest = [], [], []
        for i in range(n):
            names.append(name())
            p,*offset = read('i3f')
            assert -1<=p<i
            parents.append(p)
            rest.append((rest[p] if p>=0 else np.zeros(3))+offset)
        rest = np.array(rest)
        assert len(set(names))==n and parents.count(-1)==1
        key = data((186,n,7))
        assert np.allclose(np.linalg.norm(key[:,:,3:],axis=-1),1,atol=.00001)
        q = Rotation.from_quat(key[:,:,3:].reshape(-1,4)).as_matrix().reshape(186,n,3,3)
        # First glance starts at frame 11. Compare local rotations to avoid
        # counting the sway inherited from the spine as gaze onset.
        def onset(joint):
            r = q[:,names.index(joint)]
            angles = Rotation.from_matrix(r@r[0].T).magnitude()
            return int(np.flatnonzero(angles>np.radians(3))[0])
        eyes = max(onset('l_eye'),onset('r_eye'))
        head = onset('head')
        assert eyes<head
        xyz = key[:,:,:3].astype(float)
        for i,p in enumerate(parents):
            if p!=-1:
                xyz[:,i] = xyz[:,p] + np.einsum('fij,fj->fi',q[:,p],xyz[:,i])
                q[:,i] = q[:,p] @ q[:,i]
        tex = set()
        for _ in range(read('i')[0]):
            label,size = name(),read('i')[0]
            assert label not in tex and size in (256,512,1024)
            tex.add(label)
            image = data((size,size,4),'u1')
            if label=='Eye':
                # Test each fitted pupil, brown iris and outer white over
                # small regions. The gaze offsets pull the pupils inwards.
                for col in (size//4+10,3*size//4-10):
                    y = 3*size//4-12
                    assert image[y-8:y+8,col-8:col+8,:3].max() < 25
                    iris = image[y-8:y+8,col-87:col-65,:3].mean((0,1))
                    outer = image[y-8:y+8,col-158:col-148,:3].mean((0,1))
                    assert iris[0]>65 and iris[0]>1.6*iris[2]
                    assert outer[0]>130 and outer[2]>100
            if label=='Head':
                assert np.mean(image[:,:,0]<137) > .20, 'Missing groom root layer'
            if label=='Lash':
                assert 0 < np.mean(image[:,:,3]>82) < .7
        assert tex=={'Head','Normal','Body','Arms','Eye','Check','Lash','Hair','Cloth'}
        totals = []
        for lod in range(2):
            triangles = 0
            for _ in range(read('i')[0]):
                group, m = name(),read('i')[0]
                assert group in tex and 0 < m < 65535
                points = data((m,3))
                normals = data((m,3))
                uv = data((m,2))
                joints = data((m,4),'u1')
                weights = data((m,4))
                assert np.allclose(weights.sum(1),1) and joints.max()<n
                assert weights.min()>=0 and weights.max()<=1.000001
                index = data((read('i')[0],),'<i4')
                assert index.size%3==0 and 0<=index.min() and index.max()<m
                triangles += len(index)//3
                shapes = read('?')[0]
                if shapes:
                    delta = data((2,m,3))
                    if group=='Head':
                        assert np.max(np.abs(delta[0]))>.003 and np.max(np.abs(delta[1]))>.0006
                if lod==0 and group=='Head':
                    crown = points[:,1].max()
                if lod==0 and group=='Cloth':
                    shoe_points,shoe_joints,shoe_weights = points,joints,weights
            totals.append(triangles)
        assert totals[1]<totals[0]*.3
        max_slide,pairs = 0,0
        for side in ('l','r'):
            t = data((54,4))
            ankle,toe = [names.index(side+'_'+b) for b in ('foot','toes')]
            assert parents[toe]==ankle
            # The runtime contact proxy must use the actual rendered tread points
            # with identical skinning weights, including through the toe roll.
            mask = np.any(shoe_joints==ankle,axis=1) | np.any(shoe_joints==toe,axis=1)
            loc = np.argmin(np.linalg.norm(t[:,None,:3]-shoe_points[mask][None],axis=2),axis=1)
            assert np.max(abs(shoe_points[mask][loc]-t[:,:3])) < 1e-6
            w = np.sum(shoe_weights*(shoe_joints==toe),axis=1)
            assert np.max(abs(w[mask][loc]-t[:,3]))<1e-6
            def transform(bone):
                return xyz[:,bone,None,:]+np.einsum('fij,vj->fvi',q[:,bone],t[:,:3]-rest[bone])
            walk = transform(ankle)*(1.-t[:,3:])+transform(toe)*t[:,3:]
            walk[:,:,2] += np.arange(186)[:,None]*(.626*2.38/62)
            flat = (walk[:,:,1]<.0004).sum(1)>=26
            contact = flat[1:] & flat[:-1]
            pairs += np.count_nonzero(contact)
            slide = np.linalg.norm(np.diff(walk[:,:,[0,2]],axis=0)[contact],axis=2)
            max_slide = max(max_slide,np.max(slide)*1000)
            assert walk[:,:,1].min()>=-.0002
        assert pairs>=70 and max_slide<.5
        assert stream.read()==b'DONE'
        print(path.name,path.stat().st_size,'bytes',hashlib.sha256(path.read_bytes()).hexdigest())
        print(n,'bones',totals,'triangles',round(crown-t[:,1].min(),3),'m rest height')
        print('First eye/head local rotations >3 degrees at samples',eyes+1,head+1)
        print(pairs,'captured flat pairs, max adjacent tread displacement',round(max_slide,5),'mm')


if __name__=='__main__':
    for arg in sys.argv[1:]:
        inspect(Path(arg))
