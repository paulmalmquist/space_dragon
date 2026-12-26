// The Windows scripts only ever ran on the Lenovo, so a mistake cost an evening there.
// GitHub's Linux machines have PowerShell 7. It cannot stand in for Windows PowerShell 5.1
// or for Unity. It does catch a script that cannot be read, and it checks the two pure parts.
import assert from 'node:assert/strict';
import test from 'node:test';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, utimesSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join, resolve } from 'node:path';
import { townCases } from '../tools/phase0/next.mjs';
import { exe } from '../tools/phase0/measure.mjs';
import { player } from '../tools/phase0/front-door.mjs';

const shell = ['pwsh', process.env.PWSH_PATH].filter(Boolean)
  .find(name => spawnSync(name, ['-NoProfile', '-Command', 'exit 0']).status === 0);
const skip = shell ? false : 'PowerShell 7 is not installed here';
const pwsh = (...args) => execFileSync(shell, ['-NoProfile', ...args], { encoding: 'utf8' });

test('the play menu knows every player the runner builds', () => {
  const menu = readFileSync('tools/play/menu.ps1', 'utf8');
  assert.equal(menu.match(/exe = '([^']+)'/)[1], player);
  for (const file of new Set(Object.values(exe))) assert(menu.includes("'" + file + "'"), file);
});

test('every Windows script can be read', { skip }, () => {
  const files = execFileSync('git', ['ls-files', '--cached', '--others', '--exclude-standard', '-z', '*.ps1'], { encoding: 'utf8' }).split('\0').filter(Boolean);
  assert(files.length > 10);
  const list = files.map(f => "'" + resolve(f).replaceAll("'", "''") + "'").join(',');
  const found = pwsh('-Command', `foreach ($f in @(${list})) { $t = $null; $e = $null
    [void][Management.Automation.Language.Parser]::ParseFile($f, [ref]$t, [ref]$e)
    foreach ($x in $e) { "$f $($x.Extent.StartLineNumber) $($x.Message)" } }`);
  assert.equal(found.trim(), '');
});

test('PowerShell and Node expect the same Town Drive cases', { skip }, () => {
  const seen = JSON.parse(pwsh('-Command', "& './tools/unity/Get-TownDriveCases.ps1' | ConvertTo-Json -Depth 4"));
  assert.equal(seen.total, townCases(resolve('unity/SpaceDragon/Builds')));
  assert.equal(seen.total, seen.editMode + seen.scene);
  assert(seen.classes.length >= 20 && seen.classes.every(c => c.cases > 0));
});

test('the play menu opens the newest finished game and skips a failed build', { skip }, t => {
  const parent = mkdtempSync(join(tmpdir(), 'sd-menu-'));
  t.after(() => rmSync(parent, { recursive: true, force: true }));
  const now = join(parent, 'game/unity/SpaceDragon/Builds');
  const before = join(parent, 'Space Dragon players/2026-12-21-d51f877/Builds');
  const put = (folder, id, result, when) => {
    const file = join(folder, id==='FrontDoor' ? player : exe[id]);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, 'player');
    const receipt = join(dirname(file), id === 'TownDrive' ? 'town-drive-build-receipt.json' : 'build-receipt.json');
    writeFileSync(receipt, JSON.stringify({ result }));
    utimesSync(receipt, when, when);
  };
  const monday = new Date(2026, 11, 21, 17, 29), friday = new Date(2026, 11, 25, 12, 5);
  put(now, 'FrontDoor', 'Succeeded', friday);
  put(now, 'TownDrive', 'Succeeded', friday);
  put(before, 'TownDrive', 'Succeeded', monday);
  put(now, 'LukeArena', 'Failed', friday);
  put(before, 'LukeArena', 'Succeeded', monday);
  const menu = pwsh('-File', 'tools/play/menu.ps1', '-Repo', join(parent, 'game'), '-List');
  const line = name => menu.split(/\r?\n/).find(l => l.includes(name));
  assert.match(line('Space Dragon Story'), /^  1 .*built Dec 25, 12:05 PM/);
  assert.match(line('garden center'), /built Dec 25, 12:05 PM/);
  assert.match(line('Arena with Dad'), /built Dec 21, 5:29 PM/);
  assert.match(line('Dogfight'), /not built yet/);
  // The first steps and return key fit above the prompt in an 80x24 window.
  assert.match(menu, /Story +Arrows.*Enter/);
  assert.match(menu, /Home +.*W.*Space/);
  assert.match(menu, /Arena +.*W.*T asks Dad/);
  assert.match(menu, /Dogfight +.*mouse.*left click/);
  assert.match(menu, /Alt\+F4/);
  const rows = menu.trimEnd().split(/\r?\n/);
  assert(rows.length < 24 && rows.every(row => row.length < 80));
  // Story first, then seven standalone programs. Orbit opens from Liftoff.
  assert.equal(menu.match(/^ {2}\d /gm).length, 1 + new Set(Object.values(exe)).size);
});
