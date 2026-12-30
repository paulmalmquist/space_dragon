import assert from 'node:assert/strict';
import test from 'node:test';
import { HOME_BLOCK } from '../src/game/traversal/home-block.ts';
import { LUKE_PLAYGROUND } from '../src/game/traversal/luke-playground.ts';
import { createHero } from '../src/game/traversal/hero.ts';
import { TUNING } from '../src/game/traversal/tuning.ts';
import { isStandable, supportAt } from '../src/game/traversal/world.ts';
import { penetration, play } from './helpers/traversal.ts';

const world = LUKE_PLAYGROUND;
const standable = (x: number, z: number) =>
  isStandable(world, x, z, TUNING.radius, TUNING.stepHeight, TUNING.height, TUNING.placeReach);

test("Luke's Playground keeps its compact house and save IDs with an open south lawn", () => {
  assert.equal(world.id, 'luke-playground-v001');
  const shared = HOME_BLOCK.solids.slice(HOME_BLOCK.solids.findIndex(s => s.id === 'house-east-south'))
    .filter(s => s.id !== 'street-hydrant' && s.id !== 'street-stop-post');
  assert.deepEqual(world.anchors, HOME_BLOCK.anchors);
  assert.deepEqual(world.sparks.map(s => s.id), [...HOME_BLOCK.sparks.map(s => s.id), 'spark-13', 'spark-14']);
  assert.equal(world.sparks.length, 14);
  assert.deepEqual(world.solids.slice(0, 4).map(s => [s.id, s.minX, s.maxX, s.minZ, s.maxZ]), [
    ['home-floor', -7.5, -.5, -3, 3], ['house-west', -17.5, -7.4, -3.1, 9.1],
    ['house-north', -7.6, -.4, 2.9, 9.1], ['house-south', -7.6, -.4, -3.1, -2.9],
  ]);
  assert.deepEqual(world.solids.slice(4), shared.map(s =>
    s.id === 'patio' ? { ...s, minZ: -1.5, maxZ: 1.5 } : s));
  assert.ok(shared.filter(s => s.kind === 'fence').every(s => s.maxY === 1.8288), 'same height on the shared block');
  assert.equal(supportAt(HOME_BLOCK, 1, -3.8, 0, TUNING.stepHeight).id, 'patio');
  assert.equal(supportAt(world, 1, -3.8, 0, TUNING.stepHeight).id, 'terrain');
  assert.deepEqual(world.spawn, HOME_BLOCK.spawn);
  assert.ok(standable(world.spawn.x, world.spawn.z));
  for (const list of [world.solids, world.anchors, world.sparks]) {
    assert.equal(new Set(list.map(item => item.id)).size, list.length, 'ids are unique');
    assert.ok(!list.some(item => item.id.startsWith('playset-')));
  }
});

test('the old tower, slide and bars leave clear ground and both practice sparks are in walking reach', () => {
  for (let x = .5; x <= 8.3; x += .2) for (let z = -4.7; z <= -1.9; z += .2) {
    assert.ok(standable(x, z), `clear lawn at ${x}, ${z}`);
    assert.equal(supportAt(world, x, z, 3, 0).id, 'terrain');
  }
  const reached = new Set<string>();
  const start = createHero(world, { x: .15, z: -4, yaw: Math.PI / 2 });
  const hero = play(start, [{ seconds: 1.7, moveX: 1 }, { seconds: .5, moveX: 0 }], world, state => {
    assert.equal(state.groundId, 'terrain');
    assert.ok(penetration(state, world).depth < .001);
    for (const spark of world.sparks) {
      if (Math.hypot(state.x - spark.x, state.y + .9 - spark.y, state.z - spark.z) <= 1.5) reached.add(spark.id);
    }
  });
  assert.ok(hero.x > 7.7);
  assert.deepEqual([...reached], ['spark-13', 'spark-14']);
});

test('six-foot fence panels stop Luke on both sides of the lake opening', () => {
  const fences = world.solids.filter(s => s.kind === 'fence');
  assert.equal(fences.length, 5);
  for (const panel of fences) assert.equal(panel.maxY - panel.minY, 1.8288);
  for (const z of [-2.3, 1.6]) {
    const start = createHero(world, { x: 7.7, z, yaw: Math.PI / 2 });
    const hero = play(start, [{ seconds: 1.5, moveX: 1 }], world);
    assert.ok(Math.abs(hero.x + TUNING.radius - 9.9) < .001, `fence contact at ${hero.x}, ${hero.z}`);
    assert.ok(penetration(hero, world).depth < .001);
  }
});

test('the 1.6 m opening stays clear for a walk from the yard to the dock and back', () => {
  assert.equal(world.solids.find(s => s.id === 'yard-east-south')?.maxZ, -.4);
  assert.equal(world.solids.find(s => s.id === 'yard-east-north')?.minZ, 1.2);
  for (const z of [-.1, .4, .9]) {
    assert.ok(standable(10, z));
    const start = createHero(world, { x: 7.7, z, yaw: Math.PI / 2 });
    const out = play(start, [{ seconds: 2.3, moveX: 1 }, { seconds: .5, moveX: 0 }], world);
    assert.equal(out.groundId, 'dock');
    const back = play(out, [{ seconds: 2.3, moveX: -1 }, { seconds: .5, moveX: 0 }], world);
    assert.equal(back.groundId, 'terrain');
    assert.ok(back.x < 8);
  }
});
