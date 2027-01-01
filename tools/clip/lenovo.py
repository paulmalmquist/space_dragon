"""Film a stamped local Windows player. Nothing is uploaded or published.

python tools/clip/lenovo.py the-hum --revision FULL_SHA --out artifacts/film/hum
Choose town-drive for v001 or town-afternoon for v002. With the same arguments
and --resume, encode the original picture and sound take without running Unity.
"""
import argparse
from copy import deepcopy
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/unity/cloud"))
import film
sys.path.pop(0)

ROUTES = {"the-hum": None, "town-drive": "v001", "town-afternoon": "v002"}


def chapter_windows(take):
    """Keep the complete yard through Dad's suit, including each of the three looks."""
    marks = {m["name"]: m["frame"] for m in take["markers"]}
    windows = film.CHAPTER_WINDOWS.copy()
    if ([m["name"] for m in take["markers"]] != list(windows) or
            not 7200 <= take["frames"] <= 25200 or marks["title"] != 0 or
            list(marks.values()) != sorted(marks.values()) or marks["day-2"] >= take["frames"]):
        raise ValueError("Expected the title through Day 2 and all chapter markers")
    if not 0 <= marks["yard"] < marks["suit-paul"] < take["frames"]:
        raise ValueError("Missing yard-to-suit sequence")
    # The stock cutter takes integer seconds, merges overlaps and remaps all markers.
    seconds = (marks["suit-paul"] - marks["yard"] + 59) // 60
    windows["yard"] = (windows["yard"][0], seconds)

    def length():
        kept = set()
        for name, (before, after) in windows.items():
            frame = marks[name]
            kept.update(range(max(0, frame - before * 60), min(take["frames"], frame + after * 60)))
        return len(kept)

    # Trim the longest handles first. Keep the scan, opening title and sunrise
    # intact, and at least a second following every other event.
    # Retain the full countdown for the matched old/new hand-motion review.
    keep = {"yard", "title", "opening-room", "tower-built", "day-2", "scan-tail", "scan-wing", "scan-legs"}
    while length() > 10800:
        choices = [(n, name, side) for name, pair in windows.items() if name not in keep
                   for side, n in enumerate(pair) if n > side]
        if not choices:
            raise ValueError("Full pod sequence and chapter markers exceed three minutes")
        _, name, side = max(choices)
        before, after = windows[name]
        windows[name] = (before - 1, after) if side == 0 else (before, after - 1)
    while length() < 7200:
        windows["title"] = (0, windows["title"][1] + 1)
    return windows


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def encode(folder, scene, stamp, route):
    take = read(folder / "take.json")
    first = take["markers"][0]["name"]
    old = film.CHAPTER_WINDOWS
    try:
        if scene == "first-contact":
            film.CHAPTER_WINDOWS = chapter_windows(take)
            spans = film.chapter_cut(deepcopy(take))
            marks = {m["name"]: m["frame"] for m in take["markers"]}
            if not any(a <= marks["yard"] < marks["suit-paul"] < b for a, b in spans):
                raise ValueError("Cut inside the pod scene")
        elif first != ("afternoon" if route == "town-afternoon" else "hall") or take["source"] != "Unity GameVoices":
            raise ValueError("Wrong town journey or game mix")
        film.encode(folder, scene, stamp)
    finally:
        film.CHAPTER_WINDOWS = old
    # The verifier compares the movie hash with the receipt and checks the
    # stamp, route markers, decoded motion, sound and both media clocks.
    subprocess.run(["node", str(ROOT / "tools/clip/clip.mjs"), "verify-offline", str(folder),
                    stamp["commit"]], cwd=ROOT, check=True)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("route", choices=ROUTES)
    parser.add_argument("--revision", required=True, help="full commit used to build the player")
    parser.add_argument("--out", required=True, type=Path)
    parser.add_argument("--player", type=Path)
    parser.add_argument("--width", type=int, default=960)
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--compare-old", dest="comparison", choices=("hands", "contact", "street", "houses-cars"),
                       help="Record the control take for The Hum or the original Town Drive")
    group.add_argument("--preview-looks", dest="comparison", action="store_const", const="story-looks",
                       help="Try the optional moon, puddle and flame settings in The Hum")
    parser.add_argument("--resume", action="store_true", help="re-encode the same take without launching the player")
    args = parser.parse_args(argv)
    routes = {"hands": "the-hum", "contact": "the-hum", "story-looks": "the-hum",
              "street": "town-drive", "houses-cars": "town-drive"}
    if args.comparison and routes[args.comparison] != args.route:
        parser.error(f"Use {args.comparison} with {routes[args.comparison]}")
    town = ROUTES[args.route]
    scene = "town-drive" if town else "first-contact"
    default = "TownDriveWindows/TownDrive.exe" if town else "FrontDoorWindows/SpaceDragonStory.exe"
    player = (args.player or ROOT / "unity/SpaceDragon/Builds" / default).resolve()
    folder = args.out.resolve()
    stamp = read(player.parent / "build-code-word.json")
    if (not re.fullmatch("[0-9a-f]{40}", args.revision) or stamp.get("commit") != args.revision or
            not re.fullmatch("[A-Z]{3,12}", stamp.get("codeWord", "")) or
            not player.is_file() or player.suffix.lower() != ".exe"):
        parser.error("Expected the stamped Windows player for the requested revision")
    metadata = dict(build=stamp, route=args.route, playerSha256=hashlib.sha256(player.read_bytes()).hexdigest())
    if args.comparison:
        metadata["comparison"] = args.comparison
    identity = folder / "local-take.json"
    if args.resume:
        if read(identity) != metadata or not (folder / "take.json").is_file():
            parser.error("No matching completed take for this player and route")
        # ffmpeg uses -n. Preserve an interrupted encode, even a partial MP4.
        prefix = str(time.time_ns())
        for filename in ("movie.mp4", "report.json"):
            path = folder / filename
            if path.is_file() and path.resolve().parent == folder:
                path.rename(folder / (prefix + "-" + filename))
    else:
        folder.mkdir(parents=True, exist_ok=False)
        identity.write_text(json.dumps(metadata, indent=2), encoding="utf-8")
        previous = os.environ.get("SD_TOWN_MAP")
        try:
            if town:
                os.environ["SD_TOWN_MAP"] = town
            options = {"comparison": args.comparison} if args.comparison else {}
            film.record(player, folder, scene, args.width, software=False, game_mix=bool(town), **options)
        finally:
            if previous is None:
                os.environ.pop("SD_TOWN_MAP", None)
            else:
                os.environ["SD_TOWN_MAP"] = previous
    encode(folder, scene, stamp, args.route)


if __name__ == "__main__":
    main()
