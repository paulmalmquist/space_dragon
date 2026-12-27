import test from 'node:test';
import assert from 'node:assert/strict';
import { DEFAULT_DRIVE_CONFIG, DRIVE_STEP } from '../src/game/drive/config.ts';
import { MINIVAN_DIMENSIONS, MINIVAN_DRIVER_EYE } from '../src/game/drive/minivan-config.ts';
import { driveCameraFrame, driveChaseFrame, interpolateDrivePose, smoothDriveSteering, updateDriveChase } from '../src/game/drive/presentation.ts';
import type { DriveChaseMotion, DrivePoseSample, DrivePresentationPose } from '../src/game/drive/presentation.ts';
import { createDriveState, EMPTY_DRIVE_INPUT, stepDrive } from '../src/game/drive/simulation.ts';
import { lanePoseAt, ROUTE } from '../src/game/drive/route.ts';

const near = (actual: number, expected: number, message = '') => assert.ok(Math.abs(actual - expected) < 1e-8,
  `${message}: expected ${expected}, got ${actual}`);
const poseAt = (time: number): DrivePoseSample => ({ x: time * 12, z: time * -5,
  yaw: .2 + time * .3, speed: 13, elapsedSeconds: time });

function renderCadence(cadence: readonly number[], duration = 2) {
  let current = Object.freeze(poseAt(0)); let previous = current;
  let accumulator = 0; let clock = 0; let frame = 0; let ticks = 0;
  const frames: { at: number; pose: ReturnType<typeof interpolateDrivePose> }[] = [];
  while (clock < duration - 1e-10) {
    const delta = Math.min(cadence[frame++ % cadence.length], duration - clock);
    clock += delta; accumulator += delta;
    while (accumulator + 1e-12 >= DRIVE_STEP) {
      previous = current; current = Object.freeze(poseAt(++ticks * DRIVE_STEP)); accumulator -= DRIVE_STEP;
    }
    frames.push({ at: clock, pose: interpolateDrivePose(previous, current, accumulator / DRIVE_STEP) });
  }
  return { current, frames, ticks };
}

test('30/60/144Hz and uneven render cadence sample continuous fixed-tick movement without changing simulation', () => {
  for (const cadence of [[1 / 30], [1 / 60], [1 / 144], [1 / 200, 1 / 35, 1 / 100, 1 / 47]]) {
    const run = renderCadence(cadence);
    assert.equal(run.ticks, 120);
    assert.deepEqual(run.current, poseAt(2));
    for (const frame of run.frames) {
      const displayedTime = Math.max(0, frame.at - DRIVE_STEP);
      const expected = poseAt(displayedTime);
      near(frame.pose.x, expected.x, 'continuous x'); near(frame.pose.z, expected.z, 'continuous z');
      near(frame.pose.yaw, expected.yaw, 'continuous heading');
    }
    for (let index = 1; index < run.frames.length; index++) {
      const a = run.frames[index - 1]; const b = run.frames[index];
      if (a.at <= DRIVE_STEP) continue;
      near((b.pose.x - a.pose.x) / (b.at - a.at), 12, 'no held-frame/stair-step speed');
    }
  }
});

test('heading crosses the wrap by the short arc and interpolation cannot extrapolate', () => {
  const previous = Object.freeze({ ...poseAt(0), yaw: Math.PI - .02 });
  const current = Object.freeze({ ...poseAt(DRIVE_STEP), yaw: -Math.PI + .02 });
  near(interpolateDrivePose(previous, current, .5).yaw, Math.PI);
  near(interpolateDrivePose(previous, current, -10).x, previous.x);
  near(interpolateDrivePose(previous, current, 10).x, current.x);
  near(interpolateDrivePose(previous, current, NaN).x, current.x);
  assert.deepEqual(previous, { ...poseAt(0), yaw: Math.PI - .02 });
  assert.deepEqual(current, { ...poseAt(DRIVE_STEP), yaw: -Math.PI + .02 });
});

