"""Export a playable Town Drive v2 from a *checked*, filtered OSM layout.

Only the driven streets, anonymous road geometry and gameplay parameters travel
to the player. Never pass this exporter a raw Overpass response.
"""
import argparse
import json
import math
from collections import defaultdict
from pathlib import Path

import check
from osm_town import compare_with_drive

DATA = Path(__file__).resolve().parents[2] / "unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Data"
STOP_ORDER = ["errand-groceries", "errand-garden-center", "school-girls", "school-luke", "home"]


def mix(a, b, t):
    return tuple(u + t * (v - u) for u, v in zip(a, b))


def yaw(a, b):
    return math.atan2(b[0] - a[0], b[1] - a[1])


def angle(a, b):
    return math.remainder(b - a, math.tau)


def itinerary(layout, spawn):
    """Follow every directed graph edge. Close via the mapped court ring."""
    edges = {}
    for road in layout["roads"]:
        for a, b in zip(road["points"], road["points"][1:]):
            edges[tuple(a), tuple(b)] = road
            if not road["oneway"]:
                edges[tuple(b), tuple(a)] = road
    legs = layout["route"]["legs"]
    if [leg["to"] for leg in legs] != STOP_ORDER:
        raise ValueError("Wrong prologue stop order")
    points, stops = [], {}
    for leg in legs:
        path = list(map(tuple, leg["points"]))
        if points and path[0] != points[-1]:
            raise ValueError("Disconnected prologue")
        points.extend(path[1:] if points else path)
        stops[len(points) - 1] = leg["to"]
    # Start at the driveway hand-off, in the right-hand lane of the court.
    join = min(points[:12], key=lambda p: math.dist(p, (spawn["x"], spawn["z"])))
    start = points.index(join)
    end = len(points) - 1 - points[::-1].index(join)
    court = list(map(tuple, edges[join, points[start + 1]]["points"]))
    ring = court[court.index(join):]
    if len(ring) < 5 or ring[-1] != join:
        raise ValueError("Mapped court ring changed; inspect the driveway hand-off")
    points = points[start:end] + list(reversed(ring))
    stops = {i - start: role for i, role in stops.items() if role != "home"}
    return points, [edges[a, b] for a, b in zip(points, points[1:])], stops


def curve(a, b, c):
    """Round graph knots within the carriageway, preserving each street boundary."""
    before, after = yaw(a, b), yaw(b, c)
    delta = angle(before, after)
    if abs(delta) < .035:
        return [b], delta, 0
    if abs(delta) > math.radians(170):
        # The two shops terminate in an aisle. Trace the actual parking turn
        # instead of reversing heading in one frame. Arms blend over 15 m.
        radius = 2.75
        def arc(t):
            return (b[0] + radius * math.cos(before - t),
                    b[1] - radius * math.sin(before - t))
        left = mix(b, a, min(.8, 15 / math.dist(a, b)))
        right = mix(b, c, min(.8, 15 / math.dist(b, c)))
        return [left] + [arc(i * math.pi / 30) for i in range(31)] + [right], -math.pi, radius
    trim = min(9, .45 * math.dist(a, b), .45 * math.dist(b, c))
    p, q = mix(b, a, trim / math.dist(a, b)), mix(b, c, trim / math.dist(b, c))
    count = 2 * math.ceil(abs(delta) / .16)
    return [mix(mix(p, b, t), mix(b, q, t), t) for t in (j / count for j in range(count + 1))], delta, trim


