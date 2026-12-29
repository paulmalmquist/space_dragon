"""Bake linear vertex lighting for the packed crew. Offline only.

Requirements: NumPy, Pillow and embreex 4.4.0.post1. Run cabin-crew.py
with --lighting after packing the SCC1 actors. Output has no header. The
channels per vertex, head first then suit in the exact original order, are
ambient visibility, hair, exposed skin and short-range cavity visibility.
"""
from io import BytesIO

import numpy as np
from PIL import Image
from embreex.mesh_construction import TriangleMesh
from embreex.rtcore_scene import EmbreeScene


def read_actor(data, reader):
    """Use the actual SCC1 triangles, including the fitted collar and undersuit."""
    stream = reader(data, b"SCC1")
    stream.seek(stream.integer(), 1)
    height = stream.array("<f4", 1)[0]
    stream.seek(4 * 12, 1)
    for _ in range(stream.integer()):
        stream.text()
        stream.seek(30, 1)
    color = stream.read(stream.integer())
    for _ in range(2):
        stream.seek(stream.integer(), 1)

    def skin():
        n, count = stream.integer(), stream.integer()
        fields = stream.vertices(n)
        indices = [stream.array("<u2", stream.integer()).reshape(-1, 3) for _ in range(count)]
        for _ in range(stream.integer()):
            stream.text()
            stream.seek(14 * stream.integer(), 1)
        return fields, indices

    face, (head, eyes) = skin()
    suit, parts = skin()
    if stream.read(1):
        raise ValueError("Extra SCC1 data")
    return height, color, face, head, eyes, suit, parts


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def normalized(v):
    return v / np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-9)


def masks(name, face, eyes, color):
    # The original four detached pupil/glint fans are followed by the 18
    # seal rows and the new eye grids. None of them are hair or skin.
    stop = int(eyes.min()) - 4 * 17 - 18 * 64
    pupil = (face[0][stop] + face[0][stop + 34]) * .5
    scale = {"paul": 1., "maria": 1., "luke": .78, "luna": .67, "lyla": .67}[name]
    x, y, z = ((face[0][:stop] - pupil) * (1000 / scale)).T

    # Sample the original color atlas near each UV. The median rejects the
    # occasional background pixel along a chart boundary. Profile thresholds
    # separate the five different hair tones from the adjacent skin.
    with Image.open(BytesIO(color)) as image:
        pixels = np.asarray(image)
    height, width = pixels.shape[:2]
    u, v = face[3][:stop].T
    col = np.clip((u * width).astype(int), 1, width - 2)
    row = np.clip(((1 - v) * height).astype(int), 1, height - 2)
    rgb = np.median([pixels[row+j, col+i] for i in range(-1, 2) for j in range(-1, 2)], axis=0)
    shade = .65 * rgb[:, 0] + .35 * rgb[:, 2]
    split = {"paul": 95, "maria": 99, "luke": 107, "luna": 137, "lyla": 121}[name]

    # Protect lashes, eyelids, brows and lip shadows from classification as
    # hair. At the temples and hairline the appearance of the atlas decides.
    dark = smooth((split + 17 - shade) / 34)
    side = smooth((np.abs(x) - 41) / 14)
    above = smooth((y - 17) / 16)
    behind = smooth((-z - 20) / 23)
    crown = np.maximum(smooth((y - 62) / 15), smooth((-z - 113) / 28))
    hair = np.maximum(crown, dark * np.maximum.reduce([side, above, behind]))
    if name == "paul":
        # Stubble follows the lower cheeks and the chin, around the lip line.
        beard = smooth((-y - 42) / 19) * smooth((z + 65) / 19)
        lip = smooth((32 - np.abs(x)) / 10) * smooth((13 - np.abs(y + 66)) / 6)
        hair = np.maximum(hair, beard * (1 - lip) * smooth((130 - shade) / 33))
    skin = 1 - hair
    labels = np.zeros((len(face[0]), 2), dtype=np.float32)
    labels[:stop, 0], labels[:stop, 1] = hair, skin
    return labels


