// Private, offline QA only. Neither a build receipt nor a test grants a play signoff.
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { closeSync, existsSync, lstatSync, mkdirSync, openSync, readFileSync, readSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { mediaFiles, readMedia } from './media.mjs';
import { contactTiming, contactReload } from './next.mjs';
import { player as storyPlayer, verify as verifyStory } from './front-door.mjs';
import { exe, readTiming, summarize } from './measure.mjs';

const repo = resolve(import.meta.dirname, '../..');
const read = path => JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, ''));
const route = [
  ['FirstContact','First Contact','Story','Desk → Pod → Assembly','Find the signal, scan the pod and carry Assembly through the house. Reopen the map and installation checkpoints.','Can a child find the patio door and hear the signal without a hint?','The five illustrated suit introductions are in the browser prototype. This Unity scene goes from pod discovery to the scanner.'],
  ['TownDrive','Town Drive','Journey','Home → Aisle 55 → Jog Road','Board the van, check the rear view, park at the store, recover the piece, then reboard and return.','Does the change from steering to walking feel continuous?','Traffic and pedestrians freeze during the store visit. Check the return in normal play. The 17-view rehearsal uses a fixed clock.'],
  ['LukePlayground','Luke’s Playground','Traversal','Run → Swing → Landing','Walk, sprint, jump, release a swing, miss a tether and check the camera on landing.','Is the next landing visible before Luke lets go?','This yard has no climbable wall. Try wall climbing in the Arena or Relay Run.'],
  ['LukeArena','Luke’s Arena','Combat','Course → Ring → Stealth yard','Try a takedown. Press T near Dad for the throw and again at a distance for the stun. Check the stealth gate.','Which cue makes a child try the sidekick button?','Watch Dad’s footing and hand contact. Check whether the throw and stun are easy to tell apart. Time the ring and stealth yard separately.'],
  ['RelayRun','Relay Run','Traversal','District → Rooftop → Flight','Follow all three signals, cross the bridge, board the dragon and fly home. Pause, reload and replay.','Is the goal still clear as the camera changes?','Check the separate practice save and a zero-ring flight.'],
  ['Dogfight','Dogfight','Combat','First wave → Repair → Return','Check lasers, breath, dodge, repairs and spelling. Run WebGPU and WebGL2 separately.','Can the player tell when a shot lands without losing the target?','Compare the four effects off against combat-upgrades-v002 with the original nine upgrades still on.'],
  ['LaunchLab','LaunchLab','Cinematic','Timeline → Video → Handoff','Compare the live launch and video insert. Skip early, pause, test fallback and replay.','Can the player tell when steering becomes available?','Time the entire short launch. Keep the handoff spike out of steady flight.'],
  ['OrbitLab','OrbitLab','Flight','Handoff → Boost → Replay','Enter through LaunchLab. Check velocity, pose and camera continuity, then steer, boost, pause and replay.','Does the same dragon appear to keep flying across the cut?','Orbit loads additively. LaunchLab and OrbitLab share 10 Unity tests and 8 engine-free C# tests. Each suite counts once.'],
];
export const dirs = ['Videos','Highlights','Screenshots','Performance','TestResults','BuildReceipts','Logs'];
const strings = value => Array.isArray(value) ? value.filter(s => typeof s === 'string' && s.trim()) : [];
const checks = value => Array.isArray(value) ? value
  .filter(c => typeof c?.name === 'string' && c.name.trim())
  .map(c => ({ name:c.name, passed:typeof c.passed === 'boolean' ? c.passed : null,
    detail:typeof c.detail === 'string' ? c.detail : '' })) : [];

// Evidence links must stay inside this private review, even when a report is malformed.
function localFiles(root, paths) {
  return [...new Set(strings(paths))].filter(path => {
    if (!/^(?:Logs|TestResults|BuildReceipts|Performance)\/(?:[\w-]+\/)*[\w .-]+\.(?:json|txt|log|csv|xml|trx)$/i.test(path)) return false;
    const parts = path.split('/');
    let at = root;
    return parts.every((part,i) => {
      at = join(at, part);
      const stat = lstatSync(at,{throwIfNoEntry:false});
      return i === parts.length-1 ? stat?.isFile() : stat?.isDirectory();
    });
  });
}

