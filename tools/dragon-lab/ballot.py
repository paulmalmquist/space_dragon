"""Use the project's existing calibration and preference test with fresh sessions."""
from pathlib import Path
import sys, json, hashlib, secrets
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent/'night_shift'))
import judge as j

KEY = 'oscar.ship'
VIEWS = ('flight','orbit','detail')
BRIEF = ('Keep the same dragon-shaped ship, spread wings and proportions. '
         'Judge realistic metal panels under changing angles, housings that fit the wing, '
         'and plausible dark segmented engine throats around localized blue-white emission. '
         'Which is more believable and visually coherent as a whole? '
         'Extra detail by itself earns no points. '+j.RUBRIC)
def read(p):
    return json.loads(p.read_text())
def require(test,reason):
    if not test:
        raise ValueError(reason)
def setup(root):
    for n in ('one','two'):
        d=root/n
        d.mkdir(exist_ok=False)
        card=j.bundle(d,'exam',j.exam_pairs(root/'exam'),j.EXAM)
        card.update(session=secrets.token_hex(12))
        j.write(d/'exam-key.json',card)
def ballots(root,stage):
    result=[]
    for n in ('one','two'):
        d=root/n
        key=read(d/(stage+'-key.json'))
        a={}
        for i in (1,2):
            packet=d/(stage+str(i))
            view=read(packet/'input.json')
            data=read(packet/'answers.json')
            require(set(view)==set(data),'incomplete page')
            a.update(data)
        result.append(j.decode(key['mapping'],a,exam=(stage=='exam')))
    return result
def qualified(root,model):
    exams=ballots(root,'exam')
    rec={'model':model,'maker':'ship-lab','rubric':j.RUBRIC,'examSource':j.digest(j.HERE/'exam.py'),'sessions':[]}
    for n,e in zip(('one','two'),exams):
        key=read(root/n/'exam-key.json')
        rec['examImages']=key['pairs']
        require(key['pairs']==j.fingerprints(j.exam_pairs(root/'exam'),j.EXAM),'stale exam')
        rec['sessions'].append({'exam':e,'session':key['session']})
    rec['scores']=j.qualify(rec,model)
    return rec
def images(root):
    return {KEY:[[root/v/(a+'.jpg') for a in VIEWS] for v in ('original','first')]}
def pack(root,model):
    qualified(root,model)
    for n in ('one','two'):
        d=root/n
        key=j.bundle(d,'look',images(root),{KEY:BRIEF})
        key['model']=model
        key['proofs']=evidence(root)
        j.write(d/'look-key.json',key)
def evidence(root):
    return {p.relative_to(root).as_posix():j.digest(p) for v in ('original','first')
            for p in sorted((root/v).iterdir()) if p.suffix in ('.glb','.json','.jpg')}
def decide(root,model):
    rec=qualified(root,model)
    expected=j.fingerprints(images(root),{KEY:BRIEF})
    for n,session,vote in zip(('one','two'),rec['sessions'],ballots(root,'look')):
        key=read(root/n/'look-key.json')
        require(key['model']==model and key['proofs']==evidence(root) and key['pairs']==expected,
                'changed images, proof or model')
        rec['pairs']=key['pairs']
        session['votes']=vote
    ok,reason=j.decide(rec,model,KEY,expected[KEY])
    rec.update(kept=ok,reason=reason,proofs=evidence(root))
    return rec
