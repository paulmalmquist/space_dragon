"""Compile and inject the observer into an independent private player copy."""
from pathlib import Path
import os, shutil, subprocess, sys, json
repo=Path(__file__).resolve().parents[4]
base=repo/'artifacts/oscar/film'
base.mkdir(parents=True,exist_ok=True)
sdk=Path(r'C:/Program Files/Unity/Hub/Editor/6000.6.7f1/Editor/Data/DotNetSdk')
root=repo
name='SpaceDragon.OscarTake'
source=root/'tools/unity/oscar-voice/OscarTake.cs'
def compile(d,pre=False):
    managed=d/'Managed'
    options=['-target:library','-langversion:9.0','-optimize+','-debug:portable','-nostdlib+','-nologo','-utf8output',
             '-define:DEVELOPMENT_BUILD','-define:UNITY_STANDALONE_WIN','-nowarn:0169,0649,0282,1701,1702,0618',
             '-RuntimeMetadataVersion:v4.0.30319']
    for p in managed.glob('*.dll'):
        if p.stem in (name,'Assembly-CSharp') or (pre and p.stem=='SpaceDragon.Dogfight'):continue
        options.append('-r:"'+p.as_posix()+'"')
    dest=base/('fixture.dll' if pre else name+'.dll')
    options.extend(['-out:"'+dest.as_posix()+'"','"'+source.as_posix()+'"'])
    if pre:
        options.extend(['"'+(root/'unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/OscarVoice.cs').as_posix()+'"',
            '"'+(base/'fixture.cs').as_posix()+'"'])
    rsp=base/'take.rsp'
    rsp.write_text('\n'.join(options)+'\n')
    subprocess.run([sdk/'dotnet.exe',sdk/'sdk/8.0.318/Roslyn/bincore/csc.dll','-noconfig','@'+str(rsp)],check=True)
    if pre: return
    target=managed/(name+'.dll')
    assert not target.exists() or target.stat().st_nlink==1
    shutil.copyfile(dest,target)
    for item in ['ScriptingAssemblies','RuntimeInitializeOnLoads']:
        path=d/(item+'.json')
        assert path.stat().st_nlink==1
        config=json.loads(path.read_text(encoding='utf-8-sig'))
        if item=='ScriptingAssemblies':
            if name+'.dll' not in config['names']:
                config['names'].append(name+'.dll')
                config['types'].append(16)
        elif not any(a['assemblyName']==name for a in config['root']):
            config['root'].append(dict(assemblyName=name,nameSpace='SpaceDragon.Dogfight',className='OscarTake',methodName='Load',loadTypes=0,isUnityClass=False))
        path.write_text(json.dumps(config,separators=(',',':')),encoding='utf8')
def clone(src,dest):
    def copy(a,b):
        p=Path(a)
        if p.suffix in ('.assets','.resS','.resource','.exe','.dll') and not p.name.startswith(('SpaceDragon','Oscar')):os.link(a,b)
        else:shutil.copyfile(a,b)
    assert not dest.exists() and not dest.is_relative_to(src)
    shutil.copytree(src,dest,copy_function=copy,ignore=shutil.ignore_patterns('*BackUpThisFolder*','*.log','*BurstDebugInformation*'))
if __name__=='__main__':
    src=Path(sys.argv[1]).resolve(strict=True)
    data=src.parent/(src.stem+'_Data')
    assert src.is_file() and src.suffix.lower()=='.exe'
    if 'pre' in sys.argv:
        compile(data,True)
        sys.exit(0)
    assert (src.parent/'OscarSpeech.exe').is_file()
    dest=base/sys.argv[2]
    assert dest.parent==base and dest.name.isalnum()
    clone(src.parent,dest)
    compile(dest/data.name)
    print(dest/src.name)
