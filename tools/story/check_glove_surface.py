"""Recheck deep vertex warnings against the actual opposing glove triangles.

Usage: python tools/story/check_glove_surface.py <take> <index-folder>
The local recorder writes a .tri file per glove containing the ordered
finger flags and the suit triangles fully inside the sampled hand. Use
the same player mesh and bone order for recording and exporting indices.
"""
import argparse
from pathlib import Path
import struct
import numpy as np
from scipy.spatial import cKDTree

from check_glove_samples import hand


def topology(path):
    with path.open('rb') as stream:
        count, = struct.unpack('<I', stream.read(4))
        flags = np.fromfile(stream, '<i4', count)
        triangles = np.fromfile(stream, '<i4').reshape(-1, 3)
    assert len(triangles) and triangles.min() >= 0 and triangles.max() < count
    return flags, triangles


def dot(a, b):
    return np.einsum('ij,ij->i', a, b)


def closest(p, glove, indices):
    # Orthogonal projection onto the triangle if inside. Include the three
    # clamped edge projections for outside points and degenerate triangles.
    tri = glove['p'][indices].astype(float) * 1000
    a, b, c = tri.transpose(1, 0, 2)
    u, v, w = b-a, c-a, p-a
    uu, uv, vv = dot(u,u), dot(u,v), dot(v,v)
    det = uu*vv-uv*uv
    good = det > 1e-10
    den = np.where(good, det, 1)
    y = (vv*dot(u,w)-uv*dot(v,w))/den
    z = (uu*dot(v,w)-uv*dot(u,w))/den
    bary = np.column_stack((1-y-z,y,z))
    options = [(bary, good & (bary >= 0).all(axis=1))]
    for i in range(3):
        j = (i+1) % 3
        edge = tri[:,j] - tri[:,i]
        k = np.clip(dot(p-tri[:,i],edge)/np.maximum(dot(edge,edge),1e-12),0,1)
        weights = np.zeros_like(bary)
        weights[:,i], weights[:,j] = 1-k,k
        options.append((weights, np.ones(len(k),bool)))
    best = float('inf')
    signed = None
    for weights, valid in options:
        residual = p - np.einsum('ij,ijk->ik', weights, tri)
        d = np.where(valid, dot(residual,residual), np.inf)
        j = np.argmin(d)
        if d[j] < best:
            best = d[j]
            normal = weights[j] @ glove['n'][indices[j]]
            signed = np.dot(normal,residual[j])/max(np.linalg.norm(normal),1e-12)
    return np.sqrt(best), signed


def check(folder, index):
    ap = topology(index/'Paul.tri')
    bp = topology(index/'Lyla.tri')
    warnings = []
    for path in sorted(folder.glob('*-1.bin')):
        with path.open('rb') as stream:
            hand(stream)
            hand(stream)
            a, b = hand(stream), hand(stream)
        np.testing.assert_array_equal(a['digit'],ap[0])
        np.testing.assert_array_equal(b['digit'],bp[0])
        for src, dst, faces, label in ((a,b,bp[1],'Paul'),(b,a,ap[1],'Lyla')):
            dist, j = cKDTree(dst['p']).query(src['p'])
            projection = dot(src['p'] - dst['p'][j],dst['n'][j])
            for i in np.flatnonzero((src['digit'] != 0) & (projection < -.008) & (dist < .016)):
                gap, signed = closest(src['p'][i].astype(float)*1000,dst,faces)
                warnings.append((int(path.stem.split('-')[0]),label,i,gap,signed))
    return warnings


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('take',type=Path)
    parser.add_argument('index',type=Path)
    args = parser.parse_args()
    for frame,actor,vertex,gap,signed in check(args.take,args.index):
        print(frame, actor, vertex, round(gap,3), round(signed,3))
