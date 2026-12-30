"""Check StoryRig enamel shading against the actual local HOM1 restoration lists."""
import argparse
from pathlib import Path
import re
import struct

import numpy as np
from portrait_finish import actor


def restored(path):
    with path.open("rb") as f:
        def count():
            return struct.unpack("<I", f.read(4))[0]

        if f.read(4) != b"HOM1":
            raise ValueError(path)
        f.seek(32, 1)  # SCC1 digest
        f.seek(count() * 36, 1)  # dressed vertex records
        indices = count()
        f.seek(indices * 2 + (indices // 3) * 4, 1)  # triangles and reveal times
        for _ in range(2):
            f.seek(count() * 14, 1)  # sparse body and head offsets
        n = count()
        if not 0 < n < 65536:
            raise ValueError(path)
        ids = np.fromfile(f, "<u2", n)
        uv = np.fromfile(f, "<f4", 2*n).reshape(n, 2)
        return ids, uv


def check(folder, name, scale, centre):
    path = folder / (name + ".bytes")
    maps, p, uv, _, _ = actor(path)
    ids, restored_uv = restored(path.with_suffix(".home.bytes"))
    # The brighter half of the restored strip is enamel. Identify this half
    # independently from the shader coordinates using source luminance.
    atlas = np.asarray(maps[0])
    samples = restored_uv * [2048, -2048] + [0, 2048]
    cols, rows = np.floor(samples).astype(int).T
    brightness = atlas[rows, cols, :3].mean(axis=1)
    expected = ids[brightness > (brightness.min() + brightness.max())/2]
    if 2 * len(expected) != len(ids):
        raise ValueError(f"{name} has ambiguous tooth colour groups")
    tex = uv * [2048, -2048] + [0, 2048]
    tex[ids] = samples
    x, y, z = (p * 1000 / scale).T
    inside = (abs(x) < 46) & (y < -32) & (y > -96) & (z >= -45)
    selected = np.flatnonzero(inside & (abs(tex - centre) <= [4.1, 3.1]).all(1))
    np.testing.assert_array_equal(selected, np.sort(expected))
    print(name, len(selected), "enamel vertices")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("crew", type=Path)
    args = cli.parse_args()
    story = Path(__file__).resolve().parents[2]/"unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story"
    code = (story/"StoryRig.Performance.cs").read_text(encoding="utf8")
    points = re.findall(r'case "(\w+)": return new Vector2\((\d+), (\d+)\);', code)
    centres = {name: (int(x), int(y)) for name, x, y in points}
    for member, size in dict(paul=1, maria=1, luke=.78, luna=.67, lyla=.67).items():
        check(args.crew, member, size, centres[member])
