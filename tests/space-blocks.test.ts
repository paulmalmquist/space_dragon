import { test } from 'node:test';
import assert from 'node:assert/strict';
import { advanceMission, isSpaceBlocks, SHAPES, startMission } from '../src/game/space-blocks.ts';
import type { MissionAction, MissionStage, Shape, SpaceBlocks } from '../src/game/space-blocks.ts';
import { copyGameState, createInitialState, isGameState, nextAction, transition } from '../src/game/state.ts';
import { BACKUP_SAVE_KEY, loadCheckpoint, SAVE_KEY, saveCheckpoint } from '../src/game/checkpoint.ts';

class Memory {
  data = new Map<string, string>();
  writes = 0;
  getItem(key: string) { return this.data.get(key) ?? null; }
  setItem(key: string, value: string) { this.writes++; this.data.set(key, value); }
}

function map() {
  let state = createInitialState();
  for (let i = 0; i < 15 && state.phase !== 'map'; i++) state = transition(state, nextAction(state));
  assert.equal(state.phase, 'map');
  return state;
}

function step(m: SpaceBlocks, action: MissionAction): SpaceBlocks {
  const snapshot = structuredClone(m);
  const updated = advanceMission(m, action);
  assert.deepEqual(m, snapshot, 'An action mutated its input');
  assert.equal(isSpaceBlocks(updated), true, JSON.stringify(updated));
  return updated;
}

function match(m: SpaceBlocks, slot: Shape) {
  return step(m, { type: 'place', block: slot, slot });
}

function act(m: SpaceBlocks) {
  const intent = { type: 'act', from: m.stage } as const;
  const next = step(m, intent);
  assert.equal(step(next, intent), next, 'Repeated captured action issued another reward');
  return next;
}

function reach(stage: MissionStage) {
  let m = startMission();
  for (let i = 0; i < 16 && m.stage !== stage; i++) {
    m = m.stage === 'sort' ? match(m, SHAPES[m.placed.length]) : act(m);
  }
  assert.equal(m.stage, stage);
  return m;
}

function roundTrip(storage: Memory, mission: SpaceBlocks) {
  const state = { ...map(), mission };
  assert.match(saveCheckpoint(state, storage), /saved on this device/);
  const writes = storage.writes;
  const restored = loadCheckpoint(storage);
  assert.equal(restored.canSave, true);
  assert.deepEqual(restored.state, state);
  saveCheckpoint(restored.state, storage);
  assert.equal(storage.writes, writes, 'Load or duplicate save rewrote progress');
  return restored.state.mission!;
}

test('existing v2 maps stay idle until Space Blocks starts explicitly', () => {
  const storage = new Memory();
  const old = map();
  storage.setItem(SAVE_KEY, JSON.stringify(old));
  const loaded = loadCheckpoint(storage).state;
  assert.deepEqual(loaded, old);
  assert.equal('mission' in loaded, false);
  assert.equal(transition(loaded, nextAction(loaded)), loaded);
  assert.equal(isGameState({ ...createInitialState(), mission: startMission() }), false);
  const m = roundTrip(storage, startMission());
  assert.equal(storage.getItem(BACKUP_SAVE_KEY), JSON.stringify(old));
  assert.equal(m.checkpointId, 'cp_a1_m1_arrived');
  assert.deepEqual(m.placed, []);
  assert.equal(m.installCount, 0);
  assert.equal(step(m, { type: 'place', block: 'star', slot: 'star' }), m);
  assert.equal(step(m, { type: 'act', from: 'install' }), m);
  assert.equal(step(m, { type: 'assist', from: 'sort' }), m);
  assert.equal(step(m, { type: 'act' } as MissionAction), m);
  assert.equal(step(m, { type: 'unknown' } as unknown as MissionAction), m);
});

