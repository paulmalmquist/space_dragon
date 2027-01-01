from stage import *
managed=player/data/'Managed'
name='SpaceDragon.Dogfight.dll'
target=q/name
source=q.parents[1]/'unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight'
old=(cad/'bin/SpaceDragon.Dogfight.rsp').read_text(encoding='utf-8-sig').splitlines()
opt=[x.replace((e/'Crew/SpaceDragonDogfight_Data/Managed').as_posix(),managed.as_posix()).replace((cad/'Crew/SpaceDragonDogfight_Data/Managed').as_posix(),managed.as_posix()) for x in old if x.startswith('-') and not x.startswith('-out:')]
assert all(managed.as_posix() in x for x in opt if x.startswith('-r:'))
opt+=['-out:"'+target.as_posix()+'"']+['"'+x.as_posix()+'"' for x in sorted(source.glob('*.cs'))]
rsp=q/'game.rsp'
rsp.write_text('\n'.join(opt))
sp.run([sdk/'dotnet.exe',sdk/'sdk/8.0.318/Roslyn/bincore/csc.dll','-noconfig','@'+str(rsp)],cwd=q,check=True)
dst=managed/name
assert dst.stat().st_nlink==1
shutil.copyfile(target,dst)
print(sha(dst))
