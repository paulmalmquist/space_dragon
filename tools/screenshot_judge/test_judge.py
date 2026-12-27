"""Checks that each score moves the right way on pictures where the answer is known.

    python3 tools/screenshot_judge/test_judge.py -v
"""
import json
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import judge  # noqa: E402

W, H = 320, 240
rng = np.random.default_rng(7)


def floor(level=0.45, grain=0.04):
    img = np.full((H, W), level, np.float32)
    return img + rng.normal(0, grain, (H, W)).astype(np.float32) * level


def box(img, top=60, bottom=150, left=100, right=220, level=0.8, shadow=None):
    img = img.copy()
    if shadow is not None:  # the floor goes darker under the edge, fading over 14 px
        for i in range(14):
            img[bottom + i, left:right] *= shadow + (1 - shadow) * i / 14
    img[top:bottom, left:right] = level + rng.normal(0, .03, (bottom - top, right - left))
    return img


def save(folder: Path, name: str, y: np.ndarray) -> str:
    rgb = np.clip(np.repeat(y[..., None], 3, 2), 0, 1)
    # Pad the bottom for the caption strip the judge cuts off.
    rows = next(n for n in range(1, 40) if max(1, round((y.shape[0] + n) * judge.CAPTION_ROWS)) == n)
    pad = np.zeros((rows, W, 3), np.float32)
    Image.fromarray((np.vstack([rgb, pad]) * 255).astype(np.uint8)).save(folder / name)
    return name


def scores(y):
    with tempfile.TemporaryDirectory() as d:
        return judge.score(Path(d) / save(Path(d), 'x.png', y))


class Scores(unittest.TestCase):
    def test_a_grounded_box_beats_a_floating_one(self):
        grounded = scores(box(floor(), shadow=0.45))['shadowContact']['score']
        floating = scores(box(floor()))['shadowContact']['score']
        self.assertGreater(grounded, 80)
        self.assertLess(floating, 40)

    def test_detail_beats_a_bald_surface(self):
        detailed = scores(floor(grain=0.15))['texture']['score']
        bald = scores(floor(grain=0.0))['texture']['score']
        self.assertGreater(detailed, bald + 30)

    def test_burnt_out_and_murky_frames_lose_on_lighting(self):
        good = np.clip(floor(0.45, 0.04) + np.linspace(-.3, .4, W)[None, :], 0, 1)
        good = box(good, level=0.75)
        burnt = np.clip(good * 3, 0, 1)
        murky = good * 0.03
        g, b, m = (scores(x)['lighting']['score'] for x in (good, burnt, murky))
        self.assertGreater(g, b + 10)
        self.assertGreater(g, m + 10)

    def test_too_little_lit_surface_is_unmeasured_not_zero(self):
        self.assertIsNone(scores(np.zeros((H, W), np.float32))['texture']['score'])


class Swaps(unittest.TestCase):
    def folder(self, original, candidate, word='TEST'):
        d = Path(tempfile.mkdtemp())
        b = d / f'2026-12-27T00-00-00-000Z-{word}-Unity-WebGL-000000000000-first-contact'
        b.mkdir()
        a = save(b, f'{word}-Unity-WebGL-000000000000-home.sofa.v0.png', original)
        c = save(b, f'{word}-Unity-WebGL-000000000000-home.sofa.v1.png', candidate)
        h = save(b, f'{word}-Unity-WebGL-000000000000-home.png', original)
        (b / 'first-contact.json').write_text(json.dumps({
            'madeAt': '2026-12-27T00:00:00Z', 'codeWord': word, 'commit': '0' * 40, 'screenshots': [h],
            'comparisons': [{'slot': 'sofa', 'original': a, 'candidate': c}]}))
        return d

    def test_a_floating_bald_swap_loses_and_would_be_switched_off_only_if_on(self):
        good = box(floor(), shadow=0.45)
        bad = box(floor(), level=0.8)
        bad[60:150, 100:220] = 0.8  # one flat colour
        result = judge.judge(self.folder(good, bad))
        swap = result['swaps'][0]
        self.assertEqual(swap['verdict'], 'LOSES', swap['by'])
        self.assertIn('shadowContact', swap['worse'])
        actions = judge.switch_off(result, apply=False)
        self.assertEqual(actions, [{'slot': 'home.sofa', 'action': 'already off'}])

    def test_the_same_picture_is_a_tie(self):
        y = box(floor(), shadow=0.45)
        y2 = y.copy()
        y2[60:150, 100:220] += 0.05  # changed enough to be a swap, not enough to matter
        self.assertEqual(judge.judge(self.folder(y, y2))['swaps'][0]['verdict'], 'TIE')

    def test_a_win_never_turns_anything_on(self):
        result = judge.judge(self.folder(box(floor()), box(floor(), shadow=0.45)))
        self.assertEqual(result['swaps'][0]['verdict'], 'WINS')
        self.assertEqual(judge.switch_off(result, apply=True), [])

    def test_shot_names_line_up_across_builds(self):
        self.assertEqual(judge.shot_name('COMET-Unity-WebGL-880decf90008-home-map-linked.png', 'COMET'), 'home-map-linked')


if __name__ == '__main__':
    unittest.main()
