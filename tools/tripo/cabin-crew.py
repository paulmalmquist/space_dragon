"""Pack the shared Tripo cast for Dogfight and The Hum with Python 3.10+ and NumPy.

Run python tools/tripo/cabin-crew.py to pack the current StoryData checkout.
Use --check to verify both outputs without writing. An optional StoryData input
path and --verify-kinship allow comparison with the original 29bf6206 sources.
See StoryData/NOTICE.md and assets/game/characters/tripo-v1/PROVENANCE.json.

SCC1 carries the fully dressed chapter actors with their original skeleton,
suit palette and textures. It restores jaw profiles from the same checkout's
Tripo v1 meshes, adjusts skinning and facial normals, fits the eyes and tucks
the suit neck insert beneath the animated seal. Expression channels are kept.
The six shared suit maps live once in paul.bytes. Travel uses an exact SDA2 subset.
HOM1 contains only the body, reveal and speech differences needed by The Hum.
Each sidecar is bound to the exact SCC1 bytes it extends by SHA-256.
Use --all to include visibility in the same run, or --lighting to bake it alone.
This requires Pillow and embreex 4.4.0.post1 alongside NumPy.
"""
import argparse
import hashlib
import io
from pathlib import Path
import struct

import numpy as np


PROJECT = Path(__file__).resolve().parents[2] / "unity/SpaceDragon"
DATA = PROJECT / "StoryData"
DEST = PROJECT / "Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoCrew"
MAPS = ("_c.jpg", "_n.jpg", "_m.png")
SOURCE = {
    "paul": "be0fded7c9825e4599b3e05b121160e01eb8022ae4d7a09f096b7c6e8f4546e2",
    "maria": "415fa69819570859882b8b2f9f81d6ed6db02b4d65990bef94674982e12fb90b",
    "luke": "d11a53324e2cf79b087fed8480c59fffb5a31984dbe43c5bfdd21805a3ca240f",
    "luna": "08a1b43a4f85d94288cb5b17ad91311c84970fb708a57b541742ba1ef1739d98",
    "lyla": "f08283de89d346abe7c116806fcb0c693284a19d4c2507e9b52574b613af39dc",
    "common": "958e467f2c7f911c5c84d8a1ff579e93b931f085cace05f1ba8a048396b4b55e",
}


def source(folder, key, names, verify_kinship):
    chunks = [(folder / item).read_bytes() for item in names]
    if verify_kinship and hashlib.sha256(b"".join(chunks)).hexdigest() != SOURCE[key]:
        raise ValueError(f"Unexpected KINSHIP source for {key}")
    return chunks


class Reader(io.BytesIO):
    def __init__(self, data, magic):
        super().__init__(data)
        if self.read(4) != magic:
            raise ValueError(f"Expected {magic}")

    def integer(self):
        return struct.unpack("<i", self.read(4))[0]

    def text(self):
        return self.read(self.read(1)[0]).decode()

    def array(self, dtype, n, width=1):
        raw = self.read(n * width * np.dtype(dtype).itemsize)
        return np.frombuffer(raw, dtype=dtype).reshape((n, width) if width != 1 else (n,))

    def vertices(self, n):
        return [self.array(dt, n, width) for dt, width in (
            ("<f4", 3), ("i1", 4), ("i1", 4), ("<f4", 2), ("u1", 4), ("u1", 4))]


