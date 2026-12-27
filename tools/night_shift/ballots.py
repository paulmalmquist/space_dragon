"""Hold a vote with two independent sessions that can only see pictures.

    python tools/night_shift/ballots.py open  BATCH WORK slot [slot ...]
    python tools/night_shift/ballots.py again BATCH WORK slot [slot ...] [--first FOLDER]
    python tools/night_shift/ballots.py close BATCH WORK --model MODEL

BATCH is a folder name under docs/reports. `open` builds the exam and lays out four folders for each session:
exam1, exam2, votes1 and votes2. Give a session one folder at a time, and the next only after it has saved
answers.json in the last one. Each folder holds input.json (the briefs) and the pictures, under names that say
nothing. The key goes in WORK/key.json. Never show that to a session, or tell it who made what.

`again` is for models that were changed after the vote. The same sessions vote on them afresh, in again1 and again2,
and a third time in again-b1 and again-b2. With --first, they also compare each second try with the first, whose
pictures are in FOLDER/<id>, without being told which is which.

`close` marks the exam and writes BATCH/votes.json. It refuses if either session scored under nine, or if a model or
a picture changed after the sessions saw it.
"""
import argparse
import json
from pathlib import Path
import secrets
import subprocess
import sys

from facts import GAME, check, require
from judge import (BRIEFS, EXAM, HERE, ROOT, RUBRIC, decide, decode, digest, exam_pairs, fingerprints, packet, qualify,
                   stamp, views, write)

SESSIONS = ('wren', 'martin')
MAKER = 'space-dragon-builder'


def questions(batch, slots):
    """The real pairs, plus one that has to be turned down: the right brief beside the wrong car or the wrong fence."""
    shown = {slot: views(ROOT/'docs/reports'/batch/'views'/BRIEFS[slot]['id']) for slot in slots}
    briefs = {slot: BRIEFS[slot]['brief'] for slot in slots}
    if {'traffic.sedan', 'traffic.van'} <= set(slots):
        shown['decoy'] = [shown['traffic.sedan'][0], shown['traffic.van'][1]]
        briefs['decoy'] = briefs['traffic.sedan']
    if {'street.fence', 'garden.fence'} <= set(slots):
        shown['decoy'] = [shown['street.fence'][0], shown['garden.fence'][1]]
        briefs['decoy'] = briefs['street.fence']
    return shown, briefs


def models(slots):
    return {slot: stamp(check(slot, GAME/'v1'/BRIEFS[slot]['id'])) for slot in slots}


def ask(key, work, stage, pairs, briefs):
    for name in SESSIONS:
        key['sessions'].setdefault(name, {})[stage] = packet(pairs, briefs, work/name, stage, secrets.randbits(128))


def open_(batch, work, slots):
    work.mkdir(parents=True, exist_ok=False)
    subprocess.run([sys.executable, str(HERE/'exam.py'), str(work/'exam')], check=True)
    shown, briefs = questions(batch, slots)
    key = {'batch': batch, 'slots': slots, 'pairs': fingerprints(shown, briefs), 'models': models(slots), 'sessions': {}}
    ask(key, work, 'exam', exam_pairs(work/'exam'), EXAM)
    ask(key, work, 'votes', shown, briefs)
    write(work/'key.json', key)
    print('ready: exam and votes')


def again(batch, work, slots, first):
    key = json.loads((work/'key.json').read_text(encoding='utf-8'))
    shown, briefs = questions(batch, slots)
    for slot in slots if first else ():
        shown[slot+' second try'] = [views(first/BRIEFS[slot]['id'])[1], shown[slot][1]]
        briefs[slot+' second try'] = briefs[slot]
    before = sum(stage.startswith('again') for stage in key['sessions'][SESSIONS[0]])
    stage = 'again'+('-'+'bcdefgh'[before-1] if before else '')
    ask(key, work, stage, shown, briefs)
    key['pairs'].update(fingerprints(shown, briefs))
    key['models'].update(models(slots))
    write(work/'key.json', key)
    print('ready:', stage)


def close(batch, work, model):
    key = json.loads((work/'key.json').read_text(encoding='utf-8'))
    now = fingerprints(*questions(batch, key['slots']))
    changed = [k for k in now if now[k] != key['pairs'][k]]
    changed += [k for k, v in models(key['slots']).items() if v != key['models'][k]]
    require(not changed, 'changed after the vote: '+', '.join(changed))
    record = dict(model=model, maker=MAKER, rubric=RUBRIC, sessions=[], examSource=digest(HERE/'exam.py'),
                  pairs=key['pairs'], examImages=fingerprints(exam_pairs(work/'exam'), EXAM), assets=key['models'])
    for name, stages in key['sessions'].items():
        session = {'session': name, 'firstOnLeft': {}}
        for stage, mapping in stages.items():
            answers = {}
            for turn in ('1', '2'):
                answers.update(json.loads((work/name/(stage+turn)/'answers.json').read_text(encoding='utf-8')))
            session[stage] = decode({t: tuple(v) for t, v in mapping.items()}, answers, stage == 'exam')
            session['firstOnLeft'][stage] = {k: 'ab'[first] for t, (k, first) in mapping.items() if t.startswith('1-')}
        for stage in [s for s in stages if s.startswith('again')]:      # a later vote replaces an earlier one
            session['votes'].update(session.pop(stage))
        record['sessions'].append(session)
    print('exam', qualify(record, model))
    write(ROOT/'docs/reports'/batch/'votes.json', record)
    for name in record['pairs']:
        print(name, *decide(record, model, name, record['pairs'][name]))


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('action', choices=('open', 'again', 'close'))
    p.add_argument('batch')
    p.add_argument('work', type=Path)
    p.add_argument('slots', nargs='*')
    p.add_argument('--model')
    p.add_argument('--first', type=Path)
    a = p.parse_args()
    if a.action == 'open':
        open_(a.batch, a.work.resolve(), a.slots)
    elif a.action == 'again':
        again(a.batch, a.work.resolve(), a.slots, a.first and a.first.resolve())
    elif not a.model:
        p.error('close needs --model: which AI voted')
    else:
        close(a.batch, a.work.resolve(), a.model)
