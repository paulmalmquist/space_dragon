import test from 'node:test';
import assert from 'node:assert/strict';
import { RELAY_WORLD as world, RECEIVER } from '../src/game/relay/route.ts';
import { startRun, stepRun, fly, movement, checkpoint, resumeRun, GATES, guide } from '../src/game/relay/run.ts';
import { createHero, IDLE_INPUT } from '../src/game/traversal/hero.ts';
import { execFileSync } from 'node:child_process';

test('the C# scene route and flight trace stay in sync with the browser rules', () => {
  execFileSync(process.execPath, ['tools/unity/export-relay.mjs', '--verify']);
});

for (const style of ['walk','sprint','swing']) {
  test(style + ' can earn all three notes, climb and stop at the receiver', () => {
    const run = startRun(world);
    let jumps = 0;
    const modes = new Set<string>();
    for (let tick = 0; tick < 3000 && run.phase === 'run'; tick++) {
      const jump = style === 'swing' && jumps < 2 && run.hero.z >= [6,38][jumps];
      if (jump) jumps++;
      stepRun(run, world, { ...movement(run, 0, 1, 0, true), power: style !== 'walk', jump });
      modes.add(run.hero.mode);
    }
    assert.equal(run.phase, 'summit');
    assert.equal(run.mask, 7);
    assert.equal(run.swings, style === 'swing' ? 3 : 0);
    assert.ok(modes.has('climb'));
    assert.equal(run.hero.vz, 0);
    const save = resumeRun(world, checkpoint(run))!;
    assert.equal(save.phase, 'summit');
    assert.equal(save.hero.groundId, 'tower');
    assert.equal(save.swings, run.swings);
    assert.equal(save.ticks, run.ticks);
  });
}

test('skipped notes keep their marker, a repeat pickup is harmless, and broken saves are ignored', () => {
  const r = startRun(world);
  r.hero = createHero(world, { ...RECEIVER, yaw: 0 });
  stepRun(r, world, IDLE_INPUT);
  assert.equal(r.phase, 'run');
  r.hero = createHero(world, { x: -3, z: 34, yaw: 0 });
  for (let i = 0; i < 5; i++) stepRun(r, world, IDLE_INPUT);
  assert.equal(r.mask, 2);
  const restored = resumeRun(world, checkpoint(r))!;
  assert.equal(guide(restored).id, 'relay-1');
  assert.equal(restored.hero.z, 0);
  for (const data of [null, 'invalid', '{}', '{"mask":2,"roof":true,"ticks":32,"swings":0}', '{"mask":12,"roof":false,"ticks":9,"swings":2}']) {
    assert.equal(resumeRun(world, data), undefined);
  }
  assert.deepEqual(movement(r, 0, 0, 0, true), { moveX: 0, moveZ: 0 });
  assert.deepEqual(movement(r, 0, 1, 1, true), { moveX: 1, moveZ: 1 });
});

test('precision steering clears every gate and missing all five still gets the family home', () => {
  for (const steer of [true, false]) {
    const run = startRun(world);
    run.phase = 'flight';
    for (let i=0;i<2000 && run.phase === 'flight';i++) {
      const ship = run.flight, target = GATES[ship.passed] ?? { x: 0, y: 5 };
      fly(run, steer ? (ship.x-target.x)*.46 : 1, steer ? (target.y-ship.y)*.68 : 1, steer);
      assert.ok(Math.abs(ship.x) <= 6 && ship.y >= 3.5 && ship.y <= 7.3);
    }
    assert.equal(run.phase, 'finish');
    assert.equal(run.flight.passed, 5);
    assert.equal(run.flight.hits, steer ? 5 : 0);
    const after = JSON.stringify(run);
    fly(run, 1, 1, true);
    assert.equal(JSON.stringify(run), after);
  }
});
