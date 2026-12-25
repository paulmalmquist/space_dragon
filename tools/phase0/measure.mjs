// Measure native player presents, never encoder timestamps or an Editor window.
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { mkdirSync, readFileSync, readdirSync, writeFileSync, statSync } from 'node:fs';
import { basename, join, resolve } from 'node:path';
import { parseArgs } from 'node:util';

export const exe = {
  FirstContact: 'Windows/SpaceDragon.exe', TownDrive: 'TownDriveWindows/TownDrive.exe',
  LukePlayground: 'Playground/Windows/LukePlayground.exe', LukeArena: 'Arena/Windows/LukeArena.exe',
  RelayRun: 'RelayRun/Windows/RelayRun.exe', Dogfight: 'DogfightWindows/SpaceDragonDogfight.exe',
  LaunchLab: 'LaunchWindows/SpaceDragonLaunch.exe', OrbitLab: 'LaunchWindows/SpaceDragonLaunch.exe',
};
const digest = data => createHash('sha256').update(data).digest('hex');
const check = (ok, why) => { if (!ok) throw Error(why); };
const json = path => JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, ''));

// Raw observations are separate from the route and identity checks.
const marker = /^\d+\.\d+ \[(?:P0|Phase0\w+)\] (PASS|FAIL) (.*)/;

export function driverOutcomes(run, id) {
  const checks = [];
  for (const event of run.events) {
    const m = marker.exec(event);
    if (!m) continue;
    if (id === 'LaunchLab' && m[2].startsWith('orbit.')) continue;
    if (id === 'OrbitLab' && !m[2].startsWith('orbit.')) continue;
    checks.push({name:m[2].split(' t=')[0],passed:m[1]==='PASS'});
  }
  if (id === 'Dogfight') {
    const counters = run.events.filter(e => e.includes('[P0] DOGFIGHT t='));
    for (const key of ['lasers','hits','rolls','breath','damage','repaired','camera','kills']) {
      const peak = Math.max(0,...counters.map(e => Number(e.match(new RegExp(' '+key+'=(\\d+)'))?.[1] ?? 0)));
      checks.push({ name:key+' observed in native encounter',passed:peak>0 });
    }
  }
  return checks;
}

export function summarize(frames) {
  check(frames.length >= 2 && frames.every(n => Number.isFinite(n) && n > 0), 'Invalid frame intervals');
  const sorted = [...frames].sort((a, b) => a - b);
  const count = frames.length, ms = frames.reduce((a, b) => a + b, 0);
  const percentile = p => sorted[Math.ceil(count * p) - 1];
  // Preserve short hitches in the display. Percentiles always use the full sample.
  const stride = Math.ceil(count / 240), peaks = [];
  for (let i = 0; i < count; i += stride) peaks.push(Math.max(...frames.slice(i, i + stride)));
  return { count, seconds: ms / 1000, fps: 1000 * count / ms, median: (sorted[(count - 1) >> 1] + sorted[count >> 1]) / 2,
    p95: percentile(.95), p99: percentile(.99), worst: sorted.at(-1), over33: frames.filter(n => n > 33).length,
    over50: frames.filter(n => n > 50).length, peaks, stride };
}

// --v1_metrics has a fixed set of simple columns. Reject ambiguous multi-chain captures.
export function parsePresents(text, scene, pid) {
  check(Object.hasOwn(exe, scene) && Number.isInteger(pid) && pid > 0, 'Missing native scene or PID');
  const fields = s => s.split(',').map(x => x.trim().replace(/^"|"$/g, ''));
  const [header, ...rows] = text.trim().split(/\r?\n/);
  const columns = fields(header);
  const [app, proc, swap, time] = ['Application','ProcessID','SwapChainAddress','MsBetweenPresents'].map(k => {
    const i = columns.indexOf(k);
    check(i >= 0 && i === columns.lastIndexOf(k), 'Missing or duplicated PresentMon field ' + k);
    return i;
  });
  const frames = [], chains = new Set();
  for (const [index, row] of rows.entries()) {
    const cells = fields(row);
    check(cells.length === columns.length && Number(cells[proc]) === pid &&
      cells[app].toLowerCase() === basename(exe[scene]).toLowerCase(), 'Unexpected process or malformed CSV');
    chains.add(cells[swap]);
    check(cells[swap] && chains.size === 1, 'Expected one player swap chain');
    // The first delta may start before the selected measurement window.
    if (index === 0) continue;
    frames.push(Number(cells[time]));
  }
  return summarize(frames);
}

export function readTiming(root, scene, revision, buildId, section = 'play') {
  const dir = join(root, 'Performance');
  const logs = readdirSync(dir).filter(file => file.startsWith(scene + '-' + section + '-') && file.endsWith('.json')).sort().reverse();
  for (const log of logs) {
    const m = json(join(dir, log));
    if (m.scene !== scene || m.revision !== revision || m.buildId !== buildId || m.section !== section) continue;
    check(m.source === 'PresentMon' && m.recording === false && m.fixedStep === false, 'Timing provenance missing');
    const raw = readFileSync(join(dir, log.slice(0, -5) + '.csv'));
    check(m.csvSha256 === digest(raw), 'PresentMon file changed');
    const stats = parsePresents(raw.toString('utf8'), scene, m.pid);
    return { ...stats, backend: m.backend, resolution: m.resolution, quality: m.quality,
      memoryMiB: m.memoryMiB, cpuSeconds: m.cpuSeconds, section, loadMs: m.loadMs ?? null };
  }
  return null;
}

