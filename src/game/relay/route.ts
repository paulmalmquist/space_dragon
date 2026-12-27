import type { Solid, TraversalWorld } from '../traversal/world.ts';

export const SIGNALS = [
  { id: 'relay-1', x: 0, y: 1.3, z: 10 },
  { id: 'relay-2', x: -3, y: 1.3, z: 34 },
  { id: 'relay-3', x: 3, y: 1.3, z: 62 },
] as const;
export const RECEIVER = { id: 'receiver', x: 0, y: 6, z: 80 } as const;
export const REACH = 2.6;
const spans = [19, 51];
const bridges = spans.map((z, index): Solid => ({
  id: 'bridge-' + (index + 1), kind: 'deck', minX: -14, maxX: 14,
  minZ: z - 1.8, maxZ: z + 1.8, minY: 10.5, maxY: 12,
}));
const walls = [-14, 14].map((x, index): Solid => ({
  id: 'shops-' + index, kind: 'wall', minX: Math.min(x, x * 2), maxX: Math.max(x, x * 2),
  minZ: -20, maxZ: 104, minY: 0, maxY: 60,
}));

export const RELAY_WORLD: TraversalWorld = {
  id: 'relay-run',
  bounds: { minX: -14, maxX: 14, minZ: -10, maxZ: 94 },
  spawn: { x: 0, z: 0, yaw: 0 },
  solids: [
    ...bridges, ...walls,
    { id: 'tower', kind: 'block', minX: -7, maxX: 7, minZ: 73, maxZ: 86, minY: 0, maxY: 6 },
  ],
  anchors: spans.map((z, index) => ({ id: 'tram-' + (index + 1), x: 0, y: 10, z, floor: 0, perch: false })),
  climbs: [{ id: 'grips', axis: 'z', at: 73, facing: -1, min: -7, max: 7, minY: 0, maxY: 6 }],
  recoveries: [{ id: 'plaza', x: 0, y: 0, z: 0, yaw: 0 }],
  sparks: [], water: [],
};
