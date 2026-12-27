"""python3 tools/pretend/run.py > trials.md   (Python 3.10+, .NET 8)"""
import csv
import io
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parent
N = 32


def execute(name, *args):
    command = ['dotnet', 'run', '-c', 'Release', '--project', str(ROOT / name), '--', *args]
    return subprocess.check_output(command, text=True, encoding='utf-8',
                                   env=dict(os.environ, DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1'))


def report(raw, dogfight):
    rows = csv.DictReader(io.StringIO(raw[raw.index('level,player,setting'):]))
    data = {(r['level'], r['player'], int(r['setting'])): r for r in rows}
    people = list(dict.fromkeys(key[1] for key in data))
    assert len(people) == 8

    def table(title, columns, values):
        print('\n### ' + title + '\n')
        print('| Player | ' + ' | '.join(columns) + ' |')
        print('|---|' + '---:|' * len(columns))
        for name in people:
            print('| ' + name + ' | ' + ' | '.join(values(name)) + ' |')

    def pair(a, b, key):
        return f'{a[key]} → {b[key]}'

    def feedback(name):
        for level in ('ring', 'yard'):
            off, on = [data[level, name, m] for m in (0, 1)]
            assert on['missed'] == '0'
            assert all(off[k] == on[k] for k in ('finished','median','three','presses'))
            yield pair(off, on, 'missed') if int(off['presses']) else '—'
            yield pair(off, on, 'quietMax')

    def result(level, name):
        off, on = [data[level, name, m] for m in (0, 2 if level == 'ring' else 3)]
        alone = data.get((level, name, 4), off)
        without = data.get((level, name, 5), on)
        yield pair(off, on, 'finished')
        yield pair(off, on, 'median')
        field = 'three' if level == 'ring' else 'caught'
        yield pair(off, on, field)
        yield pair(alone, without, 'median')
        yield pair(alone, without, field)

    print('# What changes when we take one thing away?\n')
    print(f'{N} seeded runs per row, five minutes each. Arrows read from today to one switch on. '
          'Times are median seconds among finishes. These are programs, not playtests.')
    for level, mode in [('ring',2),('yard',3)]:
        old, new = (data[level,'Three',m] for m in (0, mode))
        print(f"\n**Three, {level}** finished {pair(old,new,'finished')} of {N}. "
              f"Within two minutes, {pair(old,new,'under120')}.")
        assert int(new['finished']) >= int(old['finished'])
    table('Answer each press', ['Silent ring','Longest gap (s)','Silent yard','Longest gap (s)'],feedback)
    print('\nSilent counts fresh button presses with no matching event. Gaps count seconds without any rule event, even while moving.')
    table('Battle ring', ['Finished','Seconds','3 stars','No Dad (s)','No Dad 3 stars'],lambda name: result('ring',name))
    table('Stealth yard', ['Finished','Seconds','Caught','Direct (s)','Direct caught'],lambda name: result('yard',name))
    print('\nNo Dad suppresses calls. Direct skips the planned cover stop. Players already doing those things keep their original runs. '
          'Caught means at least one floodlight return. A dash means no presses or no finish.\n')
    assert data['ring','Masher',2]['finished'] == str(N) and data['ring','Masher',2]['three']=='0'
    assert int(data['ring','Adult',2]['three']) > N/2
    assert float(data['ring','Adult',2]['median']) < float(data['ring','Adult',5]['median'])
    assert int(data['yard','Runner',3]['caught']) > N/2
    assert int(data['yard','Sneaker',3]['hid']) > N/2
    assert float(data['yard','Sneaker',3]['median']) < float(data['yard','Runner',3]['median'])
    assert int(data['yard','Three',3]['under120']) > N/2
    print(dogfight[dogfight.index('### Dogfight'):].strip())


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    report(execute('Arena.csproj', str(N)), execute('dogfight/Dogfight.csproj'))
