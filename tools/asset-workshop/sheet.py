"""Turn the workshop's pictures and facts into one page that reads well on a phone.

    python tools/asset-workshop/sheet.py LOOK MAKE PAGE

LOOK and MAKE are the folders look.py and rebuild.py filled. Either may be missing or half done, and the
page says so. PAGE gets README.md, new.jpg and today.jpg. Drawing the pictures needs Pillow.
"""
import datetime
import json
import os
import pathlib
import sys
import zoneinfo

HERE = pathlib.Path(__file__).resolve().parent
INK, SOFT, WARN, PAPER = (28, 31, 36), (98, 104, 112), (178, 74, 22), (246, 245, 242)
COLUMN, GAP = 600, 14


def read(folder, name):
    return [json.loads(p.read_text(encoding="utf-8")) for p in sorted(folder.rglob(name))] if folder.is_dir() else []


def judged(report):
    verdict = report["verdict"]
    if verdict["result"] == "CANDIDATE":
        return "Both AI judges chose the new one"
    return ("The judges kept the old one: " if verdict["result"] == "KEEP ORIGINAL" else "On hold: ") + verdict.get("reason", "no reason given")


def rebuilt(report):
    if not report["rebuilt"]:
        return "It couldn't be rebuilt"
    if not report["changed_files"]:
        return "Identical"
    if not report["same_shape"]:
        return "It came out a different shape"
    moved = report.get("visible_change")
    return "Same shape, texture packed differently" if moved is None or moved > .001 else "Same to the eye"


def flags(model, heavy):
    found = ["flat colors, no textures"] if not model["textures"] else []
    return found + ([f"{model['triangles']:,} triangles, too heavy"] if model["triangles"] > heavy else [])


def words(models, reports, listed, now, env):
    """The page's text. `listed` is models.json; `models` and `reports` are what actually came back."""
    repo = f"{env.get('GITHUB_SERVER_URL', 'https://github.com')}/{env.get('GITHUB_REPOSITORY', 'paulmalmquist/space_dragon')}"
    run = env.get("GITHUB_RUN_ID")
    when = f"{now:%B} {now.day}, {now.year}, {now.hour % 12 or 12}:{now:%M} {'a.m.' if now.hour < 12 else 'p.m.'} Eastern"
    text = ["# Asset workshop", "",
            "Built and photographed on GitHub's computers. No laptop was on." if run else "A test on somebody's own computer.", "",
            when + (f" · [the run]({repo}/actions/runs/{run})" if run else ""), "", "## New models, not in the game yet", ""]
    if reports:
        text += ["![Each new model beside the one in the game today](new.jpg)", "",
                 "| | Triangles up close | The judges | Rebuilt from nothing |", "| --- | ---: | --- | --- |"]
        for r in reports:
            triangles = r["verdict"].get("triangles")
            text += [f"| {listed['titles'].get(r['slot'], r['slot'])} | {format(triangles[0], ',') if triangles else ''} | {judged(r)} | {rebuilt(r)} |"]
        text += ["", f"Made by the [asset night shift]({repo}/blob/main/docs/plans/ASSET_NIGHT_SHIFT.md), on `art/night-shift` at "
                 f"`{reports[0].get('commit', '')}`. \"Identical\" means a clean machine made the same model, file for file. "
                 "\"Same to the eye\" means it rounded a few texture pixels differently. "
                 "The pictures on the left are copies rebuilt from the game's code, not screenshots. "
                 "Putting them in the game takes Unity, which can't run here.", ""]
    else:
        text += ["Nothing came back this time. The run's log says why.", ""]

    text += ["## What's in the game today", ""]
    if models:
        text += ["![Every model the workshop may photograph, in the same plain light](today.jpg)", "",
                 "| | Triangles | Textures | Largest | Needs work |", "| --- | ---: | ---: | ---: | --- |"]
        text += [f"| {m['title']} | {m['triangles']:,} | {m['textures']} | {str(m['largest_texture']) + ' px' if m['textures'] else ''} "
                 f"| {', '.join(flags(m, listed['heavy']))} |" for m in models]
        text += [""]
    missing = [m["title"] for m in listed["models"] if m["name"] not in {x["name"] for x in models}]
    if missing:
        text += [f"Not photographed this time: {', '.join(missing)}.", ""]
    text += [f"\"Too heavy\" means over {listed['heavy']:,} triangles up close, a starting limit for the family laptop. "
             "The family, the dragon, the house and the street are never in here. Furniture that Unity draws in code isn't either, "
             f"because only Unity can photograph it. [How the workshop works]({repo}/blob/main/tools/asset-workshop/README.md).", ""]
    return "\n".join(text)


