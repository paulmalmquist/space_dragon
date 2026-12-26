import test from 'node:test';
import assert from 'node:assert/strict';
import { intervals, outcomes, qualitySample, requirePassed } from '../tools/phase0/player.mjs';

test('Lenovo quality minute includes its crossing frame and separates the whole route tail', () => {
  const frames = [...Array(5999).fill(10), 40, 70];
  const {minute,route} = qualitySample(frames);
  assert.equal(minute.count,6000);
  assert.equal(minute.slowestPercentMean,10.5);
  assert.equal(minute.over33,1);
  assert.equal(route.over33,2);
  assert.equal(route.worst,70);
  assert.equal(route.slowestPercentMean,(40 + 70 + 59 * 10) / 61);
  assert.equal(frames[0],10);
  assert.throws(()=>qualitySample(frames.slice(0,5999)),/minute/);
});

test('native samples separate launch from additive orbit, pause and handoff', () => {
  const csv = 'launchLive,15.1\r\nlaunchVideo,21\r\npause,700\r\ntransition,82\r\norbitFlight,24\r\norbitFlight,20\r\n';
  const launch = intervals('LaunchLab',csv), orbit = intervals('OrbitLab',csv);
  assert.deepEqual(launch.frames,[15.1,21]);
  assert.deepEqual(orbit.frames,[24,20]);
  assert.deepEqual(orbit.transitionFrames,[82]);
  assert.deepEqual(launch.segments.map(s=>s.name),['launchLive','launchVideo']);
  assert.throws(()=>intervals('LaunchLab','launchVideo,NaN\nlaunchLive,17'));
  assert.throws(()=>intervals('OrbitLab','launchLive,22\npause,500'));
});

test('time the street separately from van entry and exit', () => {
  const trip = intervals('TownDrive','walk,18\nboarding,140\ndriving,23\nreboarding,55\nreturned,19');
  assert.deepEqual(trip.frames,[18,23,19]);
  assert.deepEqual(trip.transitionFrames,[140,55]);
});

test('driver outcomes stay with their own scene and preserve failures', () => {
  const run = {events:['0.00000 [P0] READY','5.00000 [P0] PASS launch.skip','6.01000 [P0] FAIL orbit.pose']};
  assert.deepEqual(outcomes(run,'OrbitLab'),[{name:'orbit.pose',passed:false}]);
  assert.deepEqual(outcomes(run,'LaunchLab'),[{name:'launch.skip',passed:true}]);
  assert.equal(outcomes({events:['2.12345 [Phase0Luke] FAIL leap t=2.10']},'LukeArena')[0].passed,false);
  const native = outcomes({events:['3.00000 [P0] DOGFIGHT t=3 lasers=12 hits=0 rolls=1']},'Dogfight');
  assert.deepEqual(native.slice(0,3).map(c=>c.passed),[true,false,true]);
});

test('before encoding require every observed combat action, no driver errors and no empty checks',()=>{
  const encounter = '3.00000 [P0] DOGFIGHT t=3 lasers=3 hits=1 rolls=1 breath=1 damage=1 repaired=1 camera=1 kills=1';
  const sample = event => outcomes({events:['0.00000 [P0] READY',event,
    '6.00000 [P0] DOGFIGHT final {}','6.01000 [P0] DONE']},'Dogfight');
  const valid = sample(encounter);
  assert.doesNotThrow(()=>requirePassed([valid],[],'take'));
  for (const action of ['lasers','hits','rolls','breath','damage','repaired','camera','kills']) {
    const absent = sample(encounter.replace(new RegExp(action+'=\\d+'),action+'=0'));
    assert.throws(()=>requirePassed([absent],[],'take'),/Review driver failure/);
  }
  assert.throws(()=>requirePassed([valid],['Exception: failed'],'take'),/Review driver failure/);
  assert.throws(()=>requirePassed([valid,[]],[],'take'),/Review driver failure/);
  assert.throws(()=>requirePassed([],[],'take'),/Review driver failure/);
});
