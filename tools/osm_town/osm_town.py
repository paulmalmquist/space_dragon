"""Turn OpenStreetMap data into a Town Drive layout, with no engine and no network.

The input is an Overpass API answer (`out geom tags`). The output is plain JSON in the drive's
frame: metres, +x east, +z north, the same projection as src/game/drive/neighborhood.ts.

Map data © OpenStreetMap contributors, ODbL 1.0 (https://www.openstreetmap.org/copyright).

Privacy (Paul, December 27, 2026: "Use placeholders"): the public repository never holds the
family's schools. This module drops every school, kindergarten and childcare feature from the
output, drops house numbers and building names, and places generic in-game schools at least
`schoolExclusionM` from every real one. Only the distance figure is kept, never a real location.
"""
from __future__ import annotations

import hashlib
import heapq
import json
import math
import re
from dataclasses import dataclass, field
from pathlib import Path

LATITUDE_METRES = 111132.0  # neighborhood.ts
LONGITUDE_METRES_AT_EQUATOR = 111320.0
SCHEMA = 1
ATTRIBUTION = "© OpenStreetMap contributors · ODbL"
ATTRIBUTION_URL = "https://www.openstreetmap.org/copyright"

PRIVATE_AMENITIES = {"school", "kindergarten", "childcare", "college", "prep_school"}
# A building's type alone can point at a school, so these become plain buildings.
PRIVATE_BUILDING_KINDS = {"school", "kindergarten", "college", "university", "childcare"}

# FDOT Design Manual 210.2 lane widths and MUTCD-era defaults. "default" marks every value the
# map did not supply, so the check can report how much of the layout is measured.
ROAD_CLASSES = {
    "motorway": ("highway", 3.66, 4, 65), "motorway_link": ("ramp", 3.66, 1, 45),
    "trunk": ("arterial", 3.66, 4, 55), "trunk_link": ("ramp", 3.66, 1, 35),
    "primary": ("arterial", 3.35, 4, 45), "primary_link": ("ramp", 3.35, 1, 35),
    "secondary": ("arterial", 3.35, 4, 45), "secondary_link": ("ramp", 3.35, 1, 35),
    "tertiary": ("collector", 3.35, 2, 35), "tertiary_link": ("ramp", 3.35, 1, 30),
    "unclassified": ("local", 3.05, 2, 30), "residential": ("local", 3.05, 2, 25),
    "living_street": ("local", 3.05, 2, 15), "service": ("service", 3.05, 1, 15),
}
SKIPPED_SERVICE = {"driveway", "emergency_access"}


def stable_json(value) -> str:
    return json.dumps(value, sort_keys=True, separators=(",", ":"), ensure_ascii=False)


def sha256(value) -> str:
    return hashlib.sha256(stable_json(value).encode("utf-8")).hexdigest()


@dataclass(frozen=True)
class Projection:
    latitude: float
    longitude: float

    @property
    def longitude_metres(self) -> float:
        return LONGITUDE_METRES_AT_EQUATOR * math.cos(math.radians(self.latitude))

    def point(self, lat: float, lon: float) -> tuple[float, float]:
        return ((lon - self.longitude) * self.longitude_metres, (lat - self.latitude) * LATITUDE_METRES)


def haversine(lat1, lon1, lat2, lon2) -> float:
    r = 6371008.8
    p1, p2 = math.radians(lat1), math.radians(lat2)
    dp, dl = p2 - p1, math.radians(lon2 - lon1)
    a = math.sin(dp / 2) ** 2 + math.cos(p1) * math.cos(p2) * math.sin(dl / 2) ** 2
    return 2 * r * math.asin(math.sqrt(a))


def parse_mph(value: str | None) -> float | None:
    if not value:
        return None
    m = re.match(r"^\s*(\d+(?:\.\d+)?)\s*(mph|km/h|kmh)?\s*$", value)
    if not m:
        return None
    number = float(m.group(1))
    return number if m.group(2) == "mph" else (number / 1.609344 if m.group(2) else number / 1.609344)


def parse_float(value: str | None) -> float | None:
    try:
        return float(str(value).split()[0]) if value is not None else None
    except ValueError:
        return None


def r2(v: float) -> float:
    return round(v + 0.0, 2)


def polygon_area(points) -> float:
    return abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(points, points[1:] + points[:1]))) / 2


