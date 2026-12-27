// Run at the game checkout root. This file can also live outside the checkout.
// Use that checkout's scene names, drivers and validators, never another build's.
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, lstatSync, mkdirSync, readFileSync, readdirSync, renameSync, rmdirSync, statSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const folder = !import.meta.main && existsSync(join(import.meta.dirname,'measure.mjs'))
  ? import.meta.dirname : resolve('tools/phase0');
const local = name => import(pathToFileURL(join(folder,name+'.mjs')));
const { exe, summarize, driverOutcomes } = await local('measure');
const { mediaFiles } = await local('media');
// Keep the portable helper usable from an older checkout without a story player.
const story = existsSync(join(folder,'front-door.mjs')) ? await local('front-door') : null;
// The integration checkout still exports its event reader from player.mjs.
const outcomes = driverOutcomes ?? (await local('player')).outcomes;
const ids = Object.keys(exe);
const players = ids.filter(id => id !== 'OrbitLab');
const editor = '6000.6.7f1';
const digest = bytes => createHash('sha256').update(bytes).digest('hex');
const decode = bytes => JSON.parse(bytes.toString('utf8').replace(/^\uFEFF/,''));
const read = path => decode(readFileSync(path));
const guid = value => value.replaceAll('-','').toLowerCase();
const video = id => mediaFiles[ids.indexOf(id)+1];
const group = id => id === 'LaunchLab' ? [id,'OrbitLab'] : [id];

