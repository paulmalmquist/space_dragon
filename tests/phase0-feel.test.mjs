import assert from 'node:assert/strict';
import { test } from 'node:test';
import { allOffCase, assertFeel, compareV002 } from '../tools/phase0/feel.mjs';

const combatFlags = 'perfectRoll=True;enemyRoles=True;clawFinisher=True;wingman=True;rockWeapons=True;multiTargetBreath=True;repairCode=True;comeback=True;independentBank=True';
const feelFlags = 'impactCamera=False;killSequence=False;hitConfirm=False;hudClarity=False';

test('SD-095 requires exactly four disabled switches and nine untouched upgrades, then restores all four', () => {
  assertFeel({ combatFlags, feelFlags }, false);
  assertFeel({ combatFlags, feelFlags: feelFlags.replaceAll('False', 'True') }, true);
  for (const flag of combatFlags.split(';'))
    assert.throws(() => assertFeel({ combatFlags: combatFlags.replace(flag, flag.replace('True', 'False')), feelFlags }, false));
  for (const flag of feelFlags.split(';'))
    assert.throws(() => assertFeel({ combatFlags, feelFlags: feelFlags.replace(flag, flag.replace('False', 'True')) }, false));
});

// In-memory comparator inputs only. No gameplay receipts are written.
function run(reference) {
  const buildReceipt = { presentationVersion: reference ? 'combat-upgrades-v002' : 'combat-feel-v001',
    result: 'Succeeded', developmentBuild: true, unityVersion: '6000.6.7f1', scene: 'Dogfight', target: 'WebGL',
    sourceSha256: 'model', mechanicalAccessoriesSha256: 'plates', dragonVersion: 'oscar-v001', textureMode: 'bc7' };
  const state = reference ? { combatFlags } : { combatFlags, feelFlags };
  const cases = [
    ['racer-guided-missile-answer', { disabled: { ...state, kills: 1, missileHits: 1, missilesLaunched: 1, shotsFired: 0 } }],
    ['boost-claw-finisher-single-drop-and-refill', { finished: { ...state, finishers: 1, kills: 1, collisionHits: 0, shotsFired: 0 } }],
    ['multi-target-breath-one-impact-each-held-space-safe', { resolved: { ...state, kills: 3, breathsFired: 1, breathsResolved: 1 } }],
    ['typed-comeback-separate-word-protection-and-second-loss', { recovered: { ...state, comebackSucceeded: 1, hull: 30, comebackLetterIndex: 4 } }],
    ...Array.from({ length: 16 }, (_, i) => ['other-' + i]),
  ].map(([name, evidence]) => ({ name, result: 'PASS', evidence }));
  if (reference) cases.unshift({ name: allOffCase, result: 'PASS' });
  return { buildReceipt, servedBuildReceipt: { ...buildReceipt }, renderer: { graphics: 'WebGPU' }, viewport: [1366, 768],
    cases, result: 'PASS', fixtures: cases.map(c => ({ case: c.name, action: reference ? 'upgrades:on' : 'feel:off' })) };
}

test('the v002 comparison matches event counters and rejects drift, missing counters or different fixtures', () => {
  const current = run(false), previous = run(true);
  assert.equal(compareV002(current, previous).matched.length, 4);
  previous.cases[1].evidence.disabled.kills++;
  assert.throws(() => compareV002(current, previous), /disabled.kills/);
  delete current.cases[0].evidence.disabled.kills;
  assert.throws(() => compareV002(current, previous), /Missing counter/);
  previous.fixtures.pop();
  assert.throws(() => compareV002(current, previous), /Expected the v002 upgrades/);
});

test('candidate, incomplete, unrelated or different-backend reports cannot stand in for v002', () => {
  for (const mutate of [r => r.result = 'FAIL', r => r.cases.pop(), r => r.renderer.graphics = 'OpenGLES3',
    r => r.viewport[0]++, r => r.servedBuildReceipt.sourceSha256 = 'unrelated', r => r.buildReceipt.presentationVersion = 'combat-feel-v001']) {
    const previous = run(true);
    mutate(previous);
    assert.throws(() => compareV002(run(false), previous));
  }
});
