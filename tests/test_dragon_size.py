"""The dragon's story size (SD-174) leaves room for the family and for scenes.

tools/dragon_size/check.py tests the PROPOSED spec in tools/dragon_size/spec.json.
These cases keep the spec passing, make sure the check notices a cabin that
breaks each rule, and make sure it still reads what the game has today.
"""
import contextlib
import copy
import io
import importlib.util
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOOL = ROOT / "tools" / "dragon_size"

spec_loader = importlib.util.spec_from_file_location("dragon_size_check", TOOL / "check.py")
check = importlib.util.module_from_spec(spec_loader)
spec_loader.loader.exec_module(check)

SPEC = json.loads((TOOL / "spec.json").read_text())


def failures(spec):
    return {c["check"] for c in check.check_spec(spec) if not c["pass"]}


class SpecPasses(unittest.TestCase):
    def test_every_check_passes(self):
        self.assertEqual(failures(SPEC), set())

    def test_matches_the_decision(self):
        m, cab, liv = SPEC["machine"], SPEC["cabin"], SPEC["living"]
        self.assertEqual((m["length"], m["wingspan"]), (28.0, 32.0))
        self.assertEqual((cab["length"], cab["width"], cab["centre_headroom"]), (8.0, 3.6, 2.7))
        self.assertEqual(len(cab["seats"]), 5)
        self.assertEqual((liv["length"], liv["wingspan"], liv["saddle"]["riders"]), (18.0, 22.0, 2))


class CheckNotices(unittest.TestCase):
    def broken(self, change):
        spec = copy.deepcopy(SPEC)
        change(spec)
        return failures(spec)

    def test_low_ceiling(self):
        bad = self.broken(lambda s: s["cabin"].update(centre_headroom=2.4))
        self.assertIn("Room for a high camera over a standing grown-up", bad)

    def test_too_tall_for_the_chest(self):
        bad = self.broken(lambda s: s["machine"].update(chest_height=5.0))
        self.assertIn("Cabin and sleeping dragon fit the chest's height", bad)

    def test_seats_on_top_of_each_other(self):
        def crowd(s):
            s["cabin"]["seats"][1]["x"] = 0.0
            s["cabin"]["seats"][1]["z_front"] = 1.7
        self.assertIn("Row 1 left: inside the cabin and clear of everything", self.broken(crowd))

    def test_rows_too_close_for_a_camera(self):
        def squeeze(s):
            for seat in s["cabin"]["seats"][3:]:
                seat["z_front"] = 4.5
        self.assertIn("Row 2 left: 1.5 m clear ahead", self.broken(squeeze))

    def test_blocked_aisle(self):
        def block(s):
            s["cabin"]["core"].update(x=0.0, z=3.0, radius=1.6)
        bad = self.broken(block)
        self.assertIn("Walk from the hatch to Row 2 right without climbing over anyone", bad)

    def test_wide_shot_from_the_back_misses_seats(self):
        def back(s):
            s["scene_room"]["wide_shot"].update(z=7.2, look="forward")
        self.assertIn("One wide shot holds all five seats", self.broken(back))

    def test_one_rider_is_not_two(self):
        bad = self.broken(lambda s: s["living"]["saddle"].update(riders=1))
        self.assertIn("Two riders fit behind the neck", bad)


class GameToday(unittest.TestCase):
    def test_reads_the_game(self):
        game = check.read_game_today()
        for key in ("oscar_wingspan_m", "collision_radius_m", "chase_camera_m", "hatch_offset_m"):
            self.assertIsNotNone(game[key], key)
        rows = {r["part"]: r for r in check.compare(SPEC, game)}
        self.assertEqual(set(rows), {"DR-01", "DR-02", "DR-03", "DR-04"})

    def test_cli_exit_code(self):
        with contextlib.redirect_stdout(io.StringIO()) as out:
            self.assertEqual(check.main(["--json"]), 0)
        self.assertTrue(json.loads(out.getvalue())["spec_pass"])


if __name__ == "__main__":
    unittest.main()
