"""The asset workshop's rules and its page. No Blender, Pillow or network needed."""
import datetime
import importlib.util
import json
from pathlib import Path
import struct
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / "tools/asset-workshop"
LISTED = json.loads((TOOLS / "models.json").read_text(encoding="utf-8"))
NOW = datetime.datetime(2026, 12, 24, 18, 5)


def load(name):
    spec = importlib.util.spec_from_file_location(f"workshop_{name}", TOOLS / f"{name}.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


sheet, rebuild = load("sheet"), load("rebuild")


def report(result="CANDIDATE", reason="both sessions agreed", again=True, changed=(), same=True, moved=None):
    return {"slot": "home.sofa", "commit": "abc1234", "rebuilt": again, "changed_files": list(changed) if again else None, "same_shape": same,
            "visible_change": moved,
            "verdict": {"result": result, "reason": reason, "triangles": [10736, 5178, 2078]}}


class Models(unittest.TestCase):
    def test_every_listed_model_is_real_and_none_is_protected(self):
        names = [m["name"] for m in LISTED["models"]]
        self.assertEqual(len(names), len(set(names)))
        for model in LISTED["models"]:
            self.assertTrue((ROOT / model["file"]).is_file(), model["file"])
            self.assertNotRegex(model["file"].lower(), r"dragon-|playground-kid|home-|junction|road-chunk|terrain|photo")


class Rebuild(unittest.TestCase):
    def test_it_notices_changed_missing_and_extra_files_but_not_the_license_card(self):
        with tempfile.TemporaryDirectory() as temp:
            kept, again = Path(temp) / "kept", Path(temp) / "again"
            for folder in (kept, again):
                folder.mkdir()
                (folder / "lod0.bin").write_bytes(b"shape")
                (folder / "license.json").write_text(folder.name, encoding="utf-8")
            self.assertEqual(rebuild.differences(kept, again), [])
            (again / "lod0.bin").write_bytes(b"shapes")
            (kept / "wood.jpg").write_bytes(b"wood")
            (again / "lod9.gltf").write_text("{}", encoding="utf-8")
            self.assertEqual(rebuild.differences(kept, again), ["lod0.bin", "lod9.gltf", "wood.jpg"])


    def test_shape_ignores_textures_and_notices_a_moved_point(self):
        def model(folder, x, uv):
            folder.mkdir(exist_ok=True)
            (folder / "lod0.bin").write_bytes(struct.pack("<2f3f", uv, uv, x, 0, 0))
            (folder / "lod0.gltf").write_text(json.dumps({
                "meshes": [{"primitives": [{"attributes": {"POSITION": 0}}]}], "accessors": [{"bufferView": 0, "count": 1}],
                "bufferViews": [{"buffer": 0, "byteOffset": 8, "byteLength": 12}], "buffers": [{"uri": "lod0.bin"}]}), encoding="utf-8")
            return rebuild.shape(folder)
        with tempfile.TemporaryDirectory() as temp:
            first = model(Path(temp) / "a", 1.0, 0.1)
            self.assertEqual(first, model(Path(temp) / "b", 1.0, 0.9))
            self.assertNotEqual(first, model(Path(temp) / "c", 1.001, 0.1))

    @unittest.skipUnless(all(importlib.util.find_spec(name) for name in ("PIL", "numpy")), "needs pillow and numpy")
    def test_rounding_is_told_apart_from_a_different_texture(self):
        from PIL import Image
        with tempfile.TemporaryDirectory() as temp:
            kept, again = Path(temp) / "kept", Path(temp) / "again"
            for folder, red in ((kept, 90), (again, 94)):
                folder.mkdir()
                Image.new("RGB", (40, 40), (red, 90, 90)).save(folder / "wood.png")
            self.assertEqual(rebuild.visible(kept, again, ["wood.png"]), 0)
            Image.new("RGB", (40, 40), (140, 90, 90)).save(again / "wood.png")
            self.assertEqual(rebuild.visible(kept, again, ["wood.png"]), 1)
            self.assertIsNone(rebuild.visible(kept, again, ["lod0.bin", "wood.png"]))


class Page(unittest.TestCase):
    def words(self, models=(), reports=(), env=None):
        return sheet.words(list(models), list(reports), LISTED, NOW, env or {})

    def test_an_empty_run_says_so(self):
        text = self.words()
        self.assertIn("Nothing came back this time.", text)
        self.assertIn("Not photographed this time: Traffic sedan", text)
        self.assertNotIn("new.jpg", text)
        self.assertNotIn("No laptop was on", text)

    def test_only_github_may_say_no_laptop_was_on(self):
        text = self.words(env={"GITHUB_RUN_ID": "7", "GITHUB_REPOSITORY": "someone/game"})
        self.assertIn("No laptop was on.", text)
        self.assertIn("December 24, 2026, 6:05 p.m. Eastern · [the run](https://github.com/someone/game/actions/runs/7)", text)

    def test_the_judges_and_the_rebuild_are_reported_as_they_were(self):
        self.assertIn("| Sofa | 10,736 | Both AI judges chose the new one | Identical |", self.words(reports=[report()]))
        self.assertIn("The judges kept the old one: too shiny", self.words(reports=[report("KEEP ORIGINAL", "too shiny")]))
        self.assertIn("On hold: stale votes", self.words(reports=[report("HOLD", "stale votes")]))
        self.assertIn("| Same shape, texture packed differently |", self.words(reports=[report(changed=["lod0.bin"])]))
        self.assertIn("| Same shape, texture packed differently |", self.words(reports=[report(changed=["wood.jpg"], moved=.2)]))
        self.assertIn("| Same to the eye |", self.words(reports=[report(changed=["wood.jpg"], moved=.000008)]))
        self.assertIn("| It came out a different shape |", self.words(reports=[report(changed=["lod0.bin"], same=False)]))
        self.assertIn("It couldn't be rebuilt", self.words(reports=[report(again=False)]))

    def test_flat_and_heavy_models_are_flagged(self):
        car = {"name": "suv", "title": "Traffic SUV", "triangles": 137276, "textures": 0, "largest_texture": 0}
        self.assertIn("| flat colors, no textures, 137,276 triangles, too heavy |", self.words(models=[car]))


if __name__ == "__main__":
    unittest.main()
