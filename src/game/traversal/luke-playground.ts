import type { TraversalWorld } from './world.ts';
import { HOME_BLOCK, homeSolids } from './home-block.ts';

// Keep the compact practice house and the existing 1.6 m passage to the dock.
export const LUKE_PLAYGROUND: TraversalWorld = Object.freeze({
  ...HOME_BLOCK,
  id: 'luke-playground-v001',
  solids: Object.freeze(homeSolids('playground')),
  // Keep the same collectible IDs and order for practice saves. Both are now
  // within walking reach on the south lawn, leading back toward the gate.
  sparks: Object.freeze([
    ...HOME_BLOCK.sparks,
    Object.freeze({ id: 'spark-13', x: 3.5, y: 1.15, z: -4 }),
    Object.freeze({ id: 'spark-14', x: 6.6, y: 1.15, z: -3.1 }),
  ]),
});
