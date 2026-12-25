import assert from 'node:assert/strict';

export const combatFlags = ['perfectRoll', 'enemyRoles', 'clawFinisher', 'wingman', 'rockWeapons', 'multiTargetBreath', 'repairCode', 'comeback', 'independentBank'];
const feelFlags = ['impactCamera', 'killSequence', 'hitConfirm', 'hudClarity'];
export const allOffCase = 'flags-off-boundary-and-sound-opt-in';

export function assertFeel(state, enabled) {
  assert.equal(state.combatFlags, combatFlags.map(name => name + '=True').join(';'), 'All nine v002 upgrades must stay on.');
  assert.equal(state.feelFlags, feelFlags.map(name => name + (enabled ? '=True' : '=False')).join(';'),
    'Check all four SD-095 switches.');
}

// These event boundaries are independent of wall time. Live browser input is not a frame-locked replay.
const checkpoints = [
  ['racer-guided-missile-answer', 'disabled', ['kills', 'missileHits', 'missilesLaunched', 'shotsFired']],
  ['boost-claw-finisher-single-drop-and-refill', 'finished', ['finishers', 'kills', 'collisionHits', 'shotsFired']],
  ['multi-target-breath-one-impact-each-held-space-safe', 'resolved', ['kills', 'breathsFired', 'breathsResolved']],
  ['typed-comeback-separate-word-protection-and-second-loss', 'recovered', ['comebackSucceeded', 'hull', 'comebackLetterIndex']],
];

export function compareV002(current, reference) {
  assert.equal(reference.result, 'PASS', 'Provide the complete v002 combat-upgrades PASS report.');
  assert.equal(reference.buildReceipt.presentationVersion, 'combat-upgrades-v002');
  assert.equal(reference.buildReceipt.developmentBuild, true);
  assert.equal(reference.buildReceipt.result, 'Succeeded');
  assert.deepEqual(reference.servedBuildReceipt, reference.buildReceipt);
  assert.equal(current.buildReceipt.presentationVersion, 'combat-feel-v001');
  for (const key of ['unityVersion', 'scene', 'target', 'sourceSha256', 'dragonVersion', 'textureMode', 'mechanicalAccessoriesSha256']) {
    assert.ok(current.buildReceipt[key], 'Missing build receipt field ' + key);
    assert.equal(reference.buildReceipt[key], current.buildReceipt[key], 'Mismatched ' + key);
  }
  assert.equal(reference.renderer.graphics, current.renderer.graphics, 'Mismatched graphics backend');
  assert.deepEqual(reference.viewport, current.viewport, 'Mismatched viewport');
  assert.equal(current.cases.length, 20);
  assert.deepEqual(reference.cases.map(c => c.name), [allOffCase, ...current.cases.map(c => c.name)]);
  assert([...current.cases, ...reference.cases].every(c => c.result === 'PASS'), 'Both runs must pass every selected case.');
  const actions = (report, name) => report.fixtures.filter(f => f.case === name).map(f => f.action);
  for (const { name } of current.cases) {
    const baseline = actions(reference, name);
    assert.equal(baseline[0], 'upgrades:on', 'Expected the v002 upgrades in ' + name);
    assert.deepEqual(actions(current, name), baseline.map(a => a === 'upgrades:on' ? 'feel:off' : a),
      'Mismatched fixture sequence in ' + name);
  }

  const matched = checkpoints.map(([name, event, fields]) => {
    const read = report => report.cases.find(c => c.name === name).evidence[event];
    const measured = read(current), previous = read(reference);
    assertFeel(measured, false);
    assert.equal(previous.combatFlags, measured.combatFlags);
    const values = {};
    for (const key of fields) {
      assert(Number.isFinite(measured[key]), 'Missing counter ' + key);
      assert.equal(measured[key], previous[key], name + ' at ' + event + '.' + key);
      values[key] = measured[key];
    }
    return { name, event, values };
  });
  return { referenceHead: reference.head, referenceRun: reference.runId, matched };
}
