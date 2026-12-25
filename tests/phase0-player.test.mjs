import test from 'node:test';
import assert from 'node:assert/strict';
import { intervals, outcomes } from '../tools/phase0/player.mjs';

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