def centroid(points) -> tuple[float, float]:
    n = len(points)
    return (sum(p[0] for p in points) / n, sum(p[1] for p in points) / n)


def inside(point, polygon) -> bool:
    x, z = point
    hit = False
    for (x1, z1), (x2, z2) in zip(polygon, polygon[1:] + polygon[:1]):
        if (z1 > z) != (z2 > z) and x < (x2 - x1) * (z - z1) / (z2 - z1) + x1:
            hit = not hit
    return hit


def segment_distance(p, a, b) -> float:
    ax, az = a
    bx, bz = b
    dx, dz = bx - ax, bz - az
    length2 = dx * dx + dz * dz
    t = 0.0 if length2 == 0 else max(0.0, min(1.0, ((p[0] - ax) * dx + (p[1] - az) * dz) / length2))
    return math.hypot(p[0] - (ax + t * dx), p[1] - (az + t * dz))


def polyline_distance(p, points) -> float:
    return min(segment_distance(p, a, b) for a, b in zip(points, points[1:]))


def polyline_length(points) -> float:
    return sum(math.dist(a, b) for a, b in zip(points, points[1:]))


@dataclass
class Graph:
    coords: dict = field(default_factory=dict)
    edges: dict = field(default_factory=dict)  # node -> [(neighbor, metres, seconds, road_id)]

    def add(self, a, b, metres, seconds, road):
        self.edges.setdefault(a, []).append((b, metres, seconds, road))
        self.edges.setdefault(b, [])

    def nearest(self, point, allowed=None):
        best = None
        for node in sorted(self.edges, key=str):
            if allowed is not None and node not in allowed:
                continue
            d = math.dist(point, self.coords[node])
            if best is None or d < best[0]:
                best = (d, node)
        return best

    def fastest(self, start, goal):
        queue = [(0.0, 0, 0.0, start, None)]
        seen, count = {}, 0
        while queue:
            seconds, _, metres, node, prev = heapq.heappop(queue)
            if node in seen:
                continue
            seen[node] = (prev, metres, seconds)
            if node == goal:
                path = [node]
                while seen[path[-1]][0] is not None:
                    path.append(seen[path[-1]][0])
                return list(reversed(path)), metres, seconds
            for nxt, m, s, _ in self.edges.get(node, []):
                if nxt not in seen:
                    count += 1
                    heapq.heappush(queue, (seconds + s, count, metres + m, nxt, node))
        return None

    def reachable(self, start):
        seen, stack = {start}, [start]
        while stack:
            for nxt, *_ in self.edges.get(stack.pop(), []):
                if nxt not in seen:
                    seen.add(nxt)
                    stack.append(nxt)
        return seen


def load_origin(config: dict, repo_root: Path) -> Projection:
    origin = config["origin"]
    if "file" in origin:
        data = json.loads((repo_root / origin["file"]).read_text(encoding="utf-8"))
        return Projection(data["origin"]["latitude"], data["origin"]["longitude"])
    return Projection(origin["latitude"], origin["longitude"])


def element_points(element, projection):
    geometry = element.get("geometry") or []
    if element.get("type") == "node":
        return [projection.point(element["lat"], element["lon"])]
    if element.get("type") == "relation":
        pts = []
        for member in element.get("members", []):
            if member.get("role") in ("outer", "") and member.get("geometry"):
                pts.extend(projection.point(g["lat"], g["lon"]) for g in member["geometry"])
        return pts
    return [projection.point(g["lat"], g["lon"]) for g in geometry]


def feature_center(element, projection):
    if "center" in element:
        return projection.point(element["center"]["lat"], element["center"]["lon"])
    pts = element_points(element, projection)
    return centroid(pts) if pts else None


def matches(tags: dict, rule: dict) -> bool:
    for key, value in rule.get("tags", {}).items():
        if tags.get(key) != value:
            return False
    needle = rule.get("nameContains")
    if needle and needle.lower() not in (tags.get("name", "") + " " + tags.get("brand", "")).lower():
        return False
    return True


