import assert from 'node:assert/strict';
import test from 'node:test';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { Vector3 } from '@babylonjs/core/Maths/math.js';
import { createThirdPersonCamera } from '../src/game/third-person-camera.ts';
import { reachedLandmark, startOfLeg, stepContactWalk } from '../src/game/contact-walk.ts';
import { createHero } from '../src/game/traversal/hero.ts';
import type { HeroState } from '../src/game/traversal/hero.ts';
import { HOME_BLOCK } from '../src/game/traversal/home-block.ts';
import { clipBoom, pointInSolid } from '../src/game/traversal/world.ts';

function rig() {
  const engine = new NullEngine({ renderWidth: 1280, renderHeight: 720, textureSize: 256, deterministicLockstep: false, lockstepMaxSteps: 4 });
  const scene = new Scene(engine);
  const follow = createThirdPersonCamera(scene);
  follow.setApproach(true);
  const step = (hero: HeroState, dt = 1 / 60, reduced = false, snap = false) => {
    follow.update({ hero, x: hero.x, y: hero.y, z: hero.z, events: hero.events, cutaway: false }, dt, reduced, snap);
    return follow.snapshot();
  };
  return { follow, step, dispose: () => engine.dispose() };
}

const near = (a: number, b: number, tolerance = 1e-6) => assert.ok(Math.abs(a - b) < tolerance, `${a} vs ${b}`);
const pose = (x: number, z: number, yaw = Math.PI / 2) => createHero(HOME_BLOCK, { x, z, yaw });

test('the signal stays visible beside the actor through the full-height door, in both travel directions', () => {
  const { follow, step, dispose } = rig();
  try {
    for (const leg of ['signal', 'archive'] as const) {
      let hero = createHero(HOME_BLOCK, startOfLeg(leg));
      follow.recenter(hero);
      let old = step(hero, 0, false, true).position;
      let frames = 0;
      while (!reachedLandmark(leg, hero) && frames++ < 210) {
        // Two real fixed-step inputs per frame. No repositioning to pass the jamb.
        for (let i = 0; i < 2; i++) hero = stepContactWalk(hero, follow.yaw, 1, 0);
        const { position: eye, clipped } = step(hero);
        assert.ok(Math.hypot(old.x - eye.x, old.y - eye.y, old.z - eye.z) < 0.09, 'no doorway jump');
        old = eye;
        assert.ok(!follow.insideAvatar);
        assert.ok(!HOME_BLOCK.solids.some(s => pointInSolid(s, eye.x, eye.y, eye.z, 0.10)));
        // Actual projected signal and actor head at 16:9. Both must be
        // visible and separated, even near the end of the corridor.
        follow.camera.getViewMatrix(true);
        follow.camera.getProjectionMatrix(true);
        const matrix = follow.camera.getTransformationMatrix();
        const head = Vector3.TransformCoordinates(new Vector3(hero.x, hero.y + 1.32, hero.z), matrix);
        if (leg === 'signal') {
          assert.equal(clipped, false);
          const beacon = Vector3.TransformCoordinates(new Vector3(3.5, 1.09, 0), matrix);
          assert.ok(Math.abs(beacon.x) < .21 && Math.abs(beacon.y) < .5);
          assert.ok(head.x < beacon.x - .075 && Math.abs(head.y) < .7, 'signal clear of the head');
          assert.equal(clipBoom(HOME_BLOCK, eye, { x: 2.4, y: 1.1, z: 0 }, false, .025), 1, 'unbroken view of the arrival');
        } else {
          const screen = new Vector3(-4, 1.93, 1.303);
          const display = Vector3.TransformCoordinates(screen, matrix);
          assert.ok(Math.abs(display.x) < .6 && Math.abs(display.y) < .74);
          assert.ok(head.x < display.x - .12);
          assert.equal(clipBoom(HOME_BLOCK, eye, screen, false, .025), 1, 'clear return view of the monitor');
        }
      }
      assert.ok(reachedLandmark(leg, hero));
    }
  } finally { dispose(); }
});

test('a tight doorway takes shoulder width before camera distance, then releases smoothly', () => {
  const { follow, step, dispose } = rig();
  try {
    let hero = pose(-2, -.6);
    follow.recenter(hero);
    const start = step(hero, 0, false, true);
    let tucked = false;
    for (let i = 0; i < 180; i++) {
      for (let j = 0; j < 2; j++) hero = stepContactWalk(hero, follow.yaw, 1, 0);
      const { position, distance } = step(hero);
      near(distance, start.distance, .01);
      if (position.x > -.7 && position.x < -.3) {
        assert.ok(position.z > -.83 && position.z < 0);
        tucked = true;
      }
    }
    assert.ok(tucked);
    near(follow.snapshot().position.z, start.position.z, .02);
  } finally { dispose(); }
});

test('near the pod the boom retracts, clears the raised lid and recovers without changing pose', () => {
  const { follow, step, dispose } = rig();
  try {
    const backed = pose(2.37, 0, -Math.PI / 2);
    follow.recenter(backed);
    const atPod = step(backed, 0, false, true);
    assert.ok(atPod.clipped && atPod.position.x < 2.42 && follow.insideAvatar);
    const clear = pose(1.55, -.12, -Math.PI / 2);
    const before = JSON.stringify(clear);
    const returning = step(clear);
    assert.ok(returning.distance < .5);
    for (let i = 0; i < 60; i++) step(clear);
    assert.equal(follow.insideAvatar, false);
    assert.ok(follow.snapshot().position.x < 2.42);
    assert.equal(JSON.stringify(clear), before);
  } finally { dispose(); }
});

test('recenter changes steering immediately while the view eases consistently across frame rates', () => {
  const { follow, step, dispose } = rig();
  try {
    const sample = (fps: number, reduced: boolean) => {
      const hero = pose(13, -5);
      follow.recenter({ yaw: 0 });
      step(hero, 0, false, true);
      follow.recenter(hero);
      near(follow.yaw, Math.PI / 2);
      for (let i = 0; i < fps / 10; i++) step(hero, 1 / fps, reduced);
      return follow.snapshot().position;
    };
    const slow = sample(30, false), fast = sample(120, false), reduced = sample(30, true);
    near(slow.x, fast.x); near(slow.z, fast.z);
    assert.ok(Math.abs(slow.z - reduced.z) > .1);
    near(reduced.z, -5.715);
    follow.setApproach(false);
    const practice = step(pose(13, -5), 0, false, true);
    near(practice.distance, 3.8);
    near(practice.position.z, -5, .002); // Babylon nudges a coplanar target by 1 mm.
  } finally { dispose(); }
});

test('the patio furniture blocks story walks and there is no invisible practice trampoline', () => {
  for (const [x, limit] of [[1.35, 1.74], [2.38, 3.72], [7.25, 2.07]]) {
    let hero = pose(x, .4, 0);
    for (let i = 0; i < 245; i++) hero = stepContactWalk(hero, 0, 1, 0);
    assert.ok(hero.z > limit - .5 && hero.z < limit, 'stopped at the prop at ' + x + ', got z=' + hero.z);
  }
  const pad = HOME_BLOCK.solids.find(s => s.id === 'trampoline')!;
  // Walk down the strip between the hoop base and the far edge of the practice pad.
  let hero = pose(pad.maxX - .45, 1.1, 0);
  for (let i = 0; i < 174; i++) {
    hero = stepContactWalk(hero, 0, 1, 0);
    assert.equal(hero.mode, 'ground');
  }
  assert.ok(hero.z > (pad.minZ + pad.maxZ) / 2);
});
