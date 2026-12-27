import { test } from 'node:test';
import assert from 'node:assert/strict';
import { entry, furnishings, garage, goal, porch, roomSpots, route, secondaryBlockers, shells, spawn, stairs, walkable, walls } from '../src/game/home/blueprint.ts';
import type { Level, Point } from '../src/game/home/blueprint.ts';

function area(shape: Point[]) {
  return Math.abs(shape.reduce((sum, [x, d], i) => {
    const [nextX, nextD] = shape[(i + 1) % shape.length];
    return sum + x * nextD - nextX * d;
  }, 0)) / 2;
}

function verify(level: Level, from: Point, target: Point, exact = true) {
  const path = route(level, from, target);
  let [x, d] = from;
  for (const [u, v] of path) {
    const samples = Math.ceil(Math.hypot(u - x, v - d) * 20);
    assert.ok(samples > 0, 'Route includes the start or a duplicate waypoint');
    for (let i = 1; i <= samples; i++) {
      const p: Point = [x + (u - x) * i / samples, d + (v - d) * i / samples];
      if (!walkable(level, p)) assert.fail(`Floor ${level} path from ${from} to ${target} crosses obstacle at ${p}`);
    }
    [x, d] = [u, v];
  }
  if (exact) assert.deepEqual([x, d], target);
  return [x, d] as Point;
}

test('the two heated footprints, garage, covered entry and porch retain their areas in square feet', () => {
  assert.deepEqual([...shells, garage, entry, porch].map(area), [844.5, 1042, 380, 51.5, 286]);
  assert.equal(walkable(0, spawn), true);
  assert.equal(walkable(0, goal), true);
  assert.deepEqual(roomSpots[0].find(room => room.name === 'Porch')?.at, goal);
  for (const level of [0, 1] as const) {
    assert.deepEqual(roomSpots[level].find(room => room.name === 'Stairs')?.at, stairs[level]);
    for (const [[x, d], [u, v]] of walls[level]) {
      assert.ok(x === u || d === v, 'Axis-aligned collision expects axis-aligned walls');
      assert.equal(walkable(level, [(x + u) / 2, (d + v) / 2]), false);
    }
  }
});

test('every room on each floor is reachable from every other room without crossing walls or furniture', () => {
  for (const level of [0, 1] as const) {
    for (const from of roomSpots[level]) {
      assert.ok(walkable(level, from.at), from.name);
      for (const to of roomSpots[level]) verify(level, from.at, to.at);
    }
  }
});

test('doors, porch openings and stair approaches allow passage and preserve body clearance', () => {
  for (const p of [[6.5, 35.5], [11.5, 41], [16, 14], [22, 21], [19, 37]] as Point[]) assert.ok(walkable(0, p));
  for (const p of [[12.5, 11], [10, 16], [17, 28], [6, 30], [14, 41]] as Point[]) assert.ok(walkable(1, p));
  for (const p of [[5.4, 34.4], [10, 41], [16, 12.5], [25, 21.6], [19, 35.6]] as Point[]) assert.equal(walkable(0, p), false);
  for (const p of [[2, 37], [12, 49], [17, 14], [24, 18], [21, 37]] as Point[]) verify(0, spawn, p);
  assert.deepEqual(route(0, spawn, stairs[0]), [stairs[0]]);
  assert.deepEqual(route(0, [16, 14], [25, 14]), [[25, 14]]);
  assert.deepEqual(route(1, stairs[1], stairs[1]), []);
});

test('taps on furniture resolve to a nearby reachable cell, with stable deterministic paths', () => {
  for (const level of [0, 1] as const) {
    for (const [left, back, right, front] of furnishings[level]) {
      const center: Point = [(left + right) / 2, (back + front) / 2];
      assert.equal(walkable(level, center), false);
      const end = verify(level, stairs[level], center, false);
      assert.ok(walkable(level, end));
      // A chair may sit directly between the clicked table and the character.
      const margin = Math.min(...[...furnishings[level], ...secondaryBlockers[level]].map(([a, b, c, d]) =>
        Math.hypot(Math.max(a - end[0], 0, end[0] - c), Math.max(b - end[1], 0, end[1] - d))));
      assert.ok(margin >= 0.7 && margin < 1.25, `Unreachable furniture edge at ${center}, margin ${margin}`);
    }
  }
  for (const level of [0, 1] as const) {
    for (const [left, back, right, front] of secondaryBlockers[level]) {
      const center: Point = [(left + right) / 2, (back + front) / 2];
      assert.equal(walkable(level, center), false);
      assert.ok(walkable(level, verify(level, stairs[level], center, false)));
    }
  }
  const path = route(0, spawn, goal);
  const copy = structuredClone(path);
  path[0][0] = -10;
  assert.deepEqual(route(0, spawn, goal), copy);
});

test('no walking off the lot, into the upper setback or across floors', () => {
  for (const p of [[-1, 10], [3, 44], [22, 4], [32, 30], [20, 60.2]] as Point[]) assert.equal(walkable(0, p), false);
  for (const p of [[21, 36], [32, 14], [8, 48], [20, 54], goal] as Point[]) assert.equal(walkable(1, p), false);
  assert.deepEqual(route(0, [-1, -1], goal), []);
  assert.deepEqual(route(1, stairs[1], [NaN, 30]), []);
  assert.ok(walkable(1, verify(1, stairs[1], [23, 35], false)));
  assert.ok(walkable(0, verify(0, spawn, [50, 15], false)));
});

test('narrow approaches keep exact off-grid destinations where the body fits', () => {
  verify(0, stairs[0], [1.09, 1.26]);
  verify(1, stairs[1], [27.18, 31.31]);
  // A plant seals the far corner. Stop on the accessible side of the pot.
  const end = verify(1, stairs[1], [15.2, 0.72], false);
  assert.ok(walkable(1, end));
  assert.ok(end[0] < 13.8);
});
