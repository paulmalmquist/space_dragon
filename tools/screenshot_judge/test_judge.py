"""Checks the judge on pictures where the right answer is known.

voted/ holds the eight pairs from real builds that two blind sessions voted on: sofa, TV, desk and shelves from the AURORA
web build, the cars and the fighter from the BEACON Windows build. Everything the judge doesn't read is blacked out.

    python3 tools/screenshot_judge/test_judge.py -v
"""
import contextlib
import io
import json
import shutil
import subprocess
import sys
import tempfile
import unittest
from functools import lru_cache
from pathlib import Path
from unittest.mock import patch

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import judge  # noqa: E402
import looks  # noqa: E402
import town_visibility  # noqa: E402
import views  # noqa: E402

REPORTS = judge.ROOT / 'docs/reports'
VOTES = {}
for file in ('2026-12-27-first-contact-webgl/furniture-review.json', '2026-12-27-beacon/vehicle-review.json'):
    VOTES.update({slot: won for slot, (won, _) in json.loads((REPORTS / file).read_text(encoding='utf-8'))['decisions'].items()})


def pair(slot):
    return [HERE / 'voted' / f'{slot}.v{i}.webp' for i in (0, 1)]


def pixels(path):
    with Image.open(path) as picture:
        return np.asarray(picture.convert('RGB')).copy()


def color(y):
    """Luminance back to a gray level."""
    return 255 * np.where(y <= .0031308, 12.92 * y, 1.055 * np.maximum(y, 0) ** (1 / 2.4) - .055)


class Folder(unittest.TestCase):
    def setUp(self):
        room = tempfile.TemporaryDirectory()
        self.addCleanup(room.cleanup)
        self.dir = Path(room.name)

    def save(self, rgb, name='x.png'):
        Image.fromarray(np.clip(np.round(rgb), 0, 255).astype(np.uint8)).save(self.dir / name, compress_level=1)
        return self.dir / name


class Votes(unittest.TestCase):
    def test_it_agrees_with_every_blind_vote(self):
        self.assertEqual(len(VOTES), 8)
        for slot, won in VOTES.items():
            with self.subTest(slot):
                result = judge.judge_swap(slot, *pair(slot))
                self.assertIn(result['verdict'], ('WINS', 'TIE') if won else ('LOSES',), result)


class Damage(Folder):
    """Spoil the new model in a real picture. The score that should notice has to fall."""

    @staticmethod
    @lru_cache(None)
    def new_model(slot):
        """The new model's own pixels, its camera and the picture's size."""
        shots = [judge.Shot(p) for p in pair(slot)]
        area = looks.box(judge.difference(*shots)[0].astype(np.float32), 8, 8) > .3
        view, size = views.view(slot), shots[1].size
        return area & looks.model(view, size, area.shape[0]) if view.boxes else area, view, size

    def spoil(self, slot, how):
        area, view, size = self.new_model(slot)
        rgb = pixels(pair(slot)[1]).astype(np.float32)
        how(rgb[:area.shape[0]], area, view, size)
        return judge.judge_swap(slot, pair(slot)[1], self.save(rgb))

    def each(self, how, score, slots=VOTES, least=20):
        for slot in slots:
            with self.subTest(slot):
                result = self.spoil(slot, how)
                self.assertGreater(result['was'][score] - result['now'][score], least, result)
                self.assertEqual(result['verdict'], 'LOSES', result)

    def test_a_model_left_in_the_dark(self):
        def dark(rgb, area, *_):
            rgb[area] = color(looks.CURVE[rgb.astype(np.uint8)] * .06)[area]
        self.each(dark, 'lighting', [s for s in VOTES if s != 'dogfight.fighter'])
        self.each(dark, 'texture', ['dogfight.fighter'])    # space is meant to be dark, but then nothing shows on the hull

    def test_a_burnt_out_model(self):
        self.each(lambda rgb, area, *_: rgb.__setitem__(area, 252), 'lighting')

    def test_a_blurred_model(self):
        def soft(rgb, area, *_):
            rgb[area] = np.stack([looks.box(rgb[..., i], 6, 6) for i in range(3)], -1)[area]
        # Blurring the shelves also spreads their light into the gaps, so that pair only has to stop winning.
        self.each(soft, 'texture', [s for s in VOTES if s != 'home.shelves'])
        self.assertEqual(self.spoil('home.shelves', soft)['verdict'], 'MIXED')

    def test_a_model_without_a_shadow_at_its_foot(self):
        def float_up(rgb, area, view, size):
            for near, far in looks.rings(view, size, rgb.shape[0]):
                if near.any() and far.any():
                    rgb[near] = np.median(rgb[far], 0)
        self.each(float_up, 'shadowContact', ['home.sofa', 'home.desk', 'traffic.sedan', 'traffic.suv', 'traffic.van'], 40)

    def test_a_missing_material(self):
        def pink(rgb, area, *_):
            some = max(.03 * area.sum(), .004 * area.size)
            rgb[area & (np.cumsum(area).reshape(area.shape) <= some)] = (255, 0, 255)
        for slot in VOTES:
            with self.subTest(slot):
                self.assertEqual(self.spoil(slot, pink)['why'], 'part of the new model has no material')


