// One private family across three fresh processes. This is a persistence check,
// independent of the eight standalone timing and film routes.
import assert from 'node:assert/strict';
import { writeHumReport } from './hum-timing.mjs';
import { spawnSync } from 'node:child_process';
import { lstatSync, mkdirSync, readFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';

export const player = 'FrontDoorWindows/SpaceDragonStory.exe';
const order = ['FrontDoor','FirstContact','TownDrive','LukePlayground','LukeArena',
  'RelayRun','Dogfight','LaunchLab','OrbitLab'];
const steps = [1,2,3];
const guid = s => s.replaceAll('-','').toLowerCase();

function checkReceipt(info) {
  assert(info.result==='Succeeded' && info.target==='StandaloneWindows64' && info.output==='Builds/'+player,
    'wrong story player');
  assert(/^[0-9a-f]{32}$/.test(guid(info.buildGuid)) && !/^0+$/.test(guid(info.buildGuid)), 'missing story build GUID');
  assert.deepEqual(info.scenes.map(path=>path.split('/').at(-1)), order.map(id=>id+'.unity'), 'check story scene order');
}

function evidence(root,runId) {
  assert(typeof runId==='string' && /^[\w-]+$/.test(runId),'invalid story run ID');
  const parent = join(root,'Logs',runId);
  assert(lstatSync(join(root,'Logs')).isDirectory() && lstatSync(parent).isDirectory(),'invalid story log path');
  return join(parent,'FrontDoor');
}

function checkLog(folder,step,info) {
  const path = join(folder,step+'.log');
  assert(lstatSync(path).isFile(),'invalid story log');
  const log = readFileSync(path,'utf8');
  assert(!/Exception:|Shader error in|\[FrontDoor\] FAIL|No Render Pipeline Asset/i.test(log), 'inspect '+path);
  const lines = log.split(/\r?\n/).filter(line=>/^\[FrontDoor\] (BUILD|PASS)\b/.test(line));
  assert(lines.length===2 && lines[0].startsWith('[FrontDoor] BUILD ') &&
    guid(lines[0].slice('[FrontDoor] BUILD '.length))===guid(info.buildGuid) &&
    lines[1]==='[FrontDoor] PASS '+step, 'missing or mismatched story proof in '+path);
}

export function verify(root,row,info) {
  checkReceipt(info);
  assert(row.rehearsal==='PASS', 'missing story rehearsal');
  const folder = evidence(root,row.runId);
  assert(lstatSync(folder).isDirectory(),'invalid story log folder');
  for (const step of steps) checkLog(folder,step,info);
}

export function rehearse(repo,runId,launch=spawnSync, timeHum=false) {
  const file = join(repo,'unity/SpaceDragon/Builds',player);
  const info = JSON.parse(readFileSync(join(dirname(file),'build-receipt.json'),'utf8'));
  checkReceipt(info);
  const folder = evidence(join(repo,'artifacts/phase-0-review'),runId);
  mkdirSync(folder); // refuse an earlier run, even if it failed
  const saves = join(folder,'saves');
  mkdirSync(saves);
  for (const step of steps) {
    const args = ['-frontDoorRehearsal',String(step),'-logFile',join(folder,step+'.log'),
      '-screen-fullscreen','0','-screen-width',timeHum ? '1366' : '1280','-screen-height',timeHum ? '768' : '720'];
    if (timeHum && step === 1) args.push('-humTiming');
    const child = launch(file,args,{cwd:dirname(file),env:{...process.env,SD_FRONT_DOOR_OUTPUT:saves},
      timeout:900000,stdio:'ignore'});
    if (child.error) throw child.error;
    assert.equal(child.status,0,'story rehearsal failed at step '+step);
    checkLog(folder,step,info);
  }
  if (timeHum) return writeHumReport(folder,info.buildGuid);
}

if (import.meta.main) {
  assert(process.platform==='win32' && process.argv.length===3,'Use the Windows runner with -Scenes FrontDoor.');
  const timing = rehearse(resolve(import.meta.dirname,'../..'),process.argv[2],spawnSync,true);
  console.log('The Hum', timing.result, '· indoor p95', timing.indoors.p95.toFixed(2),
    'ms · first minute p99', timing.minute.p99.toFixed(2), 'ms · over 33 ms', timing.minute.over33);
  console.log('Space Dragon Story passed all three launches.');
}
