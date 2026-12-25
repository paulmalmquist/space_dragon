"""Rebuild one of the night shift's models from nothing, and see if the same model comes out.

    python tools/asset-workshop/rebuild.py ART SLOT OUT

ART is a checkout of the night shift's branch, and SLOT is a name from its briefs, such as home.sofa.
Everything about making, checking and judging belongs to ART's own tools/night_shift/shift.py. This only
runs it on a clean machine and keeps the results in OUT/<slot>/, with report.json as the summary.
"""
import hashlib
import json
import pathlib
import shutil
import subprocess
import sys
import time

MODEL_FILES = (".gltf", ".bin", ".jpg", ".png")


def differences(kept, rebuilt):
    """Names of model files that are missing or not identical. The license card isn't a model file."""
    def prints(folder):
        return {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in folder.iterdir() if p.suffix in MODEL_FILES}
    a, b = prints(kept), prints(rebuilt)
    return sorted(name for name in a.keys() | b.keys() if a.get(name) != b.get(name))


def visible(kept, rebuilt, names):
    """The share of pixels, in the worst texture, that moved more than anyone could miss. None if it isn't only textures."""
    import numpy as np
    from PIL import Image
    worst = 0.0
    for name in names:
        if not all((folder / name).is_file() for folder in (kept, rebuilt)) or not name.endswith((".jpg", ".png")):
            return None
        a, b = (np.asarray(Image.open(folder / name).convert("RGB"), np.int16) for folder in (kept, rebuilt))
        if a.shape != b.shape:
            return None
        worst = max(worst, float((np.abs(a - b).max(axis=-1) > 8).mean()))
    return worst


def shape(folder):
    """A fingerprint of every point in every level of the model. Textures don't count."""
    mark = hashlib.sha256()
    for path in sorted(folder.glob("*.gltf")):
        scene = json.loads(path.read_text(encoding="utf-8"))
        for part in (p for mesh in scene["meshes"] for p in mesh["primitives"]):
            spots = scene["accessors"][part["attributes"]["POSITION"]]
            view = scene["bufferViews"][spots["bufferView"]]
            start = view.get("byteOffset", 0) + spots.get("byteOffset", 0)
            data = (folder / scene["buffers"][view["buffer"]]["uri"]).read_bytes()
            mark.update(data[start:start + view.get("byteStride", 12) * spots["count"]])
    return mark.hexdigest()


def shift(art, *arguments):
    """Run the night shift's own command. Its answer is the last line that is JSON."""
    ran = subprocess.run([sys.executable, "tools/night_shift/shift.py", "job", *arguments], cwd=art, capture_output=True, text=True)
    answers = [line for line in ran.stdout.splitlines() if line.startswith("{")]
    print(ran.stdout, ran.stderr, sep="")
    return json.loads(answers[-1]) if answers else {"result": "FAILED", "reason": (ran.stderr.strip().splitlines() or ["no answer"])[-1]}


def main(art, slot, out):
    brief = json.loads((art / "tools/night_shift/briefs.json").read_text(encoding="utf-8"))[slot]
    verdict = shift(art, slot)                         # the saved model, the saved pictures, the judges' votes
    before = set((art / "artifacts/night-shift").glob("*"))
    began = time.time()
    again = shift(art, slot, "--make", "build")
    seconds = round(time.time() - began)
    work = next(iter(set((art / "artifacts/night-shift").glob("*")) - before), None)
    folder = out / slot
    folder.mkdir(parents=True, exist_ok=True)
    changed, same_shape, moved = None, False, None
    if work and (work / "candidate/lod0.gltf").is_file():
        kept = art / "assets/game/night-shift/v1" / brief["id"]
        changed, same_shape = differences(kept, work / "candidate"), shape(kept) == shape(work / "candidate")
        moved = visible(kept, work / "candidate", changed)
        shutil.copytree(work / "candidate", folder / "model", dirs_exist_ok=True)
        for name in ("before.jpg", "after.jpg"):
            if (work / "views" / name).is_file():
                shutil.copy(work / "views" / name, folder / name)
    elif work and (work / "blender.log").is_file():
        shutil.copy(work / "blender.log", folder)
    commit = subprocess.run(["git", "rev-parse", "--short=7", "HEAD"], cwd=art, capture_output=True, text=True).stdout.strip()
    report = {"slot": slot, "commit": commit, "about": brief["brief"], "verdict": verdict, "rebuilt": changed is not None,
              "changed_files": changed, "same_shape": same_shape, "visible_change": moved, "rebuild_says": again.get("reason"), "seconds": seconds}
    (folder / "report.json").write_text(json.dumps(report, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(report))
    return 0 if report["rebuilt"] else 1


if __name__ == "__main__":
    sys.exit(main(pathlib.Path(sys.argv[1]).resolve(), sys.argv[2], pathlib.Path(sys.argv[3]).resolve()))
