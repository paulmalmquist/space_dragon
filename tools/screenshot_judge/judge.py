"""Screenshot judge: scores build screenshots on lighting, shadow contact and texture detail.

It reads the folders a cloud or Lenovo build writes under docs/reports/clips (each holds a
first-contact.json with its screenshots and any original/candidate pairs), then

  * scores every screenshot 0-100 on three things,
  * compares the same shot across builds, oldest first, and flags a drop,
  * for each asset swap pair (slot.v0 beside slot.v1, same camera) scores only the part of the
    picture that changed, and says whether the new model WINS, LOSES or is MIXED.

The judge can only switch a swap off, never on: a LOSE on a slot that is on runs
`shift.py undo <slot>` when --apply is given. Turning a model on still needs its blind vote.
These are pixel measures, not taste. They catch the things they name (a floating model with no
shadow under it, a burnt-out or murky frame, a flat untextured surface) and nothing else.

    python3 tools/screenshot_judge/judge.py <clips-folder> [--out report.md] [--json out.json] [--apply]

Needs Python 3.10+, NumPy and Pillow.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
MARGIN = 5.0          # points on a 0-100 scale; smaller differences are a tie
CAPTION_ROWS = 0.035  # the build stamp along the bottom edge is ignored

# ---------------------------------------------------------------- pixels


def load(path: Path) -> np.ndarray:
    """Linear-ish luminance and RGB in 0..1, with the caption strip at the bottom cut off."""
    rgb = np.asarray(Image.open(path).convert('RGB'), dtype=np.float32) / 255.0
    cut = max(1, int(round(rgb.shape[0] * CAPTION_ROWS)))
    return rgb[:-cut]


def luma(rgb: np.ndarray) -> np.ndarray:
    return rgb @ np.array([0.2126, 0.7152, 0.0722], dtype=np.float32)


def blur(img: np.ndarray, radius: int) -> np.ndarray:
    """Box blur by summed-area table; good enough for local averages."""
    if radius <= 0:
        return img
    pad = np.pad(img, radius + 1, mode='edge')
    s = pad.cumsum(0).cumsum(1)
    k = 2 * radius + 1
    out = s[k:, k:] - s[:-k, k:] - s[k:, :-k] + s[:-k, :-k]
    h, w = img.shape
    return (out / (k * k))[:h, :w]


def clamp(x: float) -> float:
    return float(max(0.0, min(100.0, x)))


# ---------------------------------------------------------------- the three scores


def lighting(y: np.ndarray, mask: np.ndarray | None = None) -> dict:
    """Good lighting: little burnt-out or crushed area, a full tonal range, and shape in the mid-tones."""
    v = y[mask] if mask is not None else y.ravel()
    clipped = float((v > 0.98).mean())
    crushed = float((v < 0.015).mean())
    lo, hi = np.percentile(v, [5, 95])
    spread = float(hi - lo)
    local = np.abs(y - blur(y, 8))
    shape = float((local[mask] if mask is not None else local).mean())
    score = 100 * min(1.0, spread / 0.55) * 0.45 + 100 * min(1.0, shape / 0.035) * 0.35 \
        + 20 * (1 - min(1.0, (clipped + crushed) / 0.25))
    return {'score': clamp(score), 'clipped': round(clipped, 4), 'crushed': round(crushed, 4),
            'range': round(spread, 3), 'midShape': round(shape, 4)}


def texture(y: np.ndarray, mask: np.ndarray | None = None) -> dict:
    """Fine detail: band-pass energy, minus the share of surfaces that are bald (one flat colour)."""
    fine = np.abs(y - blur(y, 1))
    tile = 12
    h, w = (y.shape[0] // tile) * tile, (y.shape[1] // tile) * tile
    t = fine[:h, :w].reshape(h // tile, tile, w // tile, tile).mean((1, 3))
    lit = blur(y, 6)[:h, :w].reshape(h // tile, tile, w // tile, tile).mean((1, 3))
    use = lit > 0.04  # pitch black reads as bald whatever the art is
    if mask is not None:
        m = mask[:h, :w].reshape(h // tile, tile, w // tile, tile).mean((1, 3)) > 0.5
        use &= m
    if use.sum() < 20:  # too little lit surface to say anything
        return {'score': None, 'detail': None, 'bald': None, 'tiles': int(use.sum())}
    rel = t[use] / np.maximum(lit[use], 0.04)  # detail relative to brightness, so a dark room isn't punished
    bald = float((rel < 0.012).mean())
    detail = float(np.median(rel))
    score = 100 * min(1.0, detail / 0.06) * 0.7 + 30 * (1 - bald)
    return {'score': clamp(score), 'detail': round(detail, 4), 'bald': round(bald, 3), 'tiles': int(use.sum())}


def contact(y: np.ndarray, mask: np.ndarray | None = None, limit: np.ndarray | None = None) -> dict:
    """Shadow contact: under the bottom edge of things, the floor should get darker right at the edge.

    For each column, the lowest strong horizontal edge inside the area is taken as where an object meets
    the floor (for a swap, no lower than the changed pixels reach in that column, so a rug edge below
    the model isn't mistaken for it). Floor brightness 2-10 px below it is compared with 18-40 px below. A grounded object darkens
    the near band (ratio well under 1); a floating one leaves it the same (about 1) or lighter."""
    h, w = y.shape
    gy = np.abs(np.diff(blur(y, 1), axis=0))
    rows = np.arange(h - 1)
    area = mask[:-1] if mask is not None else np.ones_like(gy, dtype=bool)
    strong = gy > 0.04
    strong = strong & np.roll(strong, 1, 1) & np.roll(strong, -1, 1) & area  # an edge, not a speck of grain
    ratios = []
    step = max(1, w // 256)
    for x in range(0, w, step):
        hits = rows[strong[:, x]]
        if limit is not None:
            if limit[x] < 0:
                continue
            hits = hits[hits <= limit[x] + 4]
        if not hits.size:
            continue
        edge = int(hits.max())
        if edge + 40 >= h:
            continue
        near = y[edge + 2: edge + 10, x].mean()
        far = y[edge + 18: edge + 40, x].mean()
        if far < 0.02:
            continue
        ratios.append(near / far)
    if len(ratios) < 8:
        return {'score': None, 'ratio': None, 'columns': len(ratios)}
    r = float(np.median(ratios))
    # 0.6 or darker under the edge scores 100; no darkening (1.0) scores 20; lighter than the floor scores 0.
    score = 100 - (r - 0.6) / 0.4 * 80 if r >= 0.6 else 100
    return {'score': clamp(score), 'ratio': round(r, 3), 'columns': len(ratios)}


def score(path: Path, mask: np.ndarray | None = None, limit: np.ndarray | None = None) -> dict:
    y = luma(load(path))
    return {'lighting': lighting(y, mask), 'shadowContact': contact(y, mask, limit), 'texture': texture(y, mask)}


def changed(a: Path, b: Path) -> tuple[np.ndarray | None, np.ndarray | None]:
    """Where an original and a candidate from the same camera differ, grown a little to take in the floor below,
    and for each column the lowest changed row (-1 where nothing changed)."""
    ya, yb = luma(load(a)), luma(load(b))
    if ya.shape != yb.shape:
        return None, None
    d = blur(np.abs(ya - yb), 2) > 0.035
    if d.mean() < 0.002:
        return None, None
    any_col = d.any(0)
    lowest = np.where(any_col, d.shape[0] - 1 - np.argmax(d[::-1], axis=0), -1)
    rows, cols = np.nonzero(d)
    top, bottom = rows.min(), min(ya.shape[0], rows.max() + 48)
    left, right = max(0, cols.min() - 8), min(ya.shape[1], cols.max() + 9)
    m = np.zeros_like(d)
    m[top:bottom, left:right] = True
    return m, lowest


# ---------------------------------------------------------------- verdicts

CRITERIA = ('lighting', 'shadowContact', 'texture')


def compare(old: dict, new: dict) -> dict:
    out, better, worse = {}, [], []
    for c in CRITERIA:
        a, b = old[c]['score'], new[c]['score']
        if a is None or b is None:
            out[c] = 'unmeasured'
            continue
        d = b - a
        out[c] = 'better' if d > MARGIN else 'worse' if d < -MARGIN else 'tie'
        (better if d > MARGIN else worse if d < -MARGIN else []).append(c)
    if worse and not better:
        verdict = 'LOSES'
    elif better and not worse:
        verdict = 'WINS'
    elif better or worse:
        verdict = 'MIXED'
    else:
        verdict = 'TIE'
    return {'verdict': verdict, 'by': out, 'better': better, 'worse': worse}


def shot_name(file: str, word: str) -> str:
    """COMET-Unity-WebGL-880decf90008-arrival.png -> arrival"""
    stem = Path(file).stem
    parts = stem.split('-')
    return '-'.join(parts[4:]) if len(parts) > 4 and parts[0] == word else stem


def builds(folder: Path) -> list[dict]:
    found = []
    for manifest in sorted(folder.glob('*/first-contact.json')) + sorted(folder.glob('*/*.json')):
        try:
            data = json.loads(manifest.read_text())
        except (ValueError, OSError):
            continue
        if not isinstance(data, dict) or 'screenshots' not in data or any(b['dir'] == manifest.parent for b in found):
            continue
        found.append({'dir': manifest.parent, 'word': data.get('codeWord', '?'), 'madeAt': data.get('madeAt', ''),
                      'commit': data.get('commit', '')[:12], 'shots': data.get('screenshots', []),
                      'pairs': data.get('comparisons', [])})
    return sorted(found, key=lambda b: b['madeAt'])


def judge(folder: Path) -> dict:
    result = {'builds': [], 'drops': [], 'swaps': []}
    history: dict[str, tuple[str, dict]] = {}
    for b in builds(folder):
        entry = {'word': b['word'], 'madeAt': b['madeAt'], 'commit': b['commit'], 'shots': {}}
        for f in b['shots']:
            p = b['dir'] / f
            if not p.exists():
                continue
            name = shot_name(f, b['word'])
            s = score(p)
            entry['shots'][name] = s
            if name in history:
                was_word, was = history[name]
                c = compare(was, s)
                if c['worse']:
                    result['drops'].append({'shot': name, 'from': was_word, 'to': b['word'], **c,
                                            'scores': {k: (was[k]['score'], s[k]['score']) for k in CRITERIA}})
            history[name] = (b['word'], s)
        result['builds'].append(entry)
        for pair in b['pairs']:
            a, c = b['dir'] / pair['original'], b['dir'] / pair['candidate']
            if not (a.exists() and c.exists()):
                continue
            m, lowest = changed(a, c)
            old, new = score(a, m, lowest), score(c, m, lowest)
            v = compare(old, new)
            result['swaps'].append({'build': b['word'], 'slot': pair['slot'], 'area': None if m is None else round(float(m.mean()), 3),
                                    **v, 'scores': {k: (old[k]['score'], new[k]['score']) for k in CRITERIA},
                                    'detail': {'original': old, 'candidate': new}})
    return result


# ---------------------------------------------------------------- switching off


def slot_lists() -> dict[str, Path]:
    found = {}
    for path in (ROOT / 'assets/game/night-shift').glob('*.json'):
        try:
            data = json.loads(path.read_text())
        except ValueError:
            continue
        for s in data.get('slots', []):
            found[s['name']] = path
    return found


def full_slot(slot: str, known: dict[str, Path]) -> str | None:
    if slot in known:
        return slot
    hits = [k for k in known if k.split('.', 1)[-1] == slot]
    return hits[0] if len(hits) == 1 else None


def is_on(name: str, path: Path) -> bool:
    data = json.loads(path.read_text())
    return bool(data.get('enabled')) and any(s['name'] == name and s['version'] > 0 for s in data['slots'])


def switch_off(result: dict, apply: bool) -> list[dict]:
    known, actions = slot_lists(), []
    for s in result['swaps']:
        if s['verdict'] != 'LOSES':
            continue
        name = full_slot(s['slot'], known)
        if name is None:
            actions.append({'slot': s['slot'], 'action': 'unknown slot, nothing changed'})
        elif not is_on(name, known[name]):
            actions.append({'slot': name, 'action': 'already off'})
        elif apply:
            run = subprocess.run([sys.executable, str(ROOT / 'tools/night_shift/shift.py'), 'undo', name],
                                 capture_output=True, text=True)
            actions.append({'slot': name, 'action': 'switched off' if run.returncode == 0 else f'undo failed: {run.stderr.strip()[:200]}'})
        else:
            actions.append({'slot': name, 'action': 'would switch off (run with --apply)'})
    return actions


# ---------------------------------------------------------------- report


def fmt(x) -> str:
    return '-' if x is None else f'{x:.0f}'


def report(result: dict, actions: list[dict]) -> str:
    lines = ['# Screenshot judge', '',
             'Pixel scores, 0 to 100: **lighting** (no burnt-out or crushed areas, full range, shape in mid-tones), '
             '**shadow contact** (the floor darkens right under the bottom edge of things) and **texture** '
             f'(fine detail, few bald surfaces). Differences under {MARGIN:.0f} points are a tie. These measure what '
             'they name and nothing else; a win never turns a model on.', '']
    if result['swaps']:
        lines += ['## Asset swaps (only the part of the picture that changed)', '',
                  '| Build | Slot | Verdict | Lighting | Shadow contact | Texture |', '|---|---|---|---|---|---|']
        for s in result['swaps']:
            cells = [f"{fmt(s['scores'][c][0])} → {fmt(s['scores'][c][1])}" for c in CRITERIA]
            lines.append(f"| {s['build']} | {s['slot']} | **{s['verdict']}** | " + ' | '.join(cells) + ' |')
        lines.append('')
    if actions:
        lines += ['## Switching off', ''] + [f"- {a['slot']}: {a['action']}" for a in actions] + ['']
    lines += ['## Builds, shot by shot', '']
    for b in result['builds']:
        lines += [f"### {b['word']} · {b['commit']} · {b['madeAt']}", '',
                  '| Shot | Lighting | Shadow contact | Texture |', '|---|---|---|---|']
        for name, s in b['shots'].items():
            lines.append(f"| {name} | " + ' | '.join(fmt(s[c]['score']) for c in CRITERIA) + ' |')
        lines.append('')
    lines += ['## Drops from one build to the next', '']
    if result['drops']:
        for d in result['drops']:
            worse = ', '.join(f"{c} {fmt(d['scores'][c][0])} → {fmt(d['scores'][c][1])}" for c in d['worse'])
            lines.append(f"- {d['shot']}, {d['from']} → {d['to']}: {worse}")
    else:
        lines.append('- None.')
    return '\n'.join(lines) + '\n'


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    ap.add_argument('folder', type=Path, help='a clips folder, e.g. docs/reports/clips from lenovo/results')
    ap.add_argument('--out', type=Path, help='write the Markdown report here')
    ap.add_argument('--json', type=Path, help='write every number here')
    ap.add_argument('--apply', action='store_true', help='switch off a losing swap that is on')
    args = ap.parse_args(argv)
    result = judge(args.folder)
    if not result['builds']:
        print(f'no build screenshots under {args.folder}', file=sys.stderr)
        return 1
    actions = switch_off(result, args.apply)
    text = report(result, actions)
    if args.out:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_text(text, encoding='utf-8')
    if args.json:
        args.json.parent.mkdir(parents=True, exist_ok=True)
        args.json.write_text(json.dumps({**result, 'actions': actions}, indent=1) + '\n', encoding='utf-8')
    print(text)
    return 0


if __name__ == '__main__':
    sys.exit(main())
