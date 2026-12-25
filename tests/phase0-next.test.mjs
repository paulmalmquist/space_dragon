import assert from 'node:assert/strict';
import test from 'node:test';
import { createHash } from 'node:crypto';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { exe } from '../tools/phase0/measure.mjs';
import { plan } from '../tools/phase0/next.mjs';

const revision = 'a'.repeat(40);
const first = 'FirstContact';
const target = 'StandaloneWindows64';
const editor = '6000.6.7f1';
function fixture(t) {
  const repo = mkdtempSync(join(tmpdir(),'sd-resume-'));
  t.after(()=>rmSync(repo,{recursive:true,force:true}));
  const root = join(repo,'artifacts/phase-0-review');
  function put(path,value,dir=root) {
    const file = join(dir,path);
    mkdirSync(dirname(file),{recursive:true});
    const bytes = typeof value === 'string' ? value : JSON.stringify(value);
    writeFileSync(file,bytes);
    return createHash('sha256').update(bytes).digest('hex');
  }
  const scenes = Object.keys(exe).map(id=>({id,build:'NOT TESTED',target}));
  const row = id=>scenes.find(s=>s.id===id);
  const report = {schema:1,editor,revision,runId:'test',scenes,preflight:'PASS'};
  function build(id=first) {
    const base = join(repo,'unity/SpaceDragon/Builds');
    const info = {target,unityVersion:editor,result:'Succeeded',output:'Builds/'+exe[id],buildGuid:'abc',bytes:100};
    const receipt = 'BuildReceipts/test/'+id+'.json';
    Object.assign(row(id),{receipt,buildId:put(receipt,info),build:'BUILT',passed:1,total:1});
    put(exe[id],'test',base);
    put(exe[id].replace('.exe','_Data/globalgamemanagers'),'test',base);
    put(join(dirname(exe[id]),'UnityPlayer.dll'),'test',base);
    put(join(dirname(exe[id]),'build-receipt.json'),info,base);
  }
  function run(id,mode,events,log='') {
    const folder = 'Logs/test/'+(id==='OrbitLab'?'LaunchLab':id)+'-'+mode+'-12345/';
    const path = folder+'run.json';
    put(path,{complete:true,recording:false,fixedStep:false,guid:'abc',
      events:events.map(e=>'1.00000 '+e).concat('2.00000 [P0] DONE')});
    put(folder+'player.log',log);
    const proof = {scene:id,buildId:row(id).buildId,guid:'abc',revision,source:'Unity',fixedStep:false,
      recording:false,frames:[12,18],checks:[{name:'route',passed:true}],logs:[path]};
    if (mode==='time') row(id).timingSha256=put('Performance/'+id+'.json',proof);
    else Object.assign(row(id),{logs:[path],checks:proof.checks});
  }
  function next() { put('BuildReceipts/windows.json',report); return plan(repo,revision); }
  return {repo,report,row,put,build,run,next};
}
const journey = ['[Phase0Contact] PASS journey'];
test('cold start plans seven players for eight scenes without writing a report',t=>{
  const {repo}=fixture(t);
  assert.deepEqual(plan(repo,revision).build,[first,'TownDrive','LukePlayground','LukeArena','RelayRun','Dogfight','LaunchLab']);
  assert.deepEqual(plan(repo,revision).play,[]);
});
test('wrong revision, failed preflight and ambiguous reports stop before a build',t=>{
  const {report,next}=fixture(t);
  report.revision='b'.repeat(40);
  assert.throws(next,/preflight/);
  report.revision=revision;
  report.preflight='FAILED';
  assert.throws(next,/preflight/);
  report.preflight='PASS';
  report.scenes[0]=report.scenes[1];
  assert.throws(next,/duplicate/);
});
test('resume uses timing then both save reloads, preserves an existing take',t=>{
  const {next,build,run,put}=fixture(t);
  build();
  assert.deepEqual(next().play,[[first,'time']]);
  assert(!next().build.includes(first));
  run(first,'time',journey);
  assert.deepEqual(next().play,[[first,'reload']]);
  const map='[Phase0Contact] PASS restored Map pod=1 installed=0 notes=0';
  const done='[Phase0Contact] PASS restored Complete pod=1 installed=1 notes=1';
  run(first,'reload',[map,done,...journey]);
  assert.match(next().blocked.join(),/both checkpoint/);
  run(first,'reload',[map,map,done,done,...journey]);
  assert.deepEqual(next().film,[[first,'film']]);
  put('Videos/01-First-Contact.mp4','existing');
  assert.deepEqual(next().film,[]);
});
test('wrong test counts, a different receipt and unlinked or modified timing are held',t=>{
  const {next,build,row,put,run}=fixture(t);
  build();
  row(first).passed=0;
  assert.match(next().blocked.join(),/Unity tests/);
  build();
  put(row(first).receipt,'changed');
  assert.match(next().blocked.join(),/receipts/);
  build();
  run(first,'time',journey);
  put('Performance/FirstContact.json','changed');
  assert.match(next().blocked.join(),/changed timing/);
  delete row(first).timingSha256;
  assert.match(next().blocked.join(),/unlinked timing/);
  assert.deepEqual(next().play,[]);
});
test('a complete measurement with a failed route or engine error never clears a scene',t=>{
  const {build,next,run}=fixture(t);
  build();
  run(first,'time',journey,'Shader error in wing');
  assert.match(next().blocked.join(),/player error/);
  run(first,'time',['[Phase0Contact] FAIL journey']);
  assert.match(next().blocked.join(),/route checks/);
  assert.deepEqual(next().measured,[]);
});
test('a Dogfight with missing actions stays open even if the driver returned success',t=>{
  const {build,next,run}=fixture(t);
  build('Dogfight');
  run('Dogfight','time',['[P0] DOGFIGHT t=5 lasers=1 hits=0']);
  assert.match(next().blocked.join(),/Dogfight: .*route checks/);
  assert.match(next().blocked.join(),/Dogfight Web/);
  assert.deepEqual(next().film,[]);
  assert(next().build.includes(first));
});
test('one Launch player covers both scenes and protects partial captures',t=>{
  const {build,next,run,put}=fixture(t);
  build('LaunchLab');
  build('OrbitLab');
  assert.deepEqual(next().play,[['LaunchLab','time']]);
  const checks=['[P0] PASS launch.skip','[P0] PASS orbit.pose'];
  run('LaunchLab','time',checks);
  assert.match(next().blocked.join(),/partial launch/);
  run('OrbitLab','time',checks);
  assert.deepEqual(next().film,[['LaunchLab','film']]);
  put('Videos/08-OrbitLab.mp4','preserve');
  assert.match(next().blocked.join(),/partial takes/);
});