def matrix(x, y, z, w):
    # Unity local quaternion, x y z w. Use doubles while composing child transforms.
    return np.array([
        [1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
        [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
        [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)],
    ])


def contact(joints, vertices, side):
    xyz, ids, weights = vertices[0], vertices[4], vertices[5]
    dominant = ids[np.arange(len(ids)), weights.argmax(axis=1)]

    def bone(part):
        return joints[f"Bip01 {side} {part}"]

    # Distal index pad along the direction of the fingertip and palm. The
    # boot support lies below the ankle at the lowest point of the sole.
    i, tip, turn = bone("Finger12")
    along = tip - bone("Finger11")[1]
    push = .65 * along / np.linalg.norm(along) + [0, -.76, 0]
    pads = xyz[dominant == i]
    pad = turn.T @ (pads[np.argmax(pads @ push)] - tip)
    i, foot, turn = bone("Foot")
    low = xyz[(dominant == i) | (dominant == bone("Toe0")[0]), 1].min()
    heel = turn.T @ [0, low - foot[1], 0]
    return pad, heel


def block(data):
    return struct.pack("<i", len(data)) + data


def skin(output, fields, groups, shapes):
    count = len(fields[0])
    if count > 65535 or not np.all(fields[5].sum(axis=1) == 255):
        raise ValueError("Invalid vertex count or weight sum")
    output.write(struct.pack("<ii", count, len(groups)))
    for field in fields:
        output.write(field.tobytes())
    for indices in groups:
        if indices.min() < 0 or indices.max() >= count or len(indices) % 3:
            raise ValueError("Triangle index out of bounds")
        output.write(struct.pack("<i", len(indices)))
        output.write(indices.astype("<u2").tobytes())
    output.write(struct.pack("<i", len(shapes)))
    for label, (indices, deltas) in shapes.items():
        output.write(struct.pack("<B", len(label)) + label.encode("ascii"))
        output.write(struct.pack("<i", len(indices)))
        output.write(indices.astype("<u2").tobytes())
        output.write(deltas.tobytes())


# Tripo v1's POSITION stream starts at byte zero. Quantities following the
# vertex count are the two original iris centres in mm (tripo_expressions.py),
# and the eye-to-jaw correction region relative to the adult heads.
PROFILES = {
    "paul": (32863, (-32, 1671, 96), (37, 1670, 93), 1.0,
             "36ed7a6cfac42ce1a3210a203d41b91c133b1f6038eaf6a8d76906247a109f95"),
    "maria": (33205, (-26, 1568, 73), (42, 1568, 66), 1.0,
              "d7f00d218afbf8ef9ec4b6ba32d4aa60f71f84c5ca0cfbe40c8e47ef4367ab4c"),
    "luke": (34142, (-28, 1098, 61), (28, 1098, 60), .78,
             "cf16d881a77bf290c8d60a31a61336b54c8a8d38514f1b6621bcf229593e82d8"),
    "luna": (32841, (-27, 775, 125), (29, 775, 124), .67,
             "388988fe86d3d77d3937965aea136e8ba4706aae76a67bae2a1d651560db6943"),
    "lyla": (32233, (-24, 846, 70), (24, 847, 69), .67,
             "f36623bb1e9e70d941fd6b2c435a8847fb74cf01919e68766ceac7afd5391765"),
}


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def surface(face, triangles, soften):
    """Update normals across coincident UV seams and tangents within each island."""
    p, normals, tangents, uv = face[:4]
    i, j, k = triangles.reshape(-1, 3).T
    a, b = p[j] - p[i], p[k] - p[i]
    du, dv = uv[j] - uv[i], uv[k] - uv[i]
    direction = np.where(du[:, 0] * dv[:, 1] >= du[:, 1] * dv[:, 0], 1, -1)
    cross = np.cross(a, b)
    along = (a * dv[:, 1:] - b * du[:, 1:]) * direction[:, None]
    weld = np.unique(np.round(p, 6), axis=0, return_inverse=True)[1].ravel()
    n, t = np.zeros_like(p), np.zeros_like(p)
    for vertex in (i, j, k):
        np.add.at(n, weld[vertex], cross)
        np.add.at(t, vertex, along)

    def update(data, vectors):
        size = np.linalg.norm(vectors, axis=1)
        active = size > 1e-12
        data[active, :3] = np.rint(vectors[active] * (127 / size[active, None])).astype("i1")

    # The refined lids and bridge use many thin triangles. A few local
    # passes diffuse sudden normal changes across the skin, with no vertex
    # movement, UV changes or blending across detached eyes or lips.
    def unit(v):
        return v / np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-15)

    shading = unit(n[weld])
    a = np.concatenate((i, j, k, j, k, i))
    b = np.concatenate((j, k, i, i, j, k))
    keep = soften[a] > 0
    a, b = a[keep], b[keep]
    for _ in range(3):
        adjacent = np.zeros_like(p)
        np.add.at(adjacent, weld[a], shading[b])
        shading = unit(shading + unit(adjacent[weld]) * soften[:, None])
    update(normals, shading)
    normal = normals[:, :3].astype(float)
    normal /= np.maximum(1, np.linalg.norm(normal, axis=1, keepdims=True))
    update(tangents, t - normal * np.sum(normal * t, axis=1, keepdims=True))


