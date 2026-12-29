import { test } from 'node:test';
import assert from 'node:assert/strict';
import { chaise, desk, entry, furnishings, garage, goal, porch, roomSpots, route, secondaryBlockers, sectional, shells, spawn, stairs, walkable, walls } from '../src/game/home/blueprint.ts';
import type { Level, Point } from '../src/game/home/blueprint.ts';
import { createHomePlan } from '../src/game/home/model.ts';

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

test('the rooms follow the walkthrough order', () => {
  const names = (level: Level) => roomSpots[level].map(room => room.name);
  for (const name of ['Kids playroom', 'Kitchen', 'Dining', 'Theater room', 'Powder room', 'Garage']) assert.ok(names(0).includes(name), name);
  for (const name of ['Primary bedroom', 'Walk-in closet', 'Primary bath', 'Hall', 'Loft playroom', 'Kids bath', 'Laundry', 'Girls bedroom', 'Luke bedroom']) assert.ok(names(1).includes(name), name);
  const at = (level: Level, name: string) => roomSpots[level].find(room => room.name === name)!.at;
  // Bedroom, closet and bath in a row: the bath is reached through the closet.
  const path = [at(1, 'Primary bedroom'), ...route(1, at(1, 'Primary bedroom'), at(1, 'Primary bath'))];
  const crossing = (line: number) => path.slice(1).flatMap(([u, v], i) => {
    const [x, d] = path[i];
    return (d - line) * (v - line) <= 0 && d !== v ? [x + (u - x) * (line - d) / (v - d)] : [];
  });
  assert.ok(crossing(11).some(x => x > 4 && x < 7), 'Bath route enters the closet from the bedroom');
  assert.ok(crossing(15).some(x => x > 3 && x < 6), 'Bath route leaves the closet for the bath');
  // The playroom sits between the kitchen and the yard.
  assert.ok(at(0, 'Kids playroom')[1] < at(0, 'Kitchen')[1]);
});

test('the primary bed, chair and desk line up with a clear route to the closet and hall', () => {
  const bed = furnishings[1][0], center = (desk[1] + desk[3]) / 2;
  assert.equal((bed[1] + bed[3]) / 2, center);
  assert.ok(bed[2] < desk[0]);
  const chair = secondaryBlockers[1].find(([x1, d1, x2, d2]) =>
    x1 > bed[2] && x1 < desk[0] && x2 <= desk[2] && (d1 + d2) / 2 === center);
  assert.ok(chair, 'a chair sits at the desk with its back toward the bed');
  assert.ok(walkable(1, [12, 6]) && chair[0] - 12 > .36 / .3048, 'the marker fits by the desk');
  const aisle: Point = [(bed[2] + chair[0]) / 2, center];
  assert.ok(walkable(1, aisle));
  verify(1, aisle, [5.5, 11]);
  verify(1, aisle, [12.5, 11]);
});

test('corner TV, slider and kitchen leave a clear run from the playroom to the yard', () => {
  const [tvUnit, cabinets, island, dining] = furnishings[0];
  const parts = createHomePlan().floors[0].parts;
  const screen = parts.find(p => p.color === '#4db9cd' && p.d < 10);
  assert.ok(screen && screen.x > 15 && screen.x < 16 && screen.d < 3);
  assert.ok(Math.abs(screen.d - (tvUnit[1] + tvUnit[3]) / 2) < .001);
  assert.ok(tvUnit[3] < 8.5 && walkable(0, [16, 11.25]));
  assert.equal(walkable(0, [16, screen.d]), false);
  assert.ok(walkable(0, [4.5, 2.75]), 'no extra two-seat table');
  assert.deepEqual(furnishings[0].filter(([, d1, , d2]) => d1 < 21 && d2 > 10.5), [cabinets, island]);
  assert.ok(dining[1] > 21);
  verify(0, [5.5, 16], [9, 5]);
  verify(0, [9, 5], [16, 11.25]);
});

test('the three theater seats face the wall TV and the chaise extends from the stair end', () => {
  const parts = createHomePlan().floors[0].parts;
  const screen = parts.find(p => p.color === '#4db9cd' && p.d > 21);
  assert.ok(screen && screen.x > 27 && screen.x < 28 && screen.l > 6);
  assert.equal(screen.d, (sectional[1] + sectional[3]) / 2);
  const seats = parts.filter(p => p.color === '#cfcbca');
  assert.equal(seats.length, 3);
  assert.ok(seats.every(p => p.x < screen.x && p.d >= sectional[1] && p.d <= sectional[3]));
  assert.equal(chaise[0], sectional[2]);
  assert.equal(chaise[3], sectional[3]);
  assert.ok(chaise[3] < stairs[0][1] && seats[2].w > seats[0].w);
  assert.ok(!walkable(0, [20, 30]) && walkable(0, [20, 33]));
  verify(0, [14, 33], [23.7, 29]);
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
  // Ground floor: front door, garage door, playroom slider to the yard, patio, powder room.
  for (const p of [[6.5, 35.5], [11.5, 41], [16, 11.25], [22, 21], [19, 37]] as Point[]) assert.ok(walkable(0, p));
  // Upstairs: bedroom to hall, bedroom to closet, closet to bath, kids' bath, laundry,
  // girls' room at the top of the stairs, Luke's room.
  for (const p of [[12.5, 11], [5.5, 11], [4.5, 15], [17, 24.75], [17, 30], [12, 31.75], [14, 41]] as Point[]) assert.ok(walkable(1, p));
  for (const p of [[5.4, 34.4], [10, 41], [16, 15.5], [25, 21.6], [19, 35.6]] as Point[]) assert.equal(walkable(0, p), false);
  // The primary bath opens only from the closet, and the girls' room no longer opens on the loft.
  for (const p of [[10, 16], [6, 30], [17, 22]] as Point[]) assert.equal(walkable(1, p), false);
  for (const p of [[2, 37], [12, 49], [17, 12], [24, 18], [21, 37]] as Point[]) verify(0, spawn, p);
  assert.deepEqual(route(0, spawn, stairs[0]), [stairs[0]]);
  assert.deepEqual(route(0, [16, 12.6], [27, 12.6]), [[27, 12.6]]);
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
