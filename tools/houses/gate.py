"""Screenshot-judge gate for the Florida street houses (SD-169).

    python3 tools/houses/gate.py OUT        # OUT from assets/source/houses/v1/houses.py, preview.py and street.py

Scores each house's own views (OUT/views/<name>-street.png and -close.png) against a lighting floor,
and each street view old beside new (OUT/views/old-<view>.png, new-<view>.png) on the part of the picture that
changed. Writes OUT/judge.json and OUT/judge.md. Exits 1 if a house view falls below a floor or a street view LOSES.

The judge measures pixels (light range, contact shadow under the lowest edge, fine texture), not taste. It can only
switch a change off. Switching the houses on in the game still takes prompt 19 part G's blind readers on the Lenovo.
"""
import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / 'screenshot_judge'))
import judge  # noqa: E402

# Lighting is gated. Shadow contact is reported, not gated: in a wide outdoor view the judge's "lowest strong edge"
# is the sidewalk or the kerb, not the house, so the old boxes and the new houses both score about 20 (December 28).
FLOORS = {'lighting': 45}


def main(out: pathlib.Path) -> int:
    views = out / 'views'
    rows, failed = [], []
    for png in sorted(views.glob('*.png')):
        if png.stem.startswith(('old-', 'new-')):
            continue
        s = judge.score(png)
        row = {'view': png.stem, **{k: round(v['score'], 1) if v['score'] is not None else None for k, v in s.items()}}
        misses = [k for k, f in FLOORS.items() if row[k] is None or row[k] < f]
        row['passes'] = not misses
        rows.append(row)
        if misses:
            failed.append(f"{png.stem}: {', '.join(misses)}")
    pairs = []
    for old in sorted(views.glob('old-*.png')):
        new = views / ('new-' + old.stem[4:] + '.png')
        if not new.exists():
            continue
        mask, lowest = judge.changed(old, new)
        a, b = judge.score(old, mask, lowest), judge.score(new, mask, lowest)
        verdict = judge.compare(a, b)
        pairs.append({'view': old.stem[4:], 'verdict': verdict['verdict'], 'by': verdict['by'],
                      'old': {k: (round(v['score'], 1) if v['score'] is not None else None) for k, v in a.items()},
                      'new': {k: (round(v['score'], 1) if v['score'] is not None else None) for k, v in b.items()}})
        if verdict['verdict'] == 'LOSES':
            failed.append(f"street {old.stem[4:]}: LOSES")
    (out / 'judge.json').write_text(json.dumps({'floors': FLOORS, 'houses': rows, 'street': pairs}, indent=2))
    lines = ['| Street view | Verdict | Lighting old → new | Shadow contact old → new | Texture old → new |', '| --- | --- | --- | --- | --- |']
    for p in pairs:
        lines.append(f"| {p['view']} | {p['verdict']} | " + ' | '.join(f"{p['old'][k]} → {p['new'][k]}" for k in ('lighting', 'shadowContact', 'texture')) + ' |')
    lines += ['', '| House view | Lighting | Shadow contact | Texture | Passes |', '| --- | ---: | ---: | ---: | --- |']
    lines += [f"| {r['view']} | {r['lighting']} | {r['shadowContact']} | {r['texture']} | {'yes' if r['passes'] else 'NO'} |" for r in rows]
    (out / 'judge.md').write_text('\n'.join(lines) + '\n')
    print('\n'.join(lines))
    if failed:
        print('\nFailed: ' + '; '.join(failed))
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main(pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else 'artifacts/houses')))
