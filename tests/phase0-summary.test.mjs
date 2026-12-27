import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { exe } from '../tools/phase0/measure.mjs';
import { performanceSummary } from '../tools/phase0/summary.mjs';

const revision = 'a'.repeat(40), editor = '6000.6.7f1', target = 'StandaloneWindows64';
function fixture(t) {
  const root = mkdtempSync(join(tmpdir(),'sd-public-'));
  t.after(() => rmSync(root,{recursive:true,force:true}));
  mkdirSync(join(root,'BuildReceipts/run'),{recursive:true});
  mkdirSync(join(root,'Performance'));
  function put(path,value) {
    const bytes = JSON.stringify(value);
    writeFileSync(join(root,path),bytes);
    return createHash('sha256').update(bytes).digest('hex');
  }
  const win = { schema:1, editor, revision, preflight:'PASS', scenes:[],
    hardware:{ cpu:'AMD Ryzen 7 5825U with Radeon Graphics ', gpu:'PRIVATE', power:'GUID PRIVATE (Balanced)', serial:'PRIVATE' } };
  function sample(id,overrides={}) {
    const receipt = 'BuildReceipts/run/'+id+'.json';
    const buildId = put(receipt,{unityVersion:editor,target,output:'Builds/'+exe[id],result:'Succeeded'});
    const timingSha256 = put('Performance/'+id+'.json',{scene:id,revision,buildId,source:'Unity',guid:'PRIVATE',
      recording:false,fixedStep:false,backend:'Direct3D11',quality:'Ultra',resolution:'1280x720',
      frames:[33,50,51,66],transitionFrames:[550],loadMs:id==='OrbitLab'?null:250,
      memoryMiB:128,cpuSeconds:3.5,gpu3DPercent:0,fps:999,logs:['C:/PRIVATE/log'],issues:['PRIVATE'],...overrides});
    const row = {id,build:'BUILT',target,receipt,buildId,timingSha256};
    win.scenes = [...win.scenes.filter(s=>s.id!==id),row];
    return row;
  }
  return {win,put,sample,read() { put('BuildReceipts/windows.json',win); return performanceSummary(root,revision); }};
}

test('public export recomputes frame stats and omits private fields, unapproved labels and raw samples',t=>{
  const {sample,read} = fixture(t);
  const row = sample('FirstContact',{quality:'PRIVATE',backend:'C:/PRIVATE',memoryMiB:0});
  const result = read();
  assert.equal(result.scenes.length,8);
  assert.equal(result.scenes[0].buildId,row.buildId);
  assert.equal(result.scenes[1].status,'NOT TESTED');
  assert.deepEqual(result.scenes[0].play,{count:4,seconds:.2,fps:20,p50Ms:50.5,p95Ms:66,p99Ms:66,worstMs:66,over33:3,over50:2});
  const proc = result.processes.FirstContact;
  assert.equal(proc.transition.worstMs,550);
  assert.equal(proc.transition.p95Ms,undefined);
  assert.equal(proc.cpuSeconds,3.5);
  assert.equal(proc.gpu3DPercent,0);
  assert.equal(proc.memoryMiB,null);
  assert.equal(result.hardware.power,'Balanced');
  assert.equal(result.hardware.cpu,'AMD Ryzen 7 5825U with Radeon Graphics');
  assert.doesNotMatch(JSON.stringify(result),/PRIVATE|frames|peaks|serial|guid|logs|issues/);
});

test('native evidence requires a matching preflight, build receipt, digest and real-time scene identity',t=>{
  const {win,sample,read,put} = fixture(t);
  for (const patch of [{scene:'TownDrive'},{revision:'b'.repeat(40)},{buildId:'other'},{source:'video'},
    {fixedStep:true},{recording:true},{frames:[0,5]},{transitionFrames:[-5]}]) {
    sample('FirstContact',patch);
    assert.throws(read);
  }
  const row = sample('FirstContact');
  put(row.receipt,{});
  assert.throws(read,/digest/);
  sample('FirstContact');
  put('Performance/FirstContact.json',{});
  assert.throws(read,/digest/);
  delete sample('FirstContact').timingSha256;
  assert.equal(read().scenes[0].status,'NOT TESTED');
  win.revision = 'b'.repeat(40);
  assert.throws(read,/revision/);
});

test('Launch and Orbit share process measurements and transitions once, with separate gameplay tails',t=>{
  const {sample,read} = fixture(t);
  sample('LaunchLab');
  sample('OrbitLab',{frames:[11,12]});
  const result = read();
  assert.deepEqual(Object.keys(result.processes),['LaunchOrbit']);
  assert.equal(result.processes.LaunchOrbit.loadMs,250);
  assert.equal(result.processes.LaunchOrbit.memoryMiB,128);
  assert.deepEqual(result.scenes.slice(-2).map(s=>s.play.p95Ms),[66,12]);
  sample('OrbitLab',{transitionFrames:[99]});
  assert.throws(read,/process mismatch/);
});
