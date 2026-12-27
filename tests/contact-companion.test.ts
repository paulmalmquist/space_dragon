import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { createCompanionMotion } from '../src/game/companion-motion.ts';
import { loadContactCompanion } from '../src/game/contact-companion.ts';
import { atPod, desk, reachedLandmark, startOfLeg, stepContactWalk, STORY_HOME } from '../src/game/contact-walk.ts';
import { createThirdPersonCamera } from '../src/game/third-person-camera.ts';
import { createHero } from '../src/game/traversal/hero.ts';
import { HOME_BLOCK, HOME_FLOOR } from '../src/game/traversal/home-block.ts';
import { TRAVERSAL_STEP } from '../src/game/traversal/tuning.ts';
import { pointInSolid } from '../src/game/traversal/world.ts';

async function companion(scene: Scene) {
  const file = await readFile('public/assets/drive/pedestrians/adult-male.glb', 'base64');
  return loadContactCompanion(scene, 'data:model/gltf-binary;base64,' + file);
}

test('both walks keep the companion clear of the camera, signal, child and furniture', async () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const follow = createThirdPersonCamera(scene);
    follow.setApproach(true);
    const adult = await companion(scene);
    const root = scene.getTransformNodeByName('contact.companion')!;
    scene.activeCamera = follow.camera;
    for (const leg of ['signal', 'archive'] as const) {
      let hero = createHero(HOME_BLOCK, startOfLeg(leg));
      adult.update(leg === 'signal' ? 'living-room' : 'backyard', null, hero, 0, false, false);
      follow.recenter(hero);
      follow.update({ hero, x: hero.x, y: hero.y, z: hero.z, events: hero.events, cutaway: false }, 0, false, true);
      let walked = false;
      for (let frame = 0; frame < 210 && !reachedLandmark(leg, hero); frame++) {
        for (let step = 0; step < 2; step++) hero = stepContactWalk(hero, follow.yaw, 1, 0);
        follow.update({ hero, x: hero.x, y: hero.y, z: hero.z, events: hero.events, cutaway: false }, 1 / 60, false);
        adult.update(leg, leg, Object.freeze(hero), 1 / 60, false, false);
        const pose = root.position;
        assert.ok(adult.snapshot().visible);
        walked ||= adult.snapshot().gait > .85;
        const eye = follow.snapshot().position;
        const dx = pose.x - eye.x, dz = pose.z - eye.z;
        assert.ok(Math.hypot(dx, dz) > .75);
        assert.ok(Math.hypot(pose.x - hero.x, pose.z - hero.z) > .64);
        assert.ok(!HOME_BLOCK.solids.some(solid => pointInSolid(solid, pose.x, pose.y + .88, pose.z, .28)));
        // Only points between the eye and the subject could occlude it.
        const clearance = (x: number, z: number) => {
          const vx = x - eye.x, vz = z - eye.z;
          const t = Math.max(0, Math.min(1, (vx * dx + vz * dz) / (vx * vx + vz * vz)));
          return Math.hypot(dx - t * vx, dz - t * vz);
        };
        assert.ok(clearance(hero.x, hero.z) > .4);
        assert.ok((leg === 'signal' ? clearance(3.5, 0) : clearance(-4, 1.3)) > .32);
      }
      assert.ok(walked && reachedLandmark(leg, hero));
    }
    adult.dispose();
  } finally { scene.dispose(); engine.dispose(); }
});

test('the shipped adult stands at both landmarks and leaves practice mode to the player', async () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const adult = await companion(scene);
    const joint = (name: string) => scene.getTransformNodeByName('Bip01 ' + name)!.computeWorldMatrix(true).getTranslation();
    for (const [phase, hero, floor] of [['living-room', desk, HOME_FLOOR], ['backyard', atPod, .06]] as const) {
      adult.update(phase, null, hero, 0, false, false);
      assert.ok(adult.snapshot().visible && adult.snapshot().gait === 0);
      assert.ok(adult.meshes.every(mesh => mesh.isEnabled() && !mesh.isPickable));
      assert.ok(Math.abs(joint('R Toe0').y - floor) < .015);
      assert.ok(Math.abs(joint('L Toe0').y - floor) < .015);
      assert.ok(joint('R Hand').y < joint('Neck').y - .45);
      assert.ok(joint('L Hand').y < joint('Neck').y - .45);
    }
    adult.update('backyard', null, atPod, .05, false, true);
    assert.ok(adult.meshes.every(mesh => !mesh.isEnabled()));
    adult.dispose();
    assert.equal(scene.meshes.length, 0);
    assert.equal(scene.transformNodes.length, 0);
  } finally { scene.dispose(); engine.dispose(); }
});

