// Native, opt-in Phase 0 runs. One process, one isolated evidence folder.
// Run from a Windows checkout after run-windows.ps1. Never measure a film.
import { execFile, execFileSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { promisify } from 'node:util';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { exe, summarize, driverOutcomes } from './measure.mjs';
import { verifyContact, contactTiming } from './next.mjs';
import { mediaFiles } from './media.mjs';
import assert from 'node:assert/strict';

const repo = resolve(import.meta.dirname, '../..');
const builds = join(repo,'unity/SpaceDragon/Builds');
const root = join(repo,'artifacts/phase-0-review');
const sha = path => createHash('sha256').update(readFileSync(path)).digest('hex');
const load = file => JSON.parse(readFileSync(file,'utf8').replace(/^\uFEFF/,''));
const save = (file, value) => writeFileSync(file, JSON.stringify(value,null,2)+'\n');
const ids = Object.keys(exe);
const drivers = {
  FirstContact:['-phase0Journey'], TownDrive:['-phase0Journey'],
  LukePlayground:['-phase0Luke'], LukeArena:['-phase0Luke'], RelayRun:['-phase0Luke'],
  Dogfight:['-phase0Route','dogfight'], LaunchLab:['-phase0Route','launch']
};
// Preserve diagnostic events even if the route is incomplete.
export function outcomes(run, id, mode = 'time', timingGuid) {
  const checks = driverOutcomes(run,id);
  if (id === 'FirstContact') {
    const name = 'First Contact route and player identity';
    try {
      verifyContact(run,mode,timingGuid);
      checks.push({name,passed:true});
    } catch (error) {
      checks.push({name,passed:false,detail:error.message});
    }
  }
  return checks;
}

export function intervals(id, csv) {
  const frames = [], transitionFrames = [], groups = new Map();
  for (const line of csv.trim().split(/\r?\n/)) {
    const [name,s,...extra] = line.split(','), ms = Number(s);
    assert(name && !extra.length && ms>0 && Number.isFinite(ms),'Corrupt Unity interval');
    if (name==='pause') continue;
    if (['transition','boarding','reboarding'].includes(name)) {
      transitionFrames.push(ms);
      continue;
    }
    if ((id==='OrbitLab') !== name.startsWith('orbit')) continue;
    frames.push(ms);
    if (!groups.has(name)) groups.set(name,[]);
    groups.get(name).push(ms);
  }
  assert(frames.length>1,'Missing gameplay intervals for '+id);
  return {frames,transitionFrames,segments:[...groups].map(([name,frames])=>({name,frames}))};
}

function encode(folder, run, rows, id) {
  assert(run.recording && run.pictures>1 && rows.length===run.pictures);
  const pos = event => Number(run.events.find(e=>e.endsWith('[P0] SEGMENT '+event))?.split(' ')[0]);
  const splits = [[id,0,run.duration]];
  if (id==='LaunchLab') {
    const start = pos('orbitFlight'), end = pos('pause');
    assert(start>1 && end>start && end<run.duration);
    splits[0][2] = start;
    splits.push(['OrbitLab', Math.max(0,start-2),end]);
  }
  const input = ['-framerate','30','-i','%06d.jpg'];
  if (!run.fixedStep) {
    const timestamps = rows.map((row,i)=>{
      const [name,ts] = row.split(',');
      assert.equal(name,String(i).padStart(6,'0')+'.jpg');
      return Number(ts);
    });
    const list = timestamps.map((t,i)=>{
      const duration = (timestamps[i+1] ?? run.duration) - (i===0 ? 0 : t);
      assert(duration>0,'Invalid recording clock');
      return 'file '+String(i).padStart(6,'0')+'.jpg\noption framerate 1000\nduration '+duration.toFixed(6);
    });
    writeFileSync(join(folder,'take.ffconcat'),list.join('\n')+'\n');
    input.splice(0,input.length,'-f','concat','-safe','0','-i','take.ffconcat');
  }
  const mix = join(folder,'mix.f32le');
  if (existsSync(mix) && statSync(mix).size>0) {
    const seconds = statSync(mix).size/(run.channels*run.rate*4);
    assert(Math.abs(seconds-run.duration)<.6,'Check capture/audio duration mismatch '+seconds+' vs '+run.duration);
    input.push('-f','f32le','-ar',String(run.rate),'-ac',String(run.channels),'-i','mix.f32le');
  }
  for (const [scene,start,end] of splits) {
    const target = join(root,mediaFiles[ids.indexOf(scene)+1]);
    const args = ['-nostdin','-n','-v','error','-xerror',...input,'-ss',String(start),'-t',String(end-start),
      '-vf','fps=30,scale=in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p',
      '-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709',
      '-c:v','libx264','-crf','17','-preset','veryfast','-c:a','aac','-b:a','192k','-movflags','+faststart',target];
    execFileSync(process.env.FFMPEG_PATH || 'ffmpeg',args,{cwd:folder,windowsHide:true,stdio:'inherit'});
    console.log(scene, target, sha(target));
  }
}

async function resources(pid, folder) {
  try {
    const {stdout} = await promisify(execFile)('powershell.exe', ['-NoProfile','-ExecutionPolicy','Bypass',
      '-File',join(import.meta.dirname,'resources.ps1'),'-PlayerId',String(pid)], {windowsHide:true});
    const metrics = JSON.parse(stdout);
    save(join(folder,'resources.json'),metrics);
    return metrics;
  } catch (error) {
    console.warn('Optional Windows process counters unavailable:',error.message);
    return {};
  }
}

// Keep diagnostic logs and timings even for a failed run. Never encode it.
export function requirePassed(routes, errors, folder) {
  assert(!errors.length && routes.length &&
    routes.every(checks=>checks.length && checks.every(c=>c.passed===true)),
    'Review driver failure. See '+folder);
}

// Report a fixed minute of interactive frames as well as the entire route.
// The frame crossing 60 seconds belongs to the sample. Keep cuts separate.
export function qualitySample(frames) {
  let end = 0, elapsed = 0;
  while (end < frames.length && elapsed < 60000) elapsed += frames[end++];
  assert(elapsed >= 60000, 'The quality sample needs a minute of play');
  function stats(values) {
    const {count, seconds, fps, p95, p99, worst, over33} = summarize(values);
    const tail = [...values].sort((a,b) => b - a).slice(0, Math.ceil(count / 100));
    return {count, seconds, fps, p95, p99, worst, over33, slowestPercentMean:tail.reduce((a,b)=>a+b,0)/tail.length};
  }
  return {minute:stats(frames.slice(0,end)), route:stats(frames)};
}

async function play(id, mode, qualityRun = false) {
  assert(process.platform==='win32' && Object.hasOwn(drivers,id),'Use a Windows scene ID. OrbitLab runs with LaunchLab.');
  assert(['time','film','reload'].includes(mode));
  assert(mode!=='reload' || id==='FirstContact');
  const summary = join(root,'BuildReceipts/windows.json'), report = load(summary);
  const revision = execFileSync('git',['rev-parse','HEAD'],{cwd:repo,encoding:'utf8'}).trim();
  assert.equal(report.preflight,'PASS');
  assert.equal(report.revision,revision,'Different checkout revision');
  const build = report.scenes.find(s=>s.id===id);
  assert.equal(build.build,'BUILT');
  const player = join(builds,exe[id]);
  const receipt = join(dirname(player), id==='TownDrive'?'town-drive-build-receipt.json':'build-receipt.json');
  assert.equal(sha(receipt),build.buildId);
  assert.equal(sha(join(root,build.receipt)),build.buildId);
  if (mode==='film') {
    assert(id!=='TownDrive','Use Record Space Dragon.cmd for Town Drive');
    for (const scene of id==='LaunchLab'?[id,'OrbitLab']:[id])
      assert(!existsSync(join(root,mediaFiles[ids.indexOf(scene)+1])),'Archive previous recording before a new take');
  }
  const info = load(receipt);
  const timingGuid = id==='FirstContact' && mode!=='time'
    ? contactTiming(root,build,info,revision) : undefined;
  const takes = join(root,'Logs',report.runId);
  mkdirSync(takes,{recursive:true});
  const folder = mkdtempSync(join(takes,id+'-'+mode+'-'));
  if (qualityRun) assert(['FirstContact','TownDrive'].includes(id));
  const args = ['-logFile',join(folder,'player.log'),'-screen-fullscreen','0',
    '-screen-width',qualityRun?'1366':'1280','-screen-height',qualityRun?'768':'720',
    '-phase0Probe',...drivers[id]];
  if (mode==='film') args.push('-phase0Film');
  if (mode==='reload') args.push('-phase0Reload');
  console.log('Starting',id,mode,folder);
  const child = spawn(player,args,{env:{...process.env,SD_PHASE0_OUTPUT:folder},cwd:dirname(player),
    timeout:mode==='film'?1800000:900000,stdio:'ignore'});
  const metrics = mode==='time' && child.pid ? resources(child.pid,folder) : {};
  const [status] = await once(child,'close');
  const counters = await metrics;
  assert.equal(status,0,'Player failed. Check '+folder);
  const run = load(join(folder,'run.json'));
  assert(run.complete && run.guid && run.recording===(mode==='film'));
  if (qualityRun) assert.equal(run.resolution,'1366x768');
  if (info.buildGuid) assert.equal(info.buildGuid.replaceAll('-','').toLowerCase(),run.guid.replaceAll('-','').toLowerCase());
  const csv = readFileSync(join(folder,'intervals.csv'),'utf8');
  const logs = ['player.log','run.json','intervals.csv'].map(name=>join(folder,name).slice(root.length+1).replaceAll('\\','/'));
  if (existsSync(join(folder,'resources.json'))) logs.push(logs[0].replace('player.log','resources.json'));
  const errors = readFileSync(join(folder,'player.log'),'utf8').match(/^(?:.*?Exception:|Shader error in).*$/gm) ?? [];
  const routes = [];
  for (const scene of id==='LaunchLab'?[id,'OrbitLab']:[id]) {
    const checks = outcomes(run,scene,mode,timingGuid);
    const row = report.scenes.find(s=>s.id===scene);
    assert.equal(row.buildId,build.buildId);
    const issues = errors.map(e=>e.split(':')[0]);
    if (scene==='FirstContact') issues.push('The Unity route goes from the pod to the scan. No five-suit sequence is implemented.');
    if (scene==='LukePlayground') issues.push('No climbable wall in this playset. Check the wall in Arena and the Relay district.');
    console.log(scene,checks);
    routes.push(checks);
    if (mode==='time') {
      assert(!run.recording && !run.fixedStep);
      const {backend,quality,resolution,loadMs,guid,gpu,cpuSeconds,memoryMiB} = run;
      const data = {scene,revision,buildId:build.buildId,guid,source:'Unity',backend,quality,resolution,gpu,
        cpuSeconds:cpuSeconds || null,memoryMiB:counters.memoryMiB ?? (memoryMiB || null),
        gpu3DPercent:counters.gpu3DPercent ?? null,loadMs:scene==='OrbitLab'?null:loadMs,recording:false,fixedStep:false,
        ...intervals(scene,csv),checks,issues,logs};
      const path = join(root,'Performance',scene+'.json');
      save(path,data);
      if (qualityRun) {
        const result = qualitySample(data.frames);
        save(join(folder,'quality.json'),result);
        console.log(scene, result);
      }
      row.timingSha256 = sha(path);
      const {fps,median,p95,p99,count,seconds} = summarize(data.frames);
      console.log(scene,{fps,median,p95,p99,count,seconds});
    } else if (mode==='reload') {
      row.checks = checks.map(c=>({...c,name:'Reload · '+c.name}));
      row.logs = [...(row.logs ?? []),...logs];
    }
  }
  save(summary,report);
  requirePassed(routes,errors,folder);
  if (mode==='film') encode(folder,run,csv.trim().split(/\r?\n/),id);
}
if (import.meta.main) await play(process.argv[2],process.argv[3],process.argv[4]==='--quality');
