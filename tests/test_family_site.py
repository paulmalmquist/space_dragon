"""The family site shows only what was checked. No Pillow or network needed."""
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
SITE = ROOT / "tools/family-site"
spec = importlib.util.spec_from_file_location("family_site_build", SITE / "build.py")
build = importlib.util.module_from_spec(spec)
spec.loader.exec_module(build)


class FamilySite(unittest.TestCase):
    def test_a_toy_is_published_only_as_the_exact_checked_file(self):
        with tempfile.TemporaryDirectory() as temp:
            def git(*words):
                return subprocess.run(["git", "-c", "user.name=t", "-c", "user.email=t@example.com", *words], cwd=temp, check=True, capture_output=True, text=True).stdout.strip()
            git("init", "--quiet")
            (Path(temp) / "toy.html").write_bytes(b"<title>Toy</title>")
            git("add", "toy.html")
            git("commit", "--quiet", "-m", "toy")
            pinned = {"commit": git("rev-parse", "HEAD"), "file": "toy.html", "sha256": hashlib.sha256(b"<title>Toy</title>").hexdigest()}
            self.assertEqual(build.toy("toy", pinned, temp), b"<title>Toy</title>")
            with self.assertRaisesRegex(SystemExit, "isn't the file named"):
                build.toy("toy", {**pinned, "sha256": "0" * 64}, temp)

    def test_every_toy_is_pinned_to_one_commit_and_one_file(self):
        toys = {k: v for k, v in json.loads((SITE / "toys.json").read_text(encoding="utf-8")).items() if k != "about"}
        # No toys since December 27: Paul took Little Lights off. Any toy added later must still be pinned.
        self.assertNotIn("little-lights", toys)
        self.assertNotIn("little-lights", (SITE / "pages/home.html").read_text(encoding="utf-8"))
        for toy in toys.values():
            self.assertRegex(toy["commit"], r"^[0-9a-f]{40}$")
            self.assertRegex(toy["sha256"], r"^[0-9a-f]{64}$")

    def test_pages_stay_out_of_search_and_only_the_models_page_asks_github(self):
        self.assertIn("Disallow: /\n", build.ROBOTS)
        for page in sorted((SITE / "pages").glob("*.html")):
            text = page.read_text(encoding="utf-8")
            self.assertIn('content="noindex,nofollow"', text, page.name)
            self.assertEqual(re.findall(r'(?:src|srcset|action)="(?:https?:)?//', text), [], page.name)
            self.assertNotRegex(text, r"@import|url\(\s*['\"]?https?:|sendBeacon|<iframe|innerHTML", page.name)
            self.assertEqual(re.findall(r"fetch\(([^,)]*)", text), ["LIVE+'models.json'"] if page.name == "models.html" else [], page.name)


if __name__ == "__main__":
    unittest.main()
