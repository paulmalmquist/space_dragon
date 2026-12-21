// Private, offline QA only. Neither a build receipt nor a test grants a play signoff.
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { mediaFiles, readMedia } from './media.mjs';
import { exe, readTiming } from './measure.mjs';

const repo = resolve(import.meta.dirname, '../..');
const read = path => JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, ''));
const route = [
  ['FirstContact','First Contact','Story','Desk → Pod → Assembly','Find the signal, watch or interrupt launch night, scan the pod, then return with Assembly. Reload on both floors.','Can a child find the patio door and hear the signal without a hint?','The Unity save tracks the pod, scan and map. Check for the five suit introductions separately. They are documented in the browser version.'],
  ['TownDrive','Town Drive','Journey','Home → Aisle 55 → Jog Road','Board the van, check the rear view, park at the store, recover the piece, then reboard and return.','Does the change from steering to walking feel continuous?','Traffic and pedestrians freeze during the store visit. Check the return in normal play. The 17-view rehearsal uses a fixed clock.'],
  ['LukePlayground','Luke’s Playground','Traversal','Desk → Roof → Landing','Walk, sprint, jump, release a swing, miss a tether and climb back to the roof.','Is the next landing visible before Luke lets go?','Compare the same jump and landing in Relay Run.'],
  ['LukeArena','Luke’s Arena','Combat','Course → Ring → Stealth yard','Try a takedown. Press T near Dad for the throw and again at a distance for the stun. Check the stealth gate.','Which cue makes a child try the sidekick button?','Dad is a placeholder figure. Check whether the throw and stun are easy to tell apart. Time the ring and stealth yard separately.'],
  ['RelayRun','Relay Run','Traversal','District → Rooftop → Flight','Follow all three signals, cross the bridge, board the dragon and fly home. Pause, reload and replay.','Is the goal still clear as the camera changes?','Check the separate practice save and a zero-ring flight.'],
  ['Dogfight','Dogfight','Combat','First wave → Repair → Return','Check lasers, breath, dodge, repairs and spelling. Run WebGPU and WebGL2 separately.','Can the player tell when a shot lands without losing the target?','Compare the four effects off against combat-upgrades-v002 with the original nine upgrades still on.'],
  ['LaunchLab','LaunchLab','Cinematic','Timeline → Video → Handoff','Compare the live launch and video insert. Skip early, pause, test fallback and replay.','Can the player tell when steering becomes available?','Time the entire short launch. Keep the handoff spike out of steady flight.'],
  ['OrbitLab','OrbitLab','Flight','Handoff → Boost → Replay','Enter through LaunchLab. Check velocity, pose and camera continuity, then steer, boost, pause and replay.','Does the same dragon appear to keep flying across the cut?','Loaded additively. The eight launch state tests are shared and counted once.'],
];
export const dirs = ['Videos','Highlights','Screenshots','Performance','TestResults','BuildReceipts','Logs'];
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
        info.output !== (target === 'WebGL' ? 'Builds/DogfightWeb' : 'Builds/' + exe[id])) throw Error();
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
  const managed = read(join(repo,'docs/reports/2026-12-21-phase-0/managed.json'));
  if (managed.unityTree !== unityTree) warnings.push('The recorded C# run used a different Unity source tree.');
  try { media = readMedia(root); } catch { warnings.push('Inspect the local media before opening recordings.'); }
  function clip(i, buildId) {
    const m = media[i];
    if (!m || m.status !== 'ready') return {status:m?.status ?? 'missing'};
    if (m.path !== mediaFiles[i] || m.revision !== revision || (i && m.buildId !== buildId)) return {status:'mismatch'};
    return {status:'ready',path:m.path,thumbnail:m.thumbnail,duration:m.duration,encodedFps:m.fps,audio:m.audio,width:m.width,height:m.height};
  }
  const scenes = route.map(([id,name,category,course,task,question,note],i) => {
    const row = windows?.preflight === 'PASS' ? windows.scenes.find(x=>x?.id === id) : undefined;
    const native = localBuild(root,row,id,'StandaloneWindows64');
    const web = id === 'Dogfight' ? localBuild(root,row?.web,id,'WebGL') : null;
    function timing(section) {
      if (!native.buildId) return null;
      try { return readTiming(root,id,revision,native.buildId,section); }
      catch { warnings.push(name + ' · Recheck the ' + section + ' timing files.'); return null; }
    }
    return {id,name,category,course,task,question,note,core:managed.cases[id],native,web,
      timing:timing('play'),transition:timing('transition'),movie:clip(i+1,native.buildId)};
  });
  return { revision, scenes, managed, warnings, highlights:clip(0), run:windows?.runId,
    hardware:windows?.hardware, preflight:windows?.preflight ?? 'NOT TESTED' };
}

export function render(report) {
  return readFileSync(join(import.meta.dirname,'dashboard.html'),'utf8')
    .replace('/*REPORT*/', () => JSON.stringify(report).replaceAll('<','\\u003c'));
}
if (import.meta.main) {
  const rev = ref => execFileSync('git',['rev-parse',ref],{cwd:repo,encoding:'utf8'}).trim();
  const root = join(repo,'artifacts/phase-0-review');
  const report = review(root,rev('HEAD'),rev('HEAD:unity'));
  const result = join(root,'index.html');
  writeFileSync(result, render(report));
  console.log(result);
  for (const s of report.scenes) console.log(s.name, s.native.build, s.movie.status, s.timing?.p95 ?? 'No p95');
  for (const message of report.warnings) console.warn(message);
}
