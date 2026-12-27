"""OpenStreetMap layout pipeline for the Town Drive (tools/osm_town). No network, no engine."""
import copy
import json
import math
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools" / "osm_town"))
sys.path.insert(0, str(ROOT / "tools" / "osm_town" / "fixtures"))
import check  # noqa: E402
import drive  # noqa: E402
import make_tiny_town  # noqa: E402
import osm_town  # noqa: E402


def build(raw=None, config=None):
    return osm_town.build_layout(raw or make_tiny_town.town(), config or copy.deepcopy(make_tiny_town.CONFIG), ROOT)


class LayoutTests(unittest.TestCase):
    def test_access_lanes_match_only_their_own_unnamed_ways(self):
        roads = [{"id": 8, "points": [[0, 3], [10, 3]], "name": ""},
                 {"id": 9, "points": [[0, 0], [10, 0]], "name": ""}]
        span = {"fromS": 0, "toS": 10, "label": "Access lane", "wayIds": [8], "invented": False}
        data = {"route": {"length": 10, "streetSpans": [span],
                          "samples": [{"x": i, "z": 0, "s": i} for i in range(11)]}}
        result = osm_town.compare_with_drive({"roads": roads}, data)["spans"][0]
        self.assertEqual(3, result["offsetP95M"])
        span["wayIds"] = [99]
        self.assertFalse(osm_town.compare_with_drive({"roads": roads}, data)["spans"][0]["mapped"])

    def test_turnarounds_have_no_heading_flip_and_fit_the_aisle(self):
        path, delta, radius = drive.curve((0, 0), (0, 20), (0, 0))
        self.assertLess(radius, 3)
        self.assertAlmostEqual(delta, -math.pi)
        headings = [drive.yaw(p, q) for p, q in zip(path, path[1:])]
        self.assertTrue(all(abs(drive.angle(a, b)) < .3 for a, b in zip(headings, headings[1:])))
        self.assertTrue(all(osm_town.polyline_distance(p, [(0, 0), (0, 20)]) < 3 for p in path))

    def test_same_input_gives_the_same_layout(self):
        self.assertEqual(build()["contentHash"], build()["contentHash"])

    def test_committed_fixture_matches_its_generator(self):
        committed = json.loads((ROOT / "tools/osm_town/fixtures/tiny-town.json").read_text(encoding="utf-8"))
        self.assertEqual(committed, json.loads(json.dumps(make_tiny_town.town())))

    def test_projection_matches_the_drive_and_great_circle_distance(self):
        p = osm_town.Projection(26.575, -80.133)
        x, z = p.point(26.575 + 0.01, -80.133 + 0.01)
        great = osm_town.haversine(26.575, -80.133, 26.585, -80.123)
        self.assertLess(abs(math.hypot(x, z) - great) / great, 0.005)

    def test_credit_is_kept(self):
        layout = build()
        self.assertEqual(layout["license"], "ODbL-1.0")
        self.assertIn("OpenStreetMap", layout["attribution"])

    def test_no_school_address_or_house_name_reaches_the_output(self):
        text = json.dumps(build())
        for word in ("Invented Academy", "addr:", "Invented House", "amenity", "housenumber"):
            self.assertNotIn(word, text)

    def test_generic_schools_stay_away_from_real_ones_and_each_other(self):
        layout = build()
        schools = [s for s in layout["stops"] if s["role"].startswith("school")]
        self.assertEqual(len(schools), 2)
        real = (-600, 300)
        for s in schools:
            self.assertTrue(s["generic"])
            self.assertGreaterEqual(math.dist((s["x"], s["z"]), real), 1000)
            self.assertGreaterEqual(math.hypot(s["x"], s["z"]), 300)
        self.assertGreaterEqual(math.dist((schools[0]["x"], schools[0]["z"]), (schools[1]["x"], schools[1]["z"])), 800)
        self.assertGreaterEqual(layout["privacy"]["minGenericToRealSchoolM"], 1000)

    def test_every_stop_is_reached_in_order(self):
        route = build()["route"]
        self.assertTrue(route["complete"])
        self.assertEqual([leg["from"] for leg in route["legs"]], route["order"][:-1])
        self.assertGreater(route["lengthM"], 0)

    def test_driveways_are_left_out_and_mapped_speeds_win(self):
        layout = build()
        self.assertFalse(any(r["highway"] == "service" and r["points"][-1] == [30.0, 20.0] for r in layout["roads"]))
        main = next(r for r in layout["roads"] if r["name"] == "Main Street")
        self.assertEqual((main["maxspeedMph"], main["speedSource"], main["lanes"]), (40.0, "osm", 4))
        elm = next(r for r in layout["roads"] if r["name"] == "Elm Lane")
        self.assertEqual(elm["speedSource"], "default")

    def test_mapped_limits_by_street_name(self):
        limits = build()["streetLimitsMph"]
        self.assertEqual(limits["Main Street"], 40.0)
        self.assertNotIn("Elm Lane", limits)

    def test_one_way_streets_are_routed_one_way(self):
        raw = {"elements": [
            {"type": "way", "id": 1, "nodes": [1, 2], "tags": {"highway": "residential", "oneway": "yes"},
             "geometry": [make_tiny_town.ll(0, 0), make_tiny_town.ll(100, 0)]}]}
        config = copy.deepcopy(make_tiny_town.CONFIG)
        config["stops"] = {"home": {"label": "Home"}, "errands": [], "genericSchools": []}
        config["route"] = {"order": ["home"]}
        layout = osm_town.build_layout(raw, config, ROOT)
        graph = osm_town.Graph()
        graph.coords = {1: (0, 0), 2: (100, 0)}
        graph.add(1, 2, 100, 10, 1)
        self.assertIsNotNone(graph.fastest(1, 2))
        self.assertIsNone(graph.fastest(2, 1))
        self.assertTrue(layout["roads"][0]["oneway"])

    def test_without_node_lists_coinciding_points_join_the_network(self):
        raw = make_tiny_town.town()
        for e in raw["elements"]:
            e.pop("nodes", None)
        layout = build(raw=raw)
        self.assertTrue(layout["route"]["complete"])
        self.assertTrue(check.run(layout, 5)["pass"])
        self.assertEqual(layout["route"]["lengthM"], build()["route"]["lengthM"])

    def test_a_school_building_becomes_a_plain_building(self):
        raw = make_tiny_town.town()
        raw["elements"].append(make_tiny_town.way([(0, 900), (20, 900), (20, 920), (0, 920), (0, 900)], {"building": "school"}))
        kinds = {b["kind"] for b in build(raw=raw)["buildings"]}
        self.assertNotIn("school", kinds)

    def test_every_leg_is_at_least_its_straight_line(self):
        for leg in build()["route"]["legs"]:
            self.assertGreaterEqual(leg["lengthM"] + 1, leg["straightM"])

    def test_missing_errand_is_reported_not_invented(self):
        config = copy.deepcopy(make_tiny_town.CONFIG)
        config["stops"]["errands"].append({"role": "errand-library", "label": "The library", "tags": {"amenity": "library"}})
        config["route"]["order"].insert(1, "errand-library")
        layout = build(config=config)
        self.assertTrue(any(s.get("missing") for s in layout["stops"]))
        self.assertFalse(check.run(layout)["pass"])

    def test_the_checks_pass_on_the_fixture_and_catch_a_leak(self):
        layout = build()
        self.assertTrue(check.run(layout, 5)["pass"])
        leaked = copy.deepcopy(layout)
        leaked["roads"][0]["addr:street"] = "x"
        self.assertFalse(check.run(leaked)["pass"])
        self.assertFalse(check.run(layout, deny=["main street"])["pass"])

    def test_drive_comparison_measures_offset_and_invented_share(self):
        layout = build()
        drive = {"route": {"length": 400, "estimatedDistanceScale": 0.55,
                           "samples": [{"x": x, "z": 3.0, "s": x + 300} for x in range(-300, 1, 50)]
                           + [{"x": 0, "z": z, "s": 300 + z} for z in range(50, 101, 50)],
                           "streetSpans": [{"label": "Main Street", "fromS": 0, "toS": 300, "invented": False},
                                           {"label": "Invented connector", "fromS": 300, "toS": 400, "invented": True}]}}
        result = osm_town.compare_with_drive(layout, drive)
        main = result["spans"][0]
        self.assertTrue(main["mapped"])
        self.assertAlmostEqual(main["offsetP95M"], 3.0, places=1)
        self.assertAlmostEqual(result["inventedShare"], 0.25)


class RepositoryTests(unittest.TestCase):
    def test_public_area_config_names_no_school_and_uses_the_existing_origin(self):
        config = json.loads((ROOT / "tools/osm_town/config/area.json").read_text(encoding="utf-8"))
        origin = json.loads((ROOT / config["origin"]["file"]).read_text(encoding="utf-8"))["origin"]
        b = config["bbox"]
        self.assertTrue(b["south"] < origin["latitude"] < b["north"] and b["west"] < origin["longitude"] < b["east"])
        self.assertTrue(all(s["label"] in ("The girls' school", "Luke's school") for s in config["stops"]["genericSchools"]))
        self.assertNotIn("latitude", json.dumps(config["stops"]))

    def test_private_folder_and_raw_downloads_are_ignored(self):
        for path in ("tools/osm_town/private/deny.txt", "tools/osm_town/private/area.json"):
            out = subprocess.run(["git", "check-ignore", "-q", path], cwd=ROOT)
            self.assertEqual(out.returncode, 0, path)


if __name__ == "__main__":
    unittest.main()
