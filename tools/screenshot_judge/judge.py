"""Screenshot judge: scores build screenshots on lighting, shadow contact and texture detail.

It reads the folders that builds write (docs/reports/clips on lenovo/results, or one run's own pictures), then

  * scores every screenshot,
  * compares the same shot from one build to the next and lists what got worse, and
  * for each asset swap (the old shape and the new model, from one player and one camera) scores the part of the
    picture that changed, and says whether the new model WINS, LOSES, is MIXED or is a TIE.

With --apply, a swap that loses is switched off if it's on, and the newest verdict on each model goes into judged.json.
The night shift won't switch that model on again until a newer pair of pictures does better. The judge never switches
anything on: that takes a blind vote.

    python3 tools/screenshot_judge/judge.py <folder> [--out report.md] [--json scores.json] [--apply]

Needs Python 3.10+, NumPy and Pillow. looks.py explains the three scores, views.py finds the cameras.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import looks
import views
from renders import changed, compare, score  # noqa: F401  the helmet and house workshops call these

ROOT = Path(__file__).resolve().parents[2]
JUDGED = ROOT / 'tools/screenshot_judge/judged.json'
GAME = 'assets/game/night-shift'
MARGIN = 10             # points; anything closer is a tie
LOST = 20               # what got worse has to outweigh what got better by this much, so a smooth new surface alone can't lose
NOISE = 8               # levels out of 255; anything closer is the same color
SAME, OTHER = .002, .9  # less change than this is the same picture, more is another view or moment
STAYED = .68            # outlines in the same place from one build to the next, or the camera moved
MOVED = 'it shows another view or moment'
NAMES = {'lighting': 'lighting', 'shadowContact': 'shadow contact', 'texture': 'texture'}
RECORDS = ('first-contact.json', 'slot-review.json', 'street-review.json', 'report.json')


class Shot:
    def __init__(self, path: Path):
        with Image.open(path) as picture:
            self.size = picture.size[::-1]
        self.rgb = looks.load(path)
        self.y = looks.light(self.rgb)
        self.l = looks.lightness(self.y)
        self.all = np.ones(self.y.shape, bool)


def difference(a: Shot, b: Shot) -> tuple[np.ndarray | None, str]:
    """The part that changed, or why the two can't be compared."""
    if a.size != b.size:
        return None, 'the pictures have different sizes'
    area = np.abs(a.rgb.astype(int) - b.rgb).max(2) > NOISE
    if area.mean() < SAME:
        return None, 'the pictures are the same'
    if area.mean() > OTHER:
        return None, MOVED
    return area, ''


def verdict(was: dict, now: dict) -> dict:
    by, gain, loss = {}, 0., 0.
    for name in NAMES:
        if was[name] is None or now[name] is None:
            by[name] = 'not measured'
            continue
        step = now[name] - was[name]
        by[name] = 'better' if step > MARGIN else 'worse' if step < -MARGIN else 'same'
        gain += step if step > MARGIN else 0
        loss -= step if step < -MARGIN else 0
    word = 'LOSES' if loss - gain > LOST else 'MIXED' if loss else 'WINS' if gain else 'TIE'
    result = {'verdict': word, 'by': by, 'was': was, 'now': now}
    if all(v == 'not measured' for v in by.values()):
        result.update(verdict='NOT COMPARED', why='too little of the picture changed to score')
    return result


def judge_swap(slot: str, original: Path, candidate: Path) -> dict:
    """The old shape and the new model, from the same player and camera."""
    a, b = Shot(original), Shot(candidate)
    area, why = difference(a, b)
    if area is None:
        return {'verdict': 'NOT COMPARED', 'why': why}
    view = views.view(slot)
    space = bool(view and view.space)
    # Light and texture are the model's own. The floor counts once, as shadow contact, and a car passing behind not at all.
    own = area & looks.model(view, a.size, area.shape[0]) if view and view.boxes else area

    def scores(shot: Shot) -> dict:
        return {'lighting': looks.lighting(shot.l, own, space),
                'shadowContact': looks.contact(shot.y, view, shot.size) if view and view.boxes else None,
                'texture': looks.texture(shot.l, own, space)}

    result = verdict(scores(a), scores(b))
    if looks.pink(b.rgb, own) and not looks.pink(a.rgb, own):
        result.update(verdict='LOSES', why='part of the new model has no material')
    return {**result, 'changed': round(float(area.mean()), 4)}


def judge_builds(old: Path, new: Path) -> dict:
    """The same shot in two builds. Nobody recorded what stands where, so only edges that both have are compared."""
    a, b = Shot(old), Shot(new)
    area, why = difference(a, b)
    if area is not None and looks.same_view(a.l, b.l) < STAYED:
        area, why = None, MOVED
    if area is None:
        return {'verdict': 'NOT COMPARED', 'why': why}
    area = looks.box(area.astype(np.float32), 2, 2) > .5    # not the hairlines that a moment's difference moves
    near = looks.box(area.astype(np.float32), 20, 20) > .02
    places = looks.shared_feet(a.l, b.l, near)
    was, now = ({'lighting': looks.lighting(s.l, area), 'shadowContact': looks.contact_by_eye(s.y, None, places),
                 'texture': looks.texture(s.l, area)} for s in (a, b))
    return {**verdict(was, now), 'changed': round(float(area.mean()), 4)}


