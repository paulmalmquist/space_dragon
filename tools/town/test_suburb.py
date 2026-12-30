"""Layout checks need no paid content. Additional checks run on a private local export."""
import struct
import unittest
from unittest.mock import Mock, patch

from .check_suburb import check, check_sites
from . import suburb_sites
from .suburb_sites import LOCAL, SITES, lots


class StreetsTest(unittest.TestCase):
    def test_selected_lots_only(self):
        sites = check_sites()
        self.assertEqual(len(sites), 23)
        self.assertEqual({s[2] % 10 for s in sites}, {1, 2, 3, 5, 6, 7})
        self.assertEqual([s[:3] for s in sites if s[0] == 4], [(4, 3, 6)])

    def test_reject_changed_lot(self):
        i, seed, scan, design = SITES[0]
        with patch.object(suburb_sites, "SITES", ((i, seed + 1, scan, design),)):
            with self.assertRaisesRegex(ValueError, "Recheck the approach"):
                list(lots())

    def test_reject_duplicate_lot(self):
        with patch.object(suburb_sites, "SITES", SITES + SITES[:1]):
            with self.assertRaisesRegex(ValueError, "duplicate site"):
                list(lots())


@unittest.skipUnless(LOCAL.exists(), "Requires private TownDriveLocal export and Pillow")
class PrivateExportTest(unittest.TestCase):
    def test_export(self):
        report = check(LOCAL)
        self.assertEqual(set(report["scales"]), {s[0] for s in SITES})

    def test_reader_rejects_bad_inventory(self):
        data = LOCAL.read_bytes()
        count_at = len(data) - 32 * len(SITES) - 4
        self.assertEqual(struct.unpack_from("<i", data, count_at), (len(SITES),))
        bad_lot = data[:-32] + struct.pack("<i", 83) + data[-28:]
        for name, payload in (("version", b"ASD2" + data[4:]), ("short", data[:-1]),
                              ("trailing", data + b"!"), ("placement", bad_lot)):
            with self.subTest(name=name):
                source = Mock(wraps=LOCAL)
                source.read_bytes.return_value = payload
                with self.assertRaises(ValueError):
                    check(source)