function measure() {
  check(process.platform === 'win32', 'Requires a visible Windows player and PresentMon console');
  const { values: v, positionals } = parseArgs({ allowPositionals: true, options: {
    presentmon: { type:'string' }, seconds: { type:'string', default:'60' }, delay: { type:'string', default:'5' },
    backend: { type:'string' }, resolution: { type:'string' }, quality: { type:'string' }, 'load-ms': { type:'string' },
    section: { type:'string', default:'play' }, 'realtime-only': { type:'boolean' },
  }});
  const [scene] = positionals, section = v.section, seconds = Number(v.seconds), delay = Number(v.delay);
  check(positionals.length === 1 && Object.hasOwn(exe, scene), 'Specify one scene ID');
  check(['play','transition'].includes(section) && Number.isInteger(seconds) && seconds >= 1 && seconds <= 900 &&
    Number.isInteger(delay) && delay >= 0 && delay <= 120, 'Check section, duration and delay');
  check(v['realtime-only'], 'Confirm no recorder, rehearsal or fixed timestep with --realtime-only');
  check(v.backend && v.quality && /^\d{3,5}x\d{3,5}$/.test(v.resolution), 'Specify actual --backend --quality --resolution WIDTHxHEIGHT');
  const loadMs = v['load-ms'] == null ? null : Number(v['load-ms']);
  check(loadMs === null || (Number.isFinite(loadMs) && loadMs > 0), 'Loading time must be a measured positive duration');
  const revision = execFileSync('git', ['rev-parse','HEAD'], {encoding:'utf8'}).trim();
  const root = resolve('artifacts/phase-0-review'), folder = join(root, 'Performance');
  const win = json(join(root, 'BuildReceipts/windows.json'));
  const row = win.scenes.find(x => x.id === scene);
  check(win.preflight === 'PASS' && win.editor === '6000.6.7f1' && win.revision === revision && row?.build === 'BUILT' && row.target === 'StandaloneWindows64' && row.buildId,
    'Rebuild this revision and select the verified native player');
  const player = resolve('unity/SpaceDragon/Builds', exe[scene]);
  const liveReceipt = resolve(player, '..', scene === 'TownDrive' ? 'town-drive-build-receipt.json' : 'build-receipt.json');
  check(digest(readFileSync(liveReceipt)) === row.buildId, 'Live player receipt changed after the build');
  const stat = statSync(player);
  check(stat.mtimeMs <= statSync(join(root, 'BuildReceipts/windows.json')).mtimeMs, 'Player changed after build review');
  const getProcess = () => JSON.parse(execFileSync('powershell.exe', ['-NoProfile','-NonInteractive','-Command',
    '$p=@(Get-Process | Where-Object {$_.MainWindowHandle -ne 0 -and $_.Path -eq $env:SD_PLAYER_EXE}); ' +
    'if ($p.Count -ne 1) { throw "Open exactly one matching game window." }; ' +
    '$p[0] | Select-Object Id,CPU,WorkingSet64 | ConvertTo-Json -Compress'],
    {encoding:'utf8', env:{ ...process.env, SD_PLAYER_EXE:player }}));
  mkdirSync(folder, { recursive:true });
  const stamp = new Date().toISOString().replace(/[:.]/g, '-');
  const file = join(folder, scene + '-' + section + '-' + stamp);
  const start = getProcess();
  console.log('Return to ' + scene + ' within ' + delay + 's. Sample duration ' + seconds + 's.');
  execFileSync(v.presentmon ?? 'PresentMon.exe', ['--process_id', String(start.Id), '--v1_metrics', '--delay', String(delay),
    '--timed', String(seconds), '--terminate_after_timed','--no_console_stats','--output_file', file + '.csv'],
    {stdio:'inherit', timeout:(seconds + delay + 40) * 1000});
  const end = getProcess();
  check(start.Id === end.Id, 'Player changed during measurement');
  check(digest(readFileSync(liveReceipt)) === row.buildId, 'Live receipt changed during measurement');
  const raw = readFileSync(file + '.csv');
  const stats = parsePresents(raw.toString('utf8'), scene, start.Id);
  const meta = { scene, section, revision, buildId: row.buildId, pid:start.Id, source:'PresentMon', recording:false, fixedStep:false,
    backend:v.backend, resolution:v.resolution, quality:v.quality, memoryMiB:end.WorkingSet64 / 1048576,
    cpuSeconds:end.CPU - start.CPU, loadMs, csvSha256:digest(raw), ...stats };
  writeFileSync(file + '.json', JSON.stringify(meta, null, 2) + '\n', {flag:'wx'});
  console.log(file, stats.count, 'frames, p95', stats.p95, 'ms');
}
if (import.meta.main) measure();
