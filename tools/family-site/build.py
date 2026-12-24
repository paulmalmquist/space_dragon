"""Build the family's website: something to play, and the new 3D models beside today's.

    python tools/family-site/build.py LOOK MAKE SITE

LOOK and MAKE are the asset workshop's results. SITE gets plain files, ready to host anywhere: no server
and no tracking. Toys are published only as the exact file named in toys.json. The models page also asks GitHub
for the newest list when it's opened, because the host isn't told about new commits.
"""
import datetime
import hashlib
import json
import os
import pathlib
import shutil
import subprocess
import sys
import zoneinfo

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / "tools/asset-workshop"))
from sheet import flags, judged, read  # noqa: E402  one source for the workshop's wording

HEADERS = """/*
  X-Robots-Tag: noindex, nofollow
  X-Content-Type-Options: nosniff
  X-Frame-Options: DENY
  Referrer-Policy: no-referrer
  Permissions-Policy: microphone=(self), camera=(), geolocation=()
"""


def toy(name, pinned, root=ROOT):
    """The toy's exact bytes, or stop. A newer or altered file is never published by accident."""
    def show():
        return subprocess.run(["git", "show", f"{pinned['commit']}:{pinned['file']}"], cwd=root, capture_output=True)
    found = show()
    if found.returncode:
        subprocess.run(["git", "fetch", "--quiet", "--depth", "1", "origin", pinned["commit"]], cwd=root, check=True)
        found = show()
    if hashlib.sha256(found.stdout).hexdigest() != pinned["sha256"]:
        raise SystemExit(f"{name}: this isn't the file named in toys.json, so nothing was built.")
    return found.stdout


def picture(source, target, wide):
    from PIL import Image
    shot = Image.open(source).convert("RGB")
    if shot.width > wide:
        shot = shot.resize((wide, round(shot.height * wide / shot.width)), Image.LANCZOS)
    shot.save(target, quality=80, progressive=True)
    return shot.size


def fill(page, **values):
    text = (HERE / "pages" / page).read_text(encoding="utf-8")
    for key, value in values.items():
        text = text.replace("{{" + key + "}}", value)
    if "{{" in text:
        raise SystemExit(f"{page} still has an empty spot")
    return text


def main(look, make, site):
    listed = json.loads((ROOT / "tools/asset-workshop/models.json").read_text(encoding="utf-8"))
    models = site / "models"
    models.mkdir(parents=True, exist_ok=True)

    pairs, slots = [], list(listed["titles"])
    for report in sorted(read(make, "report.json"), key=lambda r: slots.index(r["slot"]) if r["slot"] in slots else 99):
        shots = [next(iter(make.rglob(f"{report['slot']}/{n}.jpg")), None) for n in ("before", "after")]
        if all(shots):
            name = report["slot"].replace(".", "-")
            size = [picture(shot, models / f"{name}-{side}.jpg", 1024) for shot, side in zip(shots, ("today", "new"))][1]
            pairs.append({"name": name, "title": listed["titles"].get(report["slot"], report["slot"]), "line": judged(report), "w": size[0], "h": size[1]})

    today, order = [], [m["name"] for m in listed["models"]]
    for model in sorted(read(look, "*.json"), key=lambda m: order.index(m["name"])):
        size = picture(look / f"{model['name']}.png", models / f"{model['name']}.jpg", 600)
        wrong = ", ".join(flags(model, listed["heavy"]))
        today.append({"name": model["name"], "title": model["title"], "line": wrong or f"{model['triangles']:,} triangles", "fix": bool(wrong), "w": size[0], "h": size[1]})

    now = datetime.datetime.now(zoneinfo.ZoneInfo("America/New_York"))
    shown = {"stamp": int(now.timestamp()), "when": f"{now:%B} {now.day} at {now.hour % 12 or 12}:{now:%M} {'a.m.' if now.hour < 12 else 'p.m.'} Eastern",
             "pairs": pairs, "today": today}
    (models / "models.json").write_text(json.dumps(shown, indent=1) + "\n", encoding="utf-8")
    repo = os.environ.get("GITHUB_REPOSITORY", "paulmalmquist/space_dragon")
    (models / "index.html").write_text(fill("models.html", list=json.dumps(shown).replace("<", "\\u003c"),
        live=f"https://raw.githubusercontent.com/{repo}/family-site/models/", source=f"https://github.com/{repo}/tree/asset-workshop"), encoding="utf-8")
    (site / "index.html").write_text(fill("home.html", cover=f"{pairs[0]['name']}-new.jpg" if pairs else "../little-lights.jpg"), encoding="utf-8")

    for name, pinned in json.loads((HERE / "toys.json").read_text(encoding="utf-8")).items():
        if name != "about":
            (site / name).mkdir(exist_ok=True)
            (site / name / "index.html").write_bytes(toy(name, pinned))
    shutil.copy(HERE / "pages/little-lights.jpg", site)
    shutil.copy(HERE / "pages/404.html", site)
    (site / "_headers").write_text(HEADERS, encoding="utf-8")
    (site / "robots.txt").write_text("User-agent: *\nDisallow: /\n", encoding="utf-8")
    files = [p for p in site.rglob("*") if p.is_file() and ".git" not in p.parts]
    print(f"{len(pairs)} new models, {len(today)} of today's, {len(files)} files, {sum(p.stat().st_size for p in files) / 1e6:.1f} MB")


if __name__ == "__main__":
    look, make, site = (pathlib.Path(a).resolve() for a in sys.argv[1:4])
    site.mkdir(parents=True, exist_ok=True)
    main(look, make, site)