// Count Town Drive's EditMode and scene cases from this checkout's own sources, as
// tools/unity/Get-TownDriveCases.ps1 does. New tests then need no number changed here.
export function townCases(builds) {
  const tests = join(builds,'../Assets/SpaceDragon/TownDrive/Tests');
  return readdirSync(tests,{recursive:true}).filter(name=>/Tests\.cs$/.test(name))
    .reduce((sum,name)=>sum+[...readFileSync(join(tests,name),'utf8').matchAll(/\[(?:Test|TestCase)\b/g)].length,0);
}

function validateBuild(root, builds, row, id, web = false) {
  const output = web ? 'DogfightWeb' : id==='FrontDoor' ? story.player : exe[id];
  const target = web ? 'WebGL' : 'StandaloneWindows64';
  const folder = join(builds,web ? output : dirname(output));
  const file = id === 'TownDrive' ? 'town-drive-build-receipt.json' : 'build-receipt.json';
  assert(row?.id === id && row.build === 'BUILT' && !row.error && row.target === target, 'check the build log');
  if (id !== 'OrbitLab' && id !== 'FrontDoor') {
    assert(Number.isInteger(row.total) && row.total > 0 && row.passed === row.total, 'check Unity tests');
    if (id === 'TownDrive') {
      const expected = townCases(builds);
      assert(row.total === expected,'check the Town Drive cases. '+row.total+' ran and the sources hold '+expected);
    }
  }
  assert(/^BuildReceipts\/[\w-]+\/[\w-]+\.json$/.test(row.receipt),'invalid receipt path');
  const bytes = readFileSync(join(root,row.receipt));
  assert(digest(bytes) === row.buildId && digest(readFileSync(join(folder,file))) === row.buildId,
    'archived and installed receipts must match');
  const info = decode(bytes);
  assert(info.target === target && info.result === 'Succeeded' && info.unityVersion === editor &&
    info.bytes > 0 && info.output === 'Builds/'+output,'check target, output and Editor');
  const files = web ? ['index.html'] : [output.split('/').at(-1),'UnityPlayer.dll',
    output.split('/').at(-1).replace(/\.exe$/,'_Data/globalgamemanagers')];
  const present = name => {
    const s = statSync(join(folder,name),{throwIfNoEntry:false});
    return s?.isFile() && s.size > 0;
  };
  assert(files.every(present),'incomplete player');
  if (web) assert(readdirSync(join(folder,'Build')).some(n=>/\.wasm/.test(n) && present('Build/'+n)),'missing wasm');
  return info;
}

// These milestones come from the native Phase Zero drivers. The same pad
// drives three different worlds. Their common success markers cannot tell
// us which world was exercised. Launch and Orbit share one event stream.
const milestones = {
  TownDrive: [/^\[Phase0Town\] PASS journey$/],
  LukePlayground: [/^\[Phase0Luke\] PASS landed on the house roof t=/,
    /^\[Phase0Luke\] PASS home with [1-9]\d* sparks t=/],
  LukeArena: [/^\[Phase0Luke\] PASS quiet takedown t=/,
    /^\[Phase0Luke\] PASS existing yard pickup t=/],
  RelayRun: [/^\[Phase0Luke\] PASS summit scene reload with all signals t=/,
    /^\[Phase0Luke\] PASS separate relay practice save status=Restored /],
  Dogfight: [/^\[P0\] DOGFIGHT t=/, /^\[P0\] DOGFIGHT final /],
  LaunchLab: [/^\[P0\] PASS launch\.blenderPlayback$/, /^\[P0\] PASS launch\.missingMediaLiveRecovery$/],
  OrbitLab: [/^\[P0\] PASS orbit\.steering$/, /^\[P0\] PASS orbit\.replayRestored$/,
    /^\[P0\] PASS orbit\.singleHandoff\.fallback$/, /^\[P0\] PASS orbit\.continuity\.fallback$/],
};

function routeEvents(events) {
  let previous = -1;
  const times = [];
  const messages = events.map(e=>{
    const prefix = /^(\d+\.\d+) /.exec(e);
    assert(prefix,'missing route timestamp');
    const time = Number(prefix[1]);
    assert(Number.isFinite(time) && time>=previous,'invalid route clock');
    times.push(time);
    previous = time;
    return e.slice(prefix[0].length);
  });
  const ready = messages.indexOf('[P0] READY'), done = messages.indexOf('[P0] DONE');
  assert(ready >= 0 && ready < done && ready === messages.lastIndexOf('[P0] READY') &&
    done === messages.lastIndexOf('[P0] DONE'),'check route start and finish');
  return {route:messages.slice(ready+1,done),times:times.slice(ready+1,done)};
}

// FirstContactExperience.Journey.cs calls CheckSave both before and after
// loading the scene. The probe survives both loads and keeps one clock.
const tour = ['lounge','dining','kitchen','hall','garage','workshop','porch','front',
  'street','workstation','threshold','lanai','pool','lakeside','lawn'];
export function verifyContact(run, mode, timingGuid) {
  const film = mode==='film', reload = mode==='reload';
  assert(film || reload || mode==='time','unknown First Contact run');
  assert(run.complete===true && run.recording===film && run.fixedStep===film &&
    typeof run.guid==='string' && guid(run.guid).trim(),'incomplete First Contact player run');
  if (mode!=='time') assert(typeof timingGuid==='string' && guid(run.guid)===guid(timingGuid),
    'First Contact timing and rehearsal used different players');
  const {route,times} = routeEvents(run.events);
  assert(run.events.length===route.length+2,'unexpected events outside the First Contact run');
  const map = '[Phase0Contact] PASS restored Map pod=1 installed=0 notes=0';
  const cubby = '[Phase0Contact] PASS restored Cubby pod=1 installed=0 notes=0';
  const end = '[Phase0Contact] PASS restored Complete pod=1 installed=1 notes=1';
  const segment = name => '[P0] SEGMENT '+name;
  const transition = segment('transition');
  const views = tour.map(name=>'[Phase0Contact] VIEW '+name);
  const expected = [
    ...['transition','launch','patio','scan','computer'].map(segment), map,
    ...(reload ? [transition,map] : []),
    transition,segment('classroom'),segment('blocks'),cubby,segment('cubby'),transition,
    ...['Ramp','Scan','Slip','Catch','Piece','Carry'].map(segment),transition,
    segment('house'),segment('upstairs'),segment('install'),end,
    segment('pause'),...views,segment('resumed'),
    ...(reload ? [transition,end] : []),'[Phase0Contact] PASS journey'
  ];
  assert(route.length===expected.length && expected.every((message,i)=>route[i]===message),
    reload ? 'check both checkpoint reloads, route and tour order' : 'check journey save sequence and tour order');
  // READY and the first segment can coincide. Different views and scene
  // loads have explicit waits in the driver and cannot share one instant.
  for (const view of views) {
    const at = route.indexOf(view);
    assert(times[at+1]>times[at],'missing house tour interval');
  }
  if (reload) for (const marker of [map,end]) {
    const at = route.lastIndexOf(marker);
    assert(times[at]>times[at-1],'missing checkpoint reload interval');
  }
}

function validateRoute(events, id) {
  const {route} = routeEvents(events);
  let step = 0;
  for (const mark of milestones[id]) {
    while (step < route.length && !mark.test(route[step])) step++;
    assert(step < route.length,'missing or out-of-order route marker '+mark);
    step++;
  }
}

// Check the actual run, including engine errors. A timing digest by itself
// only shows that intervals were collected, even on a failed encounter.
function driver(root, logs, id, mode, info, timingGuid) {
  const name = id === 'OrbitLab' ? 'LaunchLab' : id;
  const pattern = new RegExp('^Logs/[A-Za-z0-9_-]+/'+name+'-'+mode+'-[A-Za-z0-9_-]+/run[.]json$');
  const path = logs?.findLast(p=>pattern.test(p));
  assert(path,'missing '+mode+' logs');
  // In an archived review, never follow a linked log out of the evidence folder.
  let dir = root;
  for (const part of path.split('/').slice(0,-1)) {
    dir = join(dir,part);
    assert(lstatSync(dir).isDirectory(),'invalid player log folder');
  }
  for (const file of ['run.json','player.log'])
    assert(lstatSync(join(dir,file)).isFile(),'invalid player log file');
  const run = read(join(root,path));
  const film = mode === 'film';
  assert(run.complete === true && run.recording === film && run.fixedStep === film && run.guid &&
    (!info.buildGuid || guid(run.guid) === guid(info.buildGuid)), 'wrong or incomplete player run');
  const log = readFileSync(join(root,dirname(path),'player.log'),'utf8');
  assert(!/^(?:.*?Exception:|Shader error in)/m.test(log),'inspect the player error');
  const checks = outcomes(run,id);
  assert(checks.length && checks.every(c=>c.passed),'inspect failed or missing route checks');
  if (id==='FirstContact') verifyContact(run,mode,timingGuid);
  else validateRoute(run.events,id);
  return run.guid;
}

// An older launcher can report success on incomplete recordings. Only
// consider evidence from this invocation. Never replace an existing take.
export const watchDogfightFilm = repo => watchFilm(repo,'Dogfight');
export function watchFilm(repo,id) {
  assert(id==='Dogfight' || id==='FirstContact','unsupported film check');
  const root = join(repo,'artifacts/phase-0-review');
  const report = read(join(root,'BuildReceipts/windows.json'));
  assert(typeof report.runId === 'string' && /^[A-Za-z0-9_-]+$/.test(report.runId),'invalid recording run');
  const row = report.scenes.find(s=>s.id===id);
  const info = validateBuild(root,join(repo,'unity/SpaceDragon/Builds'),row,id);
  const timingGuid = id==='FirstContact' ? contactTiming(root,row,info,report.revision)
    : read(join(root,'Performance/Dogfight.json')).guid;
  const pattern = new RegExp('^'+id+'-film-[A-Za-z0-9_-]+$');
  const dir = 'Logs/'+report.runId;
  const takes = () => !existsSync(join(root,dir)) ? [] : readdirSync(join(root,dir),{withFileTypes:true})
    .filter(d=>d.isDirectory() && pattern.test(d.name)).map(d=>d.name);
  const before = new Set(takes());
  return () => {
    const fresh = takes().filter(name=>!before.has(name));
    assert.equal(fresh.length,1,'expected one new '+id+' recording log');
    const recorded = driver(root,[dir+'/'+fresh[0]+'/run.json'],id,'film',info,timingGuid);
    assert.equal(guid(recorded),guid(timingGuid),'different timing and recording players');
  };
}

function timed(root, row, info, revision) {
  if (row.timingSha256 == null) {
    assert(!existsSync(join(root,'Performance',row.id+'.json')),'archive unlinked timing first');
    return false;
  }
  const bytes = readFileSync(join(root,'Performance',row.id+'.json'));
  assert(digest(bytes) === row.timingSha256,'changed timing');
  const m = decode(bytes);
  assert(m.scene === row.id && m.revision === revision && m.buildId === row.buildId &&
    m.source === 'Unity' && m.recording === false && m.fixedStep === false,'wrong measurement');
  summarize(m.frames);
  assert(m.checks?.length && m.checks.every(c=>c.passed === true),'check the timed route');
  assert.equal(driver(root,m.logs,row.id,'time',info),m.guid,'wrong timing GUID');
  return m.guid;
}

export function contactTiming(root,row,info,revision) {
  assert(row.id==='FirstContact','expected First Contact');
  const identity = timed(root,row,info,revision);
  assert(identity,'run First Contact timing first');
  return identity;
}

export function contactReload(root,row,info,timingGuid) {
  assert(row.id==='FirstContact' && row.checks?.length && row.checks.every(c=>c.passed===true),'failed reload');
  return driver(root,row.logs,row.id,'reload',info,timingGuid);
}

export function plan(repo, revision) {
  const root = join(repo,'artifacts/phase-0-review');
  const builds = join(repo,'unity/SpaceDragon/Builds');
  const summary = join(root,'BuildReceipts/windows.json');
  const report = existsSync(summary) ? read(summary) : null;
  const build = [], play = [], film = [], blocked = [], measured = [];
  const result = {build,play,film,blocked,measured};
  if (report) {
    assert(report.schema === 1 && report.revision === revision && report.editor === editor &&
      report.preflight === 'PASS' && /^[\w-]+$/.test(report.runId) && report.runId,'archive mismatched or failed preflight evidence first');
    assert(report.scenes.length === ids.length && ids.every(id=>report.scenes.some(r=>r.id===id)),
      'missing or duplicate scene');
  }
  const row = id => report?.scenes.find(r=>r.id===id);
  if (story) {
    const current = report?.frontDoor;
    try {
      if (!current || (current.build==='NOT TESTED' && !current.error && !current.receipt && !current.rehearsal)) {
        assert(!existsSync(join(builds,dirname(story.player))),'preserve existing story build first');
        build.push('FrontDoor');
      } else {
        const info = validateBuild(root,builds,current,'FrontDoor');
        story.verify(root,current,info);
        result.frontDoor = 'PASS';
      }
    } catch (e) { blocked.push('FrontDoor: '+e.message); }
  }
  for (const id of players) {
    const scenes = group(id);
    try {
      const current = row(id);
      if (!report || scenes.every(s=>row(s).build==='NOT TESTED' && !row(s).error && !row(s).receipt && !row(s).timingSha256)) {
        assert(!existsSync(join(builds,exe[id])) && !scenes.some(s=>existsSync(join(root,video(s))) || existsSync(join(root,'Performance',s+'.json'))) &&
          !(id==='Dogfight' && existsSync(join(builds,'DogfightWeb/index.html'))),'preserve existing player or recordings first');
        build.push(id);
        continue;
      }
      const info = validateBuild(root,builds,current,id);
      if (id==='Dogfight') {
        try { validateBuild(root,builds,current.web,id,true); }
        catch (e) { blocked.push('Dogfight Web: '+e.message); }
      }
      if (id==='LaunchLab') {
        assert(row('OrbitLab').buildId===current.buildId,'check shared Orbit receipt');
        validateBuild(root,builds,row('OrbitLab'),'OrbitLab');
      }
      const done = scenes.map(s=>timed(root,row(s),info,revision));
      if (!done.every(Boolean)) {
        assert(!done.some(Boolean),'inspect partial launch timing');
        play.push([id,'time']);
        continue;
      }
      measured.push(...scenes);
      if (id==='FirstContact') {
        if (!current.checks?.length) { play.push([id,'reload']); continue; }
        contactReload(root,current,info,done[0]);
      }
      const takes = scenes.map(s=>existsSync(join(root,video(s))));
      if (takes.every(Boolean)) continue; // Never infer review or replace a take.
      assert(id!=='TownDrive' && !takes.some(Boolean),'recover the rehearsal or archive the partial takes');
      film.push([id,'film']);
    } catch (e) { blocked.push(id+': '+e.message); }
  }
  return result;
}

// A new revision cannot reuse the last one's players or evidence, and plan() refuses to
// replace them. Move both to one folder beside the checkout. Nothing is deleted, and the
// last players still open from there while the next ones build.
export function setAside(repo, now = new Date(), move = renameSync) {
  const builds = join(repo,'unity/SpaceDragon/Builds'), evidence = join(repo,'artifacts/phase-0-review');
  // The evidence folder may be a link to a private one. Move the link, never what it holds.
  const moves = [[builds,'Builds'],[evidence,'evidence']].filter(([from])=>lstatSync(from,{throwIfNoEntry:false}));
  if (!moves.length) return null;
  let revision = 'unknown';
  try { revision = /^[a-f0-9]{40}$/.exec(read(join(evidence,'BuildReceipts/windows.json')).revision)[0].slice(0,7); } catch {}
  const shelf = resolve(repo,'../Space Dragon players'), name = now.toISOString().slice(0,10)+'-'+revision;
  let target = join(shelf,name);
  for (let n = 2; existsSync(target); n++) target = join(shelf,name+'-'+n);
  mkdirSync(target,{recursive:true});
  const moved = [];
  try {
    for (const [from,to] of moves) {
      move(from,join(target,to));
      moved.push([from,join(target,to)]);
    }
  } catch (error) {
    for (const [from,to] of moved.reverse()) move(to,from);
    rmdirSync(target);
    throw Error('Nothing was moved. Close any File Explorer window or game that is using '+builds+' and try again. '+error.message);
  }
  return target;
}

function run(command,...args) {
  const child = spawnSync(command,args,{windowsVerbatimArguments:command==='cmd.exe',stdio:['ignore','inherit','inherit']});
  if (child.error) throw child.error;
  return child.status === 0;
}
function managed() {
  const tests = readdirSync('tests').filter(n=>/^phase0-.*\.test\.mjs$/.test(n)).map(n=>'tests/'+n);
  assert(tests.length,'No Phase 0 tests found');
  let ok = run(process.execPath,'--test',...tests);
  for (const name of ['campaign/tests','contact-statetest','town-journey-tests','traversal-parity/editmode','dogfight-statetest','launch-statetest','buildstamp/tests']) {
    ok = run('dotnet','test','tools/unity/'+name,'-c','Release','--nologo') && ok;
  }
  ok = run('dotnet','run','--project','tools/unity/campaign/families','-c','Release') && ok;
  ok = run('dotnet','run','--project','tools/unity/traversal-parity/harness','-c','Release') && ok;
  for (const name of ['contact-compile','playground-compile','dogfight-compile','journey-compile','buildstamp/compile']) {
    ok = run('dotnet','build','tools/unity/'+name,'-c','Release','--nologo') && ok;
  }
  ok = run('dotnet','build','tools/unity/contact-compile','-c','Release','--nologo',
    '--no-restore','--no-incremental','-p:DefineConstants=UNITY_WEBGL') && ok;
  if (!ok) process.exitCode = 1;
  console.log('Engine-free checks only. Unity players and family play remain separate.');
}
const git = (...args)=>execFileSync('git',args,{encoding:'utf8'}).trim();
const idle = () => run('powershell.exe','-NoProfile','-NonInteractive','-Command',
  'if (Get-Process Unity,SpaceDragonStory,SpaceDragon,TownDrive,LukePlayground,LukeArena,RelayRun,SpaceDragonDogfight,SpaceDragonLaunch -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne "Unity" -or $_.Path -notlike "*\\WindowsApps\\UnityTechnologies.UnityCLI_*\\app\\unity.exe" }) { exit 1 }; exit 0');
// Shared by --run and the standalone PowerShell launcher. Use only fetched
// remote refs so a rehearsal never changes the checkout or starts a network job.
function checkCheckout(revision) {
  const branch = git('branch','--show-current');
  assert(branch==='main' || branch==='integrate/story-to-build','Use main or integrate/story-to-build.');
  try {
    git('merge-base','--is-ancestor','refs/remotes/origin/'+branch,revision);
  } catch {
    throw Error('Checkout is behind origin/'+branch+' or its history is missing. Fetch and check the branch.');
  }
  if (branch!=='main') {
    // A documentation change alone on main does not invalidate a tested player.
    const changes = git('diff','--name-only',revision+'...refs/remotes/origin/main','--',
      'unity/SpaceDragon','tools/phase0','tools/unity','tools/play','Play Space Dragon.cmd',
      'Run Phase 0.cmd','Record Space Dragon.cmd','Start Space Dragon.cmd');
    assert(!changes,'Reconcile new Unity or runner changes before starting');
  }
  return branch;
}
function windows(revision) {
  assert(process.platform==='win32','Use --check here. Native runs require the Lenovo.');
  const branch = checkCheckout(revision);
  const guard = () => {
    assert(git('branch','--show-current')===branch && git('rev-parse','HEAD')===revision,'check the rehearsal checkout');
    assert(idle(),'another Editor or player is active');
  };
  guard();
  const root = resolve('artifacts/phase-0-review');
  const lock = join(root,'next.lock');
  mkdirSync(root,{recursive:true});
  mkdirSync(lock);
  try {
    const snapshot = () => plan(process.cwd(),revision);
    const initial = snapshot();
    const attempted = new Set();
    let ok = true;
    if (initial.build.length) {
      guard();
      // Only IDs from the fixed list above can reach cmd.exe.
      const args = ' -Scenes '+initial.build.join(',')+(initial.build.includes('TownDrive')?' -UseRecordLauncher':'');
      ok = run('cmd.exe','/d','/s','/c','call "Run Phase 0.cmd"'+args);
      if (!existsSync(join(root,'BuildReceipts/windows.json'))) throw Error('Check the build logs');
    }
    for (;;) {
      guard();
      const state = snapshot();
      const next = [...state.play,...state.film].find(job=>!attempted.has(job.join('/')));
      if (!next) break;
      attempted.add(next.join('/'));
      const inspect = next[1]==='film' && ['FirstContact','Dogfight'].includes(next[0])
        ? watchFilm(process.cwd(),next[0]) : null;
      if (!run(process.execPath,'tools/phase0/player.mjs',...next)) ok = false;
      else if (inspect) {
        try { inspect(); }
        catch (error) {
          ok = false;
          console.error('Check the new '+next[0]+' recording before using it:',error.message);
        }
      }
    }
    if (ids.some(id=>existsSync(join(root,video(id)))))
      ok = run(process.execPath,'tools/phase0/media.mjs','inspect') && ok;
    ok = run(process.execPath,'tools/phase0/review.mjs') && ok;
    const end = snapshot();
    console.log(end);
    if (!ok || end.blocked.length || end.build.length || end.play.length || end.film.length) process.exitCode = 1;
    console.log('Check recordings and Dogfight browser evidence separately. No play signoff.');
  } finally { rmdirSync(lock); }
}
if (import.meta.main) {
  const mode = process.argv[2] ?? '--plan';
  assert(process.argv.length <= 3 && ['--plan','--check','--run','--fresh','--revision'].includes(mode),'Use --plan, --check, --run, --fresh or --revision');
  if (mode==='--check') managed();
  else if (mode==='--fresh') {
    if (process.platform==='win32') assert(idle(),'another Editor or player is active');
    const target = setAside(process.cwd());
    console.log(target ? 'The last players still open from '+join(target,'Builds') : 'Nothing to set aside.');
  }
  else {
    const revision = git('rev-parse','HEAD');
    if (mode==='--revision') { checkCheckout(revision); console.log(revision); }
    else if (mode==='--run') windows(revision);
    else console.log({revision,platform:process.platform,...plan(process.cwd(),revision)});
  }
}
