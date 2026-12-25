"""Engine-free checks for the isolated Town Drive audition."""
import tempfile
import unittest
from pathlib import Path

import numpy as np

import departure as d


class DepartureTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.exterior, cls.action, cls.probe = d.scene()
        cls.sides, cls.rows = d.compare()

    def test_source_and_timing(self):
        d.contract()
        for k, sec in [('latch', 0), ('belt', 1.7), ('close', 2.29), ('start', 2.45)]:
            self.assertAlmostEqual(d.EVENTS[k] - d.BOARD, sec)
        with tempfile.TemporaryDirectory() as folder:
            p = Path(folder) / 'unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Core/DriveDeparture.cs'
            p.parent.mkdir(parents=True)
            p.write_text('SeatDuration = 3;')
            with self.assertRaisesRegex(ValueError, 'Recheck'):
                d.contract(Path(folder))

    def test_repeatable_action(self):
        for x, y in zip((self.exterior, self.action, self.probe), d.scene()):
            np.testing.assert_array_equal(x, y)
            np.testing.assert_array_equal(x[[0, -1]], 0)
        for at in [.32, .74, 1.15, 1.59, 2.04, 2.49] + list(d.EVENTS.values()):
            x = self.probe if at == d.EVENTS['probe'] else self.action
            self.assertGreater(d.rms(x[d.frames(at):d.frames(at+.13)]), .012)

    def test_filter_timing_and_navigation_space(self):
        a, b = d.cabin(self.exterior)
        np.testing.assert_array_equal(a[:d.frames(d.BOARD+1.78)], b[:d.frames(d.BOARD+1.78)])
        tail = slice(d.frames(d.BOARD + 2.85), d.frames(7.4))
        self.assertLess(d.rms(b[tail]), .4*d.rms(a[tail]))
        self.assertGreater(self.rows[0]['probe_margin_db'], 5)
        self.assertGreater(self.rows[1]['probe_margin_db'] - self.rows[0]['probe_margin_db'], 8)

    def test_levels(self):
        self.assertLess(abs(self.rows[0]['lufs'] - self.rows[1]['lufs']), .2)
        for x, row in zip(self.sides, self.rows):
            self.assertEqual(x.shape, (d.frames(8), 2))
            self.assertEqual(x.dtype, np.int16)
            self.assertLessEqual(row['true_peak_dbtp'], -2)
            self.assertLess(abs(row['mono_lufs']-row['lufs']), 1)
            np.testing.assert_array_equal(x[[0, -1]], 0)


if __name__ == '__main__':
    unittest.main()