def fit_face(folder, name, joints, face, head, visible, body_count):
    """Recover the Tripo jaw profile and let the skull carry it through turns.

    Chapter retargeting blends lower facial points toward the shoulders. The
    collar fit then pulls some of those points inward again. Register the
    original by its irises and fade that profile out across the throat. Leave
    the articulated fabric seal, loose hair and moving mouth topology intact.
    """
    count, left, right, size, digest = PROFILES[name]
    path = folder.resolve().parents[2] / "assets/game/characters/tripo-v1" / (name + ".bin")
    data = path.read_bytes()
    if hashlib.sha256(data).hexdigest() != digest:
        raise ValueError(f"Unexpected Tripo v1 mesh for {name}")
    src = np.frombuffer(data, "<f4", count * 3).reshape(-1, 3)
    eye_l = joints["Bip01 LEye"][1] * 1000
    eye_r = joints["Bip01 REye"][1] * 1000
    origin = (eye_l + eye_r) / 2
    scale = np.clip(np.linalg.norm(eye_l - eye_r) / np.linalg.norm(np.subtract(left, right)), .85, 1)
    rigid = (src * 1000 - np.mean([left, right], axis=0)) * [-scale, scale, scale]

    # The last 18 rows of 64 vertices are the knitted seal (tripo_collar.py).
    skin = visible < body_count - 18 * 64
    p = face[0].astype(float) * 1000 - origin
    x, y, z = (p / size).T
    support = skin * smooth((z + 68) / 41) * smooth((83 - np.abs(x)) / 28) * smooth((y + 162) / 42)
    jaw = support * smooth((-y - 40) / 35)
    known = (visible < count) & (jaw > 0)
    delta = np.zeros_like(p)
    delta[known] = rigid[visible[known]] - p[known]
    # The expression rig inserted additional lip and cheek points. Carry
    # their edges with the same nearby offsets, including both rows of the
    # mouth opening, so the rim stays continuous under a smile.
    extra = np.flatnonzero((visible >= count) & (jaw > 0))
    for start in range(0, len(extra), 128):
        rows = extra[start:start + 128]
        diff = p[rows, None] - p[known]
        weights = 1 / (np.sum(diff * diff, axis=2) + 1)**2
        delta[rows] = (weights @ delta[known]) / weights.sum(axis=1, keepdims=True)
    p += jaw[:, None] * delta
    if name == "paul":
        # Shorten the pointed beard below the lower lip. Carry the jaw
        # corners out slightly and soften the downward hook at the tip.
        beard = support * smooth((-p[:, 1] - 73) / 46)
        p[:, 1] += 9 * beard
        p[:, 0] *= 1 + .10 * beard
        p[:, 2] -= 3 * beard
    face[0][:] = (p + origin) * .001

    # Rigid face, flexible throat. A large head turn otherwise leaves nearly
    # half the chin with the neck. Preserve the original four-weight format.
    skull = joints["Bip01 Head"][0]
    ids, weights = face[4:]
    has_head = ids == skull
    rows = np.flatnonzero((support > 0) & has_head.any(axis=1))
    slots = np.argmax(has_head[rows], axis=1)
    weights[rows] = np.rint(weights[rows] * (1 - support[rows, None])).astype("u1")
    weights[rows, slots] = 0
    weights[rows, slots] = 255 - weights[rows].sum(axis=1)
    soften = skin * smooth((z + 33) / 24) * smooth((68 - np.abs(x)) / 18)
    soften *= smooth((y + 73) / 16) * smooth((54 - y) / 24)
    surface(face, head, 1.7 * soften)



def tuck_liner(joints, face, gear, weave):
    """Fit the old suit neck insert inside the moving KINSHIP seal."""
    # tools/story/suit.py emits three separate weave pieces, in order:
    # undersuit, gloves, neck insert. The gloves end well outside the shoulders
    # in the bind pose. Isolate only the following disconnected insert.
    neck = joints["Bip01 Neck"][1]
    head = joints["Bip01 Head"][1]
    origin = .55 * neck + .45 * head
    unit = np.linalg.norm(head - neck) / 67
    fabric = np.unique(weave)
    last_glove = fabric[np.abs(gear[0][fabric, 0]) > 250 * unit].max()
    insert = fabric[fabric > last_glove]
    crossing = (weave.reshape(-1, 3) > last_glove).sum(axis=1)
    if len(insert) == 0 or np.any((crossing != 0) & (crossing != 3)):
        raise ValueError("Unexpected suit neck insert topology")

    # Leave the chest and the base of the shirt alone. Gather the loose
    # corners below the solid ring, then carry the upper fabric with the
    # articulated gasket. Work in the same neck-length units as tripo_collar.
    local = (gear[0][insert] - origin) / unit
    tuck = smooth((local[:, 1] + 45) / 28)
    local[:, 0] *= 1 - .56 * tuck
    local[:, 2] += (6 - local[:, 2]) * .56 * tuck
    local[:, 1] -= np.maximum(0, local[:, 1] + 15) * .48
    gear[0] = gear[0].copy()
    gear[0][insert] = origin + local * unit

    # Copy the closest seal row's skinning instead of letting shoulder
    # weights hoist the lining out through the rim as the wearer looks back.
    upper = insert[tuck == 1]
    rim = (face[0][-18*64:] - origin) / unit
    diff = local[tuck == 1, None] - rim
    nearest = np.argmin(np.sum(diff * diff, axis=2), axis=1)
    for stream in (4, 5):
        gear[stream] = gear[stream].copy()
        gear[stream][upper] = face[stream][-18*64:][nearest]



