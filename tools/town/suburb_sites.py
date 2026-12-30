"""Private Windows scenery export. All site coordinates come from the original route."""
import json
import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / "unity/SpaceDragon/Assets"
DATA = ROOT / "SpaceDragon/TownDrive/Data"
LOCAL = ROOT / "StreamingAssets/TownDriveLocal/suburb.bin"

# Design number, maximum uniform scale, step centre across the house and
# distance from pivot, garage opening centre and distance (zero for car pads).
# Widths are set by the building envelope and measured again at import.
ENTRY = {
    1: (1.00,  .116, 5.714, 0, 0),
    2: ( .94, 2.115, 5.714, 0, 0),
    3: ( .94,-1.065, 5.794, 0, 0),
    5: ( .83,-2.056, 7.408, 5.942, 3.561),
    6: ( .783407, 1.134, 6.408, 6.45, 2.56),
    7: ( .89,-1.941, 6.408, 6.074, 2.56),
}

# Two siding swatches in one atlas. The tens digit selects the alternate
# finish. Brick remains brick. Reuse the envelope and entry coordinates.
ALTERNATES = (1, 2, 5, 6, 7)
ENTRY.update({10 + key: ENTRY[key] for key in ALTERNATES})

# Index, stable source seed, expected scan number, replacement design.
# Do not repeat a silhouette on adjacent lots.
SITES = (
    ( 3,  11206241,  3, 7), ( 4, 11206577,  3, 6),
    (15,  11208929, 10, 2), (17, 11209266,  3, 11),
    (23,  11219172,  6, 15), (24, 11219340,  5, 3),
    (27,  11238381, 10, 16), (31, 11238885,  3, 1),
    (32,  11239053,  5, 17), (36, 11249187,  5, 12),
    (46,  11230208,  3, 3), (52, 11208801,  5, 5),
    (55,  11208635, 10, 17), (56, 11221114, 10, 6),
    (57,  11221282,  3, 12), (58, 11221450,  6, 3),
    (60,  11214286,  3, 15), (62, 11210874,  5, 11),
    (67,  11204147,  6, 7), (70, 11204651,  3, 16),
    (71,  11204820,  6, 3), (72, 11188633,  5, 2),
    (77, 774606028, 10, 5),
)


def lots():
    original = json.loads((DATA / "town-drive-v001.json").read_bytes())["context"]["lots"]
    if len(original) != 83 or len({i for i, *_ in SITES}) != len(SITES):
        raise ValueError("Town inventory changed or duplicate site")
    for index, seed, scan, model in SITES:
        site = original[index]
        if site["seed"] != seed or not site["compact"] or site["driveLength"] != 7.6:
            raise ValueError(f"Recheck the approach to lot {index}")
        # DriveHouses.LotSize, also verified in the player against the kit's
        # generated transform. The seed is independent of the variant shuffle.
        def sample(s):
            return math.sin(s * 63.17 + 341.8) * 9758.543 % 1
        width = 14.8 + sample(seed) * 1.7
        depth = 11.5 + sample(seed + 4) * 1.5
        yield index, scan, model, site["x"], site["z"], site["yaw"], width, depth
