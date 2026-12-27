from copy import deepcopy
import json
from pathlib import Path
import struct
import tempfile
import unittest
from unittest.mock import patch
from uuid import uuid4

import photos


class SlotPhotos(unittest.TestCase):
    def setUp(self):
        self.view = dict(slot="traffic.van", scene="TownDrive", id="van-1", engine="6000.6.7f1",
                         guid=str(uuid4()), replaced=False, graphicsApi="Direct3D11", fov=35,
                         **{key: dict(x=0., y=1., z=2.) for key in photos.POSE})
        self.other = deepcopy(self.view)
        self.other["replaced"] = True

    def match(self):
        photos.match("traffic.van", (self.view, b"a"), (self.other, b"b"))

    def test_same_subject_and_view(self):
        self.match()
        for key in ("id", "guid", "engine", "slot", "scene", "graphicsApi", "fov"):
            with self.subTest(key=key), patch.dict(self.other, {key: "changed"}), self.assertRaises(ValueError):
                self.match()
        for key in photos.POSE:
            for value in (.01, float("nan")):
                with self.subTest(key=key), patch.dict(self.other[key], x=value), self.assertRaises(ValueError):
                    self.match()

    def test_identical_images_fail(self):
        with self.assertRaisesRegex(ValueError, "identical"):
            photos.match("traffic.van", (self.view, b"a"), (self.other, b"a"))

    def test_fallback_or_wrong_frame_fails_before_publication(self):
        with tempfile.TemporaryDirectory() as tmp:
            folder = Path(tmp)
            (folder / "view.json").write_text(json.dumps(self.view), encoding="utf-8")
            png = b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" + struct.pack(">II", *photos.SIZE) + bytes(8192)
            (folder / "frame.png").write_bytes(png)
            self.assertEqual(photos.read_frame(folder, "traffic.van", 0), (self.view, png))
            with self.assertRaises(ValueError):
                photos.read_frame(folder, "traffic.van", 1)
            with self.assertRaises(ValueError):
                photos.read_frame(folder, "traffic.suv", 0)
            (folder / "frame.png").write_bytes(png[:24])
            with self.assertRaises(ValueError):
                photos.read_frame(folder, "traffic.van", 0)

    @patch.object(photos, "read_frame")
    @patch.object(photos.subprocess, "run")
    def test_forward_one_slot_only_in_second_process(self, launch, _):
        launch.return_value.returncode = 0
        with tempfile.TemporaryDirectory() as tmp:
            for version in (0, 1):
                photos.shoot(Path(tmp) / "game.exe", Path(tmp) / str(version), "traffic.suv", version, False)
                args = launch.call_args.args[0]
                self.assertEqual(args[args.index("-slotPhoto")+1], "traffic.suv")
                self.assertNotIn("-offlineFilm", args)
                self.assertEqual(args.count("-nightShiftSlot"), version)
                if version:
                    self.assertEqual(args[-2:], ["-nightShiftSlot", "traffic.suv"])
