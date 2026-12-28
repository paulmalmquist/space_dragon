import assert from 'node:assert/strict';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { measure } from '../tools/phase0/boarding.mjs';

// A short version of the Windows trace, with the same two handoffs and a
// separately measured live minute. Each Aboard interval ends at the next launch.
function run(t, first, second, { helped = false, miss = false } = {}) {
  const folder = mkdtempSync(join(tmpdir(), 'boarding-'));
  t.after(() => rmSync(folder, { recursive: true, force: true }));
  const save = (file, data) => writeFileSync(join(folder, file), data);
  save('run.json', JSON.stringify({ complete: true, events: ['BOARDING complete=True helped=' + (helped ? 'True' : 'False')] }));
  save('intervals.csv', 'boarding,20\n'.repeat(3000));
  const rows = ['phase,runs,command,dt,weight,dismantles,kills,active,x,y,z,renderX,renderY,renderZ,suitDepth,suitU,suitV'];
  function frame(phase, trip, weight = 1, command = 'Wait') {
    const u = miss && phase === 'Docking' ? 1.01 : .5;
    rows.push([phase, trip, command, .02, weight, 1, 1, 1, 0, 0, 0, 0, 0, 0, 3, u, .5].join(','));
  }
  frame('Aboard', 0, 0);
  for (const trip of [1, 2]) {
    frame('Deploying', trip);
    frame('Flying', trip);
    if (trip === 1) {
      frame('Docking', trip);
      frame('Dismantling', trip, 1, 'Work');
    }
    frame('Returning', trip, 1, trip === 2 ? 'Recall' : 'Wait');
    frame('Boarding', trip, .1);
    for (const weight of trip === 1 ? first : second) frame('Aboard', trip, weight);
  }
  save('boarding.csv', rows.join('\n'));
  return measure(folder);
}

const easing = [.08, .06, .04, .02, .009];
test('METEOR and a camera that finishes easing after each hatch closure both return home', t => {
  assert.ok(run(t, [.004], [.004]).DF16);
  const result = run(t, easing, easing);
  assert.ok(result.DF16);
  assert.deepEqual(result.seatHomeSeconds, [.08, .08]);
});

test('both trips have to settle during their own 1.5 second recovery', t => {
  assert.equal(run(t, [.08], [.004]).route, false);
  assert.equal(run(t, [.004], [.01]).route, false);
  assert.equal(run(t, easing, [...Array(76).fill(.08), 0]).route, false);
});

test('a missed suit or automatic help fails the live check even when the seat settles', t => {
  assert.equal(run(t, [0], [0], { miss: true }).DF16, false);
  assert.equal(run(t, [0], [0], { helped: true }).DF16, false);
});
