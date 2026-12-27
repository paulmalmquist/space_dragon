/** The return trip is one small, versioned extension of the town map save.
 * The render clock, selected suit, camera, voices and practice inventory never
 * advance it. Replaying a presentation cannot issue another component. */
export const SHAPES = ['circle', 'square', 'triangle', 'star'] as const;
export type Shape = typeof SHAPES[number];
const STAGES = ['arrive', 'sort', 'cubby', 'ramp', 'scan', 'slip', 'catch', 'piece', 'carry', 'install', 'complete'] as const;
export type MissionStage = typeof STAGES[number];
const TRICKS = ['launch_goo_ramp', 'launch_holo_pad', 'finishers_all', 'oop_slide_and_spy'] as const;
const HINTS = ['trace', 'dim', 'wiggle', 'joint'] as const;

type Observation = {
  challenge_id: 'a1m1_space_blocks_v1';
  skill: 'shape_matching';
  stimulus: Shape;
  result: 'completed' | 'skipped';
  assistance: (typeof HINTS[number])[];
  independent: boolean;
};

export interface SpaceBlocks {
  version: 1;
  stage: MissionStage;
  checkpointId: 'cp_a1_m1_arrived' | 'cp_a1_m1_blocks' | 'cp_a1_m1_chase' | 'cp_a1_m1_complete';
  placed: Shape[];
  hint: number;
  /** Remember assistance for its intended slot, even when a different block is placed. */
  hintShape: Shape | null;
  shapeHints: Record<Shape, number>;
  /** Cancelling the puzzle keeps both placed blocks and assistance in progress. */
  cancelled: boolean;
  observations: Observation[];
  component: 'missing' | 'carried' | 'installed';
  componentId: 'component_assembly' | null;
  installCount: 0 | 1;
  sosNotesRestored: 0 | 1;
  builderBugsUnlocked: boolean;
  unlocks: (typeof TRICKS[number])[];
}

export type MissionAction =
  | { type: 'act'; from: MissionStage }
  | { type: 'help'; slot?: Shape }
  | { type: 'place'; block: Shape; slot: Shape }
  | { type: 'assist' | 'skip'; slot?: Shape; from?: MissionStage }
  | { type: 'cancel' };

function atLeast(stage: MissionStage, mark: MissionStage) {
  return STAGES.indexOf(stage) >= STAGES.indexOf(mark);
}

/** Installation is an atomic transition. The two visuals and the SOS read
 * the same entitlement, even if the game closed before rendering a frame. */
function rewards(stage: MissionStage) {
  const complete = stage === 'complete';
  const caught = atLeast(stage, 'piece');
  const recovered = atLeast(stage, 'carry');
  const unlocks = caught ? [...TRICKS] : [];
  return {
    checkpointId: complete ? 'cp_a1_m1_complete' : caught ? 'cp_a1_m1_chase' :
      atLeast(stage, 'ramp') ? 'cp_a1_m1_blocks' : 'cp_a1_m1_arrived',
    component: complete ? 'installed' : recovered ? 'carried' : 'missing',
    componentId: recovered ? 'component_assembly' : null,
    installCount: complete ? 1 : 0,
    sosNotesRestored: complete ? 1 : 0,
    builderBugsUnlocked: complete,
    unlocks,
  } as const;
}

export function startMission(): SpaceBlocks {
  return {
    version: 1, stage: 'arrive', placed: [], hint: 0,
    hintShape: null, shapeHints: { circle: 0, square: 0, triangle: 0, star: 0 },
    cancelled: false, observations: [], ...rewards('arrive'),
  };
}

function observe(stimulus: Shape, result: Observation['result'], assistance: Observation['assistance']): Observation {
  return {
    challenge_id: 'a1m1_space_blocks_v1', skill: 'shape_matching', stimulus, result,
    assistance, independent: result === 'completed' && assistance.length === 0,
  };
}

function place(m: SpaceBlocks, action: MissionAction): SpaceBlocks {
  if (action.type === 'act' && m.hint < HINTS.length) return m;
  const shape = ('slot' in action && action.slot !== undefined)
    ? action.slot : m.hintShape ?? SHAPES.find(candidate => !m.placed.includes(candidate));
  // The UI can animate a mismatch. An accidental tap never subtracts a block
  // or generates a learner record.
  if (!shape || !SHAPES.includes(shape) || m.placed.includes(shape) ||
      (action.type === 'place' && (action.slot !== shape || action.block !== shape))) return m;
  const help = HINTS.slice(0, m.shapeHints[shape]);
  if (action.type === 'assist' && !help.includes('joint')) help.push('joint');
  const entry = observe(shape, action.type === 'skip' ? 'skipped' : 'completed', help);
  const placed = [...m.placed, shape];
  const shapeHints = { ...m.shapeHints, [shape]: 0 };
  const hintShape = m.hintShape !== shape ? m.hintShape : SHAPES.find(candidate => shapeHints[candidate]) ?? null;
  return {
    ...m, stage: placed.length === SHAPES.length ? 'cubby' : 'sort',
    hint: hintShape ? shapeHints[hintShape] : 0, hintShape, shapeHints, placed, observations: [...m.observations, entry],
  };
}