def picture(path, wide):
    from PIL import Image
    shot = Image.open(path).convert("RGB")
    return shot.resize((wide, round(shot.height * wide / shot.width)), Image.LANCZOS)


def strip(wide, title, line, color):
    from PIL import Image, ImageDraw, ImageFont
    band = Image.new("RGB", (wide, 104), PAPER)
    draw = ImageDraw.Draw(band)
    draw.text((18, 12), title, INK, ImageFont.load_default(36))
    draw.text((18, 58), line, color, ImageFont.load_default(27))
    return band


def stack(rows):
    """Rows of pieces, each row as tall as its tallest piece."""
    from PIL import Image
    wide = max(sum(p.width for p in row) + GAP * (len(row) - 1) for row in rows)
    sheet = Image.new("RGB", (wide, sum(max(p.height for p in row) for row in rows)), (255, 255, 255))
    top = 0
    for row in rows:
        left = 0
        for piece in row:
            sheet.paste(piece, (left, top))
            left += piece.width + GAP
        top += max(p.height for p in row)
    return sheet


def main(look, make, page):
    from PIL import Image
    listed = json.loads((HERE / "models.json").read_text(encoding="utf-8"))
    order = [m["name"] for m in listed["models"]]
    models = sorted((m for m in read(look, "*.json") if (look / f"{m['name']}.png").is_file()), key=lambda m: order.index(m["name"]))
    slots = list(listed["titles"])
    reports = sorted(read(make, "report.json"), key=lambda r: slots.index(r["slot"]) if r["slot"] in slots else 99)
    space = Image.new("RGB", (1, GAP), (255, 255, 255))
    rows = []
    for r in reports:
        shots = [next(iter(make.rglob(f"{r['slot']}/{n}.jpg")), None) for n in ("before", "after")]
        if all(shots):
            good = r["verdict"]["result"] == "CANDIDATE" and r["rebuilt"]
            rows += [[picture(s, COLUMN) for s in shots],
                     [strip(COLUMN, listed["titles"].get(r["slot"], r["slot"]), "in the game today", SOFT),
                      strip(COLUMN, "New", judged(r), SOFT if good else WARN)], [space]]
    if rows:
        stack(rows[:-1]).save(page / "new.jpg", quality=84)
    if models:
        cards = [(picture(look / f"{m['name']}.png", COLUMN),
                  strip(COLUMN, m["title"], " · ".join(flags(m, listed["heavy"])) or f"{m['triangles']:,} triangles",
                        WARN if flags(m, listed["heavy"]) else SOFT)) for m in models]
        rows = []
        for i in range(0, len(cards), 2):
            rows += [[c[0] for c in cards[i:i + 2]], [c[1] for c in cards[i:i + 2]], [space]]
        stack(rows[:-1]).save(page / "today.jpg", quality=84)
    now = datetime.datetime.now(zoneinfo.ZoneInfo("America/New_York"))
    (page / "README.md").write_text(words(models, reports, listed, now, os.environ), encoding="utf-8")


if __name__ == "__main__":
    folders = [pathlib.Path(a).resolve() for a in sys.argv[1:4]]
    folders[2].mkdir(parents=True, exist_ok=True)
    main(*folders)
