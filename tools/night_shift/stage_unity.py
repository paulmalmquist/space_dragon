"""Pin or verify the eight disabled, offline model candidates for the Unity pre-export hook.

The Editor reads this same tree from the repository. For a standalone project,
--stage unity/SpaceDragon/NightShiftStage makes a new self-contained input folder.
Neither operation writes to Assets or changes a live slot.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
GAME = Path("assets/game/night-shift")
INVENTORY = Path("tools/night_shift/unity-v1.json")
BRIEFS = {slot: brief for slot, brief in json.loads((ROOT / "tools/night_shift/briefs.json").read_text(encoding="utf-8")).items()
          if brief.get("list") != "street"}  # The street's props have a list of their own.
CHANNELS = {"drive.traffic." + name for name in ("paint", "alloy", "tail", "rubber", "brake")}


def digest(data):
    return hashlib.sha256(data).hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def read(root, path):
    source = root / path
    require(source.is_file() and not source.is_symlink() and source.resolve().is_relative_to(root.resolve()),
            f"Missing or linked model input: {path}")
    return source.read_bytes()


def validate_level(slot, level, files):
    model = json.loads(files[f"lod{level}.gltf"])
    binary = f"lod{level}.bin"
    require(model["buffers"] == [{"uri": binary, "byteLength": len(files[binary])}],
            f"{slot}: unexpected or truncated buffer")
    for image in model.get("images", []):
        require(image["uri"] in files and image["uri"].endswith(".jpg"), f"{slot}: non-local texture")
    require(not any(key in model for key in ("skins", "animations", "cameras", "extensionsRequired"))
            and all(set(node) <= {"name", "mesh"} for node in model["nodes"]), f"{slot}: non-static model")
    if slot.startswith("traffic."):
        parts = [[model["materials"][p["material"]]["name"] for p in mesh["primitives"]]
                 for mesh in model["meshes"]]
        require(CHANNELS.issubset(name for part in parts for name in part)
                and all(len(part) == 1 for part in parts if "drive.traffic.brake" in part),
                f"{slot}: missing paint, alloy, tire, tail or isolated brake")


def inventory(root):
    data = {GAME / "slots.json": read(root, GAME / "slots.json")}
    manifest = json.loads(data[GAME / "slots.json"])
    expected = [{"name": slot, "version": 0, "fallback": 0, "previous": 0} for slot in BRIEFS]
    require(len(BRIEFS) == 8 and manifest == {"enabled": False, "slots": expected},
            "Expected the eight disabled version-zero slots")
    entries = []
    for slot, brief in BRIEFS.items():
        directory = GAME / "v1" / brief["id"]
        card = json.loads(read(root, directory / "license.json"))
        require(card["slot"] == slot and card["version"] == 1 and card["costUSD"] == 0 and card["license"],
                f"{slot}: missing or mismatched provenance")
        files = {}
        for name, checksum in sorted(card["files"].items()):
            require(re.fullmatch(r"lod[012]\.(bin|gltf)|[a-z-]+\.jpg", name), f"{slot}: unlisted file type")
            files[name] = read(root, directory / name)
            require(digest(files[name]) == checksum, f"{slot}: changed {name}")
        for level in range(3):
            validate_level(slot, level, files)
        files["license.json"] = read(root, directory / "license.json")
        # Pin the names, license and all bytes as one small, reproducible record per slot.
        record = "".join(f"{name}:{digest(files[name])}\n" for name in sorted(files))
        entries.append(dict(slot=slot, folder=brief["id"], sha256=digest(record.encode())))
        data.update({directory / name: blob for name, blob in files.items()})
    return dict(manifest=digest(data[GAME / "slots.json"]), models=entries), data


def verify(root, destination=None):
    expected, data = inventory(root)
    data[INVENTORY] = read(root, INVENTORY)
    require(expected == json.loads(data[INVENTORY]), "Model inventory differs from the reviewed inputs")
    if destination:
        destination.mkdir(exist_ok=False, parents=True)
        for path, blob in data.items():
            target = destination / path
            target.parent.mkdir(exist_ok=True, parents=True)
            target.write_bytes(blob)
    return len(expected["models"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    operation = parser.add_mutually_exclusive_group(required=True)
    operation.add_argument("--verify", action="store_true")
    operation.add_argument("--stage", type=Path)
    operation.add_argument("--inventory", action="store_true", help="print new pins after reviewing source changes")
    args = parser.parse_args()
    if args.inventory:
        print(json.dumps(inventory(ROOT)[0], indent=2))
    else:
        print(f"Verified {verify(ROOT, args.stage)} models and 24 glTF levels. All slots remain at version zero.")
