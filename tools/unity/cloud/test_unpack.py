import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

from unpack import unpack


class Extract(unittest.TestCase):
    def setUp(self):
        tmp = TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.folder = Path(tmp.name)
        self.output = self.folder / "Web"
        self.source = self.folder / "WebGL.zip"
        self.revision = "a" * 40
        with ZipFile(self.source, "w") as archive:
            archive.writestr("export/index.html", "page")
            archive.writestr("export/build-code-word.json",
                             json.dumps({"codeWord": "TEST", "commit": self.revision}))
            archive.writestr("export/Build/engine.wasm.gz", "wasm")
            archive.writestr("build.log", "private")

    def test_only_player_and_no_overwrite(self):
        unpack(self.source, self.revision, self.output)
        self.assertEqual((self.output / "index.html").read_text(), "page")
        self.assertFalse((self.output / "build.log").exists())
        with self.assertRaises(FileExistsError):
            unpack(self.source, self.revision, self.output)

    def test_mismatched_stamp(self):
        with self.assertRaises(ValueError):
            unpack(self.source, "b" * 40, self.output)
        self.assertFalse(self.output.exists())

    def test_escape(self):
        with ZipFile(self.source, "a") as archive:
            archive.writestr("export/../outside", "unwanted")
        with self.assertRaises(ValueError):
            unpack(self.source, self.revision, self.output)
        self.assertFalse((self.folder / "outside").exists())
