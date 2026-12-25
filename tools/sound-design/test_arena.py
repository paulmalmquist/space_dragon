"""Engine-free proof of the paired edit, distinct attacks and source assumptions."""
import tempfile
import unittest
from pathlib import Path

import numpy as np
from scipy.signal import find_peaks

import arena as a


class ArenaTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.bed, cls.layers = a.render()
        cls.pcm, cls.levels = a.compare()

    def test_bindings(self):
        a.contract()
        with tempfile.TemporaryDirectory() as root:
            path = Path(root) / 'unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/ArenaGame.cs'
            path.parent.mkdir(parents=True)
            path.write_text('New event')
            with self.assertRaisesRegex(ValueError, 'Recheck'):
                a.contract(Path(root))

    def test_reproducibility_and_boundaries(self):
        bed, layers = a.render()
        np.testing.assert_array_equal(bed, self.bed)
        for key, x in layers.items():
            np.testing.assert_array_equal(x, self.layers[key])
            first = a.frames(a.CUES[key])
            self.assertFalse(np.any(x[:first]))
            self.assertFalse(np.any(x[first+a.frames(.95):]))
        for x, row in zip(self.pcm, self.levels):
            self.assertEqual(x.shape, (a.frames(a.LENGTH), 2))
            np.testing.assert_array_equal(x[[0, -1]], 0)
            self.assertLessEqual(row['true_peak_dbtp'], -2.0)

    def test_mono_is_same_edit_at_constant_gain(self):
        first, second = self.pcm
        rows = self.levels
        self.assertLess(abs(rows[0]['lufs'] - rows[1]['lufs']), .15)
        self.assertFalse(np.array_equal(first[:, 0], first[:, 1]))
        np.testing.assert_array_equal(second[:, 0], second[:, 1])
        expected = a.mono(first) * (rows[1]['gain']/rows[0]['gain'])
        np.testing.assert_allclose(expected, second, atol=1.1, rtol=0)

    def test_attacks_in_both_full_mixes(self):
        # Count actual energy peaks in the final audio, including the action bed.
        expected = {'assist': [0, .172], 'landing': [0], 'parry_sketch': [0, .088, .176]}
        self.assertEqual(set(expected), set(self.layers))
        for name, offsets in expected.items():
            t = a.CUES[name]
            excerpt = slice(a.frames(t-.04), a.frames(t+.41))
            for pcm, row in zip(self.pcm, self.levels):
                x = pcm[excerpt].astype(float) / (32767 * row['gain'])
                energy = np.sqrt(np.mean(x.reshape(-1, a.frames(.005), 2)**2, axis=(1, 2)))
                peaks, _ = find_peaks(energy, prominence=.033, distance=10)
                np.testing.assert_allclose(peaks*.005 - .04, offsets, atol=.012, rtol=0)
            ratio = a.rms(a.mono(self.layers[name])[excerpt]) / a.rms(a.mono(self.bed)[excerpt])
            self.assertGreater(20*np.log10(ratio), 6)


if __name__ == '__main__':
    unittest.main()
