import test from 'node:test';
import assert from 'node:assert/strict';
import { DEFAULT_DRIVE_CONFIG as config, DRIVE_STEP } from '../src/game/drive/config.ts';
import { Departure, threshold, walkLength } from '../src/game/drive/departure.ts';
import type { DepartureCue } from '../src/game/drive/departure.ts';
import { PARKED, apronLift, fromVan, parkedDrive, stepDriveway, stepFirstBend } from '../src/game/drive/driveway.ts';
import { MINIVAN_DIMENSIONS as van, MINIVAN_DRIVER_EYE as eye } from '../src/game/drive/minivan-config.ts';
import { NEIGHBORHOOD } from '../src/game/drive/neighborhood.ts';
import { ROUTE, nearestRoutePoint } from '../src/game/drive/route.ts';
import { roadName, turnGuide } from '../src/game/drive/route-guide.ts';
import { EMPTY_DRIVE_INPUT as idle, angleDelta } from '../src/game/drive/simulation.ts';
import type { DriveInput } from '../src/game/drive/simulation.ts';
import { createTrafficState, stepTraffic, trafficCollisionProxies } from '../src/game/drive/traffic.ts';

const forward = { ...idle, throttle: 1 };
const back = { ...idle, brake: 1 };
function walk(person: Departure, input: DriveInput, seconds: number) {
  for (let tick = 0; tick < Math.round(seconds / DRIVE_STEP); tick++) person.step(input, DRIVE_STEP);
}
function close(actual: number, expected: number, tolerance = 1e-6) {
  assert.ok(Math.abs(actual - expected) < tolerance, `Expected ${expected}, got ${actual}`);
}

test('holding W waits at the door, S stops outside the swing and reopening lets the walker return home', () => {
  const cues: DepartureCue[] = [];
  const person = new Departure(cue => cues.push(cue));
  const hall = person.frame(true);
  assert.equal(hall.surface, 'tile');
  assert.equal(hall.inside, 1);
  walk(person, forward, 4);
  assert.equal(person.action, 'door');
  assert.equal(person.outsideDoor, false);
  assert.ok(person.distance < threshold && person.distance > threshold - 1.5);
  assert.equal(person.frame().walkSpeed, 0);
  assert.equal(person.frame().frontDoor, 0);
  const waiting = person.distance;
  person.interact();
  walk(person, forward, .25);
  assert.equal(person.distance, waiting);
  const opening = person.frame();
  assert.ok(opening.frontDoor > 0 && opening.frontDoor < 1);
  walk(person, { ...forward, paused: true }, 3);
  assert.deepEqual(person.frame(), opening);
  walk(person, forward, 6);
  assert.equal(person.frame().inside, 0);
  assert.equal(person.frame().frontDoor, 0);

  walk(person, back, 8);
  assert.equal(person.action, 'door');
  assert.equal(person.outsideDoor, true);
  assert.ok(person.distance > threshold + 1.5, 'the outward swing needs a clear landing');
  assert.equal(person.frame().walkSpeed, 0);
  person.interact();
  walk(person, back, 9);
  assert.equal(person.distance, 0);
  assert.equal(person.outsideDoor, false);
  assert.equal(person.frame().frontDoor, 0);
  assert.equal(person.frame().inside, 1);
  assert.deepEqual(cues, ['front-open', 'front-close', 'front-open', 'front-close']);
});

test('click walking toggles off, yields to reverse and needs a fresh command after a door or pause', () => {
  const person = new Departure();
  person.interact();
  assert.equal(person.automatic, true);
  walk(person, idle, 1);
  assert.ok(person.distance > 1);
  person.interact();
  assert.equal(person.automatic, false);
  walk(person, idle, .5);
  const stopped = person.distance;
  walk(person, idle, 1);
  assert.equal(person.distance, stopped);
  person.interact();
  walk(person, back, .5);
  assert.equal(person.automatic, false);
  assert.ok(person.distance < stopped);
  person.interact();
  walk(person, idle, 5);
  assert.equal(person.action, 'door');
  assert.equal(person.automatic, false);
  person.interact();
  walk(person, idle, 1);
  assert.equal(person.frame().frontDoor, 1);
  assert.equal(person.automatic, false);
  person.interact();
  walk(person, idle, 3);
  person.cancelWalk();
  const paused = person.frame();
  walk(person, { ...idle, paused: true }, 2);
  assert.deepEqual(person.frame(), paused);
  assert.equal(person.automatic, false);
  person.interact();
  walk(person, idle, 14);
  assert.equal(person.action, 'van');
  assert.equal(person.automatic, false);
});

