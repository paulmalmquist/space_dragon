"""The cabin blockout (DR-02) is built from the spec and checked as built.

tools/dragon_size/cabin_blockout.py writes a grey-box glTF model and measures
its layout back from the model's vertices. These cases make sure the committed
files are current, that the built cabin passes the same 33 checks as the spec,
and that a cabin built wrong is caught from its geometry, not from its inputs.
"""
import copy
import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOOL = ROOT / "tools" / "dragon_size"


def load(name, file):
    spec = importlib.util.spec_from_file_location(name, TOOL / file)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


blockout = load("dragon_cabin_blockout", "cabin_blockout.py")
check = load("dragon_size_check_for_blockout", "check.py")
SPEC = json.loads((TOOL / "spec.json").read_text())


def built_failures(spec):
    """Build a cabin from spec, measure the model, and check what was measured against the real spec."""
    with tempfile.TemporaryDirectory() as d:
        glb = Path(d) / "cabin.glb"
        blockout.write_glb(blockout.build(spec), glb)
        layout = blockout.measure(glb)
    return {c["check"] for c in check.check_spec(check.spec_with_layout(SPEC, layout)) if not c["pass"]}, layout


class Committed(unittest.TestCase):
    def test_files_are_current(self):
        self.assertEqual(blockout.main(["--check"]), 0)

    def test_committed_layout_passes_every_check(self):
        layout = json.loads(blockout.LAYOUT.read_text())
        res = check.check_spec(check.spec_with_layout(SPEC, layout))
        self.assertEqual(len(res), 33)
        self.assertEqual([c["check"] for c in res if not c["pass"]], [])


class Measured(unittest.TestCase):
    def test_measures_what_the_spec_asked_for(self):
        bad, lay = built_failures(SPEC)
        self.assertEqual(bad, set())
        cab = SPEC["cabin"]
        for k in ("length", "width", "centre_headroom", "side_headroom", "aisle_width", "floor_thickness"):
            self.assertAlmostEqual(lay[k], cab[k], places=3, msg=k)
        self.assertEqual(len(lay["seats"]), 5)
        self.assertAlmostEqual(lay["core"]["radius"], cab["core"]["radius"], places=3)
        self.assertEqual(lay["hatch"], cab["hatch"])

    def test_every_seat_has_a_back_below_the_ceiling(self):
        _, lay = built_failures(SPEC)
        for s in lay["seats"]:
            self.assertLess(s["_measured_back_top"], lay["side_headroom"], s["name"])

    def test_a_seat_built_into_its_neighbour_is_caught(self):
        spec = copy.deepcopy(SPEC)
        spec["cabin"]["seats"][3].update(x=0.5)
        bad, _ = built_failures(spec)
        self.assertIn("Row 2 left: inside the cabin and clear of everything", bad)

    def test_a_low_roof_is_caught(self):
        spec = copy.deepcopy(SPEC)
        spec["cabin"]["centre_headroom"] = 2.4
        bad, lay = built_failures(spec)
        self.assertAlmostEqual(lay["centre_headroom"], 2.4, places=3)
        self.assertIn("Room for a high camera over a standing grown-up", bad)

    def test_rows_built_too_close_are_caught(self):
        spec = copy.deepcopy(SPEC)
        for seat in spec["cabin"]["seats"][3:]:
            seat["z_front"] = 4.5
        bad, _ = built_failures(spec)
        self.assertIn("Row 2 left: 1.5 m clear ahead", bad)


class File(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        cls.glb = Path(cls.tmp.name) / "cabin.glb"
        blockout.write_glb(blockout.build(SPEC), cls.glb)

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def test_glb_is_valid_and_untransformed(self):
        nodes = blockout.read_glb(self.glb)
        for name in ("Floor", "Roof", "Wall left", "Wall right", "Wall back", "Core", "Planning panel", "Galley counter", "Hatch rim"):
            self.assertIn(name, nodes)
        self.assertEqual(sum(n.startswith("Seat · ") for n in nodes), 5)
        self.assertLess(self.glb.stat().st_size, 200_000)

    def test_hatch_is_a_hole_in_the_floor(self):
        h = SPEC["cabin"]["hatch"]
        floor = blockout.read_glb(self.glb)["Floor"]
        # No floor vertex lies strictly inside the opening.
        inside = [v for v in floor if abs(v[0] - h["x"]) < h["size"] / 2 - 1e-3 and abs(v[2] - h["z"]) < h["size"] / 2 - 1e-3]
        self.assertEqual(inside, [])

    def test_cli_reads_the_built_cabin(self):
        import contextlib, io
        with contextlib.redirect_stdout(io.StringIO()) as out:
            self.assertEqual(check.main(["--json", "--layout", str(blockout.LAYOUT)]), 0)
        data = json.loads(out.getvalue())
        self.assertTrue(data["spec_pass"])
        self.assertTrue(data["game_today"]["cabin_blockout"])


if __name__ == "__main__":
    unittest.main()
