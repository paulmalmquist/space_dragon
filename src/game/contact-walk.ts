import type { Phase } from './state.ts';
import { stepHero } from './traversal/hero.ts';
import type { HeroState } from './traversal/hero.ts';
import { HOME_BLOCK } from './traversal/home-block.ts';
import { TUNING } from './traversal/tuning.ts';

// A leg can be replayed from its landmark. Practice inventory and practice
// position never enter the story save, even when using the same character.
export type WalkLeg = 'signal' | 'archive';
export function isWalkLeg(phase: Phase): phase is WalkLeg { return phase === 'signal' || phase === 'archive'; }
export const desk = { x: -4, z: 0, yaw: 0 };
export const atPod = { x: 1.65, z: -.12, yaw: Math.PI / 2 - .06 };
export function startOfLeg(leg: WalkLeg) {
  return leg === 'signal' ? { ...desk, yaw: Math.PI / 2 } : { ...atPod, yaw: -Math.PI / 2 };
}

export function reachedLandmark(leg: WalkLeg, hero: HeroState) {
  if (hero.mode !== 'ground' || hero.y > .22) return false;
  return leg === 'signal'
    ? Math.hypot(3.5 - hero.x, hero.z) <= 1.94
    : hero.z <= .3 && Math.hypot(hero.x + 4, hero.z) <= .92;
}

export function stepContactWalk(hero: HeroState, yaw: number, forward: number, right: number) {
  const scale = 2.275 / (TUNING.runSpeed * Math.max(1, Math.hypot(forward, right)));
  return stepHero(HOME_BLOCK, hero, {
    moveX: (Math.sin(yaw) * forward + Math.cos(yaw) * right) * scale,
    moveZ: (Math.cos(yaw) * forward - Math.sin(yaw) * right) * scale,
    jump: false, power: false,
  });
}
