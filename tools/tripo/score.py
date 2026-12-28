import sys, json, pathlib
sys.path.insert(0, str(__import__('pathlib').Path(__file__).resolve().parents[1] / 'screenshot_judge'))
import judge
views = pathlib.Path(sys.argv[1]); rows = []
f = lambda s: {k: (round(x['score'], 1) if x['score'] is not None else None) for k, x in s.items()}
for old in sorted(views.glob('old-*.png')):
    new = views / ('new-' + old.stem[4:] + '.png')
    if not new.exists(): continue
    mask, lowest = judge.changed(old, new)
    a, b = judge.score(old, mask, lowest), judge.score(new, mask, lowest)
    v = judge.compare(a, b)
    rows.append({'view': old.stem[4:], 'verdict': v['verdict'], 'old': f(a), 'new': f(b)})
    print(old.stem[4:], v['verdict'], f(a), '->', f(b))
json.dump(rows, open(sys.argv[2], 'w'), indent=1)
