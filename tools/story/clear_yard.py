"""Remove the playset, replaced fences and one lakeside bush from The Hum.

Run after compose.py with Python 3.10+ (standard library only):
    python tools/story/clear_yard.py [path/to/yard.sds]
    python tools/story/clear_yard.py --check

The baked texture pages also serve the house and porch. Keep the existing
pages, normals and UVs. Drop only whole components of wood and leaves.
"""

import argparse
from collections import defaultdict
from pathlib import Path
from struct import Struct
from tempfile import NamedTemporaryFile


YARD = Path(__file__).resolve().parents[2] / "unity/SpaceDragon/StoryData/yard.sds"
INT = Struct("<i")
POINT = Struct("<fff")
FACE = Struct("<III")

# The bake can split a part (one post has a separate bottom) or join
# coincident parts (the two fence ends share a post at the corner).
# Each row lists welded components, packed vertices, then triangles by
# roughness in compose.py order. Stop on an unexpected bake before writing.
EXPECTED = {
    "boards": [71, 4528, 2849, 0, 0],
    "rails":  [6, 182, 133, 0, 0],
    "posts":  [9, 733, 775, 0, 0],
    "caps":   [8, 791, 868, 0, 0],
    "tower":  [59, 3197, 3121, 0, 0],
    "swings": [9, 472, 240, 216, 0],
    "slide":  [1, 456, 0, 0, 432],
    "lake bars": [79, 1731, 0, 861, 0],
    "pool screen": [272, 6128, 0, 3050, 0],
    "bush": [786, 5432, 0, 4574, 0],
}


def target(name, points):
    """Whole component bounds in set_yard.py game coordinates, in metres."""
    xs, ys, zs = zip(*points)
    x, y, z = min(xs), min(ys), min(zs)
    X, Y, Z = max(xs), max(ys), max(zs)

    if name == b"leaves":
        # The packer groups Pool_fence_and_deck with the foliage. Only
        # the x=10 bars and z=-5.20 screen are replaced. Their rails run
        # through the bushes, so reject small leaves in those two strips.
        if -.101 <= y and Y <= 1.361:
            if 9.962 <= x and X <= 10.038 and -5.238 <= z and Z <= 5.226:
                if Y - y > .5 or Z - z > 10:
                    return "lake bars"
            if -.526 <= x and X <= 10.038 and -5.238 <= z and Z <= -5.162:
                if Y - y > .5 or X - x > .16:  # includes the scalloped top
                    return "pool screen"
        # Seed 7 at (9.6, .2), 840 leaves before shadow culling.
        if 9.19 <= x and X <= 10.04 and -.11 <= y and Y <= .58 and -.56 <= z and Z <= .90:
            return "bush"
        return None

    # Include the ladder, both roof slopes and the swing A-frame. The
    # swing beam shares the west edge of the tower, not its vertices.
    if 6.50 <= x and X <= 8.37 and -.16 <= y and Y <= 3.17 and -3.93 <= z and Z <= -2.37:
        return "tower"
    if 4.38 <= x and X <= 7.04 and -.16 <= y and Y <= 2.22 and -4.50 <= z and Z <= -2.70:
        return "swings"
    if 7.25 <= x and X <= 7.85 and -.01 <= y and Y <= 1.46 and -2.54 <= z and Z <= -.27:
        return "slide"

    # Rear run z=5.20, short return x=-.45. Festoon sockets share this
    # space, so check dimensions as well as the roughness counts above.
    rear = -.511 <= x and X <= 10.081 and 5.089 <= z and Z <= 5.211
    side = -.511 <= x and X <= -.389 and 3.019 <= z and Z <= 5.211
    if (rear or side) and -.131 <= y and Y <= 1.683:
        if y > 1.65 and X - x > .11 and Z - z > .11:
            return "caps"
        if y < -.11:
            return "posts"
        if Y - y > 1.60:
            return "boards"
        if max(X - x, Z - z) > 2.0:
            return "rails"
    return None


