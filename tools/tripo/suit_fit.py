"""Tailor the original suit.py shells to the flexible weave underneath.

Python 3.10+, NumPy and SciPy. Run from the checkout before cabin-crew.py
--all. Both commands accept --check for a read-only reproducibility check.

    python tools/tripo/suit_fit.py
    python tools/tripo/cabin-crew.py --all

By default read the original Blender exports from local Git history, so a
second run never shrinks the suit again. For shallow checkouts, or to use
fresh exports, pass --source path/to/originals containing the five SUITs.
"""

import argparse
import os
from pathlib import Path
import struct
import subprocess

import numpy as np
from scipy.spatial import cKDTree


ROOT = Path(__file__).resolve().parents[2]
DATA = Path("unity/SpaceDragon/StoryData")
ORIGINAL = "fbf56e77bb1dcc87b1ea2e2305ed5584a4cc55bc"
MEMBERS = ("paul", "maria", "luke", "luna", "lyla")


def read(raw):
    magic, size, groups = struct.unpack_from("<4sii", raw)
    if magic != b"SUIT" or size <= 0 or size > 65535 or groups != 3:
        raise ValueError("Expected a three-layer suit.py export")
    fields, parts, offset = [], [], 12
    for dt, width in (("<f4", 3), ("i1", 4), ("i1", 4), ("<f4", 2), ("u1", 4), ("u1", 4)):
        values = np.frombuffer(raw, dt, size * width, offset).reshape(size, width)
        offset += values.nbytes
        fields.append(values)
    for _ in range(groups):
        count, = struct.unpack_from("<i", raw, offset)
        faces = np.frombuffer(raw, "<u4", count, offset + 4).reshape(-1, 3)
        if not count or faces.max() >= size:
            raise ValueError("Bad suit index")
        parts.append(faces)
        offset += 4 + faces.nbytes + count // 3 * 4
    return fields, parts


def unit(a):
    return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-12)


def dot(a, b):
    return np.einsum("...i,...i->...", a, b)


def closest(p, triangles):
    """Closest point on candidate triangles, including edges and corners."""
    a, b, c = triangles[:, :, 0], triangles[:, :, 1], triangles[:, :, 2]
    ab, ac, ap = b - a, c - a, p[:, None] - a
    aa, bb, cc = dot(ab, ab), dot(ab, ac), dot(ac, ac)
    da, dc = dot(ap, ab), dot(ap, ac)
    det = aa * cc - bb * bb
    u = (da * cc - dc * bb) / np.maximum(det, 1e-20)
    v = (dc * aa - da * bb) / np.maximum(det, 1e-20)
    bary = np.stack([1 - u - v, u, v], axis=-1)
    diff = ap - u[..., None] * ab - v[..., None] * ac
    distance = np.where((det > 1e-20) & (bary.min(axis=2) >= 0), dot(diff, diff), np.inf)
    for i in range(3):
        j = (i + 1) % 3
        edge = triangles[:, :, j] - triangles[:, :, i]
        delta = p[:, None] - triangles[:, :, i]
        t = np.clip(dot(delta, edge) / np.maximum(dot(edge, edge), 1e-20), 0, 1)
        diff = delta - edge * t[..., None]
        d = dot(diff, diff)
        closer = d < distance
        distance[closer] = d[closer]
        bary[closer] = 0
        bary[closer, i] = 1 - t[closer]
        bary[closer, j] = t[closer]
    rows = np.arange(len(p))
    best = distance.argmin(axis=1)
    return best, bary[rows, best]


def anchors(vertices, weave, stop):
    # Only the first weave piece is the decimated body. A glove can lie
    # closer to a wrist panel, and the neck insert moves in the chapter.
    # Find the first vertex boundary crossed by no triangle in this group.
    events = (np.bincount(weave.min(axis=1), minlength=len(vertices))
              - np.bincount(weave.max(axis=1), minlength=len(vertices)))
    end = stop + np.flatnonzero(np.cumsum(events)[stop:] == 0)[0]
    weave = weave[weave[:, 0] <= end]
    # Work in batches to bound scratch space. Collect nearby faces, then
    # project onto their surfaces so neighbouring points can bend smoothly.
    tri = vertices[weave]
    tree = cKDTree(tri.mean(axis=1))
    hits = np.empty((stop, 3), np.int32)
    bary = np.empty((stop, 3))
    for lo in range(0, stop, 1024):
        batch = slice(lo, min(lo + 1024, stop))
        points = vertices[batch]
        _, nearby = tree.query(points, k=24)
        best, bary[batch] = closest(points, tri[nearby])
        hits[batch] = weave[nearby[np.arange(len(points)), best]]
    return hits, bary


def keep_winding(old, moved, faces):
    """Relax the rare sliver at a bent bevel without splitting UV twins."""
    _, first, twins = np.unique(old, axis=0, return_index=True, return_inverse=True)
    twins = twins.ravel()
    tri = twins[faces]
    a, b, c = old[first][tri].transpose(1, 0, 2)
    before = np.cross(b - a, c - a)
    axis = unit(before)
    area = dot(before, axis)
    points = moved[first].astype(float)
    for _ in range(12):
        a, b, c = points[tri].transpose(1, 0, 2)
        signed = dot(np.cross(b - a, c - a), axis)
        bad = signed < area * .025
        if not bad.any():
            return points[twins]
        # The gradient of the projected area gives the smallest correction
        # to each corner. Keep a small margin for float32 quantisation.
        sides = np.stack([b[bad] - c[bad], c[bad] - a[bad], a[bad] - b[bad]], axis=1)
        gradient = np.cross(sides, axis[bad, None])
        step = (.08 * area[bad] - signed[bad]) / np.sum(gradient**2, axis=(1, 2))
        np.add.at(points, tri[bad], gradient * step[:, None, None])
    raise ValueError("A suit bevel could not be fitted without flipping")


