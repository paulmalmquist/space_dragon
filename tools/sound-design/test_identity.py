"""Technical checks for the provisional three-stage melodic sketch."""
import json
from pathlib import Path
import struct
import tempfile
import unittest
import wave

import numpy as np

import identity as m


class IdentityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        root = tempfile.TemporaryDirectory()
        cls.addClassCleanup(root.cleanup)
        cls.out = Path(root.name)/'study'
        m.write(cls.out)
        cls.report = json.loads((cls.out/'identity.json').read_text())
        with wave.open(str(cls.out/'Ripple-Three-Voices.wav')) as w:
            cls.params = w.getparams()
            cls.mixes = m.decode(w.readframes(w.getnframes())).reshape(3, 240000, 2)

    def test_grid_and_headroom(self):
        self.assertEqual(self.params[:4], (2, 3, 48000, 720000))
        stages = self.report['stages']
        self.assertEqual([r['start'] for r in stages], [0., 5., 10.])
        self.assertLess(np.ptp([r['lufs'] for r in stages]), .1)
        for row, mix in zip(stages, self.mixes):
            self.assertLessEqual(row['true_peak_dbtp'], -2.)
            self.assertLess(abs(row['lufs']-row['mono_lufs']), .25)
            np.testing.assert_array_equal(mix[[0, -1]], 0)

    def test_midi_matches_all_note_starts_lengths_and_pitches(self):
        data = (self.out/'Ripple.mid').read_bytes()
        self.assertEqual(struct.unpack('>4sIHHH4sI', data[:22]),
                         (b'MThd', 6, 0, 1, 960, b'MTrk', len(data)-22))
        self.assertEqual(data[22:37], bytes.fromhex('00 ff 51 03 09 89 68 00 ff 58 04 04 02 18 08'))
        it = iter(data[37:])

        def delta():
            n = 0
            for byte in it:
                n = (n << 7) + (byte & 127)
                if byte < 128:
                    return n
            self.fail('Unterminated delta')

        tick = 0
        for step, length, key, velocity in m.PHRASE:
            for pos, v in [(step, velocity), (step+length, 0)]:
                tick += delta()
                self.assertEqual(tick, 240*pos)
                self.assertEqual((next(it), next(it), next(it)), (0x90, key, v))
        self.assertEqual(tick+delta(), 7680)
        self.assertEqual(bytes(it), b'\xff\x2f\x00')

    def test_pitch_in_each_audio_stage(self):
        for mix in self.mixes:
            mono = mix.mean(axis=1)
            for step, _, key, _ in m.PHRASE:
                start = m.samples(step)
                # Measure the settled pitch over 100 ms, past the initial scoop.
                x = mono[start+3000:start+7800]
                peak_hz = np.argmax(abs(np.fft.rfft(x*np.hanning(len(x)), m.SR)))
                self.assertLess(abs(peak_hz - 440*2**((key-69)/12)), 1.5)

    def test_aligned_blend_and_repeatability(self):
        wood, synth = m.voices()
        for x, layer, row in zip(self.mixes, [wood, .5*(wood+synth), synth], self.report['stages']):
            np.testing.assert_array_equal(m.decode(m.pcm24(layer*row["linear_gain"])), x)
        self.assertGreater(m.rms(wood-synth), .05)
        with self.assertRaises(FileExistsError):
            m.write(self.out)

    def test_pcm_bounds(self):
        x = np.array([[-.99999, .99999], [0, -.2]])
        np.testing.assert_allclose(m.decode(m.pcm24(x)), x, atol=2e-7)
        for value in (np.nan, np.inf, -1., 1.):
            with self.assertRaises(ValueError):
                m.pcm24(np.array([[value, 0]]))


if __name__ == '__main__':
    unittest.main()
