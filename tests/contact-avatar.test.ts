import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { attentionPose, soleLift } from '../src/game/hero/contact-pose.ts';
import { loadPersonAvatar } from '../src/game/hero/person-avatar.ts';
import { createHero } from '../src/game/traversal/hero.ts';
import { HOME_BLOCK } from '../src/game/traversal/home-block.ts';

test('the child watches a reachable target and never twists toward a signal behind them', () => {
  const right = attentionPose(0, 1, 1.8, 1, 0, 1);
  const left = attentionPose(0, -1, 1.8, 1, 0, 1);
  assert.equal(right.yaw, -left.yaw);
  assert.ok(right.yaw > 0 && right.pitch < 0 && right.gesture > 0.8);
  assert.ok(Math.abs(attentionPose(Math.PI / 2, 1, 1.32, 0, 0, 1).yaw) < 1e-6);
  for (const x of [-0.001, 0, 0.001]) {
    const behind = attentionPose(0, x, 1, -2, 0, 1);
    assert.ok(behind.yaw === 0 && behind.pitch === 0 && behind.gesture === 0);
  }
  assert.equal(attentionPose(0, 0, 1.32, 1, 4.6, 1).gesture, 0);
  assert.equal(soleLift(-0.2, 0), 0.045);
  assert.ok(soleLift(0.14, 1) === 0, 'keep both shoes off the ground during the flight of a sprint');
});

// Exercise the shipped bones, transformations and authored clips in Babylon's
// CPU engine. Only image textures are excluded. This is not a render test.
async function rigSource() {
  const dir = 'public/assets/playground/hero/';
  const data = JSON.parse(await readFile(dir + 'playground-kid.gltf', 'utf8'));
  data.buffers[0].uri = 'data:application/octet-stream;base64,' + await readFile(dir + 'playground-kid.bin', 'base64');
  data.materials = [{ name: 'body' }, { name: 'head' }];
  delete data.images;
  delete data.samplers;
  delete data.textures;
  return 'data:' + JSON.stringify(data);
}

test('the shipped stand-in looks, reaches and walks on the support plane without moving the controller', async () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const actor = await loadPersonAvatar(scene, await rigSource());
    const joint = (name: string) => scene.getTransformNodeByName('Bip01 ' + name)!.getAbsolutePosition();
    const hero = Object.freeze(createHero(HOME_BLOCK, { x: -4, z: 0, yaw: 0 }));
    const frame = { hero, x: hero.x, y: hero.y, z: hero.z, events: 0, anchor: null };
    actor.update(frame, 0, false, true);
    const handAtRest = joint('R Hand').clone();
    const focus = { x: -3.55, y: 1.7, z: 1.2 };
    for (let i = 0; i < 45; ++i) actor.update({ ...frame, focus, interaction: 1 }, 1 / 60, false);
    assert.ok(joint('R Hand').y > handAtRest.y + 0.3);
    assert.ok(joint('R Hand').z > handAtRest.z + 0.2);
    assert.ok(actor.snapshot().glance > 0 && actor.snapshot().nod < 0);
    for (let i = 0; i < 90; ++i) {
      const z = hero.z + 0.799 * i / 60;
      actor.update({ ...frame, hero: { ...hero, vz: 0.799, z }, z }, 1 / 60, false);
      const sole = Math.min(joint('L Toe0').y, joint('R Toe0').y, joint('L Foot').y - 0.0803, joint('R Foot').y - 0.0803);
      assert.ok(Math.abs(sole - frame.y) < 0.006, `walk contact at ${i}`);
      assert.equal(actor.root.position.z, z);
    }
    assert.ok(actor.snapshot().gesture < 0.001, 'hand returns to its authored walking pose');
    actor.update({ ...frame, hero: { ...hero, mode: 'air', vy: 3 } }, 0.05, false);
    assert.equal(actor.snapshot().lift, 0, 'floor correction switches off in air');
    actor.dispose();
  } finally {
    scene.dispose();
    engine.dispose();
  }
});

test('an invalid rig leaves no partial character behind the fallback', async () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const broken = (await rigSource()).replace('"Bip01 L Toe0"', '"Missing toe"');
    await assert.rejects(loadPersonAvatar(scene, broken), /missing Bip01 L Toe0/);
    assert.equal(scene.meshes.length, 0);
    assert.equal(scene.transformNodes.length, 0);
  } finally {
    scene.dispose();
    engine.dispose();
  }
});