test('all 24 placement orders work, with no penalty for mismatch, duplicates or stray actions', () => {
  let solved = 0;
  function explore(m: SpaceBlocks) {
    if (m.placed.length === 4) {
      assert.equal(m.stage, 'cubby');
      assert.equal(m.observations.every(o => o.independent && !o.assistance.length), true);
      assert.deepEqual(m.observations.map(o => o.stimulus), m.placed);
      solved++;
      return;
    }
    assert.equal(m.stage, 'sort');
    assert.equal(act(m), m);
    for (const block of SHAPES) {
      for (const slot of SHAPES) {
        const next = step(m, { type: 'place', block, slot });
        if (block !== slot || m.placed.includes(slot)) assert.equal(next, m);
        else explore(next);
      }
    }
  }
  explore(reach('sort'));
  assert.equal(solved, 24);
});

test('slot hints survive switching shapes, cancellation and interrupted play', () => {
  const storage = new Memory();
  let m = roundTrip(storage, reach('sort'));
  m = roundTrip(storage, step(m, { type: 'help', slot: 'star' }));
  m = roundTrip(storage, match(m, 'square'));
  assert.equal(m.observations[0].independent, true);
  assert.equal(m.hintShape, 'star');
  m = roundTrip(storage, step(m, { type: 'cancel' }));
  assert.equal(m.stage, 'arrive');
  assert.equal(m.cancelled, true);
  m = roundTrip(storage, act(m));
  assert.equal(m.hint, 1);
  assert.deepEqual(m.placed, ['square']);
  assert.equal(step(m, { type: 'help', slot: 'square' }), m);
  m = step(m, { type: 'help', slot: 'triangle' });
  m = roundTrip(storage, match(m, 'triangle'));
  assert.equal(m.observations[1].independent, false);
  assert.deepEqual(m.observations[1].assistance, ['trace']);
  assert.equal(m.hintShape, 'star');
  for (let hint = 2; hint <= 4; hint++) {
    m = roundTrip(storage, step(m, { type: 'help' }));
    assert.equal(m.hint, hint);
    if (hint < 4) assert.equal(act(m), m);
  }
  assert.equal(step(m, { type: 'help' }), m);
  m = roundTrip(storage, act(m));
  assert.deepEqual(m.observations[2], {
    challenge_id: 'a1m1_space_blocks_v1', skill: 'shape_matching', stimulus: 'star', result: 'completed',
    assistance: ['trace', 'dim', 'wiggle', 'joint'], independent: false,
  });
  assert.equal(m.hint, 0);
  assert.equal(m.hintShape, null);
  m = roundTrip(storage, match(m, 'circle'));
  assert.equal(m.stage, 'cubby');
  assert.equal(m.observations[3].independent, true);
});

test('joint help and adult skip each fit one block and never claim independent success', () => {
  let m = step(reach('sort'), { type: 'assist' });
  assert.deepEqual(m.placed, ['circle']);
  assert.deepEqual(m.observations[0].assistance, ['joint']);
  m = step(m, { type: 'help' });
  m = step(m, { type: 'assist', slot: 'square' });
  assert.deepEqual(m.observations[1].assistance, ['trace', 'joint']);
  assert.equal(step(m, { type: 'assist', slot: 'square' }), m);
  m = step(m, { type: 'skip', slot: 'star' });
  assert.equal(m.observations[2].result, 'skipped');
  m = step(m, { type: 'skip' });
  assert.equal(m.observations.every(o => !o.independent), true);
  assert.equal(m.stage, 'cubby');
  for (const type of ['assist', 'skip'] as const) {
    let current = m;
    for (const stage of ['ramp', 'scan', 'slip', 'catch', 'piece', 'carry', 'install', 'complete']) {
      const intent = { type, from: current.stage };
      current = step(current, intent);
      assert.equal(current.stage, stage);
      assert.equal(step(current, intent), current);
    }
    assert.deepEqual(current, { ...reach('complete'), placed: m.placed, observations: m.observations });
  }
});