def build_layout(raw: dict, config: dict, repo_root: Path) -> dict:
    projection = load_origin(config, repo_root)
    elements = sorted(raw.get("elements", []), key=lambda e: (e.get("type", ""), e.get("id", 0)))
    roads, buildings, water, signals, stop_signs = [], [], [], [], []
    real_schools = []
    graph = Graph()
    road_points = {}

    for e in elements:
        tags = e.get("tags", {})
        if tags.get("amenity") in PRIVATE_AMENITIES:
            center = feature_center(e, projection)
            if center:
                real_schools.append(center)
            continue  # never in the output, by name, tag or shape
        if e.get("type") == "node":
            if tags.get("highway") == "traffic_signals":
                signals.append([r2(c) for c in projection.point(e["lat"], e["lon"])])
            elif tags.get("highway") == "stop":
                stop_signs.append([r2(c) for c in projection.point(e["lat"], e["lon"])])
            continue
        highway = tags.get("highway")
        if e.get("type") == "way" and highway in ROAD_CLASSES and tags.get("service") not in SKIPPED_SERVICE \
                and tags.get("area") != "yes":
            kind, lane_width, lanes_default, mph_default = ROAD_CLASSES[highway]
            pts = element_points(e, projection)
            if len(pts) < 2:
                continue
            oneway = tags.get("oneway") in ("yes", "1", "-1") or tags.get("junction") == "roundabout"
            lanes = parse_float(tags.get("lanes"))
            mph = parse_mph(tags.get("maxspeed"))
            width = parse_float(tags.get("width"))
            lanes_value = int(lanes) if lanes else (max(1, lanes_default // 2) if oneway else lanes_default)
            road = {
                "id": e["id"], "name": tags.get("name", ""), "ref": tags.get("ref", ""), "class": kind,
                "highway": highway, "oneway": oneway, "lanes": lanes_value,
                "lanesSource": "osm" if lanes else "default",
                "laneWidth": lane_width, "width": r2(width if width else lanes_value * lane_width),
                "widthSource": "osm" if width else "default",
                "maxspeedMph": round(mph if mph else mph_default, 1),
                "speedSource": "osm" if mph else "default",
                "private": tags.get("access") in ("private", "no"),
                "points": [[r2(x), r2(z)] for x, z in pts],
            }
            roads.append(road)
            road_points[e["id"]] = pts
            # Shared OSM node ids join the network. Without them (an answer printed without node
            # lists), points that coincide to the centimetre join instead.
            nodes = e.get("nodes") if len(e.get("nodes") or []) == len(pts) else [("xz", round(x, 2), round(z, 2)) for x, z in pts]
            if tags.get("oneway") == "-1":
                nodes, pts = list(reversed(nodes)), list(reversed(pts))
            speed = road["maxspeedMph"] * 0.44704
            for i in range(len(pts) - 1):
                a, b = nodes[i], nodes[i + 1]
                graph.coords[a], graph.coords[b] = pts[i], pts[i + 1]
                metres = math.dist(pts[i], pts[i + 1])
                graph.add(a, b, metres, metres / speed, e["id"])
                if not oneway:
                    graph.add(b, a, metres, metres / speed, e["id"])
            continue
        if "building" in tags and e.get("type") in ("way", "relation"):
            pts = element_points(e, projection)
            if len(pts) >= 3:
                if pts[0] == pts[-1]:
                    pts = pts[:-1]
                levels = parse_float(tags.get("building:levels"))
                height = parse_float(tags.get("height"))
                buildings.append({
                    "id": e["id"],
                    "kind": "yes" if tags.get("building") in PRIVATE_BUILDING_KINDS else tags.get("building", "yes"),
                    "levels": int(levels) if levels else None,
                    "height": r2(height if height else (levels * 3.2 if levels else 4.5)),
                    "heightSource": "osm" if height else ("levels" if levels else "default"),
                    "footprint": [[r2(x), r2(z)] for x, z in pts],
                })
            continue
        if tags.get("natural") == "water" or "water" in tags or tags.get("landuse") == "reservoir":
            pts = element_points(e, projection)
            if len(pts) >= 3:
                water.append({"id": e["id"], "outline": [[r2(x), r2(z)] for x, z in pts]})

    # Stops: the drive's home, public errands, then generic schools.
    stops = []
    home = {"role": "home", "label": config["stops"]["home"]["label"], "x": 0.0, "z": 0.0, "source": "drive origin"}
    stops.append(home)
    for rule in config["stops"].get("errands", []):
        found = []
        for e in elements:
            tags = e.get("tags", {})
            if tags.get("amenity") in PRIVATE_AMENITIES or not matches(tags, rule):
                continue
            c = feature_center(e, projection)
            if c:
                found.append((math.hypot(*c), e["id"], c))
        if not found:
            stops.append({"role": rule["role"], "label": rule["label"], "missing": True})
            continue
        _, fid, c = min(found)
        stops.append({"role": rule["role"], "label": rule["label"], "x": r2(c[0]), "z": r2(c[1]),
                      "source": f"osm {fid}" if rule.get("public", False) else "osm"})

    schools, exclusion_report = place_generic_schools(config, roads, buildings, water, real_schools)
    stops.extend(schools)

    # Route through every stop on the drivable network, in the configured order.
    drivable = set(graph.edges)
    route = {"order": [], "legs": [], "lengthM": 0.0, "seconds": 0.0, "complete": True}
    attach = {}
    for stop in stops:
        if stop.get("missing"):
            continue
        near = graph.nearest((stop["x"], stop["z"]), drivable)
        if near:
            attach[stop["role"]] = near[1]
            stop["roadOffsetM"] = r2(near[0])
    order = config["route"]["order"]
    route["order"] = order
    for a, b in zip(order, order[1:]):
        if a not in attach or b not in attach:
            route["complete"] = False
            route["legs"].append({"from": a, "to": b, "found": False})
            continue
        found = graph.fastest(attach[a], attach[b])
        if not found:
            route["complete"] = False
            route["legs"].append({"from": a, "to": b, "found": False})
            continue
        path, metres, seconds = found
        straight = math.dist(graph.coords[attach[a]], graph.coords[attach[b]])
        names = []
        for n1, n2 in zip(path, path[1:]):
            road = next(r for nb, _, _, r in graph.edges[n1] if nb == n2)
            name = next((rd["name"] or rd["ref"] or rd["class"]) for rd in roads if rd["id"] == road)
            if not names or names[-1] != name:
                names.append(name)
        route["legs"].append({"from": a, "to": b, "found": True, "lengthM": r2(metres),
                              "seconds": r2(seconds), "straightM": r2(straight), "streets": names,
                              "points": [[r2(c) for c in graph.coords[n]] for n in path]})
        route["lengthM"] = r2(route["lengthM"] + metres)
        route["seconds"] = r2(route["seconds"] + seconds)

    # Mapped speed limit per street name, by the longest mapped length, for DriveSignage.PostedMph.
    by_name = {}
    for r in roads:
        if r["name"] and r["speedSource"] == "osm":
            tally = by_name.setdefault(r["name"], {})
            tally[r["maxspeedMph"]] = tally.get(r["maxspeedMph"], 0.0) + polyline_length(r["points"])
    street_limits = {name: max(sorted(t.items()), key=lambda kv: kv[1])[0] for name, t in sorted(by_name.items())}

    xs = [p[0] for r in roads for p in r["points"]] or [0.0]
    zs = [p[1] for r in roads for p in r["points"]] or [0.0]
    layout = {
        "schemaVersion": SCHEMA,
        "attribution": ATTRIBUTION,
        "attributionUrl": ATTRIBUTION_URL,
        "license": "ODbL-1.0",
        "units": "metres", "axes": "x-east, z-north; same projection as src/game/drive/neighborhood.ts",
        "origin": config["origin"].get("file", "config"),
        "sourceRetrieved": raw.get("osm3s", {}).get("timestamp_osm_base", "fixture"),
        "sourceElements": len(elements),
        "extent": {"minX": r2(min(xs)), "maxX": r2(max(xs)), "minZ": r2(min(zs)), "maxZ": r2(max(zs))},
        "roads": roads, "buildings": buildings, "water": water,
        "trafficSignals": signals, "stopSigns": stop_signs, "streetLimitsMph": street_limits,
        "stops": stops, "privacy": exclusion_report, "route": route,
    }
    layout["contentHash"] = sha256({k: v for k, v in layout.items() if k != "contentHash"})
    return layout


def place_generic_schools(config, roads, buildings, water, real_schools):
    """Pick plausible, invented school sites that are never at a real school."""
    rules = config["stops"].get("genericSchools", [])
    exclusion = config.get("schoolExclusionM", 1000.0)
    clearance = config.get("schoolClearanceM", 45.0)
    spacing = config.get("schoolSpacingM", 800.0)
    home_clearance = config.get("homeClearanceM", 300.0)
    building_centers = [centroid(b["footprint"]) for b in buildings]
    water_polys = [w["outline"] for w in water]
    arterial_pts = [p for r in roads if r["class"] in ("arterial", "highway") for p in r["points"]]
    candidates = []
    for road in roads:
        if road["class"] not in ("collector", "local") or road["private"]:
            continue
        pts = road["points"]
        for a, b in zip(pts, pts[1:]):
            seg = math.dist(a, b)
            steps = max(1, int(seg // 50))
            nx, nz = (-(b[1] - a[1]) / seg, (b[0] - a[0]) / seg) if seg else (0, 0)
            for i in range(steps):
                t = (i + 0.5) / steps
                px, pz = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
                for side in (1, -1):
                    c = (px + nx * side * 40, pz + nz * side * 40)
                    if math.hypot(*c) < home_clearance:
                        continue
                    if any(math.dist(c, s) < exclusion for s in real_schools):
                        continue
                    if any(inside(c, w) for w in water_polys):
                        continue
                    free = min((math.dist(c, bc) for bc in building_centers), default=999.0)
                    if free < clearance:
                        continue
                    art = min((math.dist(c, p) for p in arterial_pts), default=9999.0)
                    score = (2 if road["class"] == "collector" else 0) + (1 if 150 <= art <= 800 else 0) \
                        + min(free, 150) / 150
                    candidates.append((-round(score, 4), round(c[0], 1), round(c[1], 1), road["id"]))
    candidates.sort()
    chosen = []
    for rule in rules:
        for neg, x, z, road_id in candidates:
            if all(math.dist((x, z), (s["x"], s["z"])) >= spacing for s in chosen):
                chosen.append({"role": rule["role"], "label": rule["label"], "x": x, "z": z,
                               "generic": True, "source": "invented site, plausible frontage"})
                break
        else:
            chosen.append({"role": rule["role"], "label": rule["label"], "missing": True, "generic": True})
    nearest_real = [min((math.dist((s["x"], s["z"]), r) for r in real_schools), default=None)
                    for s in chosen if not s.get("missing")]
    report = {
        "schoolsRemovedFromOutput": len(real_schools),
        "schoolExclusionM": exclusion,
        "minGenericToRealSchoolM": r2(min(nearest_real)) if nearest_real and None not in nearest_real else None,
        "candidateSites": len(candidates),
    }
    return chosen, report


def compare_with_drive(layout: dict, drive: dict) -> dict:
    """How far the current Town Drive route sits from the mapped streets of the same name."""
    roads_by_name = {}
    unnamed = {}
    for r in layout["roads"]:
        if r["name"]:
            roads_by_name.setdefault(r["name"].lower(), []).append(r["points"])
        elif "id" in r:
            unnamed[r["id"]] = r["points"]
    samples = drive["route"]["samples"]
    spans = []
    for span in drive["route"]["streetSpans"]:
        pts = [(s["x"], s["z"]) for s in samples if span["fromS"] <= s["s"] <= span["toS"]]
        entry = {"label": span["label"], "invented": span["invented"], "fromS": r2(span["fromS"]),
                 "lengthM": r2(span["toS"] - span["fromS"]), "samples": len(pts)}
        lines = roads_by_name.get(span["label"].lower())
        # An unnamed access aisle has no same-name match. Compare with its
        # specific source ways, never with arbitrary nearby roads.
        if not lines and span.get("wayIds") and all(i in unnamed for i in span["wayIds"]):
            lines = [unnamed[i] for i in span["wayIds"]]
        if span["invented"] or not lines or not pts:
            entry["mapped"] = False
        else:
            offsets = sorted(min(polyline_distance(p, line) for line in lines) for p in pts)
            entry.update(mapped=True, offsetP50M=r2(offsets[len(offsets) // 2]),
                         offsetP95M=r2(offsets[min(len(offsets) - 1, int(len(offsets) * 0.95))]),
                         offsetMaxM=r2(offsets[-1]))
        spans.append(entry)
    total = drive["route"]["length"]
    invented = sum(s["lengthM"] for s in spans if s["invented"])
    return {"routeLengthM": r2(total), "inventedM": r2(invented),
            "inventedShare": round(invented / total, 4) if total else None,
            "estimatedDistanceScale": drive["route"].get("estimatedDistanceScale"), "spans": spans}