test('the walk stays at apron height near the garage and clears the rear bumper at either side limit', () => {
  for (const steer of [-1, 0, 1]) {
    const person = new Departure();
    close(person.frame(true).y, 1.61 + .25);
    const input = { ...forward, steer };
    walk(person, input, 4);
    person.interact();
    let crossedBehind = false;
    for (let tick = 0; tick < 16 / DRIVE_STEP; tick++) {
      person.step(input, DRIVE_STEP);
      const { x, y, z } = person.frame(true);
      if (z < -21) close(y, 1.61 + .08);
      const local = fromVan(x, z);
      if (Math.abs(local.side) < .1 && local.forward < -van.length / 2) crossedBehind = true;
      const margin = Math.hypot(Math.max(0, Math.abs(local.side) - van.width / 2),
        Math.max(0, Math.abs(local.forward) - van.length / 2));
      assert.ok(margin > .2, `bumper clearance at ${person.distance} m with steer ${steer}`);
    }
    assert.ok(crossedBehind);
    assert.equal(person.distance, walkLength);
    assert.equal(person.action, 'van');
    const arrival = person.frame(true);
    const local = fromVan(arrival.x, arrival.z);
    close(local.side, -1.78);
    close(local.forward, -.43);
    assert.equal(arrival.surface, 'concrete');
  }
});

test('backtracking never repeats unlock and boarding settles on the exact elevated driving eye', () => {
  const cues: DepartureCue[] = [];
  const person = new Departure(cue => cues.push(cue));
  walk(person, forward, 4);
  person.interact();
  walk(person, forward, 15);
  assert.equal(person.action, 'van');
  walk(person, back, 6);
  assert.ok(person.distance < walkLength - 7);
  walk(person, forward, 6);
  assert.equal(person.action, 'van');
  assert.deepEqual(cues, ['front-open', 'front-close', 'unlock']);
  assert.equal(person.frame().engineOn, false);
  person.interact();
  assert.equal(person.action, 'seating');
  walk(person, forward, .7);
  const open = person.frame();
  assert.equal(open.vanDoor, 1);
  assert.equal(open.cabin, 0);
  walk(person, { ...forward, paused: true }, 4);
  assert.deepEqual(person.frame(), open);
  walk(person, forward, 1.4);
  assert.equal(person.frame().vanDoor, 0);
  assert.equal(person.frame().cabin, 1);
  assert.equal(person.frame().engineOn, false);
  assert.deepEqual(cues.slice(3), ['van-open', 'seat', 'van-close']);
  walk(person, forward, .8);
  assert.equal(person.frame().engineOn, true);
  assert.equal(person.inSeat, false);
  walk(person, forward, .4);
  assert.equal(person.action, 'drive');
  const seated = person.frame();
  const local = fromVan(seated.x, seated.z);
  close(local.side, eye.x);
  close(local.forward, eye.z);
  assert.ok(apronLift(PARKED.x, PARKED.z) > 0);
  close(seated.y, eye.y + apronLift(PARKED.x, PARKED.z));
  close(seated.yaw, PARKED.yaw);
  assert.equal(seated.walkSpeed, 0);
  person.interact();
  walk(person, back, 4);
  assert.deepEqual(person.frame(), seated);
  assert.deepEqual(cues, ['front-open', 'front-close', 'unlock', 'van-open', 'seat', 'van-close', 'belt', 'ignition']);
});

test('reversing leaves room behind the van at the garage and W can pull away again', () => {
  let state = parkedDrive(false);
  for (let i = 0; i < 5 / DRIVE_STEP; i++) state = stepDriveway(state, back, config, []).state;
  const rear = fromVan(state.x, state.z).forward - van.length / 2;
  const door = NEIGHBORHOOD.home.garage.door;
  assert.ok(state.x > PARKED.x + 2);
  assert.ok(rear > fromVan(door.x, door.z).forward + .5);
  assert.equal(Math.abs(state.speed), 0);
  assert.ok(stepDriveway(state, forward, config, []).state.speed > 0);
});