test('each chase stage reloads safely, with one installation, four moves and the first SOS note', () => {
  const storage = new Memory();
  let m = roundTrip(storage, reach('cubby'));
  for (const expected of ['ramp', 'scan', 'slip', 'catch', 'piece', 'carry', 'install', 'complete']) {
    m = roundTrip(storage, act(m));
    assert.equal(m.stage, expected);
    const caught = ['piece', 'carry', 'install', 'complete'].includes(expected);
    const carried = ['carry', 'install'].includes(expected);
    const complete = expected === 'complete';
    assert.equal(m.checkpointId, complete ? 'cp_a1_m1_complete' : caught ? 'cp_a1_m1_chase' : 'cp_a1_m1_blocks');
    assert.deepEqual(m.unlocks, caught ? ['launch_goo_ramp', 'launch_holo_pad', 'finishers_all', 'oop_slide_and_spy'] : []);
    assert.equal(m.component, complete ? 'installed' : carried ? 'carried' : 'missing');
    assert.equal(m.componentId, complete || carried ? 'component_assembly' : null);
    assert.equal(m.installCount, complete ? 1 : 0);
    assert.equal(m.sosNotesRestored, complete ? 1 : 0);
    assert.equal(m.builderBugsUnlocked, complete);
    if (!complete) {
      for (let i = 1; i <= 3; i++) {
        m = roundTrip(storage, step(m, { type: 'help' }));
        assert.equal(m.hint, i);
      }
      assert.equal(step(m, { type: 'help' }), m);
    }
  }
  for (const intent of [
    { type: 'act', from: 'install' }, { type: 'act', from: 'complete' }, { type: 'help' }, { type: 'assist' },
    { type: 'place', block: 'circle', slot: 'circle' }, { type: 'skip' }, { type: 'cancel' },
  ] as const) assert.equal(step(m, intent), m);
  const state = loadCheckpoint(storage).state;
  assert.equal(transition(state, { type: 'replay' }), state);
});

test('inconsistent stage, observation, reward and help combinations fail validation', () => {
  const sorted = reach('cubby');
  const complete = reach('complete');
  const helped = step(reach('sort'), { type: 'help' });
  const first = sorted.observations[0];
  const invalid = [
    null, {}, { ...sorted, version: 2 }, { ...sorted, stage: 'future' }, { ...sorted, stage: 'sort' },
    { ...sorted, placed: new Array(4) }, { ...sorted, observations: new Array(4) },
    { ...sorted, placed: ['circle', 'circle', 'triangle', 'star'] },
    { ...sorted, stage: 'arrive' }, { ...sorted, unlocks: complete.unlocks },
    { ...sorted, component: 'carried' }, { ...complete, installCount: 2 }, { ...complete, sosNotesRestored: 0 },
    { ...complete, hint: 1 }, { ...complete, builderBugsUnlocked: false }, { ...complete, componentId: null },
    { ...complete, checkpointId: sorted.checkpointId }, { ...complete, unlocks: [...complete.unlocks].reverse() },
    { ...helped, hintShape: null }, { ...helped, hint: 5 }, { ...helped, shapeHints: {} },
    { ...helped, shapeHints: { ...helped.shapeHints, triangle: -1 } },
    ...[
      { assistance: ['trace'] }, { assistance: ['wiggle'], independent: false }, { result: 'skipped' },
      { stimulus: 'star' }, { challenge_id: 'other' }, { skill: 'reading' }, { independent: false },
    ].map(change => ({ ...sorted, observations: [{ ...first, ...change }, ...sorted.observations.slice(1)] })),
  ];
  const storage = new Memory();
  for (const mission of invalid) {
    assert.equal(isSpaceBlocks(mission), false, JSON.stringify(mission));
    assert.equal(isGameState({ ...map(), mission }), false);
    assert.match(saveCheckpoint({ ...map(), mission: mission as SpaceBlocks }, storage), /invalid/);
  }
  assert.equal(storage.writes, 0);
});