def home(shared, fields, worn, distances, fit, visible, face, growth):
    """Story-only streams. Body and head have independent zero-based indices.

    The WEAR order is the reveal order. Vertices at the neckline belong to
    both meshes, so each receives its own copy of the suitFit displacement.
    Original head vertices precede the new eye grids in SCC1.
    """
    out = io.BytesIO()
    out.write(b"HOM1" + hashlib.sha256(shared).digest())
    body, indices = np.unique(worn, return_inverse=True)
    out.write(struct.pack("<i", len(body)))
    for field in fields:
        out.write(field[body].tobytes())
    out.write(struct.pack("<i", len(worn)))
    out.write(indices.astype("<u2").tobytes())
    out.write(distances.tobytes())

    def sparse(ids, values):
        out.write(struct.pack("<i", len(ids)))
        out.write(ids.astype("<u2").tobytes())
        out.write(values.astype("<f4", copy=False).tobytes())

    original, offsets = fit
    for vertices in (body, visible):
        lookup = np.full(len(fields[0]), -1, dtype=int)
        lookup[vertices] = np.arange(len(vertices))
        ids = lookup[original]
        selected = ids >= 0
        sparse(ids[selected], offsets[selected])

    # cabin_eyes darkens the teeth for silent pilots. Restore just those
    # texels during speech, leaving the new cornea and lid atlas untouched.
    uv = fields[3][visible]
    changed = np.flatnonzero(np.any(uv != face[3][:len(visible)], axis=1))
    sparse(changed, uv[changed])
    for values in growth:
        out.write(struct.pack("<i", len(values)))
        out.write(values.tobytes())
    return out.getvalue()