test('Dad follows at a controlled walking pace across frame rates and waits on kitchen detours', () => {
  const clear = (pose: { x: number; y: number; z: number }) => {
    assert.ok(!STORY_HOME.solids.some(solid => pointInSolid(solid, pose.x, pose.y + .88, pose.z, .28)));
  };
  for (const fps of [20, 30, 60, 120]) {
    const dt = 1 / fps;
    for (const leg of ['signal', 'archive'] as const) {
      const adult = createCompanionMotion();
      const start = startOfLeg(leg);
      let hero = createHero(STORY_HOME, start);
      let previous = adult.update(leg === 'signal' ? 'living-room' : 'backyard', null, hero, 0);
      let travel = 0;
      for (let frame = 0; frame < 4 * fps && !reachedLandmark(leg, hero); frame++) {
        for (let step = 0; step < Math.round(dt / TRAVERSAL_STEP); step++) hero = stepContactWalk(hero, start.yaw, 1, 0);
        const pose = adult.update(leg, leg, Object.freeze(hero), dt);
        const distance = Math.hypot(pose.x - previous.x, pose.z - previous.z);
        const angle = pose.yaw - previous.yaw;
        assert.ok(distance <= dt * 1.75, 'even through bends');
        assert.ok(Math.abs(Math.atan2(Math.sin(angle), Math.cos(angle))) <= dt * 4.801);
        assert.ok(Math.hypot(pose.x - hero.x, pose.z - hero.z) > .64);
        clear(pose);
        previous = pose;
        travel += distance;
      }
      assert.ok(travel > 1.5 && reachedLandmark(leg, hero));
      for (let frame = 0; frame < 4 * fps; frame++) {
        previous = adult.update(leg, leg, { x: -15.5, z: 1.42 }, dt);
        clear(previous);
      }
      assert.ok(previous.x > -3.3 && previous.x < -3.1 && previous.gait < .001);
    }
  }
});

test('Dad checks on the child and lifts his near hand only for a live impact', async () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const adult = await companion(scene);
    const joint = (name: string) => scene.getTransformNodeByName('Bip01 ' + name)!.computeWorldMatrix(true).getTranslation();
    const root = scene.getTransformNodeByName('contact.companion')!;
    adult.update('living-room', null, desk, 0, false, false);
    const hand = joint('L Hand');
    const signal = { phase: 'signal' as const, impact: 1.65 };
    for (let i = 0; i <= 141; i++) {
      adult.update('signal', null, desk, 1 / 60, false, false, { ...signal, time: i / 60 });
      if (i <= 99) {
        assert.ok(Math.abs(joint('L Hand').y - hand.y) < .015);
        assert.equal(adult.snapshot().brace, 0);
      }
      if (i === 117) {
        assert.ok(adult.snapshot().brace > .95);
        assert.ok(joint('L Hand').y > hand.y + .26 && joint('L Hand').z > hand.z + .38);
      }
      const contact = Math.min(joint('R Toe0').y, joint('L Toe0').y);
      assert.ok(Math.abs(contact - HOME_FLOOR) < .009);
    }
    adult.update('signal', 'signal', desk, 1 / 60, false, false, { ...signal, time: 2.36 });
    assert.ok(root.rotation.y > 1.25 && joint('L Hand').y > hand.y + .08, 'still visible on the camera handoff');
    adult.update('signal', 'signal', desk, 1 / 60, false, false, { ...signal, time: 2.9 });
    assert.equal(adult.snapshot().brace, 0, 'relaxes before the first stride');
    adult.update('signal', 'signal', desk, 1 / 60, false, false, { ...signal, time: 1.95 });
    assert.equal(adult.snapshot().brace, 0, 'player takes control');
    adult.update('signal', null, desk, 1 / 60, false, false, { phase: 'signal', time: 1.95 });
    assert.equal(adult.snapshot().brace, 0, 'restore');
    adult.update('signal', null, desk, 1 / 60, true, false, { ...signal, time: 1.95 });
    assert.equal(adult.snapshot().brace, 0, 'reduced motion');
    assert.ok(Math.abs(joint('L Hand').y - hand.y) < .015, 'additive rotations never accumulate');
    adult.dispose();
  } finally { scene.dispose(); engine.dispose(); }
});