test('canonical copies detach nested data and omit unrelated metadata', () => {
  const mission = step(reach('sort'), { type: 'assist' });
  const state = { ...map(), mission };
  const copy = copyGameState(state);
  const clean = structuredClone(state);
  Object.assign(mission, { debug: true });
  Object.assign(mission.observations[0], { extraneous: 'discard' });
  assert.deepEqual(copyGameState(state), clean);
  mission.observations[0].assistance.pop();
  mission.shapeHints.star++;
  mission.placed.pop();
  mission.unlocks.push('finishers_all');
  assert.deepEqual(copy, clean);
});

test('newer nested mission saves are preserved until explicit reset, including during draft migration', () => {
  const storage = new Memory();
  const old = JSON.stringify(map());
  const newer = JSON.stringify({
    ...map(), step: 'map', demonstrated: 5, scan: 'direct', scanHelp: false,
    mission: { ...startMission(), version: 2, future: true },
  });
  storage.setItem(BACKUP_SAVE_KEY, old);
  storage.setItem(SAVE_KEY, newer);
  assert.equal(loadCheckpoint(storage).canSave, false);
  assert.match(saveCheckpoint(map(), storage), /will not replace/);
  assert.equal(storage.getItem(SAVE_KEY), newer);
  assert.equal(storage.getItem(BACKUP_SAVE_KEY), old);
  assert.match(saveCheckpoint(createInitialState(), storage, { allowOverwriteUnsupported: true }), /saved/);
  assert.equal(storage.getItem(BACKUP_SAVE_KEY), newer);
});

test('stale visits cannot erase hints, replace observations or un-install the module', () => {
  const storage = new Memory();
  const sort = reach('sort');
  const helped = roundTrip(storage, step(sort, { type: 'help' }));
  const stale = () => saveCheckpoint({ ...map(), mission: match(sort, 'circle') }, storage);
  assert.match(stale(), /Another visit/);
  roundTrip(storage, match(helped, 'circle'));
  assert.match(stale(), /Another visit/);
  const complete = roundTrip(storage, { ...reach('complete'), observations: [
    ...match(helped, 'circle').observations, ...reach('complete').observations.slice(1),
  ] });
  assert.match(saveCheckpoint(map(), storage), /Another visit/);
  assert.match(saveCheckpoint({ ...map(), mission: { ...reach('install'), observations: complete.observations } }, storage), /Another visit/);
  assert.deepEqual(loadCheckpoint(storage).state.mission, complete);
  assert.match(saveCheckpoint(createInitialState(), storage, { allowOverwriteUnsupported: true }), /saved/);
  assert.deepEqual(loadCheckpoint(storage).state, createInitialState());
});

test('interrupted installation keeps a valid backup, and recovery never doubles a reward', () => {
  const storage = new Memory();
  const install = roundTrip(storage, reach('install'));
  const blocked = {
    getItem: (key: string) => storage.getItem(key),
    setItem(key: string, value: string) {
      if (key === SAVE_KEY) throw new Error('quota');
      storage.setItem(key, value);
    },
  };
  assert.match(saveCheckpoint({ ...map(), mission: act(install) }, blocked), /unavailable or full/);
  assert.deepEqual(loadCheckpoint(storage).state.mission, install);
  const expected = roundTrip(storage, act(install));
  storage.setItem(SAVE_KEY, JSON.stringify({ ...map(), mission: { ...expected, installCount: 99 } }));
  const recovered = loadCheckpoint(storage);
  assert.match(recovered.notice, /previous checkpoint/);
  assert.deepEqual(recovered.state.mission, install);
  assert.deepEqual(roundTrip(storage, act(recovered.state.mission!)), expected);
  assert.deepEqual(JSON.parse(storage.getItem(BACKUP_SAVE_KEY)!).mission, install);
});
