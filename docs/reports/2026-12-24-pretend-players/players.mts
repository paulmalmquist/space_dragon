// A rough experiment, not a tool: made-up players with simple habits play Luke's Arena.
// It drives the browser copy of the rules (src/game/arena). The Unity C# rules were ported from them.
// Run from the repository root with Node 22 or newer, about two minutes:
//   node --experimental-strip-types docs/reports/2026-12-24-pretend-players/players.mts [runs]
import { ARENA_EVENT as E, ARENA_IDLE, ARENA_LAYOUT as LEVEL, createArena, isVulnerable, sidekickFor, stepArena } from '../../../src/game/arena/arena.ts';
import type { ArenaInput, ArenaState } from '../../../src/game/arena/arena.ts';
import { createHero } from '../../../src/game/traversal/hero.ts';
import { TRAVERSAL_STEP as DT } from '../../../src/game/traversal/tuning.ts';

type Spot = { x: number; z: number };
type Press = '' | 'action' | 'jump' | 'power' | 'sidekick';
type Move = { x: number; z: number; press: Press };
/** What a player remembers between moments: when to rethink, where they are heading, when they may press again. */
type Mind = { rethink: number; x: number; z: number; pressAt: number; dodgeUntil: number; dodgeFrom: number; dodgeX: number; dodgeZ: number };
type Player = (state: ArenaState, mind: Mind, time: number, random: () => number, goal: Spot) => Move;

const LIMIT = 300;
const RUNS = Number(process.argv[2] ?? 100);

