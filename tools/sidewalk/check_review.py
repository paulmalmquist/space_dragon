"""Compare the two isolated runs and summarize the actual player frame samples."""
import csv
import json
import math
import statistics as st
import sys
from pathlib import Path


def table(path):
    with path.open(encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def compare(a, b):
    A, B = [table(p/'views.csv') for p in (a, b)]
    assert len(A) == len(B) == 15
    for before, after in zip(A, B):
        for k in "id s dir x y z qx qy qz qw fov".split():
            assert before[k] == after[k], (k, before, after)
        for row, folder in ((before, a), (after, b)):
            assert (folder/(row['id']+'.png')).stat().st_size > 50000
            assert int(row['triangles']) > 0
    for filename in ('lots.tsv','colliders.tsv'):
        left, right = [(p/filename).read_text(encoding="utf-8-sig").splitlines() for p in (a, b)]
        assert left == right, filename
        if filename == 'lots.tsv':
            assert len(left) == 84
        print(filename, len(left) - int(filename == 'lots.tsv'), 'unchanged')
    for k in ('draws','triangles'):
        print(k, [round(st.mean(int(r[k]) for r in rows), 1) for rows in (A, B)])


def assess(folder):
    rows = table(folder/'timing.csv')
    assert float(rows[-1]['wall']) >= 60
    vals = sorted(float(r['ms']) for r in rows)
    assert all(math.isfinite(x) and x > 0 for x in vals)
    n = len(vals)
    under = sum(x < 16.7 for x in vals)
    over = sum(x > 33 for x in vals)
    visible = sum(r['both'] == 'True' for r in rows)
    percentiles = [vals[math.ceil(n*q) - 1] for q in (.95, .99)]
    print(folder.name, json.dumps(dict(frames=n, median=st.median(vals), p95=percentiles[0],
          p99=percentiles[1], tail=st.mean(vals[-math.ceil(n*.01):]), worst=vals[-1],
          under16_7=under, over33=over, both=visible,
          focused=sum(r['focus']=='True' for r in rows), hits=sum(r['hit']=='True' for r in rows),
          minimum_gap=min(float(r["gap"]) for r in rows) if "gap" in rows[0] else None,
          pass_frame_budget=visible == n and under >= n*.95 and over == 0), indent=2))


if __name__ == '__main__':
    compare(Path(sys.argv[1]), Path(sys.argv[2]))
    for name in sys.argv[3:]:
        assess(Path(name))
