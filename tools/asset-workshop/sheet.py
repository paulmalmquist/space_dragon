"""Turn the workshop's pictures and facts into one page that reads well on a phone.

    python tools/asset-workshop/sheet.py LOOK MAKE PAGE

LOOK and MAKE are the folders look.py and make.py filled. Either may be missing or half done, and the page
says so. PAGE gets README.md, today.jpg and one made-<job>.jpg for each new model. Needs only Pillow.
"""
import datetime
import json
import os
import pathlib
import sys
import zoneinfo

from PIL import Image, ImageDraw, ImageFont

HERE = pathlib.Path(__file__).resolve().parent
INK, SOFT, WARN, PAPER = (28, 31, 36), (98, 104, 112), (178, 74, 22), (246, 245, 242)


def load(path):
    return json.loads(path.read_text(encoding="utf-8")) if path.is_file() else None


def card(picture, title, line, color=SOFT):
    """One picture with its name and one line of facts underneath."""
    shot = Image.open(picture).convert("RGB")
    sheet = Image.new("RGB", (shot.width, shot.height + 104), PAPER)
    sheet.paste(shot, (0, 0))
    draw = ImageDraw.Draw(sheet)
    draw.text((18, shot.height + 12), title, INK, ImageFont.load_default(36))
    draw.text((18, shot.height + 58), line, color, ImageFont.load_default(27))
    return sheet


def grid(cards, columns):
    wide, tall, gap = cards[0].width, cards[0].height, 14
    rows = -(-len(cards) // columns)
    sheet = Image.new("RGB", (columns * wide + (columns - 1) * gap, rows * tall + (rows - 1) * gap), (255, 255, 255))
    for i, one in enumerate(cards):
        sheet.paste(one, (i % columns * (wide + gap), i // columns * (tall + gap)))
    return sheet


def flags(model, limits):
    found = ["flat colors, no textures"] if not model["textures"] else []
    return found + ([f"{model['triangles']:,} triangles, too heavy"] if model["triangles"] > limits["triangles"] else [])


def main(look, make, page):
    jobs = json.loads((HERE / "jobs.json").read_text(encoding="utf-8"))
    limits = jobs["limits"]
    now = datetime.datetime.now(zoneinfo.ZoneInfo("America/New_York"))
    env = os.environ.get
    repo = f"{env('GITHUB_SERVER_URL', 'https://github.com')}/{env('GITHUB_REPOSITORY', 'paulmalmquist/space_dragon')}"
    source = f"`{env('GITHUB_REF_NAME', 'this computer')}` at `{env('GITHUB_SHA', 'uncommitted')[:7]}`"
    run = f" · [the run]({repo}/actions/runs/{env('GITHUB_RUN_ID')})" if env("GITHUB_RUN_ID") else ""
    text = ["# Asset workshop", "",
            "Built and photographed on GitHub's computers. No laptop was on." if run else "A test on somebody's own computer.", "",
            f"{now:%B} {now.day}, {now.year}, {now:%I:%M %p} Eastern".replace(", 0", ", ") + f" · from {source}{run}", "", "## New models", ""]

    for job in jobs["make"]:
        folder = make / job["name"]
        result = load(folder / "result.json")
        text += [f"### {job['title']}", ""]
        if not result:
            text += ["It didn't finish this time. The run's log says why.", ""]
            continue
        before, after = result["before"], result["after"]
        good = result["inside_limits"]
        cards = [card(folder / "before.png", "In the game today", f"{before['triangles']:,} triangles, {job['was']}"),
                 card(folder / "after.png", "Made in the cloud", f"{after['triangles']:,} triangles, {job['now']}" if good else "turned down: " + result["reasons"][0], SOFT if good else WARN)]
        grid(cards, 1).save(page / f"made-{job['name']}.jpg", quality=86)
        lighter = [f"{after[k]:,}" for k in ("LOD1_triangles", "LOD2_triangles") if k in after]
        text += [f"![{job['title']}: the one in the game today, above the new one](made-{job['name']}.jpg)", "",
                 ("**Inside the limits.** " if good else "**Turned down:** " + "; ".join(result["reasons"]) + ". ")
                 + f"{before['triangles']:,} triangles before, {after['triangles']:,} now"
                 + (f", and {' and '.join(lighter)} from farther away" if lighter else "")
                 + f". It took {result['seconds'] // 60} min {result['seconds'] % 60} s. "
                 + "This checks size, texture and license. Nobody has judged how it looks, and it isn't in the game.", ""]

    text += ["## What's in the game today", ""]
    models = [m for m in (load(look / f"{j['name']}.json") for j in jobs["look"]) if m and (look / f"{m['name']}.png").is_file()]
    if models:
        cards = [card(look / f"{m['name']}.png", m["title"], " · ".join(flags(m, limits)) or f"{m['triangles']:,} triangles",
                      WARN if flags(m, limits) else SOFT) for m in models]
        grid(cards, 2).save(page / "today.jpg", quality=84)
        text += ["![Every model the workshop may change, in the same plain light](today.jpg)", "",
                 "| | Triangles | Textures | Largest | Needs work |", "| --- | ---: | ---: | ---: | --- |"]
        text += [f"| {m['title']} | {m['triangles']:,} | {m['textures']} | {str(m['largest_texture']) + ' px' if m['textures'] else ''} | {', '.join(flags(m, limits))} |" for m in models]
        text += [""]
    missing = [j["title"] for j in jobs["look"] if j["name"] not in {m["name"] for m in models}]
    if missing:
        text += [f"Not photographed this time: {', '.join(missing)}.", ""]
    text += ["The family, the dragon, the house and the street are never in here. Furniture that Unity draws in code isn't "
             "either, because only Unity can photograph it.", "",
             f"\"Too heavy\" means over {limits['triangles']:,} triangles up close, a starting limit for the family laptop. "
             f"[How the workshop works]({repo}/blob/{env('GITHUB_SHA', 'main')}/tools/asset-workshop/README.md)", ""]
    (page / "README.md").write_text("\n".join(text), encoding="utf-8")


if __name__ == "__main__":
    folders = [pathlib.Path(a).resolve() for a in sys.argv[1:4]]
    folders[2].mkdir(parents=True, exist_ok=True)
    main(*folders)
