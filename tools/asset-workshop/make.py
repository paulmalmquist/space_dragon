"""Build new models from their scripts, then check the facts a machine can check.

    python tools/asset-workshop/make.py OUT         every job listed under "make" in jobs.json
    python tools/asset-workshop/make.py OUT sofa    only that one

A job's script is called twice, as `script before|after REPO MATERIALS OUT`. Each call writes a picture
(before.png, after.png) and its facts (before.json, after.json). OUT/<job>/result.json then says whether
the new one is inside the limits, and if not, why. It never says whether it looks good.
"""
import json
import pathlib
import struct
import subprocess
import sys
import time

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
FETCH = ROOT / "docs/reports/2026-12-24-sofa-trial/fetch.py"


def png_size(path):
    head = path.read_bytes()[:24]
    return struct.unpack(">II", head[16:24]) if head[:8] == b"\x89PNG\r\n\x1a\n" else (0, 0)


def problems(folder, materials, wanted, limits):
    """Every reason to turn this model down. An empty list means it's inside the limits."""
    found = [f"{name} is missing" for name in ("before.png", "after.png", "after.json") if not (folder / name).is_file()]
    if (folder / "after.json").is_file():
        triangles = json.loads((folder / "after.json").read_text(encoding="utf-8")).get("triangles")
        if not isinstance(triangles, int) or triangles <= 0:
            found.append("it doesn't say how many triangles it has")
        elif triangles > limits["triangles"]:
            found.append(f"{triangles:,} triangles is over the limit of {limits['triangles']:,}")
    for path in sorted(folder.glob("*.png")):
        if path.stem not in ("before", "after") and max(png_size(path)) > limits["texture"]:
            found.append(f"{path.name} is bigger than {limits['texture']} pixels")
    for name in wanted:
        card = materials / name / "license.json"
        if not card.is_file():
            found.append(f"no license record for {name}")
        elif json.loads(card.read_text(encoding="utf-8")).get("license") != "CC0-1.0":
            found.append(f"{name} isn't CC0")
    return found


def build(job, limits, out):
    folder, materials = out / job["name"], out / "materials"
    folder.mkdir(parents=True, exist_ok=True)
    began = time.time()
    for name in job["materials"]:
        subprocess.run([sys.executable, str(FETCH), name, "texture", str(materials)], check=True)
    for version in ("before", "after"):
        subprocess.run([sys.executable, str(ROOT / job["script"]), version, str(ROOT), str(materials), str(folder)], check=True)
    reasons = problems(folder, materials, job["materials"], limits)
    facts = {v: json.loads((folder / f"{v}.json").read_text(encoding="utf-8")) for v in ("before", "after")}
    result = {"name": job["name"], "title": job["title"], "inside_limits": not reasons, "reasons": reasons,
              "materials": job["materials"], **facts, "seconds": round(time.time() - began)}
    (folder / "result.json").write_text(json.dumps(result, indent=1) + "\n", encoding="utf-8")
    print(f"{job['title']}: " + ("inside the limits" if not reasons else "turned down: " + "; ".join(reasons)), f"({result['seconds']} s)")


if __name__ == "__main__":
    listed = json.loads((HERE / "jobs.json").read_text(encoding="utf-8"))
    unknown = set(sys.argv[2:]) - {j["name"] for j in listed["make"]}
    if unknown:
        raise SystemExit(f"Not in jobs.json: {', '.join(sorted(unknown))}")
    for item in listed["make"]:
        if not sys.argv[2:] or item["name"] in sys.argv[2:]:
            build(item, listed["limits"], pathlib.Path(sys.argv[1]).resolve())
