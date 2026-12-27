"""Assemble the minimal public checkout on a fresh Linux runner without local git."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import argparse, re, subprocess

FILES = ['night_shift/'+n for n in ('exam.py','judge.py','briefs.json')]
FILES += ['dragon-lab/'+n for n in ('loop.py','rules.py','ballot.py','render.py','surface.py',
    'test_loop.py','sources.json','first.json','original.json','CREDIT.md','get-blender.sh','phone.html')]
def main():
    p=argparse.ArgumentParser()
    p.add_argument('code')
    p.add_argument('gallery')
    a=p.parse_args()
    if not all(re.fullmatch('[0-9a-f]{40}',x) for x in (a.code,a.gallery)):
        raise ValueError('immutable commit IDs required')
    def get(item):
        rev,path,dest=item
        target=Path(dest)
        target.parent.mkdir(parents=True,exist_ok=True)
        if target.exists():
            raise FileExistsError(dest)
        url='https://raw.githubusercontent.com/paulmalmquist/space_dragon/'+rev+'/'+path
        subprocess.run(['curl','-fsSL','--retry','2','--max-time','60',url,'-o',str(target)],check=True)
    queue=[(a.code,'tools/'+x,'tools/'+x) for x in FILES]
    queue.extend((a.gallery,'ship/'+n,n) for n in ('state.json','review.json'))
    with ThreadPoolExecutor(max_workers=5) as workers:
        list(workers.map(get,queue))
if __name__=='__main__':
    main()
