"""Check the prepared Town Drive exports and recorded Dogfight cues before a cloud build."""
import hashlib
import json
from pathlib import Path


def verify_files(root, rows, key="path"):
    root = root.resolve()
    checked = set()
    for row in rows:
        file = (root / row[key]).resolve()
        if not file.is_relative_to(root) or file in checked:
            raise ValueError("Invalid or duplicate input path")
        if (file.stat().st_size != row["bytes"] or
                hashlib.sha256(file.read_bytes()).hexdigest() != row["sha256"]):
            raise ValueError(f"Missing LFS content or changed input: {file.name}")
        checked.add(file)
    if not checked:
        raise ValueError("Empty export inventory")
    return len(checked)


def verify_flight(root, cues):
    expected = {"air-slow-loop.wav", "air-fast-loop.wav", "engine-loop.wav", "roll-air.wav", "brake-air.wav"}
    if {row["file"] for row in cues} != expected:
        raise ValueError("Expected all five recorded flight cues")
    return verify_files(root, cues, "file")


def check():
    project = Path("unity/SpaceDragon/Assets/SpaceDragon")
    town = project / "TownDrive"
    total = 0
    for manifest, key in (
        (town / "Imported/town-drive-scene-v001.json", "files"),
        (town / "Art/v002/provenance.json", "files"),
        (town / "Art/v004/reference-art.json", "models"),
    ):
        total += verify_files(manifest.parent, json.loads(manifest.read_bytes())[key])
    cues = json.loads(Path("assets/source/audio/open-flight/cues.json").read_bytes())["cues"]
    sounds = verify_flight(project / "Dogfight/Imported/AudioOpen", cues)
    print(f"Verified {total} Town Drive inputs and {sounds} Dogfight flight recordings.")


if __name__ == "__main__":
    check()
