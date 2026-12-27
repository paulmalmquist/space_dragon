import hashlib
from pathlib import Path
import tempfile
import unittest

from check_windows import verify_files, verify_flight


class WindowsInputs(unittest.TestCase):
    def test_reject_lfs_pointer_or_same_length_damage(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            model = root / "asset.glb"
            pin = dict(path=model.name, bytes=4, sha256=hashlib.sha256(b"glTF").hexdigest())
            model.write_bytes(b"glTF")
            self.assertEqual(verify_files(root, [pin]), 1)
            for data in [b"version https://git-lfs.github.com/spec/v1", b"bad!"]:
                model.write_bytes(data)
                with self.assertRaises(ValueError):
                    verify_files(root, [pin])

    def test_missing_cue_cannot_fall_back_to_synth(self):
        with self.assertRaisesRegex(ValueError, "five recorded"):
            verify_flight(Path("."), [{"file": "engine-loop.wav"}])

    def test_incomplete_or_unsafe_inventory(self):
        for rows in ([], [{"path": "../outside"}]):
            with self.assertRaises(ValueError):
                verify_files(Path("."), rows)