test('W turns left, stops before the painted line and carries a fresh press through the first right', () => {
  const turn = ROUTE.turns[0];
  assert.equal(turn.direction, 'right');
  let state = parkedDrive(true);
  let traffic = createTrafficState(20);
  function obstacles() {
    traffic = stepTraffic(traffic, state);
    return trafficCollisionProxies(traffic, state.x, state.z);
  }
  let stopped = false;
  for (let tick = 0; tick < 10 / DRIVE_STEP; tick++) {
    const lift = apronLift(state.x, state.z);
    const result = stepDriveway(state, forward, config, obstacles());
    state = result.state;
    assert.equal(state.bonkSeconds, 0);
    assert.equal(state.assist, true);
    assert.ok(Math.abs(apronLift(state.x, state.z) - lift) < .004);
    if (result.joined) { stopped = result.stopped; break; }
  }
  assert.ok(stopped);
  assert.ok(angleDelta(state.yaw, PARKED.yaw) < -1);
  assert.equal(apronLift(state.x, state.z), 0);
  assert.equal(state.speed, 0);
  assert.equal(state.velocityX, 0);
  assert.equal(state.velocityZ, 0);
  // The painted bar is 7.18 m back from the mapped junction along the stem.
  const [corner] = NEIGHBORHOOD.junctions;
  const heading = NEIGHBORHOOD.start.yaw;
  const clearance = (corner.x - state.x) * Math.sin(heading) + (corner.z - state.z) * Math.cos(heading)
    - 7.18 - van.length / 2;
  assert.ok(clearance > 0 && clearance < 3);
  assert.equal(turnGuide(state.routeS).action, 'right');
  const stop = state;
  for (let i = 0; i < 1 / DRIVE_STEP; i++) state = stepFirstBend(state, idle, config, obstacles()).state;
  assert.equal(state.x, stop.x);
  assert.equal(state.z, stop.z);
  let finished = false;
  for (let tick = 0; tick < 8 / DRIVE_STEP; tick++) {
    const result = stepFirstBend(state, forward, config, obstacles());
    state = result.state;
    assert.equal(state.bonkSeconds, 0);
    assert.equal(state.assist, true);
    const right = nearestRoutePoint(state.x, state.z, state.routeS).signedOffset;
    assert.ok(right > van.width / 2 && right < ROUTE.sections[0].laneWidth - van.width / 2);
    if (result.finished) { finished = true; break; }
  }
  assert.ok(finished && state.routeS > turn.exitS!);
  assert.ok(angleDelta(state.yaw, stop.yaw) > 1);
  assert.equal(roadName(state.routeS), 'Green Island Boulevard');
  assert.deepEqual(state.visited, ['home']);
});

test('manual steering and braking override both guided turns with general assist disabled', () => {
  type Guidance = typeof stepFirstBend | typeof stepDriveway;
  let state = parkedDrive(false);
  let checkedLeft = false, checkedRight = false, joined = false;
  for (let tick = 0; tick < 15 / DRIVE_STEP; tick++) {
    const step: Guidance = joined ? stepFirstBend : stepDriveway;
    const guided: ReturnType<Guidance> = step(state, forward, config, []);
    assert.equal(guided.state.assist, false);
    if ((!joined && !checkedLeft && guided.steer < -.3) || (joined && !checkedRight && guided.steer > .3)) {
      const steer: number = joined ? -.65 : .65;
      const manual: ReturnType<Guidance> = step(state, { ...forward, steer }, config, []);
      assert.equal(manual.steer, steer);
      assert.ok(angleDelta(manual.state.yaw, state.yaw) * steer > 0);
      assert.ok(step(state, back, config, []).state.speed < state.speed);
      if (joined) checkedRight = true;
      else checkedLeft = true;
    }
    state = guided.state;
    if ('joined' in guided && guided.joined) {
      assert.equal(guided.stopped, true);
      joined = true;
    }
    if (checkedRight) break;
  }
  assert.ok(checkedLeft && checkedRight);
});
