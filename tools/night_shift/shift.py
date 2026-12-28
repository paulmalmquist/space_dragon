"""Cloud dry run. No promotion, downloads, generators, Unity or scheduler."""
import argparse
from datetime import datetime, timezone
import json
import math
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile

from judge import (HERE, ROOT, BRIEFS, decide, digest, fingerprints, lost,
                   qualify, report_for, run_readers, stamp, views, write)
from facts import ALLOWED, GAME, STREET, brief_for, check, limits, require

SLOTS = GAME/'slots.json'
STREET_SLOTS = GAME/'street.json'       # the Town Drive's props, on only where they won their vote
MODEL = 'gpt-6.3-astra'
JUDGES = {'2026-12-24-night-shift-two': 'claude-opus-5-6', '2026-12-27-street-props': 'claude'}      # who voted on each later batch
FRONT = ROOT/'artifacts/night-shift'


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def validate_list(data):
    rows = {row['name']:row for row in data['slots']}
    require(type(data['enabled']) is bool and len(data['slots']) == len(rows), 'invalid slot list')
    require(set(rows) in (ALLOWED-STREET, STREET), 'protected, duplicate or missing slot')
    for row in rows.values():
        require(row['fallback']==0 and all(type(row[k]) is int and row[k]>=0
                for k in ('version','previous','fallback')), 'invalid version')
    return rows


def effective(manifest, slot, resolve):
    """Presentation-only resolver. Broken, disabled and unknown slots use existing visuals."""
    try:
        row = validate_list(manifest)[slot]
        v = row['version']
        if manifest['enabled'] and v and resolve(slot, v):
            return v
    except Exception:
        return 0
    return 0


def list_for(slot):
    return STREET_SLOTS if slot in STREET else SLOTS


def rollback(path, slot=None):
    def undo(data, rows):
        if slot is None:
            data['enabled'] = False
        else:
            row = rows[slot]
            row['version'], row['previous'] = row['previous'], 0
    change(path, undo)


def switch(path, slot, version):
    """Put one street prop on or off. Only a prop that won its vote, and hasn't lost in a real build since, may go on."""
    def turn(data, rows):
        row = rows[slot]
        if row['version'] != version:
            row['version'], row['previous'] = version, row['version']
    require(slot in STREET, 'only the street props have switches')
    if version:
        brief = brief_for(slot)
        report = report_for(brief)
        won = verdict(slot, GAME/'v1'/brief['id'], report/'views'/brief['id'], read(report/'votes.json'), JUDGES[brief['report']])
        require(version == 1 and won['result'] == 'CANDIDATE', 'it has not won its vote: '+won['reason'])
        require(not lost(slot, read(GAME/'v1'/brief['id']/'license.json')),
                'it scored worse than the old shape in a real build, see tools/screenshot_judge/judged.json')
    change(path, turn)


def change(path, how):
    original = path.read_bytes()
    data = json.loads(original)
    how(data, validate_list(data))
    if data == json.loads(original):
        return
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as tmp:
        temp = Path(tmp.name)
    try:
        write(temp, data)
        require(path.read_bytes()==original, 'slot list changed during rollback')
        temp.replace(path)
    finally:
        temp.unlink(missing_ok=True)


def performance(before, after, resident_mib, cap_mib, frame_cap=33):
    """Nearest-rank p95 as in tools/phase0/measure.mjs. Limits come from the scene."""
    def p95(frames):
        require(len(frames)>=2 and all(math.isfinite(n) and n>0 for n in frames), 'missing or bad frames')
        return sorted(frames)[math.ceil(.95*len(frames))-1]
    prior, now = p95(before), p95(after)
    require(all(math.isfinite(n) and n>0 for n in (resident_mib,cap_mib,frame_cap)), 'bad limits')
    require(now < min(frame_cap,33) and now <= prior+1, 'scene too slow')
    require(resident_mib <= cap_mib, 'scene over memory limit')
    return now


def scan_input(folder):
    """Offline Poly Haven cache in the trial fetch.py format. Restrict reads
    to the verified bundle and copy it into a private staging area before use."""
    card = read(folder/'license.json')
    name = card['id']
    require(re.fullmatch('[a-z0-9_]+',name) and card.get('license')=='CC0-1.0'
            and card.get('authors') and card.get('page')=='https://polyhaven.com/a/'+name
            and card.get('costUSD',0)==0, 'unlicensed scan')
    files = {}
    for entry in card['files']:
        rel = entry['path']
        require(re.fullmatch(r'[A-Za-z0-9_./-]+\.(bin|gltf|jpg|jpeg|png)',rel) and
                not rel.startswith('/') and '..' not in rel and rel not in files,'unsafe scan path')
        path = (folder/rel).resolve(strict=True)
        require(path.is_relative_to(folder.resolve()) and path.stat().st_size==entry['bytes']
                and digest(path)==entry['sha256'], 'scan digest mismatch')
        files[rel] = path
    main = name+'.gltf'
    doc = read(files[main])
    require(not any(k in doc for k in ('animations','skins','cameras','extensionsRequired','extensionsUsed')),
            'unsupported scan')
    for item in doc['buffers'] + doc.get('images',[]):
        require(item['uri'] in files and item['uri'] != main, 'unlicensed dependency')
    return card, files


