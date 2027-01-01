"""Stage only the local Windows Mono Town Drive assembly on a copy of SKYLINE."""
from pathlib import Path
import hashlib
import io
import json
import os
import shutil
import subprocess as sp
import sys
import tarfile

here = Path(__file__).resolve().parent
repo = here.parents[1]
src = Path('unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime')
sdk = Path(os.environ['ProgramFiles'])/'Unity/Hub/Editor/6000.6.7f1/Editor/Data/DotNetSdk'
downloads = Path.home()/'Downloads'
base = downloads/'Space Dragon SKYLINE/Play'
dest = downloads/'Space Dragon SIDEWALK/Play'
local = Path(sys.argv[1]).resolve()
work = local/'compile'
assembly = 'SpaceDragon.TownDrive.Runtime'
data = dest/'SpaceDragonStory_Data'
managed = data/'Managed'
extras = data/'StreamingAssets/TownDriveLocal'
if not base.is_dir() or local.is_relative_to(repo):
    raise RuntimeError('Need the local SKYLINE player and a private work directory')
if not dest.exists():
    shutil.copytree(base, dest)
work.mkdir(exist_ok=True, parents=True)

def digest(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()

def install(file, target):
    if not target.resolve().is_relative_to(dest.resolve()) or dest.resolve() == base.resolve():
        raise ValueError(target)
    if target.exists() and target.stat().st_nlink != 1:
        raise ValueError('Refusing shared target')
    shutil.copyfile(file, target)

def git(*args):
    return sp.check_output(['git', '-C', repo, *args])

# This player has PALMETTO scene bindings and two later shared-cast files.
# Do not replace its serialization contracts with those of the current Editor tree.
files = {}
archive = git('archive', '--format=tar', 'a644fb24', src.as_posix()+'/*.cs')
with tarfile.open(fileobj=io.BytesIO(archive)) as tar:
    for item in tar:
        path = Path(item.name)
        if path.parent == src and path.suffix == '.cs':
            files[path.name] = tar.extractfile(item).read().decode('utf-8-sig')
for name in ('TownDriveVanHinge.cs', 'TownDriveAfternoonView.cs'):
    files[name] = git('show', 'd6ac2b0d:'+(src/name).as_posix()).decode('utf-8-sig')
for pattern in ('TownDriveStreetscape.cs', 'TownDriveSuburb.cs', 'TownDriveLawn*.cs'):
    for path in (repo/src).glob(pattern):
        files[path.name] = path.read_text(encoding='utf-8-sig')

def change(name, before, after):
    if files[name].count(before) != 1:
        raise ValueError(f'Unexpected source version in {name} at {before}')
    files[name] = files[name].replace(before, after)

change('TownDriveExperience.cs', 'new TownDriveStreetscape(transform, session.Simulation.Route, GardenOrigin)',
       'new TownDriveStreetscape(transform, session.Simulation.Route, GardenOrigin, mapRoot)')
change('TownDriveExperience.Check.cs', 'if (BeginPropReview())',
       'if (BeginSidewalk()) return new CheckStore();\n            if (BeginPropReview())')
change('TownDriveExperience.cs', 'private void OnDestroy()\n        {',
       'private void OnDestroy()\n        {\n            EndSidewalk();')
change('TownDriveLawn.Grade.cs', 'if (walk) walks++; else banks++;',
       'if (walk) { SidewalkStreet.Register(filter, v, n); walks++; } else banks++;')
change('TownDriveLawn.Grade.cs', 'float flat = Mathf.Min(length-.45f,5.96f);',
       'if (SidewalkStreet.Apron(lot, x, radius, At, concrete.Section)) return;\n'
       '                    float flat = Mathf.Min(length-.45f,5.96f);')
change('TownDriveSuburb.cs', 'uv.Add(new Vector2(x, depth) * .29f);',
       'uv.Add(SidewalkStreet.ApronUV(lot, points[points.Count - 1], x, depth));')
change('TownDriveLawn.Grade.cs', 'string name = filter.name;', 'string name = filter.name; SidewalkStreet.Road(filter);')
change('TownDriveLawn.Grade.cs', 'void Cap(Vector3 a,', '''public void Section(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool first,bool last)
            {
                Quad(a,b,c,d);
                if (first) Quad(a,c,a-Vector3.up*.21f,c-Vector3.up*.21f);
                if (last) Quad(b,d,b-Vector3.up*.21f,d-Vector3.up*.21f);
            }
            void Cap(Vector3 a,''')
change('TownDriveLawn.cs', 'Plant(host, lots, map, route);', 'Plant(host, lots, map, route); EdgeLeaves(host);')
parts = [''] + ([] if '--street' in sys.argv else ['people','motion']) + ([] if '--early' in sys.argv else ['town'])
for part in parts:
    for f in (here/part).glob('*.cs'):
        if f.name in files:
            raise ValueError(f.name)
        files[f.name] = f.read_text(encoding='utf-8-sig')
for name, code in files.items():
    (work/name).write_text(code, encoding='utf-8', newline='\n')
options = ['-target:library','-langversion:9.0','-optimize+','-debug:portable','-nostdlib+','-nologo',
           '-utf8output','-nowarn:0169,0649,0282,1701,1702,0618','-RuntimeMetadataVersion:v4.0.30319',
           '-define:TOWN,DEVELOPMENT_BUILD,UNITY_STANDALONE_WIN,UNITY_STANDALONE,UNITY_6000_6_OR_NEWER']
if 'people' in parts:
    options.append('-define:PEOPLE')
if 'town' in parts:
    options.append('-define:FRONTAGES')
refs = json.loads(git('show', 'd6ac2b0d:'+(src/(assembly+'.asmdef')).as_posix()))['references']
options += ['-r:"'+p.as_posix()+'"' for p in sorted(managed.glob('*.dll'))
            if p.stem in refs or (not p.stem.startswith('SpaceDragon.') and p.stem != 'Assembly-CSharp')]
options += ['-out:'+assembly+'.dll'] + ['"'+n+'"' for n in sorted(files)]
(work/'csc.rsp').write_text('\n'.join(options))
compiler = next(sdk.glob('sdk/*/Roslyn/bincore/csc.dll'))
sp.run([sdk/'dotnet.exe', compiler, '-noconfig', '@csc.rsp'], cwd=work, check=True)
if '--check' in sys.argv:
    sys.exit()
streams = {'people':['luke.bin','lyla.bin'],'motion':['gaits.bin'],'town':['frontages.bin']}
for part in parts:
    for name in streams.get(part, []):
        install(local/part/name, extras/name)
for ext in ('.dll','.pdb'):
    install(work/(assembly+ext), managed/(assembly+ext))
receipt = dict(base=digest(base/data.name/'Managed'/(assembly+'.dll')),
               player=digest(managed/(assembly+'.dll')),
               inputs={f.name:digest(f) for f in extras.iterdir() if f.is_file()},
               sources={n:digest(work/n) for n in files})
(work/'source.json').write_text(json.dumps(receipt, indent=2))
print(receipt['player'])