test('reset, teleport, clock discontinuity and pause snap instead of sweeping through the world', () => {
  const previous = Object.freeze(poseAt(1));
  const ordinary = Object.freeze(poseAt(1 + DRIVE_STEP));
  const destination = { x: ordinary.x, z: ordinary.z, yaw: ordinary.yaw, speed: ordinary.speed };
  assert.deepEqual(interpolateDrivePose(previous, ordinary, .2, { snap: true }), destination);
  assert.deepEqual(interpolateDrivePose(previous, ordinary, .2, { paused: true }), destination);
  for (const changed of [
    { ...ordinary, x: 900, z: -1200 },
    { ...ordinary, yaw: ordinary.yaw + Math.PI },
    { ...ordinary, elapsedSeconds: 0 },
    { ...ordinary, elapsedSeconds: previous.elapsedSeconds },
    { ...ordinary, elapsedSeconds: previous.elapsedSeconds + 1 },
  ]) {
    const expected = { x: changed.x, z: changed.z, yaw: changed.yaw, speed: changed.speed };
    for (const alpha of [0, .3, 1]) assert.deepEqual(interpolateDrivePose(previous, changed, alpha), expected);
  }
  // The caller rebases previous=current on resume; a zero-tick frame cannot move backwards.
  const resumed = Object.freeze({ ...ordinary, speed: 0 });
  assert.deepEqual(interpolateDrivePose(resumed, resumed, 0), { ...destination, speed: 0 });
});

test('cabin eye and chase attachment remain rigid to the same rendered body at every cadence', () => {
  for (const cadence of [[1 / 30], [1 / 60], [1 / 144], [1 / 29, 1 / 160, 1 / 90]]) {
    for (const { pose } of renderCadence(cadence).frames) {
      const cabin = driveCameraFrame(pose, 'dashboard', .8, -.12);
      const dx = cabin.position.x - pose.x; const dz = cabin.position.z - pose.z;
      near(dx * Math.cos(pose.yaw) - dz * Math.sin(pose.yaw), MINIVAN_DRIVER_EYE.x, 'eye local x');
      near(dx * Math.sin(pose.yaw) + dz * Math.cos(pose.yaw), MINIVAN_DRIVER_EYE.z, 'eye local z');
      near(cabin.position.y, MINIVAN_DRIVER_EYE.y, 'no eye bob');
      assert.deepEqual(cabin.position, driveCameraFrame(pose, 'dashboard', -.8, .2).position, 'look turns the head without detaching the eye');
      const chase = driveCameraFrame(pose, 'chase', 0, 0, 9.1);
      near(Math.hypot(chase.position.x - pose.x, chase.position.z - pose.z), 9.1, 'no separate camera translation lag');
      near((pose.x - chase.position.x) * Math.cos(pose.yaw) - (pose.z - chase.position.z) * Math.sin(pose.yaw), 0);
    }
  }
});

test('visual steering eases consistently across frame rates, stays bounded and freezes on pause', () => {
  for (const hz of [30, 60, 144]) {
    let displayed = 0;
    for (let frame = 0; frame < hz; frame++) {
      const next = smoothDriveSteering(displayed, 1, 1 / hz);
      assert.ok(next >= displayed && next < 1); displayed = next;
    }
    near(displayed, 1 - Math.exp(-14));
    assert.equal(smoothDriveSteering(displayed, -1, .1, true), displayed);
    assert.equal(smoothDriveSteering(displayed, -1, -1), displayed);
    assert.equal(smoothDriveSteering(displayed, -1, NaN), displayed);
  }
  near(smoothDriveSteering(0, 8, .1), smoothDriveSteering(0, 1, .1));
});

const sample = (speed: number, yaw = 0): DrivePresentationPose => ({ x: 4, z: 2, speed, yaw });