def visibility(points, normals, triangles, scale, samples=192):
    """Cosine-weighted visibility with independent near and contact radii."""
    scene = EmbreeScene()
    mesh = TriangleMesh(scene, np.ascontiguousarray(points, "f"), np.ascontiguousarray(triangles, "i4"))
    # Low-discrepancy disk projected onto a hemisphere. A fixed rotation per
    # sample site decorrelates adjacent vertices without changing the bake.
    index = np.arange(samples)
    r2 = (index + .5) / samples
    radius = np.sqrt(r2).astype("f")
    height = np.sqrt(1 - r2).astype("f")
    angle = index * (np.pi * (3 - np.sqrt(5)))
    reach = np.float32(.165 * scale)
    contact = np.float32(.017 * scale)
    start = points + normals * np.float32(.00055 * scale)
    result = np.empty((len(points), 2), "f")
    for lo in range(0, len(points), 768):
        hi = min(len(points), lo + 768)
        n = normals[lo:hi]
        x = np.zeros_like(n)
        x[:, 0] = 1
        x[np.abs(n[:, 0]) > .9] = [0, 1, 0]
        y = normalized(np.cross(n, x))
        x = np.cross(y, n)
        phase = np.arange(lo, hi) * 2.399963229728653
        a = angle + phase[:, None]
        dx = radius * np.cos(a).astype("f")
        dy = radius * np.sin(a).astype("f")
        rays = x[:, None] * dx[..., None] + y[:, None] * dy[..., None] + n[:, None] * height[:, None]
        origins = np.repeat(start[lo:hi], samples, axis=0)
        distance = scene.run(origins, np.ascontiguousarray(rays.reshape(-1, 3), "f"),
                             dists=np.full(len(origins), reach, "f"), query="DISTANCE")
        distance = distance.reshape(-1, samples)
        result[lo:hi, 0] = smooth(distance / reach).mean(axis=1)
        result[lo:hi, 1] = smooth(distance / contact).mean(axis=1)
    del mesh
    return result


def bake(name, data, reader):
    height, color, face, head, eyes, suit, parts = read_actor(data, reader)
    point = np.concatenate([face[0], suit[0]])
    normal = np.concatenate([face[1], suit[1]])[:, :3].astype("f")
    material = np.zeros((len(point), 2), "f")
    material[:len(face[0])] = masks(name, face, eyes, color)
    # The moving eye surfaces receive ambient light but do not cast a frozen
    # contact shadow onto the eyelids when closed.
    triangles = np.concatenate([head.astype("i4"), np.concatenate(parts).astype("i4") + len(face[0])])

    # Weld coincident positions before casting. UV chart borders and split
    # hard-edge normals must share lighting and material weights exactly.
    _, first, weld, count = np.unique(np.round(point, 6), axis=0, return_index=True,
                                      return_inverse=True, return_counts=True)
    weld = weld.ravel()

    def average(values):
        total = np.zeros((len(first), values.shape[1]), "f")
        np.add.at(total, weld, values)
        return total / count[:, None].astype("f")

    n = average(normal)
    invalid = np.linalg.norm(n, axis=1) < 1
    n[invalid] = normal[first[invalid]]
    n = normalized(n)
    scale = np.sqrt(height / 1.75)
    illumination = visibility(point[first], n, weld[triangles], scale)
    shading = np.column_stack((illumination[:, 0], average(material), illumination[:, 1]))
    if not np.isfinite(shading).all():
        raise ValueError("Non-finite crew illumination")
    rgba = np.rint(np.clip(shading, 0, 1) * 255).astype("u1")[weld]
    if np.any(rgba[eyes, 1:3]) or np.any(rgba[len(face[0]):, 1:3]):
        raise ValueError("Skin/hair mask leaked into eyes or armor")
    print(f"{name:5}  {len(face[0])} head + {len(suit[0])} suit, {len(first)} ray sites, "
          f"mean ambient {rgba[:, 0].mean()/255:.3f}, cavity {rgba[:, 3].mean()/255:.3f}", flush=True)
    return rgba.tobytes()
