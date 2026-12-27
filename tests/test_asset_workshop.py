"""The asset workshop's rules and its page. No Blender, Pillow or network needed."""
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import struct
import sys
import tempfile
import unittest
from unittest.mock import patch
import zlib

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
with patch.object(sys, "path", [str(TOOLS), *sys.path]):
    review = load("review")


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


class InGameComparisons(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        self.results = self.root / "results"

    def fixture(self, day, word, windows=False):
        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
        made = f"2026-12-{day}T03:04:05.678Z"
        if windows:
            scene, engine, api, commit = "slot-review", "Unity Windows", "Direct3D11", "cd" * 20
            slots = ("traffic.sedan", "traffic.suv", "traffic.van", "dogfight.fighter")
        else:
            scene, engine, api, commit = "first-contact", "Unity WebGL", "OpenGLES3", "ab" * 20
            slots = ("sofa", "tv", "desk", "shelves")
        prefix = f"{word}-{engine.replace(' ', '-')}-{commit[:12]}-"
        folder = self.results / "docs/reports/clips" / f"2026-12-{day}T03-04-05-678Z-{prefix}{scene}"
        folder.mkdir(parents=True)
        manifest = dict(madeAt=made, commit=commit, codeWord=word, engine=engine,
                        unityVersion="6000.3.1f1", graphicsApi=api, comparisons=[], sha256={})
        if windows:
            manifest["scene"] = scene
        for i, slot in enumerate(slots):
            pair = {"slot": slot}
            for v, key in enumerate(("original", "candidate")):
                name = pair[key] = f"{prefix}{'' if windows else 'home.'}{slot}.v{v}.png"
                pixels = bytes([0, i, v, 0, 255, 255, 255])
                png = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B", 2, 1, 8, 2, 0, 0, 0))
                       + chunk(b"IDAT", zlib.compress(pixels)) + chunk(b"IEND", b""))
                (folder / name).write_bytes(png)
                manifest["sha256"][name] = hashlib.sha256(png).hexdigest()
            manifest["comparisons"].append(pair)
        (folder / f"{scene}.json").write_text(json.dumps(manifest))
        return folder, manifest

    def test_both_engines_link_to_their_own_build_and_all_four_pairs(self):
        web = self.fixture(24, "FIRST")
        windows = self.fixture(25, "SECOND", windows=True)
        self.assertEqual(sheet.newest_furniture(self.results), web)
        self.assertEqual(sheet.newest_slot_review(self.results), windows)
        text = sheet.words([], [report()], LISTED, NOW, {"GITHUB_REPOSITORY": "example/game"}, web, windows)
        self.assertIn("## First Contact · FIRST · Unity WebGL", text)
        self.assertIn("## Town Drive and Dogfight · SECOND · Unity Windows", text)
        self.assertEqual(text.count("The votes below cover the Blender pictures only"), 1)
        self.assertEqual(text.count("![FIRST · Unity WebGL"), 8)
        self.assertEqual(text.count("![SECOND · Unity Windows"), 8)
        for folder, capture in (web, windows):
            self.assertIn(f"https://github.com/example/game/commit/{capture['commit']}", text)
            for name in capture["sha256"]:
                self.assertIn(f"https://github.com/example/game/raw/lenovo/results/docs/reports/clips/{folder.name}/{name}", text)
        titles = ("Traffic sedan", "Traffic SUV", "Traffic van", "Enemy fighter")
        rows = [text.index(f"| {title} | ![SECOND") for title in titles]
        self.assertEqual(rows, sorted(rows))

    def test_windows_never_borrows_a_photo_or_label_from_another_build(self):
        old = self.fixture(24, "FIRST", windows=True)
        folder, manifest = self.fixture(25, "SECOND", windows=True)
        path = folder / "slot-review.json"
        pairs = manifest["comparisons"]
        self.assertIsNone(sheet.newest_furniture(self.results))
        self.assertEqual(sheet.newest_slot_review(self.results), (folder, manifest))
        for change in (dict(scene="first-contact"), dict(engine="Unity WebGL"), dict(graphicsApi="OpenGLES3"), dict(commit="ab" * 20),
                       dict(madeAt="2026-12-24T03:04:05.678Z"), dict(codeWord="FIRST"), dict(sha256={}),
                       dict(comparisons=pairs[:-1]), dict(comparisons=pairs[::-1]),
                       dict(comparisons=[*pairs[:-1], old[1]["comparisons"][-1]])):
            with self.subTest(change=change):
                path.write_text(json.dumps({**manifest, **change}))
                self.assertEqual(sheet.newest_slot_review(self.results), old)
        path.write_text(json.dumps(manifest))
        image = folder / pairs[-1]["candidate"]
        image.unlink()
        self.assertEqual(sheet.newest_slot_review(self.results), old)
        image.write_bytes((folder / pairs[-1]["original"]).read_bytes())
        self.assertEqual(sheet.newest_slot_review(self.results), old)
        manifest["sha256"][image.name] = hashlib.sha256(image.read_bytes()).hexdigest()
        path.write_text(json.dumps(manifest))
        self.assertEqual(sheet.newest_slot_review(self.results), old)
        selected = sheet.newest_slot_review(self.results)
        self.assertEqual(selected, old)
        text = sheet.words([], [], LISTED, NOW, {}, slot_review=selected)
        self.assertEqual(text.count("![FIRST · Unity Windows"), 8)
        self.assertNotIn("SECOND", text)
        self.assertNotIn("Unity WebGL", text)

    def test_newest_verified_run_only_and_links_stay_on_results(self):
        self.assertIsNone(sheet.newest_furniture(self.results))
        old = self.fixture(25, "FIRST")
        latest = self.fixture(26, "SECOND")
        self.assertEqual(sheet.newest_furniture(self.results), latest)
        text = sheet.words([], [report()], LISTED, NOW, {"GITHUB_REPOSITORY": "example/game"}, latest)
        self.assertEqual(text.count("https://github.com/example/game/raw/lenovo/results/docs/reports/clips/"), 8)
        self.assertEqual(text.count("![SECOND · Unity WebGL"), 8)
        self.assertIn("The votes below cover the Blender pictures only", text)
        self.assertNotIn("FIRST", text)
        (latest[0] / latest[1]["comparisons"][-1]["candidate"]).write_bytes(b"changed")
        self.assertEqual(sheet.newest_furniture(self.results), old)

    def test_no_partial_identical_mislabelled_or_injected_pairs(self):
        folder, manifest = self.fixture(26, "SAMPLE")
        path = folder / "first-contact.json"
        pair = manifest["comparisons"][0]
        for change in (dict(comparisons=[]), dict(engine="Unity Windows"), dict(codeWord="X](bad)"),
                       dict(sha256={}), dict(comparisons=[dict(pair, original="../escape.png"),
                                                         *manifest["comparisons"][1:]])):
            path.write_text(json.dumps({**manifest, **change}))
            self.assertIsNone(sheet.newest_furniture(self.results))
        (folder / pair["candidate"]).write_bytes((folder / pair["original"]).read_bytes())
        manifest["sha256"][pair["candidate"]] = manifest["sha256"][pair["original"]]
        path.write_text(json.dumps(manifest))
        self.assertIsNone(sheet.newest_furniture(self.results))
        path.write_text("{")
        self.assertIsNone(sheet.newest_furniture(self.results))

    @unittest.skipIf(sys.platform == "win32", "symlinks may need elevation")
    def test_reject_symlinks_even_when_bytes_match(self):
        for windows, newest in ((False, sheet.newest_furniture), (True, sheet.newest_slot_review)):
            folder, manifest = self.fixture(26, "SAMPLE", windows=windows)
            path = folder / manifest["comparisons"][0]["candidate"]
            target = path.rename(self.root / path.name)
            path.symlink_to(target)
            self.assertIsNone(newest(self.results))

    def test_separate_blind_review_uses_unchanged_anonymous_png_context(self):
        folder, manifest = self.fixture(26, "SAMPLE")
        vehicles, windows = self.fixture(27, "NEWER", windows=True)
        expected = set(manifest["sha256"].values())
        work = self.root / "scratch"
        seen = []

        def stub(cmd, **kwargs):
            if cmd[1] == str(review.judge.HERE / "exam.py"):
                for case, (answer, _) in review.judge.CASES.items():
                    exam = Path(cmd[2]) / case
                    exam.mkdir(parents=True)
                    for side in "ab":
                        (exam / f"{side}.jpg").write_text("yes" if side == answer else "no")
                return
            self.assertEqual(cmd[:2], ["mock-reader", "exec"])
            self.assertNotIn("SAMPLE", kwargs["input"])
            self.assertNotIn("NEWER", kwargs["input"])
            cwd = kwargs["cwd"]
            keys = json.loads(Path(cmd[cmd.index("--output-schema") + 1]).read_text())["required"]
            images = sorted(cwd.glob("image-*"))
            answers = {}
            if len(keys) == 10:
                for i, token in enumerate(keys):
                    left, right = (p.read_text() for p in images[2*i:2*i+2])
                    answers[token] = "tie" if left == right else "L" if left == "yes" else "R"
            else:
                self.assertEqual(len(images), 16)
                self.assertEqual({review.judge.digest(p) for p in images if p.suffix == ".png"}, expected)
                seen.append(keys)
                answers = {token: dict(identity="both", realism="tie", context="tie", reason="fixture") for token in keys}
            Path(cmd[cmd.index("--output-last-message") + 1]).write_text(json.dumps(answers))

        with patch.object(sys, "path", [str(review.judge.HERE), *sys.path]), \
                patch("shutil.which", return_value="mock-reader"), patch("subprocess.run", side_effect=stub):
            with self.assertRaises(ValueError):
                review.review(self.results, "0" * 40, "codex", "mock", work)
            receipt = review.review(self.results, manifest["commit"], "codex", "mock", work)
            expected = set(windows["sha256"].values())
            traffic = review.review(self.results, windows["commit"], "codex", "mock", self.root / "traffic",
                                    sheet.VEHICLES)
        self.assertEqual(traffic["capture"]["manifest"], vehicles.name + "/slot-review.json")
        self.assertEqual(set(traffic["decisions"]), set(sheet.VEHICLES.slots))
        self.assertEqual(receipt["capture"]["manifest"], folder.name + "/first-contact.json")
        self.assertEqual(len(seen), 8)
        self.assertEqual(len(receipt["decisions"]), 4)
        self.assertTrue(all(not accepted for accepted, _ in receipt["decisions"].values()))


if __name__ == "__main__":
    unittest.main()