function chaseFor(hz: number, seconds: number, pose: (t: number) => DrivePresentationPose) {
  let motion = updateDriveChase(undefined, pose(0), 0);
  for (let tick = 1; tick <= Math.round(seconds * hz); tick++) {
    motion = updateDriveChase(Object.freeze(motion), Object.freeze(pose(tick / hz)), 1 / hz);
  }
  return motion;
}

function boom(motion: DriveChaseMotion) {
  const { position } = driveChaseFrame(motion);
  return Math.hypot(position.x - motion.pose.x, position.z - motion.pose.z);
}

/** Flat ground between the bumper and the bottom-centre ray of the image. */
function visibleBehind(motion: DriveChaseMotion) {
  const { position, target, fov } = driveChaseFrame(motion);
  const reach = Math.hypot(target.x - position.x, target.z - position.z);
  const pitch = Math.atan2(position.y - target.y, reach);
  return boom(motion) - MINIVAN_DIMENSIONS.length / 2 - position.y / Math.tan(pitch + fov / 2);
}

test('reverse opens a clear view behind the bumper, without flipping heading or reacting to a brief zero crossing', () => {
  const neutral = updateDriveChase(undefined, sample(0), 0);
  assert.equal(updateDriveChase(neutral, sample(-.12), 1 / 60).reverse, 0);
  for (const hz of [30, 60, 144]) {
    let motion = neutral;
    let previous = visibleBehind(motion);
    for (let i = 1; i <= 2 * hz; i++) {
      const speed = -Math.min(DEFAULT_DRIVE_CONFIG.reverseSpeed, DEFAULT_DRIVE_CONFIG.acceleration * i / hz);
      motion = updateDriveChase(motion, sample(speed), 1 / hz);
      const behind = visibleBehind(motion);
      assert.ok(behind >= previous && behind - previous < 8 / hz, 'Reverse framing jumped or reversed direction');
      if (i === hz) assert.ok(behind > 3.8);
      previous = behind;
    }
    const { position, target } = driveChaseFrame(motion);
    near(position.y, 3.55);
    assert.ok(target.z > position.z && position.z < motion.pose.z);
    assert.ok(visibleBehind(motion) > 3.9 && visibleBehind(motion) < 4);
  }
});

test('driver-led turn preview is bounded and cadence independent across a wrapped heading', () => {
  const expected = .08 * Math.tanh(1) * (1 - 12 * Math.exp(-11));
  for (const hz of [30, 60, 144]) {
    for (const direction of [-1, 1]) {
      const turn = (t: number) => {
        const yaw = direction * (Math.PI - .1 + t * .5);
        return sample(15, Math.atan2(Math.sin(yaw), Math.cos(yaw)));
      };
      const motion = chaseFor(hz, 1, turn);
      near(motion.lead, direction * expected);
      const { position, target } = driveChaseFrame(motion);
      const facing = Math.atan2(target.x - position.x, target.z - position.z);
      near(facing - motion.pose.yaw, direction * expected);
      const settled = chaseFor(hz, 1, t => turn(Math.min(.5, t)));
      assert.ok(Math.abs(settled.lead) < .002, 'The camera should recenter after the turn');
      const tap = chaseFor(hz, 1 / hz, turn);
      assert.ok(Math.abs(tap.lead) < .004);
    }
    assert.equal(chaseFor(hz, 1, t => sample(.5, t)).lead, 0);
    assert.equal(chaseFor(hz, 1, t => sample(-4, t)).lead, 0);
    assert.ok(chaseFor(hz, 1, t => sample(15, 2.5 * t)).lead < .08);
  }
});

