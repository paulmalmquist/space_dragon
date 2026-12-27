"""Exercise the Unity pre-export input contract on isolated, disposable files."""
import json
from pathlib import Path
import tempfile
import unittest

import stage_unity as stage


class UnityStageTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name) / "NightShiftStage"
        self.assertEqual(stage.verify(stage.ROOT, self.root), 8)
        self.models = self.root / stage.GAME / "v1"

    def test_isolated_stage_verifies_without_the_original_tree(self):
        self.assertEqual(len(list(self.models.glob("*/lod*.gltf"))), 24)
        self.assertEqual(stage.verify(self.root), 8)
        self.assertFalse(json.loads((self.root / stage.GAME / "slots.json").read_text())["enabled"])
        with self.assertRaises(FileExistsError):
            stage.verify(stage.ROOT, self.root)

    def test_missing_level_or_texture_keeps_output_absent(self):
        destination = self.root.parent / "copy"
        for name in ("desk/lod2.bin", "sofa/albedo.jpg"):
            path = self.models / name
            original = path.read_bytes()
            path.unlink()
            with self.assertRaisesRegex(ValueError, "Missing"):
                stage.verify(self.root, destination)
            self.assertFalse(destination.exists())
            path.write_bytes(original)

    def test_damaged_bytes_cannot_be_reapproved_by_editing_only_the_card(self):
        path = self.models / "sofa/normal.jpg"
        path.write_bytes(path.read_bytes()[:-5])
        with self.assertRaisesRegex(ValueError, "changed"):
            stage.verify(self.root)
        self.update_card(path)
        with self.assertRaisesRegex(ValueError, "inventory differs"):
            stage.verify(self.root)

    def test_remote_image_reference_is_rejected_even_before_pinning(self):
        path = self.models / "van/lod1.gltf"
        doc = json.loads(path.read_text())
        doc["images"][0]["uri"] = "https://example.invalid/unsupported.jpg"
        path.write_text(json.dumps(doc))
        self.update_card(path)
        with self.assertRaisesRegex(ValueError, "non-local texture"):
            stage.inventory(self.root)

    def test_dedicated_brake_required_on_every_lod(self):
        path = self.models / "traffic/lod2.gltf"
        doc = json.loads(path.read_text())
        for material in doc["materials"]:
            if material["name"] == "drive.traffic.brake":
                material["name"] = "drive.traffic.tail"
        path.write_text(json.dumps(doc))
        self.update_card(path)
        with self.assertRaisesRegex(ValueError, "isolated brake"):
            stage.inventory(self.root)

    def test_enabled_manifest_is_not_the_default(self):
        path = self.root / stage.GAME / "slots.json"
        doc = json.loads(path.read_text())
        doc["enabled"] = True
        path.write_text(json.dumps(doc))
        with self.assertRaisesRegex(ValueError, "disabled"):
            stage.inventory(self.root)

    @staticmethod
    def update_card(path):
        card = path.parent / "license.json"
        doc = json.loads(card.read_text())
        doc["files"][path.name] = stage.digest(path.read_bytes())
        card.write_text(json.dumps(doc))


if __name__ == "__main__":
    unittest.main()