def meshes(data):
    """Locate the affected payloads without rewriting other SDT1 groups."""
    if data[:4] != b"SDT1":
        raise ValueError("Expected a packed SDT1 set")
    buf = memoryview(data)
    offset = 8
    result = {}
    for _ in range(INT.unpack_from(data, 4)[0]):
        start = offset + 1 + data[offset]
        name = data[offset + 1:start]
        vertices = INT.unpack_from(data, start)[0]
        groups = INT.unpack_from(data, start + 4)[0]
        offset = start + 8 + vertices * 20
        faces = []
        for _ in range(groups):
            count = INT.unpack_from(data, offset)[0]
            if count < 0 or count % 3:
                raise ValueError("Invalid triangle count")
            offset += 4
            faces.append(buf[offset:offset + count * 4])
            offset += count * 4
        if name in (b"wood", b"leaves"):
            if name in result or groups != 3 or vertices <= 0:
                raise ValueError("Expected one three-material group of each kind")
            result[name] = start, offset, vertices, faces
    if offset != len(data) or len(result) != 2:
        raise ValueError("Incomplete yard set")
    return result


def components(points, faces):
    # Weld exact position duplicates across UV, normal and material seams
    # for connectivity only. Never weld vertices in the output mesh.
    first = {}
    parent = [first.setdefault(point, i) for i, point in enumerate(points)]

    def root(i):
        while i != parent[i]:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    for group in faces:
        for a, b, c in FACE.iter_unpack(group):
            parent[root(a)] = parent[root(b)] = root(c)
    parts = defaultdict(list)
    for i in range(len(points)):
        parts[root(i)].append(i)
    return parts.values()


def prune(data, name, start, end, size, faces, counts):
    points = list(POINT.iter_unpack(memoryview(data)[start + 8:start + 8 + size * 12]))
    cut = [None] * size
    for part in components(points, faces):
        kind = target(name, (points[i] for i in part))
        if kind:
            counts[kind][0] += 1
            counts[kind][1] += len(part)
            for i in part:
                cut[i] = kind
    if not any(cut):
        return data[start:end]

    # Copy the three vertex streams verbatim, in the original order.
    del points
    keep = [i for i in range(size) if not cut[i]]
    index = [None] * size
    for new, old in enumerate(keep):
        index[old] = new
    out = bytearray(INT.pack(len(keep)) + INT.pack(len(faces)))
    base = start + 8
    for stride in (12, 4, 4):
        for i in keep:
            pos = base + stride * i
            out.extend(data[pos:pos + stride])
        base += size * stride
    for material, group in enumerate(faces):
        kept = bytearray()
        for a, b, c in FACE.iter_unpack(group):
            if cut[a]:
                counts[cut[a]][2 + material] += 1
            else:
                kept.extend(FACE.pack(index[a], index[b], index[c]))
        out.extend(INT.pack(len(kept) // 4))
        out.extend(kept)
    return out


def clear(data):
    counts = defaultdict(lambda: [0] * 5)
    chunks = []
    offset = 0
    for name, (start, end, size, faces) in meshes(data).items():
        chunks.append(data[offset:start])
        chunks.append(prune(data, name, start, end, size, faces, counts))
        offset = end
    if not counts:
        return data, counts
    if counts != EXPECTED:
        raise ValueError(f"Unrecognized yard bake. Review component counts before writing: {dict(counts)}")
    chunks.append(data[offset:])
    return b"".join(chunks), counts


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("yard", type=Path, nargs="?", default=YARD)
    parser.add_argument("--check", action="store_true", help="fail if the old geometry remains, without writing")
    args = parser.parse_args()
    original = args.yard.read_bytes()
    cleaned, counts = clear(original)
    if not counts:
        print("Clear: no old fence, playset or opening shrub left in wood or leaves.")
        return
    for name, (parts, vertices, *tris) in counts.items():
        print(f"{name}: {parts} components, {vertices} vertices, {sum(tris)} triangles")
    if args.check:
        raise SystemExit("Old yard geometry remains.")
    if clear(cleaned)[1]:
        raise ValueError("Incomplete cleanup")
    with NamedTemporaryFile(dir=args.yard.parent, delete=False) as tmp:
        tmp.write(cleaned)
    Path(tmp.name).replace(args.yard)
    print(f"Updated {args.yard} ({len(original) - len(cleaned):,} bytes smaller).")


if __name__ == "__main__":
    main()