def fit(raw):
    result = bytearray(raw)
    (points, normals, tangents, _, ids, weights), (weave, panels, lights) = read(result)
    # In suit.py the torso, limb panels, seams and chest emblem precede
    # 'under'. The original gloves, neckline, wrist cuffs, emitters, boot
    # contacts and every triangle's reveal distance remain byte-identical.
    stop = int(weave.min())
    if stop == 0 or not np.all(weights.sum(axis=1) == 255):
        raise ValueError("Unexpected SUIT layout")
    xyz = points.astype(float)
    hit, bary = anchors(xyz, weave, stop)
    normal = unit(np.einsum("ijk,ij->ik", normals[hit, :3], bary))
    foot = np.einsum("ijk,ij->ik", xyz[hit], bary)
    height = dot(xyz[:stop] - foot, normal)
    scale = (np.ptp(xyz[weave, 1]) / 1.596) ** .8
    glow = np.isin(np.arange(stop), lights)

    # Keep a soft raised piping profile. Leave the lower return of each
    # bevel seated inside the cloth. The luminous crest sits above its
    # chest panel, while the narrow strips between panels hug the weave.
    relief = .0011 * scale + .24 * height
    relief[glow] += .00125 * scale
    relief = np.minimum(height, relief)
    relief[glow] = np.maximum(relief[glow], .00125 * scale)

    # Soften the transitions at the cut edges without rounding the bright
    # piping into the chest. Respect the original mirrored tangent frame.
    old = unit(normals[:stop, :3].astype(float))
    n = unit(.72 * normal + .28 * old)
    t = np.cross([0, 1, 0], n)
    pole = np.linalg.norm(t, axis=1) < 1e-5
    t[pole] = np.cross([0, 0, 1], n[pole])
    normals[:stop, :3] = np.rint(n * 127)
    tangents[:stop, :3] = np.rint(unit(t) * 127)

    # A rigid shoulder or knee clips its cloth on a bend. Carry all panels
    # and seams with the same interpolated four-bone skinning as the weave.
    full = np.zeros((len(points), int(ids.max()) + 1))
    allowance = np.zeros(stop)
    np.add.at(full, (np.arange(len(points))[:, None], ids), weights)
    for lo in range(0, stop, 2048):
        batch = slice(lo, min(stop, lo + 2048))
        mix = np.einsum("ijk,ij->ik", full[hit[batch]], bary[batch])
        # Interpolating weights and then skinning differs slightly from
        # skinning the three triangle corners first. Allow extra clearance
        # only where a joint changes influence across the anchor triangle.
        lever = xyz[hit[batch]] - foot[batch, None]
        error = np.einsum("ij,ijk,ijl->ikl", bary[batch], full[hit[batch]], lever) / 255
        slack = np.linalg.norm(error, axis=2).sum(axis=1)
        allowance[batch] = np.minimum(slack * .55, .00265 * scale)
        top = np.argsort(-mix, axis=1, kind="stable")[:, :4]
        w = np.take_along_axis(mix, top, axis=1)
        w = np.rint(255 * w / w.sum(axis=1, keepdims=True))
        w[:, 0] += 255 - w.sum(axis=1)
        ids[batch] = top
        weights[batch] = w
    # Blend the joint allowance across neighbouring stitch positions to
    # keep the silhouette smooth where a panel meets a different triangle.
    distance, near = cKDTree(foot).query(foot, k=16)
    kernel = np.exp(-(distance / (.012 * scale)) ** 2)
    average = (allowance[near] * kernel).sum(axis=1) / kernel.sum(axis=1)
    relief += (.2 * allowance + .8 * average) * (height > 0)
    moved = xyz[:stop] - normal * (height - relief)[:, None]
    faces = np.vstack([panels, lights])
    points[:stop] = keep_winding(xyz[:stop], moved, faces[faces[:, 0] < stop])
    if not np.all(weights.sum(axis=1) == 255) or not np.isfinite(points).all():
        raise ValueError("Invalid fitted suit")
    return bytes(result)


def source(folder, filename):
    if folder:
        return (folder / filename).read_bytes()
    path = (DATA / filename).as_posix()
    return subprocess.check_output(
        ["git", "cat-file", "blob", f"{ORIGINAL}:{path}"], cwd=ROOT,
        env={**os.environ, "GIT_NO_LAZY_FETCH": "1"})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, help="directory of original, unmodified Blender exports")
    parser.add_argument("--check", action="store_true", help="check the five SUIT files without writing")
    args = parser.parse_args()
    if args.source and args.source.resolve() == ROOT / DATA:
        parser.error("Keep Blender originals separate from the output directory")
    for member in MEMBERS:
        path = ROOT / DATA / (member + ".suit")
        packed = fit(source(args.source, path.name))
        if not path.exists() or packed != path.read_bytes():
            if args.check:
                raise SystemExit(f"Stale suit: {path}")
            path.write_bytes(packed)
        print(member, len(packed), "bytes")


if __name__ == "__main__":
    main()
