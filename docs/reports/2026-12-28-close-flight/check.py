"""Compare two fixed-step Windows sabotage films, first guided, then -boardingSteer."""
import csv
import json
import math
import statistics
import sys
from pathlib import Path


def read(folder):
    run = json.loads((folder / "run.json").read_text(encoding="utf-8-sig"))
    assert run["complete"] and run["recording"] and run["fixedStep"] and run["pictureFps"] == 60
    summary, = (event for event in run["events"] if "[P0] SABOTAGE " in event)
    assert all(field in summary for field in ("complete=True", "sabotages=1", "closedWindows=0",
                                               "helped=False", "phase=Aboard"))
    with (folder / "sabotage.csv").open(encoding="utf-8-sig") as handle:
        rows = list(csv.DictReader(handle))
    outside = [row for row in rows if row["phase"] != "Aboard"]
    assert all(float(row["suitDepth"]) > 0 and 0 < float(row["suitU"]) < 1 and
               0 < float(row["suitV"]) < 1 for row in outside)
    for phase in ("Flying", "Returning"):
        gaps = [float(row["cameraDistance"]) for row in outside if row["phase"] == phase]
        assert gaps and statistics.median(gaps) <= 3.6
        print(folder.name, phase, len(gaps), "samples, median camera distance", statistics.median(gaps))
    work = [float(row["cling"]) for row in outside if row["beat"] == "Sabotage"]
    assert work and all(0 <= gap < .12 for gap in work)
    print(len(outside), "visible suit centres, worst working gap", max(work))
    return run["guid"], rows


def command(row):
    return tuple(float(row[k]) for k in ("steerX", "steerY", "throttle"))


if __name__ == "__main__":
    guid, baseline = read(Path(sys.argv[1]))
    second, flown = read(Path(sys.argv[2]))
    assert guid == second and all(command(row) == (0, 0, 0) for row in baseline)
    controls = [command(row) for row in flown if any(command(row))]
    assert set(controls) == {(1, 0, 0), (-1, 0, 1), (0, 1, -1)}
    assert any(row["phase"] == "Deploying" and float(row["steerX"]) > 0 for row in flown)
    assert any(row["phase"] == "Flying" and not any(command(row)) for row in flown)
    # Compare at the same flight age. Keyboard lock time varies a few frames across runs.
    def flight(rows):
        return [tuple(float(row["member" + axis]) for axis in "XYZ")
                for row in rows if row["phase"] == "Flying"]
    distance = max(math.dist(a, b) for a, b in zip(flight(baseline), flight(flown)))
    assert distance > 5
    print(guid, len(controls), "steered frames, peak separation", distance, "m")