def whole(path: Path) -> dict:
    s = Shot(path)
    return {'lighting': looks.lighting(s.l, s.all), 'shadowContact': looks.contact_by_eye(s.y, s.all),
            'texture': looks.texture(s.l, s.all)}


# ---------------------------------------------------------------- what the builds left behind


def builds(folder: Path) -> list[dict]:
    """Every record of screenshots in the folder or one level down, oldest first."""
    found = []
    for path in sorted(p for name in RECORDS for p in (*folder.glob(name), *folder.glob('*/' + name))):
        try:
            data = json.loads(path.read_text(encoding='utf-8'))
            stamp = data.get('build') or data    # a browser run's own report keeps its stamp one level down
            build = {'dir': path.parent, 'word': stamp['codeWord'], 'commit': stamp['commit'], 'madeAt': data['madeAt'],
                     'engine': data.get('engine') or 'Unity WebGL', 'shots': data.get('screenshots', []), 'pairs': []}
            for pair in data.get('comparisons') or ():
                slot = pair['slot'] if '.' in pair['slot'] else 'home.' + pair['slot']
                build['pairs'].append((slot, pair.get('original') or pair['v0'], pair.get('candidate') or pair['v1']))
        except (OSError, ValueError, KeyError, TypeError, AttributeError) as error:
            print(f'Skipped {path}: {type(error).__name__} {error}', file=sys.stderr)
            continue
        paired = {name for _, *both in build['pairs'] for name in both}
        build['shots'] = [name for name in build['shots'] if name not in paired]
        if build['shots'] or build['pairs']:
            found.append(build)
    return sorted(found, key=lambda b: b['madeAt'])


def shot_name(file: str, word: str) -> str:
    """COMET-Unity-WebGL-880decf90008-arrival.png -> arrival"""
    parts = Path(file).stem.split('-')
    return '-'.join(parts[4:]) if len(parts) > 4 and parts[0] == word else Path(file).stem


def judge(folder: Path) -> dict:
    result = {'builds': [], 'changes': [], 'swaps': []}
    before: dict[tuple, tuple[str, Path]] = {}
    for b in builds(folder):
        about = {'build': b['word'], 'engine': b['engine'], 'commit': b['commit'][:12], 'madeAt': b['madeAt']}
        shots = {shot_name(name, b['word']): b['dir'] / name for name in b['shots'] if (b['dir'] / name).is_file()}
        if shots:
            result['builds'].append({**about, 'shots': {name: whole(path) for name, path in shots.items()}})
        for name, path in shots.items():
            key = (b['engine'], name)
            if key in before:
                result['changes'].append({'shot': name, 'engine': b['engine'], 'from': before[key][0], 'to': b['word'],
                                          **judge_builds(before[key][1], path)})
            before[key] = (b['word'], path)
        for slot, original, candidate in b['pairs']:
            a, c = b['dir'] / original, b['dir'] / candidate
            missing = [p.name for p in (a, c) if not p.is_file()]
            result['swaps'].append({'slot': slot, **about, **(
                {'verdict': 'NOT COMPARED', 'why': 'missing ' + ' and '.join(missing)} if missing
                else judge_swap(slot, a, c))})
    return result


# ---------------------------------------------------------------- switching off


def model_stamp(card: bytes) -> str:
    """One fingerprint for a model and all its files. The blind votes are pinned to the same one."""
    return hashlib.sha256(json.dumps(json.loads(card), sort_keys=True).encode()).hexdigest()


def card(slot: str) -> str:
    return f"{GAME}/v1/{views.BRIEFS[slot]['id']}/license.json"


def model_here(slot: str) -> str:
    return model_stamp((ROOT / card(slot)).read_bytes())


def model_in(slot: str, commit: str) -> str | None:
    """The model that build had, or None if this copy of the repository doesn't have that commit."""
    shown = subprocess.run(['git', '-C', str(ROOT), 'show', f'{commit}:{card(slot)}'], capture_output=True)
    return model_stamp(shown.stdout) if shown.returncode == 0 else None


def is_on(slot: str) -> bool:
    for path in sorted((ROOT / GAME).glob('*.json')):
        data = json.loads(path.read_text(encoding='utf-8'))
        for row in data.get('slots', []):
            if row['name'] == slot:
                return bool(data['enabled'] and row['version'])
    return False


