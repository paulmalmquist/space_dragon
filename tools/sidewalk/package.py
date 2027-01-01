"""Copy verified Windows review files to the private player folder only."""
from pathlib import Path
import csv
import hashlib
import json
import shutil
import sys

from check_review import compare

root = Path(sys.argv[1]).resolve()
here = Path(__file__).resolve().parent
dest = Path.home()/'Downloads/Space Dragon SIDEWALK'
data = dest/'Play/SpaceDragonStory_Data'
review = dest/'Matched views'
if root.is_relative_to(here.parents[1]) or not (data/'Managed').is_dir():
    raise RuntimeError('Expected private review data and staged Windows player')


def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def put(source, target):
    if not target.resolve().is_relative_to(dest.resolve()) or target.is_symlink():
        raise ValueError(target)
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists() and target.stat().st_nlink != 1:
        raise ValueError(target)
    shutil.copyfile(source, target)
    assert sha(target) == sha(source)


info = json.loads((root/'compile/source.json').read_text())
assert sha(data/'Managed/SpaceDragon.TownDrive.Runtime.dll') == info['player']
for folder in (here,here/'motion',here/'people',here/'town'):
    for script in folder.glob('*.cs'):
        normalized = script.read_text(encoding='utf-8-sig').encode('utf-8')
        if hashlib.sha256(normalized).hexdigest() != info['sources'][script.name]:
            raise ValueError(f'Player predates {script.name}')
for name, expected in info['inputs'].items():
    assert sha(data/'StreamingAssets/TownDriveLocal'/name) == expected
compare(root/'newBefore', root/'finalViews')
for old, new, count in [('newBefore','Before',15), ('finalViews','After',15), ('finalFaces','Portraits',12)]:
    images = list((root/old).glob('*.png'))
    assert len(images) == count
    for image in images:
        put(image, review/new/image.name)
for title in ('Drive','Luke','Lyla','Together'):
    source = root/('final'+title)
    report = (source/'review.txt').read_text(encoding='utf-8-sig')
    assert 'duplicate frames 0 ' in report and report.startswith(title)
    with (source/'trace.csv').open() as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 900
    for r in rows:
        assert r['bonk'] == 'False'
        if title == 'Together':
            assert float(r['gap']) >= .50
        if title != 'Drive':
            assert r['visible'] == 'True'
            assert max(float(r['slideLuke']),float(r['slideLyla'])) < 5
    put(source/(title+'.mp4'), dest/(title+'.mp4'))
put(here/'Compare.html',review/'Compare.html')
put(here/'Start.cmd',dest/'Start.cmd')
put(here/'Controls.txt',dest/'Controls.txt')
print(dest)
