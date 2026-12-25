import { createHero, HERO_EVENT, stepHero } from '../traversal/hero.ts';
import type { HeroInput, HeroState } from '../traversal/hero.ts';
import { TRAVERSAL_STEP } from '../traversal/tuning.ts';
import { clamp } from '../traversal/world.ts';
import type { TraversalWorld } from '../traversal/world.ts';
import { SIGNALS, REACH, RECEIVER } from './route.ts';

// The player approaches the rooftop on foot, then pilots the dragon back toward the plaza.
// Rings reward precision. Missing any number of them still returns the family safely.
export const GATES = [
  { x: 0, y: 5.8, z: 59 },
  { x: 4, y: 5.2, z: 45 },
  { x: -3, y: 6.3, z: 32 },
  { x: -4, y: 4.9, z: 15 },
  { x: 2, y: 6.5, z: 1 },
] as const;
export const ALL_SIGNALS = (1 << SIGNALS.length) - 1;
export interface Run {
  hero: HeroState;
  mask: number;
  swings: number;
  ticks: number;
  phase: 'run' | 'summit' | 'flight' | 'finish';
  flight: { x: number; y: number; z: number; vx: number; vy: number; speed: number; hits: number; passed: number };
}
export function startRun(world: TraversalWorld): Run {
  return {
    hero: createHero(world), mask: 0, swings: 0, ticks: 0, phase: 'run',
    flight: { x: 0, y: 6.5, z: 68, vx: 0, vy: 0, speed: 5, hits: 0, passed: 0 },
  };
}
export function signalCount(mask: number): number {
  return SIGNALS.filter((_, index) => mask & (1 << index)).length;
}
export function guide(run: Run) {
  // Guide a player who missed a signal back toward it before attempting the roof.
  return SIGNALS.find((_, index) => !(run.mask & (1 << index))) ?? RECEIVER;
}
export function stepRun(run: Run, world: TraversalWorld, input: HeroInput) {
  if (run.phase !== 'run') return;
  const hero = run.hero = stepHero(world, run.hero, input);
  run.ticks++;
  if (hero.events & HERO_EVENT.attach) {
    const index = world.anchors.findIndex(anchor => anchor.id === hero.tetherId);
    if (index >= 0) run.swings |= 1 << index;
  }
  for (const [index, signal] of SIGNALS.entries()) {
    if (Math.hypot(hero.x - signal.x, hero.z - signal.z) <= REACH) run.mask |= 1 << index;
  }
  if (run.mask === ALL_SIGNALS && hero.groundId === 'tower' && hero.mode === 'ground' &&
      Math.hypot(hero.x - RECEIVER.x, hero.z - RECEIVER.z) <= REACH) {
    hero.vx = hero.vz = 0;
    run.phase = 'summit';
  }
}

export function fly(run: Run, right: number, climb: number, boost: boolean) {
  if (run.phase !== 'flight') return;
  const d = run.flight;
  const dt = TRAVERSAL_STEP;
  // Screen right is world -X on the homeward leg. Soft limits keep both wings inside the avenue.
  d.vx += (-clamp(right, -1, 1) * 8 - d.vx) * (1 - Math.exp(-8 * dt));
  d.vy += (clamp(climb, -1, 1) * 4 - d.vy) * (1 - Math.exp(-8 * dt));
  d.speed += ((boost ? 13 : 6) - d.speed) * (1 - Math.exp(-3 * dt));
  d.x = clamp(d.x + d.vx * dt, -6, 6);
  d.y = clamp(d.y + d.vy * dt, 3.5, 7.3);
  d.z -= d.speed * dt;
  run.ticks++;
  const target = GATES[d.passed];
  if (target && d.z <= target.z) {
    if (Math.hypot(d.x - target.x, d.y - target.y) <= 2.8) d.hits++;
    d.passed++;
  }
  if (d.z <= -7) run.phase = 'finish';
}

/** A gentle steering aid when going straight. Releasing the stick always stops Luke. */
export function movement(run: Run, yaw: number, forward: number, right: number, assist: boolean) {
  const moveX = Math.sin(yaw) * forward + Math.cos(yaw) * right;
  const moveZ = Math.cos(yaw) * forward - Math.sin(yaw) * right;
  if (!assist || forward < 0.2 || Math.abs(right) > 0.12 || run.hero.mode === 'climb') return { moveX, moveZ };
  const aim = guide(run);
  const dx = aim.x - run.hero.x, dz = aim.z - run.hero.z;
  const distance = Math.hypot(dx, dz);
  if (distance < 0.01 || (dx * moveX + dz * moveZ) < 0.67 * distance * forward) return { moveX, moveZ };
  return { moveX: dx * forward / distance, moveZ: dz * forward / distance };
}

/** Checkpoints are milestones, never arbitrary positions or user-provided physics state. */
export function checkpoint(run: Run) {
  return JSON.stringify({ mask: run.mask, swings: run.swings, ticks: run.ticks, roof: run.phase !== 'run' });
}

export function resumeRun(world: TraversalWorld, value: string | null): Run | undefined {
  if (!value) return;
  try {
    const { mask, swings, ticks, roof } = JSON.parse(value);
    if (![mask,swings,ticks].every(Number.isSafeInteger) || mask <= 0 || mask > ALL_SIGNALS ||
      swings < 0 || swings >= 1 << world.anchors.length || ticks < 1 || ticks > 24 * 3600 / TRAVERSAL_STEP ||
      typeof roof !== 'boolean' || (roof && mask !== ALL_SIGNALS)) return;
    const run = startRun(world);
    // Spawn before the next missed note, even if the previous run collected notes out of order.
    const firstMissing = SIGNALS.findIndex((_, i) => !(mask & (1 << i)));
    const last = SIGNALS[(firstMissing === -1 ? SIGNALS.length : firstMissing) - 1];
    const pose = roof ? { x: 0, y: RECEIVER.y, z: RECEIVER.z - 2, yaw: 0 }
      : last ? { x: last.x, z: last.z, yaw: 0 } : world.spawn;
    run.hero = createHero(world, pose);
    run.mask = mask; run.swings = swings; run.ticks = ticks;
    run.phase = roof ? 'summit' : 'run';
    return run;
  } catch { return; }
}
