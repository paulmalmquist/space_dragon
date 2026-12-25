"""Nightly ship lab. An accepted design becomes the next challenger’s baseline, never a player edit."""
import argparse, base64, datetime, hashlib, json, os, shutil, subprocess, sys
from pathlib import Path
from rules import BASE, FILES, validate, verify, inspect_glb, require
from ballot import VIEWS, HERE, j, setup, pack, read, decide, qualified
from zoneinfo import ZoneInfo

NAMES={'flight':'Flight','orbit':'Wing panels','detail':'Engine'}
BEGIN=read(HERE/'first.json')
ANGLES=','.join(VIEWS)
REFERENCES=read(HERE/'sources.json')
DEFAULT={'version':0,'current':BASE,'last':None,'reviews':[], 'enabled':True,'previous':BASE}
def different(previous,trial):
    return validate(trial)!=validate(previous)
def proposal(state,patch=None):
    """Use visual feedback first. Explore unused combinations when a reader reports no further defect."""
    last=state['current']
    if patch is not None:
        require(set(patch)<=set(BEGIN)-{'plates'},'outside visual scope')
        proposal={**(BEGIN if last==BASE else last),**patch}
        require(different(last,proposal),'identical challenge')
        return proposal
    if last==BASE and not state['reviews']:
        return BEGIN
    base=BEGIN if last==BASE else last
    feedback=state['reviews'][-1]['next'].lower() if state['reviews'] else ''
    if any(t in feedback for t in ('seam','panel','grid','tile')):
        knobs=['gap','sweep','pitch']
    elif any(t in feedback for t in ('glare','gloss','plastic','shine','rough')):
        knobs=['rough','metal','grain']
    elif any(t in feedback for t in ('throat','exhaust','engine','nozzle')):
        knobs=['vanes','rough','metal']
    else:
        knobs=['trim','stripe','vanes','pitch','rough','sweep','grain','gap','metal']
    from rules import LIMITS
    import random
    rng=random.Random(j.stamp(state))
    seen={h['trial'] for h in state['reviews']}
    for i in range(60):
        trial=dict(base)
        k=rng.choice(knobs)
        if k=='vanes':
            trial[k]=rng.choice([12,14,16,18,20])
        else:
            lo,hi=LIMITS[k]
            trial[k]=round(max(lo,min(hi,base[k]+rng.choice([-1,1])*(hi-lo)*rng.uniform(.12,.34))),5)
        if different(last,trial) and j.stamp(trial) not in seen:
            return trial
    raise ValueError('no fresh trial for this brief')
def source(cache):
    folder=cache/'oscar'
    folder.mkdir(parents=True,exist_ok=True)
    for name,sha in FILES.items():
        f=folder/name
        if not f.exists():
            raw='https://media.githubusercontent.com/media/paulmalmquist/space_dragon/ef26fdd2ee94d6b8f055623d960755523ede1418/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/'
            tmp=folder/(name+'.part')
            subprocess.run(['curl','-fsSL','--retry','2','--max-time','180',raw+name,'-o',str(tmp)],check=True)
            require(j.digest(tmp)==sha,'source hash mismatch')
            tmp.replace(f)
    verify(folder)
    return folder
def book(state,day,trial):
    datetime.date.fromisoformat(day)
    require(state['enabled'] is True and (not state['last'] or state['last']<day),'paused or already completed')
    require(different(state['current'],trial) and trial!=BASE,'invalid proposal')
    require(j.stamp(trial) not in {r['trial'] for r in state['reviews']},'repeated trial')
    return {'prior':j.stamp(state),'date':day,'trial':trial}
def prepare(w,state,day,cache,patch):
    job=book(state,day,proposal(state,patch))
    w.mkdir(parents=True,exist_ok=False)
    j.write(w/'job.json',job)
    cache.mkdir(exist_ok=True,parents=True)
    src=source(cache)
    exe=os.getenv('BLENDER')
    if not exe:
        path=subprocess.check_output(['bash',str(HERE/'get-blender.sh'),str(cache/'bin')],text=True).strip()
        exe=str(Path(path)/'blender')
    env=dict(os.environ,OPENBLAS_NUM_THREADS='1',BLENDER=exe,SAMPLES='16',WIDTH='1200',ANGLES=ANGLES,SAVE_SOURCE='no')
    subprocess.run([sys.executable,str(j.HERE/'exam.py'),str(w/'exam')],env=env,check=True,timeout=300)
    setup(w)
    for label,r in [('original',state['current']),('first',job['trial'])]:
        path=w/(label+'.json')
        j.write(path,r)
        with (w/(label+'.log')).open('w') as out:
            subprocess.run([exe,'-b','--factory-startup','--disable-autoexec','-t','6','--python-exit-code','1',
                            '-P',str(HERE/'render.py'),'--',str(src),str(path),str(w/label)],
                           stdout=out,stderr=subprocess.STDOUT,check=True,timeout=900,env=env)
    check(w,state)