// Fixed local filenames only. Stills are visual references, never test results.
function stills(root, id) {
  if (!['TownDrive','Dogfight'].includes(id)) return [];
  const dir = join(root,'Screenshots',id);
  if (![join(root,'Screenshots'),dir].every(p=>lstatSync(p,{throwIfNoEntry:false})?.isDirectory())) return [];
  function png(stem) {
    const path = join(dir,stem+'.png');
    if (!lstatSync(path,{throwIfNoEntry:false})?.isFile()) return null;
    const header = Buffer.alloc(24), fd = openSync(path,'r');
    try {
      if (readSync(fd,header) !== 24 || header.toString('hex',0,16) !== '89504e470d0a1a0a0000000d49484452' ||
          !header.readUInt32BE(16) || !header.readUInt32BE(20)) return null;
      return 'Screenshots/'+id+'/'+stem+'.png';
    } finally { closeSync(fd); }
  }
  const views = [];
  if (id === 'TownDrive') {
    for (const [stem,label] of [
      ['hall','Downstairs hall'],['threshold','Front door'],['driveway','Driveway'],['boarding','Driver door'],
      ['road','On the road'],['neighborhood','Neighborhood'],['approach','Store approach'],['turn-in','Store driveway'],
      ['parking','Parking bay'],['crossing','Pedestrian crossing'],['nursery','Garden center'],['aisle','Aisle 55'],
      ['recovered','Piece recovered'],['exit','Garden exit'],['reboarding','Back in the van'],['lot-exit','Leaving the bay'],
      ['returned','Return to Jog Road']
    ]) views.push({label,images:[png(stem)]});
  } else {
    for (const [api,name] of [['webgpu','WebGPU'],['webgl2','WebGL2']]) {
      for (const [event,title] of [['framing','Framing'],['contact','Contact'],['disable','Disable'],['hud','HUD']]) {
        const sheet = png('compare-'+api+'-'+event);
        const images = sheet ? [sheet] : ['v002','off','on'].map(v=>png('compare-'+api+'-'+v+'-'+event));
        views.push({label:name+' · '+title,images});
      }
    }
  }
  return views.every(v=>v.images.every(Boolean)) ? views : [];
}

function managedEvidence(root, revision, unityTree, warnings) {
  const fallback = read(join(repo,'docs/reports/2026-12-21-phase-0/managed.json'));
  const path = join(root,'TestResults/managed.json');
  if (existsSync(path)) {
    try {
      const local = read(path);
      if (local.revision !== revision || local.unityTree !== unityTree || !Object.keys(fallback.cases).every(id => {
        const row = local.cases?.[id];
        return Number.isInteger(row?.passed) && Number.isInteger(row.total) && row.total > 0 && row.passed >= 0 && row.passed <= row.total;
      })) throw Error();
      return { ...local, cases:Object.fromEntries(Object.keys(fallback.cases).map(id => [id,local.cases[id]])) };
    } catch { warnings.push('Local C# results could not be matched to this revision. Showing the documented run.'); }
  }
  if (fallback.unityTree !== unityTree) warnings.push('The documented C# run used a different Unity source tree.');
  return fallback;
}

// The Unity recorder exports real frame intervals in ms. Ignore cached aggregates,
// video clocks and timed rehearsals. Only per-scene summaries enter the HTML.
function playerEvidence(root, scene, revision, buildId, hash) {
  const path = join(root, 'Performance', scene + '.json');
  if (!buildId || !existsSync(path)) return null;
  const bytes = readFileSync(path);
  if (createHash('sha256').update(bytes).digest('hex') !== hash) throw Error('Timing digest missing or changed');
  const m = JSON.parse(bytes.toString('utf8').replace(/^\uFEFF/, ''));
  if (m.scene !== scene || m.revision !== revision || m.buildId !== buildId || m.source !== 'Unity' ||
      m.recording !== false || m.fixedStep !== false) throw Error('Mismatched or non-real-time player data');
  const { source,backend,resolution,quality,loadMs,memoryMiB,cpuSeconds,gpuMs } = m;
  function timing(frames, section) {
    if (frames == null || frames.length === 0) return null;
    if (!Array.isArray(frames)) throw Error('Missing frame intervals');
    if (frames.length === 1 && section !== 'play' && Number.isFinite(frames[0]) && frames[0] > 0) {
      const [worst] = frames;
      return { source,backend,resolution,quality,section,worst,count:1,seconds:worst/1000,peaks:frames,stride:1,
        over33:Number(worst>33),over50:Number(worst>50) };
    }
    return { ...summarize(frames),source,backend,resolution,quality,section };
  }
  const play = timing(m.frames,'play');
  const gpu3DPercent = Number.isFinite(m.gpu3DPercent) && m.gpu3DPercent >= 0 && m.gpu3DPercent <= 100
    ? m.gpu3DPercent : null;
  if (play) Object.assign(play,{loadMs,memoryMiB,cpuSeconds,gpuMs,gpu3DPercent});
  const segments = (m.segments ?? []).filter(s=>typeof s?.name === 'string')
    .map(s=>timing(s.frames,s.name)).filter(Boolean);
  return { play, transition:timing(m.transitionFrames,'transition'),segments,
    checks:checks(m.checks),issues:strings(m.issues),logs:strings(m.logs) };
}