class NoVerdict(Folder):
    def test_the_same_picture(self):
        for slot in VOTES:
            path = pair(slot)[0]
            self.assertEqual(judge.judge_swap(slot, path, path)['verdict'], 'NOT COMPARED')

    def test_another_size_or_another_view(self):
        sofa, desk = pixels(pair('home.sofa')[0]), pixels(pair('home.desk')[0])
        small = self.save(sofa[::2, ::2], 'small.png')
        self.assertIn('sizes', judge.judge_swap('home.sofa', pair('home.sofa')[0], small)['why'])
        noise = np.random.default_rng(7).integers(0, 256, sofa.shape)
        self.assertEqual(judge.judge_swap('home.sofa', pair('home.sofa')[0], self.save(noise))['why'], judge.MOVED)
        self.assertEqual(judge.judge_builds(pair('home.sofa')[0], self.save(desk))['why'], judge.MOVED)

    def test_a_change_too_small_to_score(self):
        rgb = pixels(pair('dogfight.fighter')[0])
        rgb[200:240, 300:340] = 200
        self.assertIn('too little', judge.judge_swap('dogfight.fighter', pair('dogfight.fighter')[0], self.save(rgb))['why'])


class Builds(Folder):
    def test_darker_light_is_listed_and_the_moment_is_not(self):
        path = pair('traffic.van')[1]
        rgb = pixels(path)
        dark = color(looks.CURVE[rgb] * .05)
        self.assertEqual(judge.judge_builds(path, self.save(dark))['by']['lighting'], 'worse')
        later = rgb.copy()
        later[1:] = np.where((np.arange(rgb.shape[1]) % 50 == 0)[:, None], rgb[:-1], rgb[1:])    # hairlines
        self.assertNotIn('worse', judge.judge_builds(path, self.save(later)).get('by', {}).values())


class TownVisibility(unittest.TestCase):
    def test_lane_and_signal_contrast_use_opposite_polarities(self):
        road = np.full((768, 1366, 3), 100, dtype=np.uint8)
        road[136:168, 686:700] = 15  # mapped signal housing
        road[446, 555:646] = 190
        road[473, 816:862] = 55
        road[462:466, 882:886] = 115  # glare in the shadow
        result = town_visibility.gaps('mapped', '03-signal', road)
        self.assertAlmostEqual(result['White dash'], 90)
        self.assertAlmostEqual(result['Signal arm shadow'], 45)
        self.assertAlmostEqual(result['Pole shadow'], -15)
        with self.assertRaisesRegex(ValueError, 'original signal'):
            town_visibility.gaps('original', '03-signal', road)

    def test_missing_car_cannot_be_scored_as_a_contact_shadow(self):
        road = np.full((768, 1366, 3), 100, dtype=np.uint8)
        with self.assertRaisesRegex(ValueError, 'rear lights'):
            town_visibility.gaps('mapped', '08-le-chalet-road', road)
        for x in (669, 782):
            road[428:434, x-3:x+4] = [100, 20, 10]
        road[478:484, 685:766] = 65
        self.assertAlmostEqual(town_visibility.gaps('mapped', '08-le-chalet-road', road)['Under rear axle'], 35)


