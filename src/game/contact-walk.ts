import type { Phase } from './state.ts';
import { stepHero } from './traversal/hero.ts';
import type { HeroState } from './traversal/hero.ts';
import type { Solid, TraversalWorld } from './traversal/world.ts';
import { HOME_BLOCK, PATIO } from './traversal/home-block.ts';
import { TUNING } from './traversal/tuning.ts';

// The story patio and the practice trampoline occupy different footprints.
// The walking capsule and the shoulder camera share these story-only props.
function furniture(id: string, minX: number, maxX: number, minZ: number, maxZ: number, maxY: number): Solid {
  return { id, kind: 'prop', minX, maxX, minZ, maxZ, minY: 0, maxY };
}
export const STORY_HOME: TraversalWorld = {
  ...HOME_BLOCK,
  solids: [
    ...HOME_BLOCK.solids.filter(s => s.id !== 'trampoline' && s.id !== 'trampoline-step'),
    furniture('patio-table', .21, 1.93, 2.41, 3.19, PATIO.top + .85),
    furniture('patio-chair-south', 1.03, 1.69, 1.74, 2.41, PATIO.top + .9),
    furniture('patio-chair-north', .94, 1.61, 3.19, 3.86, PATIO.top + .9),
    furniture('garden-hoop', 7.04, 7.89, 2.07, 2.63, 2.46),
    ...[-1, 1].flatMap(side => [
      furniture('porch-post-' + side, 2.30, 2.46, 3.8 * side - .08, 3.8 * side + .08, 2.7),
      furniture('porch-pier-' + side, -.373, -.199, 2.456 * side - .087, 2.456 * side + .087, 2.7),
    ]),
  ],
};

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
  return stepHero(STORY_HOME, hero, {
    moveX: (Math.sin(yaw) * forward + Math.cos(yaw) * right) * scale,
    moveZ: (Math.cos(yaw) * forward - Math.sin(yaw) * right) * scale,
    jump: false, power: false,
  });
}
