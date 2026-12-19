import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ROUTE, lanePoseAt } from '../src/game/drive/route.ts';
import { createDriveState } from '../src/game/drive/simulation.ts';
import { distanceLabel, driveFeedback, insetScale, turnGuide } from '../src/game/drive/route-guide.ts';
import { TRAFFIC_SIGNALS } from '../src/game/drive/traffic.ts';

const at = (s:number) => ({ ...createDriveState(), ...lanePoseAt(s), routeS:s });

test('next street uses each exit and the cue remains through the whole bend', () => {
  const expected = ['Green Island Boulevard','Winston Trails South','Hypoluxo Road',
    'Jog Road','Lantana Road','Hagen Ranch Road','Home connector','Home connector',
    'Green Island Boulevard','Starpass Court','Starpass Court'];
  assert.equal(turnGuide(0).instruction, 'Right in 60 ft');
  for (const [index,turn] of ROUTE.turns.entries()) {
    const target = turnGuide(turn.approachS! - 10);
    assert.equal(target.distance,10);
    assert.equal(target.street,expected[index]);
    assert.equal(target.action,turn.id==='starpass-turnaround' ? 'around' : turn.direction);
    assert.equal(turnGuide(turn.s).index,index);
    assert.match(turnGuide(turn.exitS! - .01).instruction,/now$/);
    assert.notEqual(turnGuide(turn.exitS!).index,index);
  }
  assert.equal(turnGuide(ROUTE.length - .1).action,'home');
  assert.equal(distanceLabel(.1),'5 ft');
  assert.equal(distanceLabel(804.672),'0.5 mi');
});

test('driver feedback follows real signals and avoids stale warnings beyond the light', () => {
  const signal = TRAFFIC_SIGNALS[0];
  const before = at(signal.s - 19);
  assert.equal(driveFeedback(before,0,false),'');
  assert.equal(driveFeedback(before,21,false),'Light changing');
  assert.equal(driveFeedback(before,25,false),'Stop for red');
  assert.equal(driveFeedback(at(signal.s + 8),25,false),'');
});

test('feedback distinguishes a reverse maneuver, wrong direction, recovery and tight turns', () => {
  const state = at(75);
  assert.equal(driveFeedback(state,0,false),'');
  assert.equal(driveFeedback({...state,speed:-1},0,false),'Reversing');
  assert.match(driveFeedback({...state,yaw:state.yaw + Math.PI},0,false),/Wrong way/);
  assert.match(driveFeedback({...state,stuckSeconds:1},0,false),/reset/);
  assert.equal(driveFeedback({...state,speed:3},0,true),'Sliding');
  assert.equal(driveFeedback({...state,speed:16},0,false),'Ease off the gas');
  assert.equal(driveFeedback({...state,x:state.x + 12*Math.cos(state.yaw),z:state.z - 12*Math.sin(state.yaw)},0,false),'Return to the road');
});

test('inset shows more of the main roads and the same field in reverse', () => {
  const town = ROUTE.sections[1].startS + 140;
  assert.ok(insetScale(town,0) < insetScale(0,0));
  assert.ok(insetScale(town,22) < insetScale(town,0));
  assert.equal(insetScale(town,-6),insetScale(town,6));
  assert.equal(insetScale(ROUTE.length,0),insetScale(0,0));
});
