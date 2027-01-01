"""Parent-controlled staging and launch for the exclusive Windows player slot."""
from pathlib import Path
import csv,io,json,os,subprocess as sp,sys
from stage import sdk, base as root
game=root/'Review'/'SpaceDragonStory.exe'
data=game.parent/(game.stem+'_Data')
managed=data/'Managed'
assembly='SpaceDragon.OscarChecks'
config=['ScriptingAssemblies.json','RuntimeInitializeOnLoads.json']
def clear():
    names=sp.check_output(['tasklist.exe','/FO','CSV','/NH'],creationflags=sp.CREATE_NO_WINDOW).decode('mbcs',errors='replace')
    for row in csv.reader(io.StringIO(names)):
        if row and row[0].lower().startswith(('unity.exe','spacedragon','oscarspeech.exe')):
            raise RuntimeError('Hold the review copy until process exits: '+row[0])
def publish(path,content):
    assert path.resolve().parent in (data,managed)
    if path.exists():
        if path.read_bytes()==content:return
        assert path.stat().st_nlink==1 and not path.is_symlink()
    tmp=path.with_name(path.name+'.oscar-new')
    with tmp.open('xb') as out:out.write(content)
    os.replace(tmp,path)
def build():
    clear()
    temp=root/(assembly+'.dll')
    lines=['-target:library','-langversion:9.0','-optimize+','-debug:portable','-nostdlib+','-nologo','-utf8output',
           '-define:DEVELOPMENT_BUILD','-define:UNITY_STANDALONE_WIN','-nowarn:0169,0649,0282,1701,1702,0618',
           '-RuntimeMetadataVersion:v4.0.30319']
    for p in managed.glob('*.dll'):
        if p.stem not in (assembly,'SpaceDragon.OscarTake','Assembly-CSharp'): lines.append('-r:"'+p.as_posix()+'"')
    lines.extend(['-out:"'+temp.as_posix()+'"','"'+(Path(__file__).with_name('Checks.cs')).as_posix()+'"'])
    rsp=root/'checks.rsp'
    rsp.write_text('\n'.join(lines)+'\n')
    sp.run([sdk/'dotnet.exe',sdk/'sdk/8.0.318/Roslyn/bincore/csc.dll','-noconfig','@'+str(rsp)],check=True)
    modified={}
    for file in config:
        path=data/file
        assert path.stat().st_nlink==1 and not path.is_symlink()
        cfg=json.loads(path.read_text(encoding='utf-8-sig'))
        if file==config[0]:
            assert len(cfg['names'])==len(cfg['types'])
            if assembly+'.dll' not in cfg['names']:
                cfg['names'].append(assembly+'.dll')
                cfg['types'].append(16)
            assert cfg['names'].count(assembly+'.dll')==1
        else:
            entries=cfg['root']
            if not any(e['assemblyName']==assembly for e in entries):
                entries.append(dict(assemblyName=assembly,nameSpace='SpaceDragon.Dogfight',className='OscarChecks',methodName='Load',loadTypes=0,isUnityClass=False))
            assert sum(e['assemblyName']==assembly for e in entries)==1
        modified[path]=json.dumps(cfg,separators=(',',':')).encode()
    clear()
    publish(managed/temp.name,temp.read_bytes())
    for p,raw in modified.items():publish(p,raw)
    print('Observer staged at',managed/temp.name)
def run(mode,label):
    clear()
    assert mode in ['trial','combat'] and label.isalnum()
    assert (managed/(assembly+'.dll')).is_file()
    out=root/label
    log=root/(label+'.log')
    assert not out.exists() and not log.exists()
    out.mkdir()
    args=[game,'-oscarCombat' if mode=='combat' else '-oscarCockpit','-cockpit','-screen-width','960','-screen-height','540','-screen-fullscreen','0','-logFile',log]
    env=dict(os.environ,OSCAR_CHECKS=str(out))
    for key in ['REEL_PIPE','OSCAR_MODE','OSCAR_PROOF']:env.pop(key,None)
    p=sp.run(args,cwd=game.parent,env=env,timeout=210)
    if (out/'checks.txt').exists():
        for line in (out/'checks.txt').read_text().splitlines():
            if 'FAIL' in line or line.startswith('mode='):print(line)
    if not (out/'result.txt').exists():raise RuntimeError('Missing result. See '+str(log))
    sys.exit(p.returncode)
if __name__=='__main__':
    if sys.argv[1:]==['stage']:build()
    elif len(sys.argv)==3:run(*sys.argv[1:])
    else:raise SystemExit('Usage: checks.py stage | trial <new label> | combat <new label>')
