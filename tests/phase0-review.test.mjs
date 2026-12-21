import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createHash } from 'node:crypto';
import { summarize, parsePresents, readTiming } from '../tools/phase0/measure.mjs';
import { render, review } from '../tools/phase0/review.mjs';

const revision = 'a'.repeat(40);
const sha = text => createHash('sha256').update(text).digest('hex');
const sample = ['Application,ProcessID,SwapChainAddress,MsBetweenPresents',
  ...['NA',10,30,20].map(v => '"SpaceDragon.exe",7,0x123,'+v)].join('\r\n');
const scene = 'FirstContact';

function fixture(t) {
  const root = mkdtempSync(join(tmpdir(),'sd-report-'));
  t.after(() => rmSync(root,{recursive:true,force:true}));
  review(root,revision);
  return root;
}
test('averages use elapsed presentation time, tails use nearest rank, thresholds are strict', () => {
  const result = summarize([33,50,51,66]);
  assert.equal(result.seconds,.2);
  assert.equal(result.fps,20);
  assert.equal(result.median,50.5);
  assert.equal(result.over33,3);
  assert.equal(result.over50,2);
  const large = summarize(Array.from({length:1000},(_,i)=>1000-i));
  assert.equal(large.p95,950);
  assert.equal(large.p99,990);
  assert.equal(large.worst,1000);
  assert.equal(Math.max(...large.peaks),1000);
  assert.ok(large.peaks.length<=240);
  assert.throws(()=>summarize([12,NaN]));
});
test('discard only the first interval and reject other processes, chains or invalid samples', () => {
  const result = parsePresents(sample,scene,7);
  assert.equal(result.count,3);
  assert.equal(result.fps,50);
  assert.equal(result.median,20);
  assert.throws(()=>parsePresents(sample,'TownDrive',7));
  assert.throws(()=>parsePresents(sample,scene,6));
  assert.throws(()=>parsePresents(sample.replace('0x123,30','0x000,30'),scene,7));
  assert.throws(()=>parsePresents(sample.replace(',30',',0'),scene,7));
  assert.throws(()=>parsePresents(sample.replace('MsBetweenPresents','FrameRate'),scene,7));
});
test('separate real-time play from transitions, recording, fixed clocks and edited data',t=>{
  const root = fixture(t);
  const file = join(root,'Performance',scene+'-play-1');
  const meta = {scene,section:'play',pid:7,buildId:'id',revision,source:'PresentMon',recording:false,
    fixedStep:false,csvSha256:sha(sample),fps:999};
  const put = data=>writeFileSync(file+'.json',JSON.stringify({...meta,...data}));
  put({});
  writeFileSync(file+'.csv',sample);
  const read = ()=>readTiming(root,scene,revision,'id');
  assert.equal(read().fps,50);
  assert.equal(readTiming(root,scene,revision,'id','transition'),null);
  assert.equal(readTiming(root,scene,revision,'another'),null);
  for(const invalid of [{recording:true},{fixedStep:true},{source:'FFmpeg'}]){
    put(invalid); assert.throws(read,/provenance/);
  }
  put({});
  writeFileSync(file+'.csv',sample+' ');
  assert.throws(read,/changed/);
});
test('empty checkout gets eight untested rows and script-safe data',t=>{
  const result = review(fixture(t),revision);
  assert.equal(result.scenes.length,8);
  assert.ok(result.scenes.every(r=>r.timing===null && r.native.build==='NOT TESTED' && r.movie.status==='missing'));
  assert.equal(result.scenes.at(-1).core,undefined);
  result.warnings.push('</script><script>alert(1)</script>');
  const html=render(result);
  assert.equal(html.match(/<\/script>/g).length,1);
  assert.ok(!html.includes('/*REPORT*/'));
});
test('accept only current matching local receipts and reject damaged or stale ones',t=>{
  const root=fixture(t), receipts=join(root,'BuildReceipts');
  mkdirSync(join(receipts,'run'));
  const target='StandaloneWindows64', editor='6000.6.7f1';
  const bytes=JSON.stringify({target,unityVersion:editor,result:'Succeeded',output:'Builds/Windows/SpaceDragon.exe'});
  const path=join(receipts,'run','contact.json');
  const row={id:scene,build:'BUILT',target,receipt:'BuildReceipts/run/contact.json',buildId:sha(bytes),passed:2,total:3};
  const win={schema:1,editor,preflight:'PASS',revision,runId:'run',scenes:[row]};
  const save=()=>writeFileSync(join(receipts,'windows.json'),JSON.stringify(win));
  save();
  const read=()=>review(root,revision).scenes[0].native;
  assert.equal(read().build,'UNVERIFIED');
  writeFileSync(path,bytes);
  assert.equal(read().build,'BUILT');
  assert.equal(read().passed,2);
  writeFileSync(path,bytes+' ');
  assert.equal(read().build,'UNVERIFIED');
  const other=bytes.replace('Windows/SpaceDragon.exe','TownDriveWindows/TownDrive.exe');
  row.buildId=sha(other); writeFileSync(path,other); save();
  assert.equal(read().build,'UNVERIFIED');
  win.revision='b'.repeat(40); save();
  assert.deepEqual(read(),{build:'NOT TESTED'});
});