export function advanceMission(m: SpaceBlocks, action: MissionAction): SpaceBlocks {
  if (m.stage === 'complete' || !action || !['act', 'help', 'place', 'assist', 'skip', 'cancel'].includes(action.type)) return m;
  if ('from' in action && action.from !== undefined && action.from !== m.stage) return m;
  if (action.type === 'act' && action.from !== m.stage) return m;
  if (action.type === 'help') {
    if (m.stage !== 'sort') {
      if ((m.stage === 'arrive' && m.cancelled) || action.slot !== undefined || m.hint >= 3) return m;
      return { ...m, hint: m.hint + 1 };
    }
    const shape = action.slot ?? m.hintShape ?? SHAPES.find(candidate => !m.placed.includes(candidate));
    if (!shape || !SHAPES.includes(shape) || m.placed.includes(shape)) return m;
    const hint = Math.min(m.shapeHints[shape] + 1, HINTS.length);
    if (m.hintShape === shape && hint === m.hint) return m;
    return { ...m, hint, hintShape: shape, shapeHints: { ...m.shapeHints, [shape]: hint } };
  }
  if (action.type === 'cancel') return m.stage === 'sort' ? { ...m, stage: 'arrive', cancelled: true } : m;
  if (m.stage === 'sort') return place(m, action);
  if (action.type === 'place' || ('slot' in action && action.slot !== undefined)) return m;
  const stage = STAGES[STAGES.indexOf(m.stage) + 1];
  const hint = m.stage === 'arrive' && m.cancelled ? m.hint : 0;
  return { ...m, stage, hint, ...rewards(stage) };
}

function object(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value);
}

function sameList(value: unknown, expected: readonly string[]) {
  return Array.isArray(value) && value.length === expected.length && expected.every((v, i) => value[i] === v);
}

function validObservation(value: unknown, shape: Shape): boolean {
  if (!object(value) || value.challenge_id !== 'a1m1_space_blocks_v1' || value.skill !== 'shape_matching' ||
      value.stimulus !== shape || (value.result !== 'completed' && value.result !== 'skipped') ||
      !Array.isArray(value.assistance) || value.assistance.length > HINTS.length ||
      value.independent !== (value.result === 'completed' && value.assistance.length === 0)) return false;
  const steps = value.assistance;
  // Joint help may be requested before reaching the top of the hint ladder.
  return sameList(steps, HINTS.slice(0, steps.length)) ||
    (value.result === 'completed' && steps.at(-1) === 'joint' &&
     sameList(steps.slice(0, -1), HINTS.slice(0, steps.length - 1)));
}

export function isSpaceBlocks(value: unknown): value is SpaceBlocks {
  if (!object(value) || value.version !== 1 || !STAGES.includes(value.stage as MissionStage) ||
      !object(value.shapeHints) || Object.keys(value.shapeHints).length !== SHAPES.length ||
      !Array.isArray(value.placed) || value.placed.length > SHAPES.length ||
      !Array.isArray(value.observations) || value.observations.length !== value.placed.length ||
      typeof value.cancelled !== 'boolean' || typeof value.hint !== 'number' ||
      !Number.isInteger(value.hint) || value.hint < 0) return false;
  const stage = value.stage as MissionStage;
  const count = value.placed.length;
  const sorting = stage === 'sort' || (stage === 'arrive' && value.cancelled);
  let pending = false;
  for (const shape of SHAPES) {
    const level = value.shapeHints[shape];
    if (typeof level !== 'number' || !Number.isInteger(level) || level < 0 || level > HINTS.length) return false;
    if (level > 0) {
      if (!sorting || value.placed.includes(shape)) return false;
      pending = true;
    }
  }
  if (pending) {
    const target = value.hintShape as Shape;
    if (!SHAPES.includes(target) || value.hint === 0 || value.hint !== value.shapeHints[target]) return false;
  } else if (value.hintShape !== null || (sorting && value.hint !== 0)) return false;
  if (value.hint > (sorting ? HINTS.length : stage === 'complete' ? 0 : 3) ||
      (stage === 'arrive' && !value.cancelled && count !== 0) ||
      atLeast(stage, 'cubby') !== (count === SHAPES.length)) return false;
  for (let i = 0; i < count; i++) {
    const shape = value.placed[i];
    if (!SHAPES.includes(shape) || value.placed.indexOf(shape) !== i ||
        !validObservation(value.observations[i], shape)) return false;
  }
  const expected = rewards(stage);
  return value.checkpointId === expected.checkpointId && value.component === expected.component &&
    value.componentId === expected.componentId && value.installCount === expected.installCount &&
    value.sosNotesRestored === expected.sosNotesRestored && value.builderBugsUnlocked === expected.builderBugsUnlocked &&
    sameList(value.unlocks, expected.unlocks);
}

export function copySpaceBlocks(m: SpaceBlocks): SpaceBlocks {
  return {
    version: 1, stage: m.stage, placed: [...m.placed], hint: m.hint, cancelled: m.cancelled,
    hintShape: m.hintShape, shapeHints: { ...m.shapeHints },
    observations: m.observations.map(o => observe(o.stimulus, o.result, [...o.assistance])),
    ...rewards(m.stage),
  };
}

/** A stale tab or a practice replay cannot undo a saved match, assistance or
 * reward. An explicit new game is the only permitted reset. */
export function preservesMission(previous: SpaceBlocks, next?: SpaceBlocks): boolean {
  if (!next || (previous.cancelled && !next.cancelled)) return false;
  const cancelling = previous.stage === 'sort' && next.stage === 'arrive' && next.cancelled;
  if (!cancelling && !atLeast(next.stage, previous.stage)) return false;
  for (const [index, before] of previous.observations.entries()) {
    const after = next.observations[index];
    if (!after || before.stimulus !== after.stimulus || before.result !== after.result ||
        !sameList(after.assistance, before.assistance)) return false;
  }
  for (const shape of SHAPES) {
    const level = previous.shapeHints[shape];
    if (level <= next.shapeHints[shape]) continue;
    const placed = next.observations.find(o => o.stimulus === shape);
    if (!placed || !sameList(placed.assistance.slice(0, level), HINTS.slice(0, level))) return false;
  }
  return true;
}