class Cameras(unittest.TestCase):
    def test_every_model_has_a_camera_that_shows_all_of_it(self):
        for slot, brief in views.BRIEFS.items():
            with self.subTest(slot):
                view, (width, depth, height) = views.view(slot), brief['size']
                self.assertEqual(view.space, slot == 'dogfight.fighter')
                if brief.get('list') != 'street':
                    continue
                corners = [(x * width / 2, y * height, z * depth / 2) for x in (-1, 1) for y in (0, 1) for z in (-1, 1)]
                at = view.pixel(corners, (540, 960))
                self.assertTrue(((at > 8) & (at < (952, 515))).all(), at)

    def test_a_shadow_at_the_foot_shows_wherever_the_camera_is_close_enough(self):
        size, rows = (540, 960), 521
        for slot, clear in (('street.mailbox', True), ('street.bin', True), ('street.fence', True),
                            ('street.pole', False), ('garden.fence', True)):
            with self.subTest(slot):
                view = views.view(slot)
                floor = np.full((rows, 960), .3, np.float32)
                shaded = floor.copy()
                for near, _ in looks.rings(view, size, rows):
                    shaded[near] = .1
                before, after = (looks.contact(y, view, size) for y in (floor, shaded))
                self.assertEqual((before, after) if clear else before, (0, 66.7) if clear else None)

    def test_moved_code_is_noticed(self):
        with patch.object(views, 'CODE', HERE), self.assertRaises(OSError):
            views.find('x', 'NightShift/SlotPhoto.cs')
        with self.assertRaisesRegex(LookupError, 'no longer has'):
            views.find('no such line', 'NightShift/SlotPhoto.cs')


class SwitchingOff(Folder):
    """The whole way, in a small copy of the repository where the losing desk and the mailbox are both on."""

    def setUp(self):
        super().setUp()
        self.repo = self.dir / 'repo'
        report = 'docs/reports/2026-12-27-street-props'
        for path in ('tools/night_shift', 'assets/source/night-shift/v1', f'{judge.GAME}/v1/desk', f'{judge.GAME}/v1/mailbox', f'{report}/views/mailbox'):
            shutil.copytree(judge.ROOT / path, self.repo / path)
        shutil.copytree(HERE, self.repo / 'tools/screenshot_judge', ignore=shutil.ignore_patterns('voted', 'judged.json'))
        code = views.CODE.relative_to(judge.ROOT)
        for path in (f'{report}/votes.json', *(code / name for name in ('ContactHome.Furniture.cs', 'FirstContactExperience.cs',
                                                                      'NightShift/SlotPhoto.cs'))):
            (self.repo / path).parent.mkdir(parents=True, exist_ok=True)
            shutil.copy(judge.ROOT / path, self.repo / path)
        self.lists = {}
        for file, slot in (('slots.json', 'home.desk'), ('street.json', 'street.mailbox')):
            self.lists[slot] = self.repo / judge.GAME / file
            rows = json.loads((judge.ROOT / judge.GAME / file).read_text(encoding='utf-8'))
            rows['enabled'] = True
            next(row for row in rows['slots'] if row['name'] == slot).update(version=1, previous=0)
            self.lists[slot].write_text(json.dumps(rows), encoding='utf-8')
        self.git('init', '-q')
        self.git('add', '-A')
        self.git('-c', 'user.name=judge', '-c', 'user.email=judge@example.invalid', 'commit', '-qm', 'A build')
        self.commit = self.git('rev-parse', 'HEAD').strip()
        self.clips = self.dir / 'clips'

    def git(self, *args):
        return subprocess.run(['git', '-C', str(self.repo), *args], check=True, capture_output=True, text=True).stdout

    def build(self, slot='desk', swap=False, made='2026-12-28T00:00:00.000Z', commit=None):
        """What a browser run leaves behind: its own report, with the stamp one level down."""
        folder = self.clips / made[:10]
        folder.mkdir(parents=True)
        names = [f'home.{slot}.v{i}.png' for i in (0, 1)]
        for name, path in zip(names, reversed(pair('home.' + slot)) if swap else pair('home.' + slot)):
            self.save(pixels(path)).rename(folder / name)
        (folder / 'report.json').write_text(json.dumps({
            'build': {'codeWord': 'TESTING', 'commit': commit or self.commit}, 'madeAt': made, 'screenshots': names,
            'comparisons': [{'slot': slot, 'v0': names[0], 'v1': names[1]}]}), encoding='utf-8')

    def run_judge(self, *options):
        run = subprocess.run([sys.executable, str(self.repo / 'tools/screenshot_judge/judge.py'), str(self.clips), *options],
                             capture_output=True, text=True)
        self.assertEqual(run.returncode, 0, run.stderr)
        return run.stdout

    def version(self, slot='home.desk'):
        return next(row for row in json.loads(self.lists[slot].read_text(encoding='utf-8'))['slots'] if row['name'] == slot)['version']

    def test_a_losing_model_is_switched_off_and_remembered(self):
        self.build()
        self.assertIn('would be switched off', self.run_judge())
        self.assertEqual(self.version(), 1)
        self.assertIn('home.desk: switched off.', self.run_judge('--apply'))
        self.assertEqual(self.version(), 0)
        kept = json.loads((self.repo / 'tools/screenshot_judge/judged.json').read_text(encoding='utf-8'))['home.desk']
        self.assertEqual((kept['verdict'], kept['build'], kept['model']), ('LOSES', 'TESTING', judge.model_here('home.desk')))
        # A newer pair of the same model that wins clears its name, but never switches it on.
        self.build(swap=True, made='2026-12-29T00:00:00.000Z')
        self.assertNotIn('Losing models', self.run_judge('--apply'))
        self.assertEqual(self.version(), 0)

    def test_a_street_prop_that_loses_stays_off_whatever_its_vote_said(self):
        """Its pictures come from the Windows player: here a mailbox that came out black."""
        self.clips.mkdir()
        shape = np.zeros((540, 960), bool)
        shape[:521] = looks.model(views.view('street.mailbox'), (540, 960), 521)
        old = np.repeat(np.random.default_rng(3).integers(90, 170, (540, 960, 1)), 3, 2)
        names = [f'street.mailbox.v{i}.png' for i in (0, 1)]
        for name, rgb in zip(names, (old, np.where(shape[..., None], 6, old))):
            self.save(rgb).rename(self.clips / name)
        (self.clips / 'street-review.json').write_text(json.dumps({
            'codeWord': 'TESTING', 'commit': self.commit, 'madeAt': '2026-12-28T00:00:00.000Z', 'engine': 'Unity Windows',
            'comparisons': [{'slot': 'street.mailbox', 'original': names[0], 'candidate': names[1]}]}), encoding='utf-8')
        self.assertIn('street.mailbox: switched off.', self.run_judge('--apply'))
        self.assertEqual((self.version('street.mailbox'), self.version()), (0, 1))
        again = subprocess.run([sys.executable, str(self.repo / 'tools/night_shift/shift.py'), 'on', 'street.mailbox'],
                               capture_output=True, text=True)
        self.assertIn('scored worse than the old shape in a real build', again.stderr)
        self.assertEqual(self.version('street.mailbox'), 0)

    def test_a_model_that_changed_since_stays_on_until_it_has_new_pictures(self):
        self.build()
        card = self.repo / judge.GAME / 'v1/desk/license.json'
        card.write_text(json.dumps({**json.loads(card.read_text(encoding='utf-8')), 'note': 'rebuilt'}), encoding='utf-8')
        self.assertIn('needs new pictures', self.run_judge('--apply'))
        self.assertEqual(self.version(), 1)

    def test_a_build_nobody_can_look_up_switches_nothing(self):
        self.build(commit='0' * 40)
        self.assertIn('left alone', self.run_judge('--apply'))
        self.assertEqual(self.version(), 1)


