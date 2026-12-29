"""Generate the shared portrait material lookup table. Requires NumPy.

The first two channels are derivatives of recessed follicles with raised
edges. Blue holds local colour variation and occasional pigment islands.
Alpha is an independent comb running along V, from broad locks down to
single fibres. The four functions are periodic and linear, so mip levels
can average them without amplifying highlights.
"""
import argparse
from pathlib import Path
import struct
import zlib

import numpy as np


DEST = (Path(__file__).resolve().parents[2] / "unity/SpaceDragon/Assets/SpaceDragon"
        / "Runtime/Dogfight/Resources/PortraitWeave.png")
SIZE = 512


def fields():
    rng = np.random.default_rng(816231)
    y, x = np.indices((SIZE, SIZE), dtype=float)
    fy = np.fft.fftfreq(SIZE)[:, None]
    fx = np.fft.rfftfreq(SIZE)

    def blur(values, sx, sy):
        gain = np.exp(-2 * np.pi**2 * ((fx * sx)**2 + (fy * sy)**2))
        return np.fft.irfft2(np.fft.rfft2(values) * gain)

    def centred(values):
        return (values - values.mean()) / values.std()

    def noise(sx, sy):
        return centred(blur(rng.standard_normal(x.shape), sx, sy))

    def follicles(count, radius):
        seeds = np.zeros(x.shape)
        index = tuple(rng.integers(SIZE, size=(2, count)))
        seeds[index] = rng.uniform(.23, 1., count)
        well = blur(seeds, radius, radius * 1.23)
        return centred(blur(seeds, radius * 1.86, radius * 2.28) - well)

    # A 36 mm swatch. Break up the distribution of pores with shallow
    # creases and independent variation in the width of the pits.
    pores = follicles(4900, 1.04) + .53 * follicles(1750, 1.69)
    height = pores + .31 * noise(1.5, 3.4) + .35 * noise(4.3, 2.1)
    slope = [centred(np.roll(height, 1, axis) - np.roll(height, -1, axis))
             for axis in (1, 0)]
    pigment = centred(.49 * noise(22, 18) + .34 * noise(6, 7) + .29 * pores
                      + .14 * follicles(104, 3.85) + .16 * noise(.75, .84))

    def comb(sx, sy, bend):
        source = noise(sx, sy)
        # Bend neighbouring fibres together, then separate the flyaways.
        u = x + bend
        k = np.floor(u).astype(int)
        row = y.astype(int)
        t = u - k
        return centred(source[row, k % SIZE] * (1-t) + source[row, (k+1) % SIZE] * t)

    sweep = noise(67, 61)*4.3 + noise(18, 45)*1.5
    fine = comb(.48, 44, sweep)
    streak = comb(1.65, 64, sweep * .85)
    stray = comb(.38, 26, sweep + noise(39, 28)*3)
    hair = centred(fine + .77 * streak + .54 * comb(6, 84, sweep)
                   + .4 * stray + .35 * np.maximum(stray - 1.1, 0)**2)
    levels = np.stack([*slope, pigment, hair], axis=2)
    return np.uint8(np.clip(np.rint(127.5 + levels * [43, 43, 44, 51]), 0, 255))


def png(data):
    def chunk(tag, payload):
        return (struct.pack(">I", len(payload)) + tag + payload
                + struct.pack(">I", zlib.crc32(tag + payload)))

    # Put v=0 at the bottom for Unity. No gamma or alpha premultiplication.
    raw = b"".join(b"\0" + row.tobytes() for row in data[::-1])
    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", struct.pack(">IIBBBBB", SIZE, SIZE, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--check", action="store_true")
    args = cli.parse_args()
    table = fields()
    encoded = png(table)
    if args.check:
        if DEST.read_bytes() != encoded:
            raise SystemExit("PortraitWeave differs from the generated lookup")
    else:
        DEST.write_bytes(encoded)
    print(DEST.name, table.shape, len(encoded), "bytes")
