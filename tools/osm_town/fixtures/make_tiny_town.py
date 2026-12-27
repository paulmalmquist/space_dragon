"""Write tiny-town.json: an invented town in Overpass format for the pipeline's tests.

Nothing in it is a real place. It has one invented school so the privacy filter has something to drop.
    python3 tools/osm_town/fixtures/make_tiny_town.py
"""
import json
import math
from pathlib import Path

LAT0, LON0 = 10.0, 10.0
LAT_M = 111132.0
LON_M = 111320.0 * math.cos(math.radians(LAT0))
_next = [1000]


def ll(x, z):
    return {"lat": round(LAT0 + z / LAT_M, 7), "lon": round(LON0 + x / LON_M, 7)}


def way(points, tags, node_ids=None):
    _next[0] += 1
    geometry = [ll(x, z) for x, z in points]
    nodes = node_ids or [hash_node(x, z) for x, z in points]
    return {"type": "way", "id": _next[0], "nodes": nodes, "geometry": geometry, "tags": tags}


def hash_node(x, z):
    return 10_000_000 + int(round(x + 5000)) * 10_000 + int(round(z + 5000))


def node(x, z, tags):
    _next[0] += 1
    return {"type": "node", "id": _next[0], **ll(x, z), "tags": tags}


def town():
    _next[0] = 1000
    e = []
    xs = list(range(-1500, 1501, 300))
    main = [(x, 0) for x in xs]
    e.append(way(main, {"highway": "secondary", "name": "Main Street", "lanes": "4", "maxspeed": "40 mph"}))
    e.append(way([(600, z) for z in range(-1500, 1501, 300)], {"highway": "tertiary", "name": "Oak Road", "maxspeed": "35 mph"}))
    e.append(way([(-600, z) for z in range(-1500, 1501, 300)], {"highway": "residential", "name": "Elm Lane"}))
    for zz, name in ((600, "Pine Lane"), (-600, "Birch Lane"), (1200, "Cedar Lane")):
        e.append(way([(x, zz) for x in xs], {"highway": "residential", "name": name, "maxspeed": "25 mph"}))
    e.append(way([(900, 0), (900, -60), (960, -60)], {"highway": "service", "service": "parking_aisle"}))
    e.append(way([(1200, 0), (1200, 90)], {"highway": "service"}))
    e.append(way([(30, 0), (30, 20)], {"highway": "service", "service": "driveway"}))
    for i, (x, z) in enumerate([(-60, 40), (60, 40), (-60, -40), (60, -40), (1200, 140), (300, 640), (-300, 640)]):
        sq = [(x - 10, z - 8), (x + 10, z - 8), (x + 10, z + 8), (x - 10, z + 8), (x - 10, z - 8)]
        tags = {"building": "house", "building:levels": "2", "addr:housenumber": str(100 + i), "name": f"Invented House {i}"}
        if (x, z) == (1200, 140):
            tags = {"building": "retail", "shop": "doityourself", "name": "The Home Depot", "height": "11"}
        e.append(way(sq, tags))
    e.append(way([(-650, 250), (-550, 250), (-550, 350), (-650, 350), (-650, 250)],
                 {"amenity": "school", "name": "Invented Academy", "building": "school"}))
    e.append(node(910, -70, {"shop": "supermarket", "name": "Invented Grocer"}))
    e.append(way([(200, -400), (400, -400), (400, -250), (200, -250), (200, -400)], {"natural": "water"}))
    e.append(node(600, 0, {"highway": "traffic_signals"}))
    e.append(node(-600, 0, {"highway": "stop"}))
    return {"version": 0.6, "osm3s": {"timestamp_osm_base": "fixture"}, "elements": e}


CONFIG = {
    "origin": {"latitude": LAT0, "longitude": LON0},
    "bbox": {"south": 9.98, "west": 9.98, "north": 10.02, "east": 10.02},
    "schoolExclusionM": 1000, "schoolClearanceM": 45, "schoolSpacingM": 800, "homeClearanceM": 300,
    "stops": {
        "home": {"label": "Home"},
        "errands": [
            {"role": "errand-groceries", "label": "The grocery store", "tags": {"shop": "supermarket"}},
            {"role": "errand-garden-center", "label": "The Home Depot garden center",
             "tags": {"shop": "doityourself"}, "nameContains": "Home Depot", "public": True},
        ],
        "genericSchools": [{"role": "school-girls", "label": "The girls' school"},
                           {"role": "school-luke", "label": "Luke's school"}],
    },
    "route": {"order": ["home", "errand-groceries", "errand-garden-center", "school-girls", "school-luke", "home"]},
}

if __name__ == "__main__":
    here = Path(__file__).resolve().parent
    (here / "tiny-town.json").write_text(json.dumps(town(), indent=1) + "\n", encoding="utf-8")
    (here / "tiny-town-config.json").write_text(json.dumps(CONFIG, indent=1) + "\n", encoding="utf-8")
    print("wrote tiny-town.json and tiny-town-config.json")
