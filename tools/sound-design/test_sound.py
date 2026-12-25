import hashlib
import json
from pathlib import Path
import tempfile
import unittest

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

import audition as a
import bank
from baseline import CUES, RATE, contract


class FirstContact(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temp = tempfile.TemporaryDirectory()
        cls.addClassCleanup(cls.temp.cleanup)
        cls.out = Path(cls.temp.name) / 'run'
        a.write(cls.out)
        cls.data = json.loads((cls.out/'manifest.json').read_text())
        cls.cues = {row['event'].split('.')[1]: wavfile.read(cls.out/row['file'])[1].astype(float)/32768
                    for row in cls.data['events']}
        cls.preview = wavfile.read(cls.out/'First-Contact-AB.wav')[1]
        cls.mix = wavfile.read(cls.out/'First-Contact-01.wav')[1]

    def test_contact_contract(self):
        self.assertIn('const float Master = .48f',contract())
        self.assertEqual(len(self.cues),11)
        a.validate(self.cues)
        self.assertEqual(sum(len(x) for x in self.cues.values()),sum(int(d*RATE+.5) for d in CUES.values()))
        self.assertEqual({r['event'] for r in self.data['events'] if r['loop']},{'Contact.Room','Contact.Yard'})

    def test_rebuild(self):
        for k,v in bank.bank().items():
            np.testing.assert_array_equal(a.as_pcm(v),self.cues[k]*32768)
        for row in self.data['events']:
            self.assertEqual(hashlib.sha256((self.out/row['file']).read_bytes()).hexdigest(),row['sha256'])

    def test_reject_bad_tail_bad_loop_and_wrong_length(self):
        for name in ('Signal','Room','Block'):
            cues=self.cues.copy()
            cues[name]=cues[name].copy()
            if name=='Block':
                cues[name]=cues[name][:-1]
            else:
                cues[name][-1]=.57
            with self.assertRaises(ValueError):
                a.validate(cues)

    def test_loudness_and_mono(self):
        info=self.data['preview']
        old,new=info['meters']
        self.assertLessEqual(abs(new['lufs']-old['lufs']),.2)
        self.assertLessEqual(abs(new['lufs']-info['after_mono']['lufs']),.3)
        self.assertLessEqual(max(m['true_peak_dbtp'] for m in (old,new,info['after_mono'])),-2)

    def test_order_and_edits(self):
        frames=bank.frames(a.DURATION)
        self.assertEqual(self.preview.shape,(2*frames+bank.SR,2))
        self.assertEqual(a.EVENTS[:2],[(.83,'Signal'),(1.65,'Impact')])
        self.assertFalse(self.preview[frames:frames+bank.SR].any())
        np.testing.assert_array_equal(self.mix,self.preview[-frames:])
        self.assertFalse(np.array_equal(self.mix,self.preview[:frames]))
        self.assertEqual(set(k for _,k in a.EVENTS)|{'Room','Yard'},set(CUES))
        self.assertEqual([k for t,k in a.EVENTS if 8.9<t<11.5],[])

    def test_editable_stems(self):
        total=np.zeros_like(self.mix,dtype=int)
        for name in a.GROUPS:
            rate,data=wavfile.read(self.out/'Stems'/(name+'.wav'))
            self.assertEqual(rate,48000)
            total+=data
        self.assertLessEqual(np.max(np.abs(total-self.mix)),2)

    def test_small_speaker_proxy(self):
        # Only a midrange energy check. No device or perception is simulated.
        x=sosfilt(butter(3,[270,4600],btype='bandpass',fs=bank.SR,output='sos'),
                  self.mix.mean(axis=1)/32768)
        levels=lambda t,end:20*np.log10(bank.rms(x[bank.frames(t):bank.frames(end)]))
        self.assertLess(abs(levels(.83,1.65)-levels(1.65,2.32)),4)
        self.assertGreater(levels(11.66,12.3)-levels(10.8,11.6),9)

    def test_guide(self):
        data=(self.out/'Contact-guide.mid').read_bytes()
        self.assertTrue(data.startswith(bytes.fromhex('4d546864000000060000000103c04d54726b')))
        self.assertEqual(int.from_bytes(data[18:22],'big'),len(data)-22)
        self.assertTrue(data.endswith(bytes.fromhex('00ff2f00')))

    def test_refuse_overwrite(self):
        with self.assertRaises(FileExistsError):
            a.write(self.out)


if __name__ == '__main__':
    unittest.main()