class Records(Folder):
    def test_published_and_raw_builds_read_the_same(self):
        for name, stamp in (('slot-review.json', {'codeWord': 'BEACON', 'commit': 'a' * 40, 'engine': 'Unity Windows'}),
                            ('report.json', {'build': {'codeWord': 'BEACON', 'commit': 'a' * 40}})):
            (self.dir / name[:4]).mkdir()
            (self.dir / name[:4] / name).write_text(json.dumps({
                **stamp, 'madeAt': '2026-12-27T07:12:26.737Z', 'screenshots': ['home.png', 'a.png'],
                'comparisons': [{'slot': 'traffic.van', 'original': 'a.png', 'candidate': 'b.png'}]}), encoding='utf-8')
        (self.dir / 'broken').mkdir()
        (self.dir / 'broken/report.json').write_text('{ not json', encoding='utf-8')
        with contextlib.redirect_stderr(io.StringIO()) as said:
            found = judge.builds(self.dir)
        self.assertIn('Skipped', said.getvalue())
        self.assertEqual([(b['word'], b['shots'], b['pairs']) for b in found],
                         [('BEACON', ['home.png'], [('traffic.van', 'a.png', 'b.png')])] * 2)

    def test_shot_names_line_up_across_builds(self):
        self.assertEqual(judge.shot_name('COMET-Unity-WebGL-880decf90008-home-map-linked.png', 'COMET'), 'home-map-linked')

    def test_the_workshops_keep_the_measures_their_floors_were_set_with(self):
        import renders
        self.assertIs(judge.score, renders.score)
        self.assertIs(judge.changed, renders.changed)
        self.assertIs(judge.compare, renders.compare)

    def test_a_model_has_the_fingerprint_its_votes_are_pinned_to(self):
        votes = json.loads((REPORTS / '2026-12-27-street-props/votes.json').read_text(encoding='utf-8'))
        for slot, stamp in votes['assets'].items():
            if slot in views.BRIEFS:
                self.assertEqual(judge.model_here(slot), stamp)


if __name__ == '__main__':
    unittest.main()
