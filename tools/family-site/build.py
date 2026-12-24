"""Build the family's website: something to play, and the new 3D models beside today's.

    python tools/family-site/build.py LOOK MAKE SITE

LOOK and MAKE are the asset workshop's results. SITE gets plain files, ready to host anywhere: no server,
no tracking and nothing from another site. Toys are published only as the exact file named in toys.json.
"""
import datetime
import hashlib
import html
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

    pairs, cover = [], "little-lights.jpg"
    slots = list(listed["titles"])
    for report in sorted(read(make, "report.json"), key=lambda r: slots.index(r["slot"]) if r["slot"] in slots else 99):
        shots = [next(iter(make.rglob(f"{report['slot']}/{n}.jpg")), None) for n in ("before", "after")]
        if not all(shots):
            continue
        title, name = html.escape(listed["titles"].get(report["slot"], report["slot"])), report["slot"].replace(".", "-")
        size = [picture(shot, models / f"{name}-{side}.jpg", 1024) for shot, side in zip(shots, ("today", "new"))][1]
        if not pairs:
            cover = f"{name}-new.jpg"
        box = f'width="{size[0]}" height="{size[1]}" draggable="false"' + (' loading="lazy"' if pairs else "")
        pairs.append(f'<figure class="pair"><div class="frame"><img src="{name}-new.jpg" {box} alt="{title}, the new version">'
                     f'<img class="was" src="{name}-today.jpg" {box} alt="{title}, as it is in the game today"><i></i>'
                     f'<span class="l">Today</span><span class="r">New</span><input type="range" min="0" max="100" value="50" aria-label="Compare: {title}"></div>'
                     f'<figcaption><b>{title}</b>{html.escape(judged(report))}</figcaption></figure>')

    order = [m["name"] for m in listed["models"]]
    today = []
    for model in sorted(read(look, "*.json"), key=lambda m: order.index(m["name"])):
        size = picture(look / f"{model['name']}.png", models / f"{model['name']}.jpg", 600)
        wrong = ", ".join(flags(model, listed["heavy"]))
        note = f'<span class="fix">{html.escape(wrong)}</span>' if wrong else f"{model['triangles']:,} triangles"
        today.append(f'<figure><img src="{model["name"]}.jpg" width="{size[0]}" height="{size[1]}" loading="lazy" alt="">'
                     f'<figcaption><b>{html.escape(model["title"])}</b>{note}</figcaption></figure>')

    now = datetime.datetime.now(zoneinfo.ZoneInfo("America/New_York"))
    when = f"{now:%B} {now.day} at {now.hour % 12 or 12}:{now:%M} {'a.m.' if now.hour < 12 else 'p.m.'} Eastern"
    repo = f"https://github.com/{os.environ.get('GITHUB_REPOSITORY', 'paulmalmquist/space_dragon')}"
    (models / "index.html").write_text(fill("models.html", pairs="\n".join(pairs) or "<p>None are ready right now.</p>",
        today="\n".join(today) or "<p>No pictures this time.</p>", when=when, source=f"{repo}/tree/asset-workshop"), encoding="utf-8")
    (site / "index.html").write_text(fill("home.html", cover=cover if pairs else "../little-lights.jpg",
        count=f"{len(pairs)} new models" if len(pairs) != 1 else "one new model"), encoding="utf-8")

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