/** The same seed always gives the same player. */
function dice(seed: number) {
  let a = seed >>> 0;
  return () => { a = (a + 0x6d2b79f5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}
const toward = (from: Spot, to: Spot, wobble = 0): [number, number] => {
  const dx = to.x - from.x, dz = to.z - from.z, d = Math.hypot(dx, dz) || 1, c = Math.cos(wobble), s = Math.sin(wobble);
  return [(dx * c - dz * s) / d, (dx * s + dz * c) / d];
};
const awake = (state: ArenaState) => state.robots.filter((robot, index) => LEVEL.robots[index].trial === state.trial && robot.mode !== 'dormant' && robot.mode !== 'resolved');
function nearest(state: ArenaState) {
  let best = awake(state)[0], gap = Infinity;
  for (const robot of awake(state)) { const d = Math.hypot(robot.x - state.hero.x, robot.z - state.hero.z); if (d < gap) { gap = d; best = robot; } }
  return best ? { robot: best, gap } : undefined;
}
/** Steers loosely and late, the way a child does: a fresh, slightly wrong heading every third of a second to a second. */
function looseSteer(state: ArenaState, mind: Mind, time: number, random: () => number, target: Spot, wobble: number) {
  if (time >= mind.rethink) { mind.rethink = time + 0.35 + random() * 0.5; [mind.x, mind.z] = toward(state.hero, target, (random() - 0.5) * wobble); }
}

const PLAYERS: Record<string, Player> = {
  // Wanders in bursts, stops, and presses whatever is under a thumb about once a second.
  'Three-year-old': (state, mind, time, random, goal) => {
    if (time >= mind.rethink) {
      mind.rethink = time + 0.6 + random() * 1.6;
      if (random() < 0.3) { mind.x = 0; mind.z = 0; }
      else if (random() < 0.4) [mind.x, mind.z] = toward(state.hero, nearest(state)?.robot ?? goal);
      else { const angle = random() * 2 * Math.PI; mind.x = Math.sin(angle); mind.z = Math.cos(angle); }
    }
    const thumb: Press[] = ['action', 'jump', 'sidekick', 'action', 'power'];
    return { x: mind.x * 0.8, z: mind.z * 0.8, press: random() < DT ? thumb[Math.floor(random() * thumb.length)] : '' };
  },
  // Runs at the nearest robot, presses the action about twice a second when close, and tries Dad now and then.
  'Five-year-old': (state, mind, time, random, goal) => {
    const near = nearest(state);
    looseSteer(state, mind, time, random, near?.robot ?? goal, 0.7);
    const press: Press = near && near.gap < 8 && random() < DT * 2 ? 'action' : random() < DT * 0.25 ? 'sidekick' : random() < DT * 0.2 ? 'jump' : '';
    return { x: mind.x, z: mind.z, press };
  },
  // A child's steering, and one button about three times a second. Never uses Dad.
  'One-button masher': (state, mind, time, random, goal) => {
    looseSteer(state, mind, time, random, nearest(state)?.robot ?? goal, 0.9);
    let press: Press = '';
    if (time >= mind.pressAt) { mind.pressAt = time + 0.25 + random() * 0.17; press = 'action'; }
    return { x: mind.x, z: mind.z, press };
  },
  // Heads for the goal and never touches a button.
  'Just runs': (state, mind, time, random, goal) => { looseSteer(state, mind, time, random, goal, 0.9); return { x: mind.x, z: mind.z, press: '' }; },
  // Keeps some distance, sidesteps attacks, finishes robots that are open, and calls on Dad.
  'Grown-up': (state, mind, time, random, goal) => {
    const hero = state.hero, near = nearest(state);
    let x = 0, z = 0, press: Press = '';
    const attack = awake(state).find(robot => robot.mode === 'windup' && Math.hypot(robot.x - hero.x, robot.z - hero.z) < 9);
    if (attack) {
      if (time > mind.dodgeUntil) { mind.dodgeUntil = time + 1.1; mind.dodgeFrom = time + 0.45; const [ax, az] = toward(hero, attack), side = random() < 0.5 ? 1 : -1; mind.dodgeX = -az * side; mind.dodgeZ = ax * side; }
      if (time > mind.dodgeFrom) { x = mind.dodgeX; z = mind.dodgeZ; }
    } else if (near) {
      const [nx, nz] = toward(hero, near.robot);
      if (near.gap > 5) { x = nx; z = nz; } else if (near.gap < 3 && !isVulnerable(near.robot)) { x = -nx; z = -nz; }
    } else [x, z] = toward(hero, goal);
    if (time > mind.pressAt) {
      const open = awake(state).some(robot => isVulnerable(robot) && Math.hypot(robot.x - hero.x, robot.z - hero.z) < 8);
      if (open || (near && near.gap < 7.5 && state.snareCooldown <= 0)) { press = 'action'; mind.pressAt = time + 0.45 + random() * 0.25; }
      else if (near && sidekickFor(LEVEL, state) !== 'none') { press = 'sidekick'; mind.pressAt = time + 0.6; }
    }
    return { x, z, press };
  },
  // Two people on one couch: a grown-up only moves, and a three-year-old has one button, Dad's.
  'Two seats': (state, mind, time, random, goal) => { const { x, z } = PLAYERS['Grown-up'](state, mind, time, random, goal); return { x, z, press: random() < DT ? 'sidekick' : '' }; },
  'Does nothing': () => ({ x: 0, z: 0, press: '' }),
};

function play(player: Player, seed: number, start: Spot, goal: Spot, stars: (state: ArenaState) => number) {
  const random = dice(seed), mind: Mind = { rethink: 0, x: 0, z: 0, pressAt: 0, dodgeUntil: 0, dodgeFrom: 0, dodgeX: 0, dodgeZ: 0 };
  let state = createArena(), released = true, presses = 0, answered = 0;
  state = { ...state, hero: createHero(LEVEL.world, { ...start, yaw: 0 }), sidekick: { ...state.sidekick, x: start.x - 1.7, z: start.z - 1.4 } };
  const didSomething = E.snare | E.pounce | E.quiet | E.toss | E.dive | E.stun;
  for (let step = 0; step * DT < LIMIT; step++) {
    const move = player(state, mind, step * DT, random, goal), press = released ? move.press : '';
    released = press === '';
    const input: ArenaInput = { ...ARENA_IDLE, moveX: move.x, moveZ: move.z, ...(press ? { [press]: true } : {}) };
    state = stepArena(state, input, DT, LEVEL);
    if (press === 'action' || press === 'sidekick') { presses++; if (state.events & didSomething) answered++; }
    if (stars(state) > 0) return { seconds: step * DT, stars: stars(state), presses, answered };
  }
  return { seconds: Infinity, stars: 0, presses, answered };
}

function table(title: string, names: string[], seed: number, start: Spot, goal: Spot, stars: (state: ArenaState) => number) {
  console.log(`\n${title} · ${RUNS} runs each, up to five minutes a run\n\n| Player | Finished | Typical time | 1 star | 2 stars | 3 stars | Action and Dad presses that did something |\n| --- | ---: | ---: | ---: | ---: | ---: | ---: |`);
  for (const name of names) {
    const runs = Array.from({ length: RUNS }, (_, index) => play(PLAYERS[name], seed + index, start, goal, stars));
    const done = runs.filter(run => run.stars > 0).sort((a, b) => a.seconds - b.seconds), count = (n: number) => runs.filter(run => run.stars === n).length;
    const presses = runs.reduce((sum, run) => sum + run.presses, 0), answered = runs.reduce((sum, run) => sum + run.answered, 0);
    console.log(`| ${name} | ${done.length} | ${done.length ? `${Math.round(done[Math.floor(done.length / 2)].seconds)} s` : '—'} | ${count(1)} | ${count(2)} | ${count(3)} | ${presses ? `${Math.round(100 * answered / presses)}%` : '—'} |`);
  }
}

table('Battle ring', ['Three-year-old', 'Five-year-old', 'One-button masher', 'Grown-up', 'Two seats', 'Does nothing'], 1000, { x: 0, z: 0 }, { x: 0, z: 10 }, state => state.progress.ringStars);
// Starts at the yard's own gate. The grown-up is left out: that player only knows how to fight, not how to sneak.
table('Stealth yard', ['Three-year-old', 'Five-year-old', 'One-button masher', 'Just runs', 'Does nothing'], 2000, { x: 14.4, z: -5.6 }, { x: 27.4, z: 17.4 }, state => state.progress.stealthStars);