function localBuild(root, item, id, target) {
  if (!item || item.id !== id || item.target !== target) return {build:'NOT TESTED'};
  const {total, passed, error, build, receipt, buildId} = item;
  const counts = Number.isInteger(total) && total > 0 && Number.isInteger(passed) && passed >= 0 && passed <= total ? {passed,total} : {};
  if (build !== 'BUILT') return {...counts,build:build === 'FAILED' ? 'FAILED' : 'NOT TESTED', error};
  try {
    if (!/^BuildReceipts\/[\w-]+\/[\w-]+\.json$/.test(receipt)) throw Error();
    const bytes = readFileSync(join(root,receipt));
    const info = JSON.parse(bytes.toString('utf8').replace(/^\uFEFF/, ''));
    if (createHash('sha256').update(bytes).digest('hex') !== buildId || info.result !== 'Succeeded' ||
        info.unityVersion !== '6000.6.7f1' || info.target !== target ||
        info.output !== (target === 'WebGL' ? 'Builds/DogfightWeb' : 'Builds/' + (id==='FrontDoor' ? storyPlayer : exe[id]))) throw Error();
    return {...counts,build,buildId,error};
  } catch { return {...counts,build:'UNVERIFIED',error:'Missing or mismatched build receipt.'}; }
}

export function review(root, revision, unityTree) {
  for (const name of dirs) mkdirSync(join(root,name),{recursive:true});
  const warnings = [], path = join(root,'BuildReceipts/windows.json');
  let windows, media = [];
  if (existsSync(path)) {
    try {
      const w = read(path);
      if (w.schema === 1 && w.revision === revision && w.editor === '6000.6.7f1' && Array.isArray(w.scenes)) windows = w;
      else warnings.push('Windows results do not match this checkout. Rebuild before comparing.');
    } catch { warnings.push('Cannot read the local Windows report.'); }
  }
  const managed = managedEvidence(root,revision,unityTree,warnings);
  try { media = readMedia(root); } catch { warnings.push('Inspect the local media before opening recordings.'); }
  function clip(i, buildId) {
    const m = media[i];
    if (!m || m.status !== 'ready') return {status:m?.status ?? 'missing'};
    if (m.path !== mediaFiles[i] || m.revision !== revision || (i && m.buildId !== buildId)) return {status:'mismatch'};
    return {status:'ready',path:m.path,thumbnail:m.thumbnail,duration:m.duration,encodedFps:m.fps,audio:m.audio,width:m.width,height:m.height};
  }
  const scenes = route.map(([id,name,category,course,task,question,note],i) => {
    const row = windows?.scenes.find(x=>x?.id === id);
    const candidate = item => windows?.preflight === 'PASS' || item?.build !== 'BUILT'
      ? item : {...item,build:'NOT TESTED'};
    const native = localBuild(root,candidate(row),id,'StandaloneWindows64');
    const web = id === 'Dogfight' ? localBuild(root,candidate(row?.web),id,'WebGL') : null;
    let player;
    try { player = playerEvidence(root,id,revision,native.buildId,row?.timingSha256); }
    catch { warnings.push(name + ' · Check the player measurements and source identity.'); }
    function timing(section) {
      if (!native.buildId) return null;
      if (player?.[section]) return player[section];
      try {
        const sample = readTiming(root,id,revision,native.buildId,section);
        return sample && { ...sample,source:'PresentMon' };
      }
      catch { warnings.push(name + ' · Recheck the ' + section + ' timing files.'); return null; }
    }
    let verification = checks(row?.checks);
    if (id==='FirstContact' && (verification.some(c=>c.name.startsWith('Reload · ')) ||
        strings(row?.logs).some(s=>s.includes('/FirstContact-reload-')))) {
      // The older launcher may have recorded passing rows for a partial replay.
      // Re-read the same raw events as the portable planner before showing a pass.
      try {
        if (!native.buildId || !player?.play) throw Error();
        const info = read(join(root,row.receipt));
        contactReload(root,row,info,contactTiming(root,row,info,revision));
      } catch {
        warnings.push('First Contact · Check the timing and both reload logs for this build.');
        verification = [{name:'First Contact reload evidence',passed:false,
          detail:'Missing, failed or mismatched timing or reload. Keep the original logs.'}];
      }
    }
    let views = [];
    try { if (id==='Dogfight' ? web?.buildId : native.buildId) views = stills(root,id); }
    catch { warnings.push(name + ' · Local reference images could not be read.'); }
    return {id,name,category,course,task,question,note,core:managed.cases[id],native,web,views,
      segments:player?.segments ?? [],checks:player?.checks ?? [],verification,
      issues:[...strings(row?.issues),...(player?.issues ?? [])],
      logs:localFiles(root,[...strings(row?.logs),...(player?.logs ?? []),native.buildId && row?.receipt,
        web?.buildId && row?.web?.receipt,player && 'Performance/'+id+'.json',
        'Logs/'+windows?.runId+'/'+id+'-StandaloneWindows64.log']),
      timing:timing('play'),transition:timing('transition'),movie:clip(i+1,native.buildId)};
  });
  const extra = checks(windows?.checks), story = windows?.frontDoor;
  if (story && story.build !== 'NOT TESTED') {
    const check = {name:'Space Dragon Story · Start, return home, reopen and continue',passed:false};
    try {
      const receipt = localBuild(root,story,'FrontDoor','StandaloneWindows64');
      if (windows.preflight!=='PASS' || receipt.build!=='BUILT' || receipt.error) throw Error();
      verifyStory(root,story,read(join(root,story.receipt)));
      check.passed = true;
    } catch { warnings.push('Space Dragon Story · Check the combined build and three launch logs.'); }
    extra.push(check);
  }
  return { revision, scenes, managed, warnings, highlights:clip(0), run:windows?.runId,
    blocker:typeof windows?.blocker === 'string' ? windows.blocker : null,
    checks:extra,issues:strings(windows?.issues),
    logs:localFiles(root,[...strings(windows?.logs),...strings(story?.logs),story?.receipt,'BuildReceipts/windows.json','TestResults/managed.json',
      'Logs/'+windows?.runId+'/preflight.log','Logs/'+windows?.runId+'/import.log']),
    hardware:windows?.hardware, preflight:windows?.preflight ?? 'NOT TESTED' };
}

export function render(report) {
  return readFileSync(join(import.meta.dirname,'dashboard.html'),'utf8')
    .replace('/*REPORT*/', () => JSON.stringify(report).replaceAll('<','\\u003c'));
}
if (import.meta.main) {
  const {values} = parseArgs({options:{root:{type:'string'},revision:{type:'string'}}});
  const rev = ref => execFileSync('git',['rev-parse',ref],{cwd:repo,encoding:'utf8'}).trim();
  const root = values.root ? resolve(values.root) : join(repo,'artifacts/phase-0-review');
  const revision = values.revision ?? rev('HEAD');
  if (!/^[a-f0-9]{40}$/.test(revision)) throw Error('Use the full tested commit SHA for --revision.');
  const report = review(root,revision,rev(revision+':unity'));
  const result = join(root,'index.html');
  writeFileSync(result, render(report));
  console.log(result);
  for (const s of report.scenes) console.log(s.name, s.native.build, s.movie.status, s.timing?.p95 ?? 'No p95');
  for (const message of report.warnings) console.warn(message);
}
