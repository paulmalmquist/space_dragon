"""Audition only the pure synthesis part of the checked-in First Contact score."""
from pathlib import Path
import hashlib
import json
import re
import subprocess
import tempfile

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
RUNTIME = ROOT / 'unity/SpaceDragon/Assets/SpaceDragon/Runtime'
SHA = 'c7b112157eda9fbe8f8e125929093b28b31e661c92aef7af993b50dbf399dc08'
RATE = 22050
CUES = dict(Room=5, Yard=8, Signal=3.3, Impact=2.1, Near=1.2, Open=3.7,
            Scan=1.45, Floor=.22, Grass=.22, Block=1.65, FirstNote=2.8)


def contract():
    source = (RUNTIME / 'ContactSound.cs').read_text(encoding='utf-8')
    if hashlib.sha256(source.encode()).hexdigest() != SHA:
        raise ValueError('ContactSound changed. Recheck the mix and sample contract before comparing.')
    timing = (RUNTIME / 'FirstContactProgress.cs').read_text(encoding='utf-8')
    for name, t in [('SignalAt', .83), ('ImpactAt', 1.65), ('RevealDurationSeconds', 2.35)]:
        m = re.search(r'public const float ' + name + r' = ([.\d]+)f;', timing)
        if not m or float(m[1]) != t:
            raise ValueError('Opening timing changed at ' + name)
    return source


def baseline():
    source = contract()
    # Compile the unmodified pure PCM method, its lengths and its enum.
    # No Unity type, scene, private save, recorder or audio device is involved.
    body = source[source.index('const int SampleRate'):].rsplit('}', 2)[0]
    program = 'using System; using System.IO; class Dump {\n' + re.search(
        r'enum Sound \{[^}]*\}', source)[0] + '\n' + body + '''
        public static void Main() {
            Console.WriteLine(SampleRate);
            for (var n = Sound.Room; n < Sound.Count; ++n) {
                using var file = new BinaryWriter(File.Create(n + ".f32"));
                foreach (float v in Render(n)) file.Write(v);
            }
        }
    }'''
    with tempfile.TemporaryDirectory() as name:
        path = Path(name)
        (path / 'Program.cs').write_text(program, encoding='utf-8')
        (path / 'Offline.csproj').write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework>'
            '<OutputType>Exe</OutputType></PropertyGroup></Project>', encoding='utf-8')
        (path / 'NuGet.Config').write_text(
            '<configuration><packageSources><clear /></packageSources></configuration>', encoding='utf-8')
        subprocess.run(['dotnet', 'build', '--nologo', '-c', 'Release'], cwd=path, check=True)
        rate = subprocess.check_output(['dotnet', 'bin/Release/net8.0/Offline.dll'], cwd=path, text=True)
        if int(rate) != RATE or {p.stem for p in path.glob('*.f32')} != set(CUES):
            raise ValueError('Unexpected bank format')
        result = {k: np.fromfile(path / (k + '.f32'), dtype='<f4').astype(float) for k in CUES}
        for key, samples in result.items():
            if len(samples) != int(CUES[key] * RATE + .5):
                raise ValueError(key + ' duration mismatch')
        return result


if __name__ == '__main__':
    print(json.dumps({k: [len(x), float(np.max(abs(x))), float(np.std(x))]
                      for k, x in baseline().items()}))
