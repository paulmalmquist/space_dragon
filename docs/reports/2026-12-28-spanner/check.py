"""Check the Windows development pilot's real latch samples and active frame times.

Run with a fresh SD_PHASE0_OUTPUT folder per argument. Film frame times are
fixed steps. Only live probes contribute stopwatch intervals.
"""
import argparse
import csv
import json
import math
import sys
from pathlib import Path


def check(folder, helmets):
    run = json.loads((folder / "run.json").read_text(encoding="utf-8-sig"))
    summary, = (event for event in run["events"] if "[P0] SABOTAGE " in event)
    pilot = dict(pair.split("=", 1) for pair in summary.split("SABOTAGE ", 1)[1].split())
    with (folder / "sabotage.csv").open(encoding="utf-8-sig") as file:
        rows = list(csv.DictReader(file))
    work = [float(row["cling"]) for row in rows if row["beat"] == "Sabotage"]
    valid = bool(work) and all(math.isfinite(gap) and 0 <= gap < .12 for gap in work)
    if helmets:
        log = (folder / "player.log").read_text(encoding="utf-8-sig", errors="replace")
        # This lab craft yaws around the vertical axis and starts 25 m below the launch.
        # The heart is 6.8 m below that, plus its radius, plate offset and half thickness.
        plate_y = -(25 + 6.8 + 2.8 + .3 + .25)
        clearance = [plate_y - float(row["suitY"]) for row in rows if row["beat"] == "Sabotage"]
        print("minimum suit pivot clearance below closed plate", min(clearance, default=None))
        valid = (valid and all(math.isfinite(c) and c > 0 for c in clearance)
                 and "Boarding helmet luna SDH1" in log and "Boarding helmet luke SDH1" in log
                 and "Boarding keeps the capsule" not in log)
    route = (run["complete"] and pilot["complete"] == "True" and pilot["lyla"] == "True"
             and pilot["sabotages"] == "1" and pilot["closedWindows"] == "0"
             and pilot["helped"] == "False" and pilot["phase"] == "Aboard"
             and 0 < float(pilot["landedAt"]) < float(pilot["sabotagedAt"]) < 90
             and any(r["selected"] == "heart" and float(r["lock"]) >= 1 for r in rows)
             and float(rows[-1]["heart"]) == 0)
    print(folder.name, summary, "samples", len(work), "max metres", max(work, default=None))
    if run["recording"]:
        pacing = (run["fixedStep"] and run["pictureFps"] == 60 and run["gameMix"]
                  and all(abs(float(row["dt"]) - 1 / 60) < 1e-6 for row in rows))
    else:
        with (folder / "intervals.csv").open(encoding="utf-8-sig") as file:
            ms = [float(value) for segment, value in csv.reader(file) if segment == "sabotage"]
        slow = [(i, value) for i, value in enumerate(ms) if value > 33]
        pacing = not run["fixedStep"] and bool(ms) and all(0 < value <= 33 for value in ms)
        print("stopwatch frames", len(ms), "over 33 ms", slow)
    print("route", route, "latch", valid, "pacing", pacing)
    return route and valid and pacing


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--helmets", action="store_true", help="also check closed helmets and lab plate clearance")
    parser.add_argument("folders", type=Path, nargs="+")
    args = parser.parse_args()
    results = [check(folder, args.helmets) for folder in args.folders]
    sys.exit(0 if all(results) else 1)
