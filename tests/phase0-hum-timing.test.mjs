import assert from 'node:assert/strict';
import { test } from 'node:test';
import { measureHum, writeHumReport } from '../tools/phase0/hum-timing.mjs';
import { mkdirSync, writeFileSync, mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { join } from 'node:path';
import { tmpdir } from 'node:os';

const build = 'c0ffee12-1234-1234-1234-0123456789ab';
function sample() {
  return {
    build, platform: 'WindowsPlayer', graphics: 'Direct3D11', renderer: 'Test GPU',
    width: 1366, height: 768, cap: -1, vsync: 0, invalid: false,
    frames: Array.from({length: 5500}, (_, i) =>
      ({ beat: Math.floor(i/500), frame: i+120, ms: 15, scale: 1 }))
  };
}

test('HUM-02 keeps a continuous first minute and reports indoor beats separately', () => {
  const raw = sample();
  const result = measureHum(raw,build.toUpperCase().replaceAll('-',''));
  assert.equal(result.minute.seconds,60);
  assert.equal(result.minute.count,4000);
  assert.equal(result.indoors.count,1500);
  assert.equal(result.beats.length,11);
  assert.equal(result.result,'MEETS');
  raw.frames[4000].ms = 68.5;
  const late = measureHum(raw,build);
  assert.equal(late.minute.over33,0);
  assert.equal(late.route.over50,1);
  assert.equal(late.route.worstBeat,'Flight');
  assert.equal(late.route.worstFrame,4120);
  assert.equal(late.indoors.worst,15);
  raw.frames[3999].ms = 35;
  const hitch = measureHum(raw,build);
  assert.equal(hitch.minute.over33,1);
  assert.equal(hitch.result,'BELOW');
});

test('indoor p95 and route p99 use strict boundaries even when there is no 33 ms hitch', () => {
  const raw = sample();
  for (let i=500; i<576; i++) raw.frames[i].ms=16.7;
  assert.equal(measureHum(raw,build).result,'BELOW');
  const rough = sample();
  for (let i=2000;i<2050;i++) rough.frames[i].ms=25;
  assert.equal(measureHum(rough,build).result,'BELOW');
});

test('software, smaller windows and adaptive scale are useful references only', () => {
  for (const choice of [{renderer:'Microsoft Basic Render Driver'},{width:1280},{height:720}])
    assert.equal(measureHum({...sample(),...choice},build).result,'REFERENCE ONLY');
  const raw = sample();
  raw.frames[1300].scale=.88;
  assert.equal(measureHum(raw,build).result,'REFERENCE ONLY');
});

test('refuse capture, discontinuities, bad identity, incomplete chapters and invalid data', () => {
  for (const patch of [{invalid:true},{invalid:undefined},{platform:'WebGLPlayer'},{graphics:'Null'},
    {build:'a'.repeat(32)},{renderer:''}]) assert.throws(()=>measureHum({...sample(),...patch},build));
  for (const mutate of [
    a=>a.splice(5000), a=>a.splice(85,1), a=>a[2].ms=Infinity,
    a=>a[2].ms=0, a=>a[1].scale=0, a=>a[700].beat=3, a=>a.forEach(f=>f.ms=9)
  ]) {
    const raw=sample();
    mutate(raw.frames);
    assert.throws(()=>measureHum(raw,build));
  }
});

test('publish derived statistics only after reading a matching disposable run once', t => {
  const folder = mkdtempSync(join(tmpdir(),'hum-timing-'));
  t.after(()=>rmSync(folder,{force:true,recursive:true}));
  mkdirSync(join(folder,'saves'));
  writeFileSync(join(folder,'saves','hum-frames.json'),JSON.stringify(sample()));
  const timing = writeHumReport(folder,build);
  assert.deepEqual(JSON.parse(readFileSync(join(folder,'hum-timing.json'))),timing);
  assert.throws(()=>writeHumReport(folder,build),/EEXIST/);
});
