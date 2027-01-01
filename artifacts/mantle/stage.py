from pathlib import Path
import sys, json, subprocess as sp, shutil, os, hashlib
q=Path(__file__).parent.resolve()
cad=Path('C:/Projects/sd-flyer/artifacts/cadence')
e=Path('C:/Projects/sd-slingshot/artifacts/floorplan/ensemble')
src=e/'union/Live'
player=q/'Player'
data='SpaceDragonStory_Data'
sdk=Path("C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Data/DotNetSdk")
dll='SpaceDragon.Crossing'
def sha(f):
    with open(f,'rb') as st:return hashlib.file_digest(st, 'sha256').hexdigest()
def hashes(path):
    return {str(p.relative_to(path)):sha(p) for p in (path/'SpaceDragonStory.exe',path/data/'Managed/SpaceDragon.Dogfight.dll',path/data/'Managed/SpaceDragon.Family.dll',path/data/'resources.assets',path/data/'resources.assets.resS',path/'build.txt',path/data/'level6',path/data/'globalgamemanagers',path/'build-code-word.json') if p.exists()}
def compile(managed):
    old=(cad/'bin/SpaceDragon.Dogfight.rsp').read_text(encoding='utf-8-sig').splitlines()
    opt=[x for x in old if x.startswith('-') and not x.startswith(('-out:','-r:'))]+['-define:DEVELOPMENT_BUILD','-define:UNITY_STANDALONE_WIN']
    opt+=['-r:"'+x.as_posix()+'"' for x in managed.glob('*.dll') if x.stem not in (dll,'Assembly-CSharp')]
    opt+=['-out:"'+(q/(dll+'.dll')).as_posix()+'"','"'+(q/'Tour.cs').as_posix()+'"']
    rsp=q/'observer.rsp'
    rsp.write_text('\n'.join(opt),encoding='utf8')
    sp.run([sdk/'dotnet.exe',sdk/'sdk/8.0.318/Roslyn/bincore/csc.dll','-noconfig','@'+str(rsp)],cwd=q,check=True)
    print('Observer',sha(q/(dll+'.dll')))
def link_or_copy(a,b):
    p=Path(a)
    if p.suffix in ('.assets','.resS','.resource') and p.stat().st_size>2_000_000:os.link(a,b)
    else:shutil.copyfile(a,b)
def stage():
    print((src/'build.txt').read_text()[:550])
    assert not player.exists() and (src/data/'level6').exists()
    shutil.copytree(src,player,copy_function=link_or_copy,ignore=shutil.ignore_patterns('*BackUpThisFolder*','*.log','*BurstDebugInformation*'))
    root=player/data
    assets=hashes(src)
    assert assets==hashes(player) and len(assets)>=6
    (q/'baseline.json').write_text(json.dumps(assets,indent=2))
    for name in ['ScriptingAssemblies','RuntimeInitializeOnLoads']:
        p=root/(name+'.json')
        assert p.stat().st_nlink==1
        meta=json.loads(p.read_text(encoding='utf-8-sig'))
        if name=='ScriptingAssemblies':
            meta['names'].append(dll+'.dll')
            meta['types'].append(16)
        else:
            print([r['assemblyName']+':'+r['className']+'.'+r['methodName'] for r in meta['root'] if r['assemblyName'].startswith('SpaceDragon')])
            meta['root']=[r for r in meta['root'] if r['assemblyName']!='SpaceDragon.FrontDoor' and r['className']!='FrontDoorHost']
            meta['root'].append(dict(assemblyName=dll,nameSpace='SpaceDragon.Dogfight',className='WatchcrewFlight',methodName='Load',loadTypes=0,isUnityClass=False))
        p.write_text(json.dumps(meta,separators=(',',':')),encoding='utf8')
if __name__=='__main__':
    if 'test' in sys.argv:compile(cad/'Play/SpaceDragonDogfight_Data/Managed')
    elif 'check' in sys.argv:assert hashes(player)==hashes(src)==json.loads((q/'baseline.json').read_text());print('Sources match.')
    else:
        if not player.exists():stage()
        managed=player/data/'Managed'
        compile(managed)
        dst=managed/(dll+'.dll')
        assert not dst.exists() or dst.stat().st_nlink==1
        shutil.copyfile(q/dst.name,dst)
