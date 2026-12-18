import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { createCompanionMotion } from '../src/game/companion-motion.ts';
import { loadContactCompanion } from '../src/game/contact-companion.ts';
import { atPod, desk, reachedLandmark, startOfLeg, stepContactWalk } from '../src/game/contact-walk.ts';
import { createThirdPersonCamera } from '../src/game/third-person-camera.ts';
import { createHero } from '../src/game/traversal/hero.ts';
import { HOME_BLOCK, HOME_FLOOR } from '../src/game/traversal/home-block.ts';
import { pointInSolid } from '../src/game/traversal/world.ts';

test('both walks keep the companion clear of the camera, signal, child and furniture', () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const follow = createThirdPersonCamera(scene);
    follow.setApproach(true);
    const adult = createCompanionMotion();
    for (const leg of ['signal', 'archive'] as const) {
      let hero = createHero(HOME_BLOCK, startOfLeg(leg));
      adult.update(leg === 'signal' ? 'living-room' : 'backyard', null, hero, 0);
      follow.recenter(hero);
      follow.update({ hero, x: hero.x, y: hero.y, z: hero.z, events: hero.events, cutaway: false }, 0, false, true);
      let walked = false;
      for (let frame = 0; frame < 210 && !reachedLandmark(leg, hero); frame++) {
        for (let step = 0; step < 2; step++) hero = stepContactWalk(hero, follow.yaw, 1, 0);
        follow.update({ hero, x: hero.x, y: hero.y, z: hero.z, events: hero.events, cutaway: false }, 1 / 60, false);
        const pose = adult.update(leg, leg, Object.freeze(hero), 1 / 60);
        walked ||= pose.gait > .85;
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
  } finally { scene.dispose(); engine.dispose(); }
});

test('the shipped adult stands at both landmarks and leaves practice mode to the player', async () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const file = await readFile('public/assets/drive/pedestrians/adult-male.glb', 'base64');
    const adult = await loadContactCompanion(scene, 'data:model/gltf-binary;base64,' + file);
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
