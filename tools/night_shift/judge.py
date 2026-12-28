"""Two independent blind sessions. Feed only the packet to each reader.

A reader sees a brief and two anonymous sets of paths. First collect round
one, then expose round two. Keep keys and other readers' votes out of context.
The cached verdict is usable only for those exact inputs and that model.
"""
import hashlib
import json
from pathlib import Path
import random
import secrets
import shutil

from exam import CASES

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
REPORT = ROOT / 'docs/reports/2026-12-24-night-shift'
JUDGED = ROOT / 'tools/screenshot_judge/judged.json'      # how each model did in the pictures of a real build


def report_for(brief):
    """Each batch keeps its own pictures and votes."""
    return ROOT/'docs/reports'/brief['report'] if 'report' in brief else REPORT


BRIEFS = json.loads((HERE/'briefs.json').read_text())
EXAM = {key: v[1] for key, v in CASES.items()}
RUBRIC = ('Check identity first, then realism, then fit with surroundings. '
          'For identity use L, R, both or neither. For realism and fit use L, R or tie. '
          'Supply a short visual reason. No preference for position or novelty.')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')


def stamp(data):
    return hashlib.sha256(json.dumps(data, sort_keys=True).encode()).hexdigest()


def lost(slot, card, seen=None):
    """Whether this very model scored worse than the old shape in the pictures of a real build."""
    if seen is None:
        seen = json.loads(JUDGED.read_text(encoding='utf-8')) if JUDGED.exists() else {}
    return slot in seen and seen[slot]['verdict'] == 'LOSES' and seen[slot]['model'] == stamp(card)


def packet(pairs, briefs, directory, stage, seed):
    """pairs maps each key to two lists of equally ordered image paths."""
    rng = random.Random(seed)
    order = {key: rng.randrange(2) for key in sorted(pairs)}
    private = {}
    for turn in range(2):
        folder = directory / (stage + str(turn+1))
        folder.mkdir(parents=True, exist_ok=False)
        manifest = {}
        keys = sorted(pairs)
        rng.shuffle(keys)
        for i, key in enumerate(keys):
            token = f'{turn+1}-{i+1:02}'
            first = order[key] ^ turn
            private[token] = (key, first)
            item = {'brief': briefs[key]}
            for side, index in [('L', first), ('R', 1-first)]:
                item[side] = []
                for n, source in enumerate(pairs[key][index]):
                    target = folder / f'{token}-{side}{n}{source.suffix}'
                    shutil.copyfile(source, target)
                    item[side].append(target.name)
            manifest[token] = item
        write(folder/'input.json', manifest)
    return private


def exam_pairs(exam):
    return {k: [[exam/k/'a.jpg'], [exam/k/'b.jpg']] for k in CASES}


def fingerprints(pairs, briefs):
    return {k: stamp([briefs[k], [[digest(p) for p in group] for group in pair]])
            for k, pair in pairs.items()}


def bundle(directory, stage, pairs, briefs):
    seed = secrets.randbits(128)
    mapping = packet(pairs, briefs, directory, stage, seed)
    return {'seed': str(seed), 'pairs': fingerprints(pairs, briefs), 'mapping': mapping}


def decode(mapping, answers, exam=False):
    if set(mapping) != set(answers):
        raise ValueError('incomplete ballot')
    result = {}
    for token, (key, first) in sorted(mapping.items()):
        vote = answers[token]
        def side(value, extra):
            if value in ('L', 'R'):
                return 'ab'[first ^ (value == 'R')]
            if value not in extra:
                raise ValueError('unknown choice')
            return value
        if exam:
            entry = side(vote, ('tie',))
        else:
            if len(vote) != 4 or not isinstance(vote[3], str) or not vote[3].strip():
                raise ValueError('missing reason')
            entry = [side(vote[0], ('both','neither')), side(vote[1], ('tie',)),
                     side(vote[2], ('tie',)), vote[3]]
        result.setdefault(key, []).append(entry)
    return result


def score(answers):
    if set(answers) != set(CASES):
        raise ValueError('incomplete exam')
    return sum(answers[k] == [value[0]]*2 for k, value in CASES.items())


def qualify(record, model):
    sessions = record['sessions']
    if (set(record['examImages']) != set(CASES) or not model or record['model'] != model or record['examSource'] != digest(HERE/'exam.py')
            or record['rubric'] != RUBRIC or len(sessions) != 2
            or len({s['session'] for s in sessions}) != 2
            or any(s['session'] in ('', record['maker']) for s in sessions)):
        raise ValueError('fresh exam required')
    scores = [score(s['exam']) for s in sessions]
    if min(scores) < 9:
        raise ValueError('exam failed')
    return scores


def decide(record, model, key, fingerprint):
    qualify(record, model)
    if record['pairs'].get(key) != fingerprint:
        raise ValueError('fresh views or changed brief require new blind votes')
    for session in record['sessions']:
        rounds = session['votes'][key]
        if (len(rounds) != 2 or any(len(v) != 4 or not isinstance(v[3],str) or not v[3].strip() for v in rounds)):
            raise ValueError('incomplete visual assessment')
        if rounds[0][:3] != rounds[1][:3]:
            return False, 'order flip'
        identity, real, fit, reason = rounds[0]
        if identity not in ('b', 'both'):
            return False, 'outside brief: ' + reason
        if real != 'b':
            return False, 'realism: ' + reason
        if fit != 'b':
            return False, 'context: ' + reason
    return True, 'both sessions agreed in both orders'


def views(directory):
    return [[directory/f'{side}{suffix}.jpg' for suffix in ('-neutral','')]
            for side in ('before','after')]


def run_readers(worker, model, maker, pairs, briefs, directory, exam):
    """Optional local adapter. One fresh private channel per reader, two
    sequential rounds per stage. The worker receives no filenames from the
    original pair, mapping, exam key, candidate identity or other ballot.
    """
    import subprocess
    use_codex = str(worker)=='codex'
    if not use_codex:
        require_path = Path(worker).resolve(strict=True)
    sessions = [{'session':secrets.token_hex(16)} for _ in range(2)]
    record = dict(model=model, maker=maker, rubric=RUBRIC, sessions=sessions,
                  examSource=digest(HERE/'exam.py'), pairs=fingerprints(pairs, briefs),
                  examImages=fingerprints(exam_pairs(exam), EXAM))
    for stage, files, questions in [('exam', exam_pairs(exam), EXAM), ('votes', pairs, briefs)]:
        for session in sessions:
            folder = directory / session['session']
            mapping = packet(files, questions, folder, stage, secrets.randbits(128))
            votes = {}
            for turn in (1, 2):
                cwd = folder / (stage + str(turn))
                payload = dict(model=model, session=session['session'], stage=stage, round=turn,
                               rubric=RUBRIC, pairs=json.loads((cwd/'input.json').read_text()))
                if use_codex:
                    from codex_reader import assess
                    reply = assess(payload, cwd)
                else:
                    reply = json.loads(subprocess.run([str(require_path)], input=json.dumps(payload),
                                      capture_output=True, cwd=cwd, text=True, check=True, timeout=600).stdout)
                if reply['model'] != model or reply['session'] != session['session'] or set(reply['answers']) != set(payload['pairs']):
                    raise ValueError('wrong reader, model or ballot')
                votes.update(reply['answers'])
            session[stage] = decode(mapping, votes, stage=='exam')
            session.setdefault('firstOnLeft',{})[stage] = {
                key:'ab'[order] for token,(key,order) in mapping.items() if token.startswith('1-')
            }
        qualify(record, model)
    return record