def settle(result: dict, apply: bool) -> list[dict]:
    """Acts on the newest verdict for each slot. Only a pair of pictures of the model that's here now counts."""
    newest = {s['slot']: s for s in result['swaps'] if s['verdict'] != 'NOT COMPARED' and s['slot'] in views.BRIEFS}
    record = json.loads(JUDGED.read_text(encoding='utf-8')) if JUDGED.exists() else {}
    actions = []
    for slot, s in newest.items():
        model = model_in(slot, s['commit'])
        if model is None:
            actions.append({'slot': slot, 'done': False, 'action': f"left alone: this copy of the repository doesn't have {s['commit']}, "
                            'so it can\'t tell which model was photographed'})
            continue
        if record.get(slot, {}).get('madeAt', '') <= s['madeAt']:
            record[slot] = {'verdict': s['verdict'], 'model': model,
                            **{k: s[k] for k in ('build', 'engine', 'commit', 'madeAt', 'was', 'now')},
                            **({'why': s['why']} if 'why' in s else {})}
        if record[slot]['verdict'] != 'LOSES':
            continue
        if not is_on(slot):
            action, done = 'already off', True
        elif record[slot]['model'] != model_here(slot):
            action, done = 'left on: the model has changed since that build, so it needs new pictures', False
        elif not apply:
            action, done = 'would be switched off (run again with --apply)', False
        else:
            run = subprocess.run([sys.executable, str(ROOT / 'tools/night_shift/shift.py'), 'undo', slot], capture_output=True, text=True)
            done = run.returncode == 0 and not is_on(slot)
            action = 'switched off' if done else 'COULD NOT BE SWITCHED OFF: ' + (run.stderr.strip()[-200:] or 'it is still on')
        actions.append({'slot': slot, 'done': done, 'action': action})
    if apply:
        JUDGED.write_text(json.dumps(dict(sorted(record.items())), indent=2) + '\n', encoding='utf-8')
    return actions


# ---------------------------------------------------------------- report


def number(x) -> str:
    return '–' if x is None else f'{x:.0f}'


def step(s: dict, name: str) -> str:
    return f"{number(s['was'][name])} → {number(s['now'][name])}" if 'was' in s else '–'


def report(result: dict, actions: list[dict]) -> str:
    lines = ['# Screenshot judge', '',
             'Each score runs from 0 to 100. **Lighting** is how much can be seen, neither lost in the dark nor burnt white. '
             '**Shadow contact** is how much darker the floor is at the foot of a model than a step away. **Texture** is how much shows '
             'detail, not one flat color. A dash means it couldn\'t be measured.', '']
    if result['swaps']:
        lines += ['## Asset swaps', '', 'The old shape against the new model, only where the picture changed.', '',
                  '| Build | Model | Verdict | Lighting | Shadow contact | Texture |', '| --- | --- | --- | --- | --- | --- |']
        lines += [f"| {s['build']} | {s['slot']} | **{s['verdict']}**{': ' + s['why'] if 'why' in s else ''} | "
                  + ' | '.join(step(s, name) for name in NAMES) + ' |' for s in result['swaps']]
        lines.append('')
    if actions:
        lines += ['## Losing models', ''] + [f"- {a['slot']}: {a['action']}." for a in actions] + ['']
    lines += ['## What got worse from one build to the next', '',
              'For a look, never for a switch. A new model can hide something with more detail behind it.', '']
    worse = [c for c in result['changes'] if c['verdict'] != 'NOT COMPARED' and 'worse' in c['by'].values()]
    lines += [f"- {c['shot']}, {c['from']} to {c['to']}: "
              + ', '.join(f'{label} {step(c, name)}' for name, label in NAMES.items() if c['by'][name] == 'worse')
              for c in worse] or ['- Nothing.']
    other = [c for c in result['changes'] if c.get('why') == MOVED]
    if other:
        lines += ['', 'Not compared, because it shows another view or moment: ' + ', '.join(f"{c['shot']} ({c['from']} to {c['to']})" for c in other) + '.']
    lines += ['', '## Every screenshot', '', 'Here shadow contact is a guess, since nobody recorded where things stand.', '']
    for b in result['builds']:
        lines += [f"### {b['build']} · {b['engine']} · {b['commit']} · {b['madeAt'][:10]}", '',
                  '| Shot | Lighting | Shadow contact | Texture |', '| --- | --- | --- | --- |']
        lines += [f'| {name} | ' + ' | '.join(number(s[k]) for k in NAMES) + ' |' for name, s in b['shots'].items()] + ['']
    return '\n'.join(lines).rstrip() + '\n'


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    ap.add_argument('folder', type=Path, help='docs/reports/clips from lenovo/results, or the pictures of one run')
    ap.add_argument('--out', type=Path, help='write the report here')
    ap.add_argument('--json', type=Path, help='write every number here')
    ap.add_argument('--apply', action='store_true', help='switch off a model that loses and keep the verdicts in judged.json')
    args = ap.parse_args(argv)
    result = judge(args.folder)
    if not result['builds'] and not result['swaps']:
        print(f'No build screenshots under {args.folder}', file=sys.stderr)
        return 1
    actions = settle(result, args.apply)
    text = report(result, actions)
    for path, content in ((args.out, text), (args.json, json.dumps({**result, 'actions': actions}, indent=1) + '\n')):
        if path:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding='utf-8')
    print(text)
    return 2 if any(a['action'].startswith('COULD NOT') for a in actions) else 0


if __name__ == '__main__':
    sys.exit(main())
