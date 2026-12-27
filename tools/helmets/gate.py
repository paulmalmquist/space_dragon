"""Screenshot-judge gate for the helmet candidates (SD-163).

    python3 tools/helmets/gate.py OUT        # OUT from assets/source/helmets/v1/helmets.py

Scores every view in OUT/views with the screenshot judge (tools/screenshot_judge) and writes OUT/judge.json and
OUT/judge.md. Exits 1 if any view falls below the floors, so the workshop run shows red.

Lighting and shadow contact are gated. Texture is reported but not gated: a smooth gloss shell is meant to be
plain, and the judge's texture score rewards fine detail. Floors are PROPOSED and only move with a reason
written in docs/plans/HELMETS_BRIEF.md. Passing is not approval: helmets are part of the suits, which stay with Paul.
"""
import json
import pathlib
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / 'screenshot_judge'))
import judge  # noqa: E402

FLOORS = {'lighting': 45, 'shadowContact': 40}


def main(out: pathlib.Path) -> int:
    rows, failed = [], []
    for png in sorted((out / 'views').glob('*.png')):
        scores = judge.score(png)
        row = {'view': png.stem, **{k: round(v['score'], 1) for k, v in scores.items()}}
        misses = [k for k, floor in FLOORS.items() if row[k] < floor]
        row['passes'] = not misses
        rows.append(row)
        if misses:
            failed.append(f"{png.stem}: {', '.join(f'{k} {row[k]} < {FLOORS[k]}' for k in misses)}")
    if not rows:
        print('No views to judge in', out / 'views')
        return 1
    facts = json.loads((out / 'facts.json').read_text()) if (out / 'facts.json').exists() else {}
    (out / 'judge.json').write_text(json.dumps({'floors': FLOORS, 'views': rows, 'facts': facts}, indent=2))
    lines = ['| View | Lighting | Shadow contact | Texture (not gated) | Passes |', '| --- | ---: | ---: | ---: | --- |']
    lines += [f"| {r['view']} | {r['lighting']} | {r['shadowContact']} | {r['texture']} | {'yes' if r['passes'] else 'NO'} |" for r in rows]
    if facts:
        lines += ['', '| Helmet | Triangles | Size (m) |', '| --- | ---: | --- |']
        lines += [f"| {m} | {f['triangles']} | {' × '.join(str(x) for x in f['size_m'])} |" for m, f in facts.items()]
    (out / 'judge.md').write_text('\n'.join(lines) + '\n')
    print('\n'.join(lines))
    over = [m for m, f in facts.items() if f['triangles'] > 12000]
    for m in over:
        failed.append(f'{m}: {facts[m]["triangles"]} triangles > 12000')
    if failed:
        print('GATE FAILED\n' + '\n'.join(failed))
        return 1
    print(f'GATE PASSED: {len(rows)} views')
    return 0


if __name__ == '__main__':
    sys.exit(main(pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else 'out')))
