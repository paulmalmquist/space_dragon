"""Bake optional Story eyes and hair from CC0 MakeHuman system eye maps and PortraitWeave."""
import argparse
import hashlib
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates


def iris(src, hazel, reflection=True):
    expected = ('3f43a4de70e446186dac1760cfa01dfe36d530ed7564208455395b0ebcdf788a'
                if hazel else '4659691c7295ad6206c78b003e5fd0e5f91dcd53032fa914a229bb48cabe424b')
    if hashlib.sha256(src.read_bytes()).hexdigest() != expected:
        raise ValueError(f'Expected unmodified MakeHuman system eye image at {src}')
    source = np.asarray(Image.open(src).convert('RGB'), dtype=float)
    # FamilyFigure.IrisMap uses a shared 64 by 20 mm aperture. Sample the
    # upper-right eye in the source atlas. Keep tear ducts and lid strips fixed.
    row, col = np.indices((160, 512))
    x = (col + .5) / 8 - 32
    y = 10.39 - (row + .5) / 8
    d = np.hypot(x, y)
    scale = 21.1
    u, v = x * scale, -y * scale
    # Confine sclera samples to this eye, including at full gaze travel.
    shrink = np.minimum(1, 274 / np.maximum(np.hypot(u, v), 1))
    coord = [304 + v * shrink, 722 + u * shrink]
    rgb = np.stack([map_coordinates(c, coord, order=1) for c in source.transpose(2, 0, 1)], axis=-1)
    def fade(lo, hi, t):
        f = np.clip((t-lo)/(hi-lo), 0, 1)
        return (f*f*(3-2*f))[..., None]
    # Preserve the fitted palette while using the borrowed radial detail.
    lum = rgb @ [.43, .43, .14]
    value = (lum - gaussian_filter(lum, 2.4)) * .48 + lum
    tint = [.72, .68, .51] if hazel else [1.21, .92, .67]
    ring = [21, 17, 16] + value[..., None].clip(0, 194) * tint
    ring += (1 - fade(4.32, 5.44, d)) * ([7, 7, 4] if hazel else [34, 22, 13])
    ring *= 1.05 - .27 * fade(-3, 4, y)
    ring = [11, 9, 11] + (ring - [11, 9, 11]) * fade(1.67, 2.02, d)
    white = rgb * [.85, .84, .82] + [13, 11, 11]
    white += ([88, 60, 55] - white) * fade(6, 13, abs(x))
    out = ring + (white - ring) * fade(5.24, 5.87, d)
    out *= 1 - .38 * fade(.2, 5, y)
    # Diffuse window reflection and small warm practical. These highlights
    # travel with the iris, so avoid a strong painted white spot.
    window = np.exp(-((x-.95)/2.3)**2-((y-1.6)/.93)**2)
    lamp = np.exp(-((x-1.55)/.77)**2-((y-1.26)/.72)**2)
    if reflection:
        out += window[..., None]*[38, 45, 54] + lamp[..., None]*[205, 197, 178]
    out[x > 19] = [33, 19, 18]
    out[x < -19] = [107, 65, 58]
    return Image.fromarray(np.clip(np.rint(out), 0, 255).astype('uint8'))


def weave(src):
    page = np.array(Image.open(src))
    if page.shape != (512, 512, 4):
        raise ValueError('Expected a 512px RGBA PortraitWeave')
    # The shader uses alpha along the comb direction for the two specular
    # lobes. Vary groups of strands over their length without changing skin RGB.
    rng = np.random.default_rng(194)
    def locks(sigma):
        field = gaussian_filter(rng.normal(size=page.shape[:2]), sigma, mode='wrap')
        return field / field.std()
    a = page[..., 3].astype(float)
    # Break the reflected strip along its length. Strands within the same
    # lock share a gentle bend rather than running parallel at every height.
    y, x = np.indices(a.shape)
    x = x + 1.9 * locks((28, 18))
    a = map_coordinates(a, [y, x], order=1, mode='grid-wrap')
    a = 97 + .67*(a-128) + 19*locks((23, 1.4)) + 14*locks((8, .44)) + 15*locks((10, 6))
    page[..., 3] = np.clip(np.rint(a), 18, 223)
    return Image.fromarray(page)


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    for key in ('brown', 'brownlight', 'weave', 'output'):
        cli.add_argument(key, type=Path)
    args = cli.parse_args()
    args.output.mkdir(exist_ok=True, parents=True)
    for name, image in [('iris_brown', iris(args.brown, False)),
                        ('iris_hazel', iris(args.brownlight, True)),
                        ('cornea_brown', iris(args.brown, False, False)),
                        ('cornea_hazel', iris(args.brownlight, True, False)),
                        ('hair_weave', weave(args.weave))]:
        image.save(args.output / (name+'.png'))
