/** Read-only inventory. Never opens a server, alters a player or reads a profile. */
import { lstatSync, readFileSync, realpathSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { reportPage } from './page.mjs';
import { checkout, fingerprint, html, inputs, pages, portable, productionReceipt, sha256, visit } from './stamp.mjs';

const dev = 'http://127.0.0.1:5173/space-dragon/';
const preview = 'http://127.0.0.1:4173/space-dragon/';
const project = 'unity/SpaceDragon';
const builds = project + '/Builds';
const offlineTrip = ['living-room', 'signal', 'backyard', 'suits', 'scan', 'archive', 'map', 'map'];
const unityPlayers = [
  ['Story', 'FrontDoorWindows/SpaceDragonStory.exe'],
  ['First Contact', 'Windows/SpaceDragon.exe', 'Web', '5194/space-dragon-unity/'],
  ['Playground', 'Playground/Windows/LukePlayground.exe', 'Playground/Web'],
  ['Arena', 'Arena/Windows/LukeArena.exe', 'Arena/Web'],
  ['Relay Run', 'RelayRun/Windows/RelayRun.exe', 'RelayRun/Web'],
  ['Town Drive', 'TownDriveWindows/TownDrive.exe', 'TownDriveWeb', '5208/space-dragon-town-drive/'],
  ['Dogfight', 'DogfightWindows/SpaceDragonDogfight.exe', 'DogfightWeb', '5207/space-dragon-dogfight/'],
  ['Launch + Orbit', 'LaunchWindows/SpaceDragonLaunch.exe', 'LaunchWeb', '5195/space-dragon-launch/'],
];

// Paths below are fixed by the project, never taken from untrusted receipts.
function file(root, path) {
  const full = join(root, path);
  const stat = lstatSync(full, { throwIfNoEntry: false });
  if (!stat) return null;
  if (!stat.isFile() || realpathSync(full) !== full) throw new Error('Not a regular review file');
  return stat;
}
function json(root, path) {
  const stat = file(root, path);
  if (!stat || stat.size > 1024 * 1024) return null;
  try { return JSON.parse(readFileSync(join(root, path), 'utf8').replace(/^\uFEFF/, '')); }
  catch { return null; }
}

function inspect(entry, read) {
  try { return { ...entry, ...read() }; }
  catch { return { ...entry, status: 'unknown', reason: 'Missing inputs, unexpected link or unreadable files' }; }
}

function browser(root, kind) {
  const offline = kind === 'offline';
  const artifact = offline ? portable + '/' + html : 'dist';
  const receipt = offline ? portable + '/receipt.json' : productionReceipt;
  const entry = {
    name: offline ? 'First Contact offline' : 'Built browser',
    kind, artifact, receipt,
    launch: offline ? artifact : preview, build: offline ? 'node tools/first-contact/build.mjs' : 'npm run build',
  };
  return inspect(entry, () => {
    const required = offline ? [artifact] : pages.map(name => 'dist/' + name);
    if (required.some(path => !file(root, path)?.size))
      return { status: 'missing', reason: 'One or more game entries are missing' };
    const saved = json(root, receipt);
    const digest = offline ? sha256(readFileSync(join(root, artifact))) : fingerprint(root, ['dist']);
    const facts = { sha256: digest };
    if (!saved?.sha256) return { ...facts, status: 'unknown', reason: 'Missing or unreadable build receipt' };
    if (saved.sha256 !== digest || (offline && (saved.file !== html || saved.bytes !== file(root, artifact).size)))
      return { ...facts, status: 'mismatch', reason: 'Output differs from receipt' };
    const stamp = saved.review;
    if (stamp?.version !== 1 || stamp.kind !== kind || typeof stamp.sourceSha256 !== 'string')
      return { ...facts, status: 'unknown', reason: 'No matching source stamp' };
    const sourceSha256 = inputs(root, kind);
    const built = {
      ...facts, sourceSha256,
      builtFrom: /^[\da-f]{40,64}$/.test(stamp.revision) ? stamp.revision : null,
      dirtyAtBuild: typeof stamp.dirty === 'boolean' ? stamp.dirty : null,
      builtUtc: typeof stamp.createdUtc === 'string' && Number.isFinite(Date.parse(stamp.createdUtc))
        ? new Date(stamp.createdUtc).toISOString() : null,
    };
    if (stamp.stable !== true || sourceSha256 !== stamp.sourceSha256)
      return { ...built, status: 'stale', reason: 'Browser inputs changed during or after build' };
    if (offline) {
      const check = json(root, portable + '/checked.json');
      const clean = list => Array.isArray(list) && list.length === 0;
      if (check?.artifact !== digest || check.offline !== true || check.full !== true ||
          !clean(check.errors) || !clean(check.unexpectedRequests) || !Array.isArray(check.phases) ||
          check.phases.length !== offlineTrip.length || !offlineTrip.every((phase, i) => check.phases[i] === phase))
        return { ...built, status: 'unchecked', reason: 'Missing matching offline round-trip and reload check' };
    }
    return { ...built, status: 'current', reason: offline ? 'Inputs, HTML and full offline check match' : 'Inputs and all output bytes match' };
  });
}

function unity(root, revision) {
  const pin = project + '/ProjectSettings/ProjectVersion.txt';
  let newest;
  // Old Unity receipts have no full-project hash. A newer input can disqualify
  // a build. A recent receipt alone cannot establish its source revision.
  function newestInput() {
    if (newest === undefined) {
      let latest = 0;
      for (const dir of ['Assets', 'Packages', 'ProjectSettings'])
        visit(root, project + '/' + dir, (_path, _name, stat) => { latest = Math.max(latest, stat.mtimeMs); });
      newest = latest;
    }
    return newest;
  }
  return unityPlayers.flatMap(([scene, windows, web, route]) => [windows, web].filter(Boolean).map(output => {
    const isWeb = output === web;
    const folder = isWeb ? web : windows.slice(0, windows.lastIndexOf('/'));
    const artifact = builds + '/' + output + (isWeb ? '/index.html' : '');
    const receipt = builds + '/' + folder + (scene === 'Town Drive' ? '/town-drive-build-receipt.json' : '/build-receipt.json');
    const kind = isWeb ? 'WebGL' : 'StandaloneWindows64';
    const launch = isWeb && route ? 'http://127.0.0.1:' + route : artifact;
    return inspect({ name: scene + (isWeb ? ' Web' : ' Windows'), kind, artifact, receipt, launch }, () => {
      if (!file(root, artifact)?.size) return { status: 'missing', reason: 'Player missing' };
      const stamp = json(root, builds + '/' + folder + '/build-code-word.json');
      const valid = typeof stamp?.commit === 'string' && /^[a-f0-9]{40}$/.test(stamp.commit) &&
        typeof stamp.codeWord === 'string' && /^[A-Z]{3,12}$/.test(stamp.codeWord);
      const label = valid ? stamp.codeWord + ' · ' + stamp.commit.slice(0, 8) : 'Unstamped';
      const record = json(root, receipt);
      const version = file(root, pin) && readFileSync(join(root, pin), 'utf8').match(/^m_EditorVersion: (\S+)/m)?.[1];
      if (!record || !version) return { label, status: 'unknown', reason: 'Missing receipt or editor pin' };
      if (record.result !== 'Succeeded' || record.target !== kind || record.unityVersion !== version ||
          record.output !== 'Builds/' + output)
        return { label, status: 'mismatch', reason: 'Check player, target, editor and result' };
      if (valid && revision && stamp.commit !== revision)
        return { label, status: 'mismatch', reason: 'Player was built from another revision' };
      const written = file(root, receipt).mtimeMs;
      if (file(root, artifact).mtimeMs > written || newestInput() > written)
        return { label, status: 'stale', reason: 'Newer Unity input or player timestamp' };
      if (valid && revision) return { label, status: 'stamped', reason: 'Player revision matches checkout. Gameplay still needs verification.' };
      return { label, status: 'unknown', reason: 'Successful receipt without revision proof' };
    });
  }));
}

export function inventory(directory) {
  const root = realpathSync(directory);
  const browserBuilds = ['production', 'offline'].map(kind => browser(root, kind));
  const source = checkout(root);
  const players = unity(root, source.revision);
  return {
    schema: 1, checkedUtc: new Date().toISOString(), checkout: source,
    development: { command: 'npm start', launch: dev },
    browserReady: browserBuilds.every(entry => entry.status === 'current'),
    browser: browserBuilds, unity: players,
  };
}

function display(data) {
  const git = data.checkout;
  console.log('Space Dragon review · ' + data.checkedUtc);
  console.log([git.branch ?? '(detached or unavailable)', git.revision ?? 'No Git revision',
    git.dirty === null ? 'unknown' : git.dirty ? 'modified' : 'clean'].join(' · '));
  console.log('Browser references · ' + data.development.command + ' · ' + data.development.launch);
  for (const entry of [...data.browser, ...data.unity]) {
    console.log(entry.status.padEnd(11) + entry.name.padEnd(27) + (entry.label ? entry.label + ' · ' : '') + entry.reason);
    if (entry.build || entry.status !== 'missing') console.log('  ' + entry.launch);
  }
  console.log('Local files only. Server, gameplay and device checks are separate.');
}

if (import.meta.main) {
  const args = new Set(process.argv.slice(2));
  if ((args.has('--html') && args.has('--json')) || [...args].some(arg => !['--json', '--html', '--check-browser'].includes(arg))) {
    console.error('Usage: node tools/review/status.mjs [--json | --html] [--check-browser]');
    process.exitCode = 2;
  } else {
    const data = inventory(resolve(import.meta.dirname, '../..'));
    if (args.has('--json')) console.log(JSON.stringify(data, null, 2));
    else if (args.has('--html')) console.log(reportPage(data));
    else display(data);
    if (args.has('--check-browser') && !data.browserReady) process.exitCode = 1;
  }
}
