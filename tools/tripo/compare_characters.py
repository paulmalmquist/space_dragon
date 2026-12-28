"""SD-176. Today's figure beside its Tripo figure, cut from the same turnaround line-up, scored by the screenshot judge.

    python3 tools/tripo/compare_characters.py <old line-up folder> <new line-up folder> <out folder>

Old pictures are tools/story/turnaround.py's clothes-<view>.png; new ones are tripo-<view>.png from the same camera
(1600 x 760, orthographic, 5.6 m across, figures 1 m apart: Paul, Maria, Luke, Lyla, Luna).
"""
import sys, json, pathlib
import numpy as np
from PIL import Image
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / 'screenshot_judge'))
import judge
old_dir, new_dir, out = map(pathlib.Path, sys.argv[1:4]); out.mkdir(parents=True, exist_ok=True)
ORDER = ['paul', 'maria', 'luke', 'lyla', 'luna']; VIEWS = ['front', 'three-quarter', 'left', 'back', 'right']
px = 1600 / 5.6
rows = []
f = lambda s: {k: (round(x['score'], 1) if x['score'] is not None else None) for k, x in s.items()}
for v in VIEWS:
    a = Image.open(old_dir / f'clothes-{v}.png').convert('RGB'); b = Image.open(new_dir / f'tripo-{v}.png').convert('RGB')
    for i, who in enumerate(ORDER):
        c = 800 + (i - 2) * px; box = (int(c - px / 2), 0, int(c + px / 2), 760)
        oa, ob = out / f'old-{who}-{v}.png', out / f'new-{who}-{v}.png'
        a.crop(box).save(oa); b.crop(box).save(ob)
        mask, lowest = judge.changed(oa, ob)
        sa, sb = judge.score(oa, mask, lowest), judge.score(ob, mask, lowest)
        verdict = judge.compare(sa, sb)
        rows.append({'figure': who, 'view': v, 'verdict': verdict['verdict'], 'old': f(sa), 'new': f(sb)})
        print(who, v, verdict['verdict'], f(sa), '->', f(sb))
(out / 'scores.json').write_text(json.dumps(rows, indent=1) + '\n')
