# Adds new or remade voice lines to the packed sounds.snd without remaking everything else.
#   python3 append_voices.py <sounds.snd> <folder with id.wav and id.npy> [ids...]
# Each wav replaces the take of the same name, or joins the pack. Takes stay in name order, as
# pack_sounds.py writes them. The format is the one StoryVoice reads: "SND1", a count, then per
# take a name, rate, channels, samples, IMA ADPCM channels and mouth shapes (14 per frame).
import os, struct, subprocess, sys, tempfile
import numpy as np, soundfile as sf

SHAPES = 14
HERE = os.path.dirname(os.path.abspath(__file__))


def read(path):
    d = open(path, 'rb').read()
    assert d[:4] == b'SND1', 'not a sound pack'
    n = struct.unpack_from('<i', d, 4)[0]; at = 8; takes = {}
    for _ in range(n):
        start = at; k = d[at]; at += 1; name = d[at:at + k].decode('ascii'); at += k
        rate, ch, samples = struct.unpack_from('<iBi', d, at); at += 9
        at += (samples + 1) // 2 * ch
        mouths = struct.unpack_from('<i', d, at)[0]; at += 4 + mouths * SHAPES
        takes[name] = d[start:at]
    assert at == len(d), f'{len(d) - at} bytes left over'
    return takes


def write(path, takes):
    out = [b'SND1', struct.pack('<i', len(takes))] + [takes[k] for k in sorted(takes)]
    open(path, 'wb').write(b''.join(out))


def encoder():
    exe = os.path.join(tempfile.gettempdir(), 'story-adpcm')
    if not os.path.exists(exe): subprocess.run(['gcc', '-O3', '-o', exe, os.path.join(HERE, 'adpcm.c')], check=True)
    return exe


def take(name, wav, npy):
    x, sr = sf.read(wav, dtype='int16', always_2d=True)
    b = [struct.pack('<B', len(name)) + name.encode('ascii'), struct.pack('<iBi', sr, x.shape[1], len(x))]
    for c in range(x.shape[1]):
        e = subprocess.run([encoder()], input=np.ascontiguousarray(x[:, c]).tobytes(), capture_output=True, check=True).stdout
        assert len(e) == (len(x) + 1) // 2, name; b.append(e)
    q = np.load(npy) if os.path.exists(npy) else np.zeros((0, SHAPES), np.uint8)
    assert q.dtype == np.uint8 and q.shape[1] == SHAPES, name
    b += [struct.pack('<i', len(q)), q.tobytes()]
    return b''.join(b)


if __name__ == '__main__':
    pack, folder, only = sys.argv[1], sys.argv[2], sys.argv[3:]
    takes = read(pack); before = len(takes)
    names = sorted(f[:-4] for f in os.listdir(folder) if f.endswith('.wav'))
    if only: names = [n for n in names if n in only]
    missing = [n for n in only if n not in names]
    if missing: sys.exit('no recording for ' + ' '.join(missing))
    for n in names:
        old = n in takes
        takes[n] = take(n, os.path.join(folder, n + '.wav'), os.path.join(folder, n + '.npy'))
        print(('replaced ' if old else 'added    ') + n)
    write(pack, takes)
    assert set(read(pack)) == set(takes)
    print(f'{before} takes before, {len(takes)} after, {os.path.getsize(pack)} bytes')