def actor(folder, name, common, verify_kinship=False):
    prefix = "tripo_" + name
    body, wear, suit, *pictures = source(folder, name, [
        prefix + ".sdm", prefix + ".wear", name + ".suit", *(prefix + s for s in MAPS)],
        verify_kinship)
    person = Reader(body, b"SDM3")
    joints = {}
    poses = []
    for i in range(person.integer()):
        label = person.text()
        parent, *pose = struct.unpack("<h7f", person.read(30))
        at, turn = np.array(pose[:3]), matrix(*pose[3:])
        if parent >= 0:
            p, r = poses[parent]
            at, turn = p + r @ at, r @ turn
        poses.append((at, turn))
        joints[label] = (i, at, turn)
    skeleton = body[4:person.tell()]
    count, groups = person.integer(), person.integer()
    fields = person.vertices(count)
    sections = {}
    for _ in range(groups):
        label = person.text()
        sections[label] = person.array("<u2", person.integer())

    # The complete suit hides exactly the WEAR triangles. Keep the separate
    # head section, including eyes, hair and the seal around the collar.
    clothes = Reader(wear, b"WEAR")
    worn = clothes.array("<u2", clothes.integer())
    distances = clothes.array("<f4", len(worn) // 3)
    if (len(worn) % 3 or clothes.read(1) or not np.isfinite(distances).all()
            or np.any(np.diff(distances) < 0)):
        raise ValueError("Invalid wardrobe reveal distances")
    if not np.array_equal(np.sort(worn.view("V6")), np.sort(sections["body"].view("V6"))):
        raise ValueError("Body and wardrobe disagree")
    visible, head = np.unique(sections["head"], return_inverse=True)
    lookup = np.full(count, -1, dtype=int)
    lookup[visible] = np.arange(len(visible))
    face = [a[visible] for a in fields]
    shapes = {}
    fit = None
    for _ in range(person.integer()):
        label, n = person.text(), person.integer()
        original = person.array("<u2", n)
        indices = lookup[original]
        delta = person.array("<f4", n, 3)
        keep = indices >= 0
        if label == "suitFit":
            fit = original, delta
            face[0][indices[keep]] += delta[keep]
        else:
            shapes[label] = (indices[keep], delta[keep])
    if fit is None:
        raise ValueError(f"Missing suitFit on {name}")
    fit_face(folder, name, joints, face, head, visible, count)
    clothing = Reader(suit, b"SUIT")
    count, groups = clothing.integer(), clothing.integer()
    if groups != 3:
        raise ValueError(f"Expected three suit sections for {name}")
    gear = clothing.vertices(count)
    parts = []
    growth = []
    for _ in range(groups):
        indices = clothing.array("<i4", clothing.integer())
        values = clothing.array("<f4", len(indices) // 3)
        if not np.isfinite(values).all() or np.any(np.diff(values) < 0):
            raise ValueError(f"Invalid suit reveal order for {name}")
        growth.append(values)
        parts.append(indices)

    tuck_liner(joints, face, gear, parts[0])
    out = io.BytesIO()
    out.write(b"SCC1" + block(common))
    out.write(struct.pack("<f", fields[0][:, 1].max()))
    for side in ("L", "R"):
        out.write(np.asarray(contact(joints, gear, side), dtype="<f4").tobytes())
    out.write(skeleton)
    for image in pictures:
        out.write(block(image))
    from cabin_eyes import fit_eyes
    head, eyes = fit_eyes(name, face, head, shapes)
    skin(out, face, [head, eyes], shapes)
    skin(out, gear, parts, {})
    triangles = (head.size + eyes.size + sum(len(p) for p in parts)) // 3
    print(f"{name:5}  {len(joints)} bones  {len(shapes)} shapes  {len(face[0]) + count} vertices  "
          f"{triangles} triangles  {out.tell()} bytes")
    shared = out.getvalue()
    return shared, home(shared, fields, worn, distances, fit, visible, face, growth)


def travel_clips(motion):
    """Share locomotion and van passenger clips across modes.
    Copy the original SDA2 blocks verbatim, including skeleton and timing.
    """
    data = Reader(motion, b"SDA2")
    bones = data.integer()
    for _ in range(bones):
        data.text()
    header = motion[:data.tell()]
    names = {"f.idle", "f.walk", "f.run", "m.idle", "m.walk", "m.jog",
             "m.run", "f.funnyrun", "f.sit2", "m.sittable"}
    clips = []
    for _ in range(data.integer()):
        start = data.tell()
        label = data.text()
        frames = data.integer()
        data.seek(8 + frames * (12 + bones * 8), 1)
        if label in names:
            names.remove(label)
            clips.append(motion[start:data.tell()])
    if names or data.tell() != len(motion):
        raise ValueError(f"Unexpected SDA2, missing {names}")
    return header + struct.pack("<i", len(clips)) + b"".join(clips)


def lighting(check):
    from cabin_visibility import bake
    for name in SOURCE:
        if name == "common":
            continue
        data = bake(name, (DEST / (name + ".bytes")).read_bytes(), Reader)
        path = DEST / (name + ".light.bytes")
        if check:
            if path.read_bytes() != data:
                raise ValueError(f"Stale lighting for {name}")
        else:
            path.write_bytes(data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("story_data", type=Path, nargs="?", default=DATA)
    parser.add_argument("--verify-kinship", action="store_true",
                        help="require the pinned KINSHIP 29bf6206 source hashes")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--all", action="store_true", help="refresh or check all cast and lighting outputs")
    mode.add_argument("--lighting", action="store_true", help="bake only the separate light streams")
    parser.add_argument("--check", action="store_true", help="verify existing exports without writing")
    args = parser.parse_args()
    if args.lighting:
        lighting(args.check)
        return
    shared = source(args.story_data, "common", [p+s for p in ("weave", "armor") for s in MAPS],
                    args.verify_kinship)
    if not args.check:
        DEST.mkdir(parents=True, exist_ok=True)
    # Standalone Arena needs the same closed helmets as the boarding crew.
    for parent in ("paul", "maria"):
        raw = (args.story_data / (parent + ".helmet")).read_bytes()
        path = DEST / (parent + ".helmet.bytes")
        if not path.is_file() or path.read_bytes() != raw:
            if args.check:
                raise ValueError(f"Stale Arena helmet for {parent}")
            path.write_bytes(raw)
    travel = travel_clips((args.story_data / "motion.sda").read_bytes())
    path = DEST / "travel.bytes"
    if not path.is_file() or travel != path.read_bytes():
        if args.check:
            raise ValueError("Stale family travel clips")
        path.write_bytes(travel)
    for name in SOURCE:
        if name == "common":
            continue
        common = b"".join(map(block, shared)) if name == "paul" else b""
        packed, sidecar = actor(args.story_data, name, common, args.verify_kinship)
        for path, data in ((DEST / (name + ".bytes"), packed),
                           (DEST / (name + ".home.bytes"), sidecar)):
            if path.is_file() and path.read_bytes() == data:
                continue
            if args.check:
                raise ValueError(f"Missing or stale export: {path}")
            path.write_bytes(data)

    if args.all:
        lighting(args.check)


if __name__ == "__main__":
    main()