def build(slot, route, cache, work):
    brief = brief_for(slot)
    require(route != 'generate', 'AI generator disabled')
    source = None
    options = []
    if route=='find':
        require(cache is not None,'local scan required')
        source, files = scan_input(cache)
        for name,path in files.items():
            copy = work/'input'/name
            copy.parent.mkdir(exist_ok=True, parents=True)
            copy.write_bytes(path.read_bytes())
            require(digest(copy)==next(f['sha256'] for f in source['files'] if f['path']==name),'scan changed')
        options = [str(work/'input'/(source['id']+'.gltf'))]
    else:
        require(route=='build' and cache is None,'unknown route')
    output, pictures = work/'candidate', work/'views'
    with (work/'blender.log').open('w') as log:
        subprocess.run([os.environ.get('BLENDER','blender'),'-b','--factory-startup','--disable-autoexec',
                        '-t','4','--python-exit-code','1','-P',str(HERE/'finish.py'),'--',
                        slot,str(output),str(pictures),*options], check=True, stdout=log,
                       stderr=subprocess.STDOUT, timeout=3600)
    check(slot,output,create=True,scan=source)
    return output,pictures,source


def verdict(slot, folder, pictures, record, model, scan=None):
    brief = brief_for(slot)
    card = check(slot, folder, scan=scan)
    scores = qualify(record, model)
    require(record['assets'].get(slot)==stamp(card), 'new asset requires new views and votes')
    pair = fingerprints({slot:views(pictures)}, {slot:brief['brief']})[slot]
    passed, why = decide(record,model,slot,pair)
    return dict(slot=slot, result='CANDIDATE' if passed else 'KEEP ORIGINAL', reason=why,
                engine='Blender preview only', triangles=[l['triangles'] for l in card['levels']],
                exam=scores, model=model, costUSD=0, versionInGame=validate_list(read(list_for(slot)))[slot]['version'],
                unity='NOT TESTED')


def job(args, slot):
    brief = brief_for(slot)
    report = report_for(brief)
    model = args.model or JUDGES.get(brief.get('report'), MODEL)
    FRONT.mkdir(parents=True,exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix=brief['id']+'-',dir=FRONT))
    try:
        folder, pictures, scan = GAME/'v1'/brief['id'], report/'views'/brief['id'], None
        if args.make:
            folder, pictures, scan = build(slot,args.make,args.scan,work)
        if args.reader:
            card = check(slot,folder,scan=scan)
            subprocess.run([sys.executable,str(HERE/'exam.py'),str(work/'exam')],check=True)
            record = run_readers(args.reader,model,'space-dragon-builder',{slot:views(pictures)},
                                 {slot:brief['brief']},work/'readers',work/'exam')
            record['assets']={slot:stamp(card)}
            write(work/'votes.json',record)
        else:
            record = read(report/'votes.json')
        result = verdict(slot,folder,pictures,record,model,scan)
    except (OSError,ValueError,TypeError,KeyError,IndexError,subprocess.SubprocessError) as e:
        result = dict(slot=slot,result='HOLD',reason=str(e),versionInGame=0)
    write(work/'result.json',dict(result,utc=datetime.now(timezone.utc).isoformat(),brief=brief,
                                 limits=limits(brief),freshReaders=bool(args.reader)))
    print(json.dumps(result))
    return result['result']!='HOLD'


def main():
    p = argparse.ArgumentParser(description=__doc__)
    actions = p.add_subparsers(dest='action',required=True)
    run = actions.add_parser('job')
    run.add_argument('slot',choices=sorted(ALLOWED)+['all'])
    run.add_argument('--make',choices=['build','find','generate'],help='rebuild into artifacts before judging')
    run.add_argument('--scan',type=Path)
    run.add_argument('--reader',type=Path,help='codex or an absolute path to a local blind-session executable')
    run.add_argument('--model',default=os.environ.get('NIGHT_SHIFT_MODEL'),help='default: whoever voted on that batch')
    actions.add_parser('on',help='show a street prop that won its vote').add_argument('slot',choices=sorted(STREET))
    actions.add_parser('undo').add_argument('slot',choices=sorted(ALLOWED))
    actions.add_parser('off')
    args = p.parse_args()
    if args.action=='job':
        require(not args.scan or args.make=='find', 'use --make find for a scan')
        manifest = read(SLOTS)
        rows = validate_list(manifest)
        require(not manifest['enabled'] and not any(r['version'] for r in rows.values()), 'cloud dry run requires version zero')
        slots = list(BRIEFS) if args.slot=='all' else [args.slot]
        # Run every requested check even if an earlier slot was held.
        outcomes = [job(args,s) for s in slots]
        return 0 if all(outcomes) else 1
    if args.action=='on':
        switch(STREET_SLOTS,args.slot,1)
        print('Showing',args.slot)
        return 0
    for path in [list_for(args.slot)] if args.action=='undo' else (SLOTS,STREET_SLOTS):
        rollback(path,getattr(args,'slot',None))
    print('Restored',getattr(args,'slot','all slots'))


if __name__=='__main__':
    sys.exit(main())
