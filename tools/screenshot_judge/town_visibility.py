"""Measure specific lane markings and shadows in paired Town Drive cabin captures.

The windows below are for the fixed 1366 x 768 StreetReview cameras. Check the
feature positions in both images before interpreting the numbers. This is a
diagnostic for the road treatment. It never changes a model or setting.
"""
import argparse
from pathlib import Path

import numpy as np

import judge
import looks


def gaps(route: str, view: str, rgb: np.ndarray) -> dict[str, float]:
    # Encoded image luma in 8-bit levels. Keep the sign so a reflection
    # brighter than the road cannot be mistaken for a strong contact shadow.
    y = rgb @ np.array([.2126, .7152, .0722])

    def difference(bright, dark):
        return float(np.median(bright) - np.median(dark))

    # The same dashboard fills much of both routes. Match the dark signal
    # housing against sky as well, without relying on the phase of the bulb.
    if view == '03-signal':
        near = y[136:168, 686:700]
        far = y[258:269, 611:620]
        sky, housing = (near, far) if route == 'original' else (far, near)
        if difference(sky, housing) < 30:
            raise ValueError(f'Expected the {route} signal at its fixed camera position')

    if route == 'original' and view == '03-signal':
        return {'Center yellow': difference(y[446:482, 572:631].max(axis=1), y[446:482, 641:657])}
    if route == 'mapped' and view == '03-signal':
        # The dash crosses columns. The arm casts a thin horizontal shadow.
        return {
            'White dash': difference(y[441:455, 555:646].max(axis=0), y[456:462, 555:646]),
            'Signal arm shadow': difference(y[466:470, 816:862], y[472:474, 816:862].min(axis=0)),
            'Pole shadow': difference(y[462:466, 862:866], y[462:466, 882:886]),
        }
    if route == 'mapped' and view == '08-le-chalet-road':
        # Do not measure the bare road when the car has moved out of frame.
        for x in (669, 782):
            red, green, blue = np.median(rgb[428:434, x-3:x+4], axis=(0, 1))
            if red < max(green, blue) + 20:
                raise ValueError('Check the position of the Le Chalet rear lights')
        # Sample the narrow gap between the rear bumper and dashboard.
        return {
            'Double yellow': difference(y[448:480, 586:648].max(axis=1), y[448:480, 565:580]),
            'Under rear axle': difference(y[478:484, 562:581], y[478:484, 685:766]),
        }
    raise ValueError(f'No sampling windows for {route} {view}')


def compare(route: str, before: Path, after: Path):
    views = ['03-signal', '08-le-chalet-road'] if route == 'mapped' else ['03-signal']
    for view in views:
        pair = [judge.Shot(folder / (view + '.png')) for folder in (before, after)]
        if any(shot.size != (768, 1366) for shot in pair):
            raise ValueError(f'{view} requires 1366 x 768 captures')
        if looks.same_view(pair[0].l, pair[1].l) < judge.STAYED:
            raise ValueError(f'{view} cameras do not match')
        old, new = (gaps(route, view, shot.rgb) for shot in pair)
        for feature in old:
            yield view, feature, old[feature], new[feature]


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('route', choices=('mapped', 'original'))
    parser.add_argument('before', type=Path)
    parser.add_argument('after', type=Path)
    args = parser.parse_args()
    print('View               Feature               Before    After    Delta')
    for view, name, a, b in compare(args.route, args.before, args.after):
        print(f'{view:18} {name:20} {a:8.2f} {b:8.2f} {b - a:+8.2f}')