def properties(road):
    major = road["laneWidth"] >= 3.3
    return dict(label=road["name"] or "Access lane", character="arterial" if major else "neighborhood",
                oneWay=road["oneway"], lanes=max(1, road["lanes"] // (1 if road["oneway"] else 2)),
                laneWidth=road["laneWidth"], postedMph=road["maxspeedMph"], invented=False, medianWidth=0,
                curbWidth=.30, sidewalkWidth=2, landscapingDensity=.55, poleSpacing=65)


def scenery(layout, points, stops):
    """Anonymous, clipped context. Do not transfer tags, names or building IDs."""
    cells = defaultdict(list)
    for a, b in zip(points, points[1:]):
        steps = max(1, math.ceil(math.dist(a, b) / 45))
        for step in range(steps):
            p = mix(a, b, step / steps)
            cells[math.floor(p[0] / 200), math.floor(p[1] / 200)].append(p)

    def near(p):
        x, z = math.floor(p[0] / 200), math.floor(p[1] / 200)
        return any(math.dist(q, p) < 190 for i in range(x - 1, x + 2) for j in range(z - 1, z + 2)
                   for q in cells.get((i, j), ()))

    def vertices(path):
        return [dict(x=x, z=z) for x, z in path]

    driven = {frozenset((a, b)) for a, b in zip(points, points[1:])}
    roads, buildings = [], []
    for road in layout["roads"]:
        chain = []
        for a, b in zip(road["points"], road["points"][1:]):
            if frozenset((tuple(a), tuple(b))) not in driven and (near(a) or near(b)):
                if not chain:
                    chain.append(a)
                chain.append(b)
            elif chain:
                roads.append(dict(width=road["width"], points=vertices(chain)))
                chain = []
        if chain:
            roads.append(dict(width=road["width"], points=vertices(chain)))
    for building in layout["buildings"]:
        footprint = building["footprint"]
        # Keep the authored neighbourhood and the new errand forecourts clear.
        if not near(footprint[0]) or any(math.hypot(*p) < 240 for p in footprint):
            continue
        if any(math.dist(p, (s["x"], s["z"])) < 55 for p in footprint for s in stops):
            continue
        buildings.append(dict(height=building["height"], points=vertices(footprint)))
    return dict(roads=roads, buildings=buildings)


def drive(layout, template):
    spawn = template["route"]["spawn"]
    points, edges, stops = itinerary(layout, spawn)
    samples, sections, turns, spans = [], [], [], []
    signal_s, stop_turns, stations = [], [], []
    distance, prev, last_road = 0, None, None

    def append(point):
        nonlocal distance, prev
        if prev is not None:
            if math.dist(point, prev) < .001:
                return
            distance += math.dist(point, prev)
        prev = point
        samples.append(dict(x=round(point[0], 5), z=round(point[1], 5),
                            s=round(distance, 5), sectionIndex=len(sections) - 1))

    def station():
        return samples[-1]["s"]

    def transition(road):
        nonlocal last_road
        props = properties(road)
        if road["speedSource"] != "osm":
            props["postedMph"] = layout["streetLimitsMph"].get(road["name"], props["postedMph"])
        if props != last_road:
            if sections:
                sections[-1]["endS"] = station()
            sections.append(dict(id=f"mapped-{len(sections)}", startS=station(), **props))
            samples[-1]["sectionIndex"] = len(sections) - 1
            last_road = props
        if not spans or spans[-1]["label"] != props["label"]:
            if spans:
                spans[-1]["toS"] = station()
            spans.append(dict(label=props["label"], invented=False, fromS=station()))
        if not road["name"]:
            ids = spans[-1].setdefault("wayIds", [])
            if road["id"] not in ids:
                ids.append(road["id"])

    append(points[0])
    transition(edges[0])
    for i in range(1, len(points) - 1):
        b = points[i]
        path, delta, trim = curve(points[i - 1], b, points[i + 1])
        start_section = len(sections) - 1
        for j, p in enumerate(path):
            append(p)
            if j == len(path) // 2:
                center = station()
                transition(edges[i])
        if i in stops:
            # Stage a shop pickup on straight pavement before its aisle turn.
            stations.append(center - (28 if abs(delta) > 3 else 0))
        if any(math.dist(b, sig) < 2 for sig in layout["trafficSignals"]):
            if not signal_s or center - signal_s[-1] > 55:
                signal_s.append(center)
        if abs(delta) >= math.radians(32) or edges[i - 1]["name"] != edges[i]["name"]:
            ident = "starpass-green-island" if i == 1 else f"corner-{i}"
            radius = trim if abs(delta) > 3 else trim / max(.01, math.tan(abs(delta) / 2))
            turns.append(dict(id=ident, s=center, approachS=round(center - max(2, trim), 5),
                              exitS=round(center + max(2, trim), 5), fromSection=start_section,
                              toSection=len(sections) - 1, direction="right" if delta > 0 else "left",
                              reference="mapped", radius=round(radius, 4)))
            # The tutorial court stop is prescribed by PROLOGUE_DRIVE even
            # when no OSM node was mapped on this private street.
            if i == 1 or any(math.dist(b, sign) <= 12 for sign in layout["stopSigns"]):
                stop_turns.append(ident)
    append(points[-1])
    length = sections[-1]["endS"] = spans[-1]["toS"] = station()
    stations.append(length - 13)
    for i, p in enumerate(samples):
        a, b = samples[i - 1 if i else -2], samples[(i + 1) % (len(samples) - 1)]
        h = yaw((a["x"], a["z"]), (p["x"], p["z"]))
        after = yaw((p["x"], p["z"]), (b["x"], b["z"]))
        p["yaw"] = round(h + angle(h, after) / 2, 8)
    samples[0]["yaw"] = samples[-1]["yaw"] = spawn["yaw"]

    def checkpoint(role, label, s):
        idx = next(i for i, p in enumerate(samples) if p["s"] > s)
        p, q = samples[idx - 1], samples[idx]
        x, z = mix((p["x"], p["z"]), (q["x"], q["z"]), (s - p["s"]) / (q["s"] - p["s"]))
        return dict(id=role, label=label, s=round(s, 5), x=round(x, 5), z=round(z, 5),
                    yaw=p["yaw"], sectionIndex=p["sectionIndex"])

    labels = {s["role"]: s["label"] for s in layout["stops"]}
    checkpoints = [checkpoint(role, labels[role], s) for role, s in zip(STOP_ORDER, stations)]
    departure = dict(**spawn, s=0, sectionIndex=0, id="home", label="Home driveway")
    # Through traffic continues straight on the arterial instead of driving
    # up the private court. Splice either side of the gate intersection.
    if spans[3]["label"] != spans[-4]["label"]:
        raise ValueError("Inspect the changed home intersection")
    entry, exit_ = spans[3]["fromS"] + 20, spans[-4]["toS"] - 20
    bridge = [dict(x=p["x"], z=p["z"]) for p in
              (checkpoint("", "", exit_), checkpoint("", "", entry))]
    bridge_size = math.dist(tuple(bridge[0].values()), tuple(bridge[1].values()))
    route = dict(id="town-drive-v2", length=length, samples=samples, sections=sections,
                 checkpoints=[departure] + checkpoints[:-1], prologueStops=checkpoints,
                 turns=turns, spawn=spawn, streetSpans=spans, mappedSignalS=signal_s,
                 mappedStopTurns=stop_turns, safePedestrianSpans=[], sharedRoadSpans=[],
                 visibleRoadSpans=[dict(fromS=0, toS=length)],
                 trafficBridge=dict(fromS=exit_, toS=entry, length=bridge_size, points=bridge),
                 estimatedDistanceScale=1, expectedCruiseSeconds=layout["route"]["seconds"],
                 gateS=template["route"]["gateS"], bulbStartS=length - 60,
                 returnMappedStartS=spans[-3]["fromS"], homeExitSignalS=signal_s[0])
    return dict(schemaVersion=2, routeId=route["id"], sourceRevision=layout["sourceRetrieved"],
                sourceFingerprint=layout["contentHash"], units=template["units"], axes=template["axes"],
                attribution=layout["attribution"], attributionUrl=layout["attributionUrl"], license=layout["license"],
                config=template["config"], stepSeconds=template["stepSeconds"], route=route, closureObstacles=[],
                scenery=scenery(layout, points, checkpoints))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--layout", type=Path, required=True)
    parser.add_argument("--out", type=Path, default=DATA / "town-drive-v002.json")
    args = parser.parse_args()
    layout = json.loads(args.layout.read_text(encoding="utf-8"))
    deny = check.DENY.read_text(encoding="utf-8").splitlines() if check.DENY.exists() else []
    if not check.run(layout, 200, deny)["pass"] or layout["privacy"]["schoolExclusionM"] < 1000:
        raise SystemExit("Layout failed validation; no export written.")
    data = drive(layout, json.loads((DATA / "town-drive-v001.json").read_text(encoding="utf-8")))
    result = compare_with_drive(layout, data)
    if result["inventedM"] or any(not p["mapped"] or p["offsetP95M"] >= 3 for p in result["spans"]):
        raise SystemExit("Failed street comparison; no export written.")
    args.out.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")
    print(f"{result['routeLengthM']} m, {len(result['spans'])} mapped spans, max street p95 "
          f"{max(p['offsetP95M'] for p in result['spans'])} m, {result['inventedM']} m invented")


if __name__ == "__main__":
    main()
