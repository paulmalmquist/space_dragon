"""After clear_yard.py, rehouse the five lots using SD-172 Tripo LOD1 meshes.
Run with NumPy and Pillow. Keep the shore, water and all near geometry.
"""
import json
from pathlib import Path
import struct

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "unity/SpaceDragon/StoryData"
SOURCE = ROOT / "assets/game/houses/tripo-v1"


def lots():
    scene = json.loads((SOURCE / "houses.gltf").read_text())
    raw = (SOURCE / "houses.bin").read_bytes()

    def array(index):
        a = scene["accessors"][index]
        view = scene["bufferViews"][a["bufferView"]]
        assert "byteStride" not in view
        dtype = {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]]
        dim = {"SCALAR": 1, "VEC3": 3, "VEC2": 2}[a["type"]]
        start = view.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(raw, dtype, dim*a["count"], start).reshape(-1, dim)

    atlas = Image.new("RGB", (1536, 1024))
    positions, normals, coords, faces = [], [], [], []
    base = 0
    for i, z in enumerate((-23, -13, -3, 7, 17)):
        mesh = scene["meshes"][2*i+1]
        assert mesh["name"].endswith("LOD1")
        part, = mesh["primitives"]
        attrs = part["attributes"]
        p = array(attrs["POSITION"])
        n = array(attrs["NORMAL"])
        uv = array(attrs["TEXCOORD_0"])
        # Fronts face the lake. Reflect handedness and preserve uniform scale.
        scale = min(9.35/np.ptp(p[:, 0]), 12/np.ptp(p[:, 2]))
        rot = np.array([[0,0,1],[0,1,0],[1,0,0]])
        positions.append((p @ rot)*scale + [38.9, .467, z])
        normals.append(np.column_stack([n @ rot, np.zeros(len(n))]))
        faces.append(array(part["indices"]).reshape(-1,3)[:,::-1] + base)
        base += len(p)
        mat = scene["materials"][part["material"]]["pbrMetallicRoughness"]
        index = scene["textures"][mat["baseColorTexture"]["index"]]["source"]
        image = Image.open(SOURCE / scene["images"][index]["uri"]).convert("RGB")
        x, y = (i % 3)*512, (i//3)*512
        tile = np.asarray(image.resize((504,504), Image.Resampling.LANCZOS))
        atlas.paste(Image.fromarray(np.pad(tile, ((4,4),(4,4),(0,0)), mode="edge")), (x,y))
        tex = (uv.clip(0,1)*503 + [x+4.5,y+4.5]) / atlas.size
        tex[:,1] = 1-tex[:,1]
        coords.append(tex)
    atlas.save(DATA/"yard_homes_c.jpg", quality=93)
    bounce = np.asarray(atlas)*[.20,.24,.32]
    Image.fromarray(bounce.astype("uint8")).save(DATA/"yard_homes_l.jpg", quality=92)
    f = np.concatenate(faces)
    return (struct.pack("<B5sII", 5, b"homes", base, 1) +
            np.concatenate(positions).astype("<f4").tobytes() +
            np.rint(np.concatenate(normals)*127).astype("i1").tobytes() +
            np.rint(np.concatenate(coords)*65535).astype("<u2").tobytes() +
            struct.pack("<I",f.size) + f.astype("<u4").tobytes())


def pack():
    yard = DATA/"yard.sds"
    out = bytearray(b"SDT1"+struct.pack("<I",5))
    removed = []
    with yard.open("rb") as file:
        assert file.read(4) == b"SDT1"
        def count():
            return struct.unpack("<I",file.read(4))[0]
        groups = count()
        for _ in range(groups):
            start = file.tell()
            key = file.read(file.read(1)[0])
            nv, ns = count(), count()
            pts = np.fromfile(file,"<f4",3*nv).reshape(-1,3)
            file.seek(8*nv,1)
            end = file.tell()
            file.seek(start)
            header = file.read(end-start)
            if key != b"homes":
                out.extend(header)
            for _ in range(ns):
                f = np.fromfile(file,"<u4",count()).reshape(-1,3)
                if key == b"homes":
                    continue
                if key == b"far":
                    tri = pts[f]
                    old = (tri[:,:,0].min(1)>31) & (tri[:,:,1].max(1)>.5)
                    removed.append(int(old.sum()))
                    f = f[~old]
                out.extend(struct.pack("<I",f.size)+f.tobytes())
        assert not file.read()
    print("Retired facade triangles",removed)
    assert (groups == 4 and removed == [46, 200, 214]) or (groups == 5 and not any(removed))
    out.extend(lots())
    yard.write_bytes(out)


if __name__ == "__main__":
    pack()
