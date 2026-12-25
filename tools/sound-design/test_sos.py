"""Technical evidence for the isolated SOS auditions."""
import json
from pathlib import Path
import struct
import tempfile
import unittest
import wave

import numpy as np

import sos as s


def read_midi(path):
    data = path.read_bytes()
    header, size, kind, count, division = struct.unpack('>4sIHHH',data[:14])
    assert (header,size,kind,division)==(b'MThd',6,1,960)
    pos = 14
    result = []
    for _ in range(count):
        marker, size = struct.unpack('>4sI', data[pos:pos+8])
        assert marker==b'MTrk'
        pos += 8
        it = iter(data[pos:pos+size])
        pos += size
        events, meta, tick = [], {}, 0
        while True:
            delta = 0
            while True:
                byte = next(it)
                delta = delta*128+(byte & 127)
                if byte<128:
                    break
            tick += delta
            opcode = next(it)
            if opcode==255:
                key = next(it)
                meta[key] = bytes(next(it) for _ in range(next(it)))
                if key==47:
                    assert not bytes(it)
                    break
            else:
                assert 0x90<=opcode<=0x9f
                events.append((tick, opcode&15, next(it), next(it)))
        result.append((tick,meta,events))
    assert pos==len(data)
    return result


class SosTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        root = tempfile.TemporaryDirectory()
        cls.addClassCleanup(root.cleanup)
        cls.out = Path(root.name)/'new'
        s.write(cls.out)
        cls.manifest = json.loads((cls.out/'manifest.json').read_text())

    def raw(self, name, seconds):
        with wave.open(str(self.out/(name+'.wav'))) as w:
            self.assertEqual(w.getparams()[:4], (2,3,48000,seconds*48000))
            return w.readframes(w.getnframes())

    def test_call_and_answer(self):
        self.assertEqual(len(s.CALLS),3)
        for i, phrase in enumerate(s.CALLS.values()):
            self.assertTrue(5<=len(phrase)<=7)
            self.assertTrue(all(k%12 for _,_,k in phrase))
            score = s.arrange(i)
            call = score['Call']
            self.assertEqual([k for t,_,k,_ in call if 64<=t<96], [k for _,_,k in phrase])
            self.assertEqual(call[-1][2]%12, 0)
            self.assertGreaterEqual(call[-1][0],96)
            self.assertTrue(all(32<=t<64 for t,_,_,_ in score['Percussion']))

    def test_midi_files(self):
        full = {k: [(i*128+t,n,p,v) for i in range(3) for t,n,p,v in s.arrange(i)[k]] for k in s.ROLES}
        files = [('SOS-Story',384,full)]
        for i,label in enumerate(s.CALLS):
            notes = [e for e in s.arrange(i)['Call'] if e[0]<32]
            files.append((label,32,{'Call':notes}))
        for name, end, expected in files:
            header, *tracks = read_midi(self.out/(name+'.mid'))
            self.assertEqual(int.from_bytes(header[1][81], 'big'), 625000)
            self.assertEqual(header[1][88][:2], bytes((4,2)))
            self.assertEqual(header[0],end*240)
            self.assertEqual(len(tracks),len(expected))
            for (ticks,meta,notes), (role,part) in zip(tracks,expected.items()):
                self.assertEqual(meta[3].decode(),role)
                self.assertEqual(ticks, end*240)
                events = [(at*240,s.ROLES[role],k,vel) for t,n,k,v in part for at,vel in ((t,v),(t+n,0))]
                self.assertEqual(notes,sorted(events))

    def test_pitch_and_excerpt(self):
        clips = []
        for label,phrase in s.CALLS.items():
            raw = self.raw(label,5)
            clips.append(raw)
            x = s.decode(raw).mean(axis=1)
            self.assertEqual(max(abs(x[0]),abs(x[-1])),0)
            for step,_,key in phrase:
                start = s.samples(step)+1300
                win = x[start:start+4800]*np.hanning(4800)
                peak = np.argmax(abs(np.fft.rfft(win, s.SR)))
                self.assertLess(abs(peak-440*2**((key-69)/12)),1)
        self.assertEqual(b''.join(clips), self.raw('SOS-Calls',15))

    def test_headroom_and_matching(self):
        for group in ('solo','story'):
            rows = [x[group] for x in self.manifest['options']]
            self.assertLess(np.ptp([x['lufs'] for x in rows]), .15)
            for row in rows:
                self.assertLessEqual(row['true_peak_dbtp'], -2)
                self.assertLess(abs(row['mono_lufs']-row['lufs']), .25)

    def test_stem_reconstruction(self):
        master = s.decode(self.raw('SOS-Story',60))
        total = sum(s.decode(self.raw('Stems/'+k,60)) for k in s.ROLES)
        self.assertLessEqual(np.max(abs(total-master))*2**23,2)
        for item in master.reshape(3,20*48000,2):
            np.testing.assert_array_equal(item[[0,-1]],0)
            self.assertGreater(s.rms(item[5*s.SR:10*s.SR]), s.rms(item[10*s.SR:15*s.SR]))

    def test_existing_output_preserved(self):
        with self.assertRaises(FileExistsError):
            s.write(self.out)


if __name__ == '__main__':
    unittest.main()