test('explicit looks override chase aim and a portrait viewport limits the automatic pan', () => {
  const motion = chaseFor(60, 1, t => sample(9 + 4 * t, .8 * t));
  for (const yaw of [-1.48, 1.48]) {
    const { position, target } = driveChaseFrame(motion, yaw, .15);
    const manual = driveCameraFrame(motion.pose, 'chase', yaw, .15, boom(motion));
    near(position.x, manual.position.x);
    near(position.z, manual.position.z);
    near(target.x, manual.target.x);
    near(target.y, manual.target.y);
    near(target.z, manual.target.z);
  }
  const { position, target } = driveChaseFrame(motion, 0, 0, .6);
  near(Math.atan2(target.x - position.x, target.z - position.z) - motion.pose.yaw, motion.lead / 2);
});

test('acceleration and braking shift the local boom subtly at equal road speed, without reacting to impact spikes', () => {
  const distances: number[] = [];
  for (const hz of [30, 60, 144]) {
    const accelerating = chaseFor(hz, 1, t => sample(12 + (t - 1) * DEFAULT_DRIVE_CONFIG.acceleration));
    const cruising = chaseFor(hz, 1, () => sample(12));
    const braking = chaseFor(hz, 1, t => sample(12 + (1 - t) * DEFAULT_DRIVE_CONFIG.braking));
    const forward = boom(accelerating) - boom(cruising);
    const inward = boom(cruising) - boom(braking);
    assert.ok(forward > .1 && forward < .18 && inward > .09 && inward < .18);
    distances.push(boom(braking));
    const impact = updateDriveChase(cruising, sample(2), 1 / hz);
    assert.equal(impact.load, 0);
    near(driveChaseFrame(impact).position.y, 3.55);
  }
  assert.ok(Math.max(...distances) - Math.min(...distances) < .01);
});

test('reduced motion, pause, mode changes and recovery clear chase effects without dragging the car', () => {
  const turning = chaseFor(60, 1, t => sample(10 + t * 4, .4 * t));
  const pose = sample(14, .4);
  for (const options of [{ reducedMotion: true }, { paused: true }]) {
    const still = updateDriveChase(turning, pose, 1 / 30, options);
    assert.deepEqual(driveChaseFrame(still), { ...driveCameraFrame(pose, 'chase'), fov: .88 });
    assert.deepEqual(updateDriveChase(still, pose, .1, options), still);
  }
  const teleported = { ...pose, x: 80, z: -52 };
  assert.deepEqual(updateDriveChase(turning, teleported, DRIVE_STEP), updateDriveChase(undefined, teleported, 0));
  assert.deepEqual(updateDriveChase(turning, pose, DRIVE_STEP, { snap: true }), updateDriveChase(undefined, pose, 0));
  for (const dt of [0, -1, NaN]) assert.deepEqual(updateDriveChase(turning, turning.pose, dt), turning);
});

test('real drive ticks, including brake-to-reverse, stay authoritative through every camera update', () => {
  const lane = lanePoseAt(ROUTE.sections[1].startS + 150);
  let current = { ...createDriveState(), x: lane.x, z: lane.z, yaw: lane.yaw, routeS: lane.s };
  let unrendered = structuredClone(current);
  let motion = updateDriveChase(undefined, current, 0);
  for (let tick = 0; tick < 300; tick++) {
    const controls = { ...EMPTY_DRIVE_INPUT, throttle: tick < 120 ? 1 : 0, brake: tick >= 120 ? 1 : 0,
      steer: tick >= 70 && tick < 85 ? .2 : 0 };
    const previous = current;
    current = stepDrive(current, controls);
    unrendered = stepDrive(unrendered, controls);
    for (const alpha of [.5, 1]) {
      const pose = interpolateDrivePose(previous, current, alpha);
      motion = updateDriveChase(motion, pose, DRIVE_STEP / 2);
      const { position } = driveChaseFrame(motion);
      near((position.x - pose.x) * Math.cos(pose.yaw) - (position.z - pose.z) * Math.sin(pose.yaw), 0);
      near(position.y, 3.55);
    }
    assert.deepEqual(current, unrendered);
  }
  assert.equal(current.speed, -DEFAULT_DRIVE_CONFIG.reverseSpeed);
  assert.ok(visibleBehind(motion) > 3.9);
});
