"""The asset workshop has to be able to say no. No Blender or network needed."""
import importlib.util
import json
from pathlib import Path
import struct
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("workshop_make", ROOT / "tools/asset-workshop/make.py")
make = importlib.util.module_from_spec(spec)
spec.loader.exec_module(make)
JOBS = json.loads((ROOT / "tools/asset-workshop/jobs.json").read_text(encoding="utf-8"))


def png(path, size):
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + struct.pack(">I", 13) + b"IHDR" + struct.pack(">II", size, size))


class Workshop(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.folder, self.materials = Path(self.temp.name) / "sofa", Path(self.temp.name) / "materials"
        (self.materials / "wool").mkdir(parents=True)
        self.folder.mkdir()
        for name, size in (("before", 1000), ("after", 1000), ("sofa-albedo", 2048)):
            png(self.folder / f"{name}.png", size)
        self.facts(6848)
        self.license("CC0-1.0")

    def facts(self, triangles):
        (self.folder / "after.json").write_text(json.dumps({"triangles": triangles}), encoding="utf-8")

    def license(self, name):
        (self.materials / "wool/license.json").write_text(json.dumps({"license": name}), encoding="utf-8")

    def reasons(self):
        return make.problems(self.folder, self.materials, ["wool"], JOBS["limits"])

    def test_a_good_model_has_no_problems(self):
        self.assertEqual(self.reasons(), [])

    def test_too_many_triangles(self):
        self.facts(480_000)
        self.assertEqual(self.reasons(), ["480,000 triangles is over the limit of 25,000"])

    def test_no_triangle_count(self):
        self.facts(None)
        self.assertEqual(self.reasons(), ["it doesn't say how many triangles it has"])

    def test_oversized_texture(self):
        png(self.folder / "sofa-albedo.png", 4096)
        self.assertEqual(self.reasons(), ["sofa-albedo.png is bigger than 2048 pixels"])

    def test_missing_license(self):
        (self.materials / "wool/license.json").unlink()
        self.assertEqual(self.reasons(), ["no license record for wool"])

    def test_wrong_license(self):
        self.license("CC-BY-NC-4.0")
        self.assertEqual(self.reasons(), ["wool isn't CC0"])

    def test_missing_picture(self):
        (self.folder / "after.png").unlink()
        self.assertEqual(self.reasons(), ["after.png is missing"])

    def test_the_job_list_points_at_real_files_and_skips_the_protected_list(self):
        names = [j["name"] for j in JOBS["look"] + JOBS["make"]]
        self.assertEqual(len(names), len(set(names)))
        for job in JOBS["look"]:
            self.assertTrue((ROOT / job["file"]).is_file(), job["file"])
            self.assertNotRegex(job["file"].lower(), r"dragon-|playground-kid|home-|junction|road-chunk|terrain")
        for job in JOBS["make"]:
            self.assertTrue((ROOT / job["script"]).is_file(), job["script"])


if __name__ == "__main__":
    unittest.main()