def check(w,state):
    job=read(w/'job.json')
    require(book(state,job['date'],job['trial'])==job,'stale state')
    mounts=None
    for folder,recipe in [('original',state['current']),('first',job['trial'])]:
        d=w/folder
        proof=read(d/'proof.json')
        require(proof['recipe']==recipe and proof['version']=='4.3.2' and proof['samples']==16
                and proof['width']==1200,'wrong proof')
        require(mounts is None or mounts==proof['mounts'],'mount moved')
        mounts=proof['mounts']
        for a in VIEWS:
            data=(d/(a+'.jpg')).read_bytes()
            require(data.startswith(b'\xff\xd8') and data.endswith(b'\xff\xd9') and len(data)>10000,'broken view')
        count=inspect_glb(d/'pods.glb',mounts) if recipe!=BASE else 720
        require(proof['podTriangles']==count,'wrong triangle count')
    return job
def advance(state,job,rec,feedback):
    require(job==book(state,job['date'],job['trial']),'stale result')
    require(feedback.strip() and len(feedback)<=320,'one concrete next observation required')
    out=dict(state)
    if rec['kept']:
        out.update(version=state['version']+1,previous=state['current'],current=job['trial'])
    row={'date':job['date'],'trial':j.stamp(job['trial']),'kept':rec['kept'],'next':feedback}
    out.update(last=job['date'],reviews=(state['reviews']+[row])[-60:])
    return out
def finish(w,state,model,summary,feedback):
    job=check(w,state)
    rec=decide(w,model)
    new=advance(state,job,rec,feedback)
    out=w/'ship'
    out.mkdir(exist_ok=False)
    rec.update(job=job,base=state['current'],sources=REFERENCES,scope='Blender only',summary=summary,feedback=feedback)
    j.write(out/'state.json',new)
    j.write(out/'review.json',rec)
    title='New study kept' if rec['kept'] else 'Previous study kept'
    data=dict(date=job['date'],revision='Study %02d'%new['version'],status=title,summary=summary,views=[])
    md=['# Space Dragon · '+title,'',job['date']+' · Blender comparison · Game unchanged','',summary,'',
        'The first picture in each pair is the previous study. The second is the challenger.','']
    for a in ('orbit','detail','flight'):
        view={'name':NAMES[a]}
        md+=['## '+NAMES[a],'']
        for label,folder in [('before','original'),('after','first')]:
            dest=out/(a+'-'+label+'.jpg')
            shutil.copyfile(w/folder/(a+'.jpg'),dest)
            view[label]='data:image/jpeg;base64,'+base64.b64encode(dest.read_bytes()).decode()
            md+=['**'+label.title()+'**','',f'![{NAMES[a]} {label}]({dest.name})','']
        data['views'].append(view)
    md+=['Both readers passed the visual exam. '+('Both preferred the challenger in both orders.' if rec['kept']
          else 'The challenger did not win both votes in both orders.'),'','[Review and source credits](review.json)','',
          (HERE/'CREDIT.md').read_text()]
    (out/'README.md').write_text('\n'.join(md))
    payload=json.dumps(data,ensure_ascii=True).replace('<',r'\u003c')
    (w/'Space-Dragon-Ship.html').write_text((HERE/'phone.html').read_text().replace('{{DATA}}',payload))
    print(title,new['version'],rec['scores'])
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('stage',choices=['prepare','qualify','score','finish'])
    p.add_argument('work',type=Path)
    p.add_argument('--state',type=Path,required=True)
    p.add_argument('--cache',type=Path,default=Path.home()/'.cache'/'space-dragon-proof')
    p.add_argument('--date',default=datetime.datetime.now(ZoneInfo('America/New_York')).date().isoformat())
    p.add_argument('--tune',type=json.loads,help='optional numerical overrides from the prior visual critique')
    p.add_argument('--model')
    p.add_argument('--summary')
    p.add_argument('--next',dest='feedback')
    a=p.parse_args()
    w=a.work.resolve()
    state=read(a.state)
    if a.stage=='prepare':
        prepare(w,state,a.date,a.cache.resolve(),a.tune)
        return
    require(a.model and a.model.strip(),'reader model required')
    check(w,state)
    if a.stage=='qualify':
        pack(w,a.model)
        print('Scores:',qualified(w,a.model)['scores'])
    elif a.stage=='score':
        r=decide(w,a.model)
        print(r['kept'],r['reason'],[s['votes'] for s in r['sessions']])
    else:
        require(a.summary and a.feedback,'supply summary and next observation')
        finish(w,state,a.model,a.summary,a.feedback)
if __name__=='__main__':
    main()
