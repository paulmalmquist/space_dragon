"""Photograph live traffic and the first enemy in a single exported player."""
from datetime import datetime, timezone
from hashlib import sha256
import json
import math
from pathlib import Path
import re
import struct
import subprocess
import sys
from tempfile import TemporaryDirectory
from uuid import UUID

from film import diagnostics, unpack
from uba import SHA

SLOTS = ("traffic.sedan", "traffic.suv", "traffic.van", "dogfight.fighter")
SIZE = (1280, 720)
POSE = ("position", "angle", "eye", "direction")


def read_frame(root, slot, version):
    view = json.loads((root / "view.json").read_text(encoding="utf-8-sig"))
    scene = "Dogfight" if slot == SLOTS[-1] else "TownDrive"
    if (view["slot"] != slot or view["scene"] != scene or not view["id"] or
            view["replaced"] is not bool(version) or not UUID(view["guid"]).int or
            view["graphicsApi"] != "Direct3D11" or view["fov"] != 35):
        raise ValueError(f"{slot} v{version} did not show the requested model and view")
    image = (root / "frame.png").read_bytes()
    if (image[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" or
            struct.unpack(">II", image[16:24]) != SIZE or len(image) < 8192):
        raise ValueError(f"Missing full-size {slot} frame")
    return view, image


def match(slot, first, second):
    left, a = first
    right, b = second
    if any(left[k] != right[k] for k in ("id", "guid", "engine", "slot", "scene", "graphicsApi", "fov")):
        raise ValueError(f"{slot} changed player or subject")
    for key in POSE:
        for axis in "xyz":
            v, w = left[key][axis], right[key][axis]
            if not math.isfinite(v) or not math.isfinite(w) or abs(v - w) > .001:
                raise ValueError(f"{slot} changed {key}")
    if a == b:
        raise ValueError(f"{slot} images are identical")


def shoot(player, root, slot, version, reverse):
    root.mkdir()
    log = root / "player.log"
    command = [str(player), "-force-d3d11", "-force-driver-type-warp",
               "-screen-fullscreen", "0", "-screen-width", str(SIZE[0]),
               "-screen-height", str(SIZE[1]), "-popupwindow", "-logFile", str(log),
               "-slotPhoto", slot, str(root)]
    if version:
        command += ["-nightShiftSlot", slot]
    if reverse:
        command.append("-slotReverse")
    print(f"Photographing {slot} v{version}", flush=True)
    try:
        result = subprocess.run(command, cwd=player.parent, timeout=180)
        if result.returncode:
            raise ValueError("Player stopped")
        return read_frame(root, slot, version)
    except Exception:
        diagnostics(log)
        if log.is_file():
            for stage in re.findall(r"^Slot photo stopped at (launch|mount|timeout|frame)$",
                                    log.read_text(encoding="utf-8", errors="replace"), flags=re.M):
                print(f"Slot photo stopped at {stage}")
        raise ValueError(f"Failed to capture {slot} v{version}") from None


def review(revision):
    if not SHA.fullmatch(revision):
        raise ValueError("Expected the player's full revision")
    made = datetime.now(timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z")
    folder = Path("artifacts/slot-review")
    folder.mkdir(parents=True, exist_ok=False)
    with TemporaryDirectory() as work:
        root = Path(work)
        player, stamp = unpack(Path("native.zip"), revision, root / "player", "dogfight")
        word = stamp["codeWord"]
        prefix = f"{word}-Unity-Windows-{revision[:12]}-"
        photos = dict(madeAt=made, engine="Unity Windows", scene="slot-review", codeWord=word,
                      commit=revision, graphicsApi="Direct3D11", comparisons=[], sha256={})
        for slot in SLOTS:
            frames = [shoot(player, root / f"{slot}-{v}", slot, v, False) for v in (0, 1)]
            match(slot, *frames)
            view = frames[0][0]
            for key, value in (("guid", view["guid"]), ("unityVersion", view["engine"])):
                if photos.setdefault(key, value) != value:
                    raise ValueError("Player changed between slots")
            names = []
            for version, (_, image) in enumerate(frames):
                name = f"{prefix}{slot}.v{version}.png"
                (folder / name).write_bytes(image)
                photos["sha256"][name] = sha256(image).hexdigest()
                names.append(name)
            photos["comparisons"].append(dict(slot=slot, original=names[0], candidate=names[1]))
    if len(set(photos["sha256"].values())) != 8:
        raise ValueError("Duplicate frames across comparisons")
    (folder / "slot-review.json").write_text(json.dumps(photos, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    review(sys.argv[1])
