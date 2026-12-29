/** Feet, with x increasing to the right and depth increasing toward the
 * street. The outline sets scale. Room order and doorways follow the family's
 * walkthrough (docs/plans/HOUSE_LAYOUT.md); interior sizes are estimates.
 * Rendering and navigation share the same openings and footprints. */
export type Point = [number, number];
export type Level = 0 | 1;
type Segment = [Point, Point];
type Footprint = [number, number, number, number];

export const shells: Point[][] = [
  [[0, 0], [16, 0], [16, 21], [28, 21], [28, 41], [8, 41], [8, 37], [5, 34], [0, 34]],
  [[0, 0], [16, 0], [16, 21], [28, 21], [28, 33], [19, 33], [19, 39], [28, 39],
    [28, 51], [8, 51], [8, 41], [0, 41]],
];
export const garage: Point[] = [[8, 41], [28, 41], [28, 60], [8, 60]];
export const entry: Point[] = [[0, 34], [5, 34], [8, 37], [8, 41], [0, 41]];
export const porch: Point[] = [[16, 8], [38, 8], [38, 21], [16, 21]];
export const stairs: Point[] = [[15.5, 36], [15.5, 36]];
export const spawn: Point = [9, 34];
export const goal: Point = [27, 15];

export const walls: Segment[][] = [
  [
    [[0, 0], [0, 34]], [[0, 0], [16, 0]], [[16, 0], [16, 8.5]], [[16, 14], [16, 21]],
    // The gap from [16,8.5] to [16,14] is the playroom's sliding door to the yard.
    [[16, 21], [19, 21]], [[25, 21], [28, 21]], [[28, 21], [28, 41]],
    [[28, 41], [13.5, 41]], [[9.5, 41], [8, 41]], [[8, 41], [8, 37]], [[5, 34], [0, 34]],
    // The gap from [5,34] to [8,37] is the angled front door.
    [[0, 34], [0, 41]], [[0, 41], [8, 41]],
    [[8, 41], [8, 60]], [[8, 60], [28, 60]], [[28, 60], [28, 41]],
    [[16, 8], [38, 8]], [[38, 8], [38, 21]], [[38, 21], [28, 21]],
    // Powder room at the foot of the stairs
    [[19, 34], [24, 34]], [[24, 34], [24, 41]], [[19, 34], [19, 35]], [[19, 39], [19, 41]],
  ],
  [
    [[0, 0], [16, 0]], [[16, 0], [16, 21]], [[16, 21], [28, 21]], [[28, 21], [28, 33]],
    [[28, 33], [19, 33]], [[19, 33], [19, 39]], [[19, 39], [28, 39]], [[28, 39], [28, 51]],
    [[28, 51], [8, 51]], [[8, 51], [8, 41]], [[8, 41], [0, 41]], [[0, 41], [0, 0]],
    // Primary suite: the bedroom opens to the hall at [10.5,14.5] and to the
    // walk-in closet at [4,7]; the bath opens only from the closet, at [3,6].
    [[0, 11], [4, 11]], [[7, 11], [10.5, 11]], [[14.5, 11], [16, 11]],
    [[0, 15], [3, 15]], [[6, 15], [10, 15]], [[10, 11], [10, 21]], [[10, 21], [0, 21]],
    // Kids' bath off the loft (door [23,26.5]) and the louvered laundry closet (door [28,32])
    [[17, 21], [17, 23]], [[17, 26.5], [17, 28]], [[17, 28], [23, 28]], [[23, 28], [23, 33]],
    [[17, 32], [17, 33]], [[17, 33], [19, 33]],
    // The girls' room opens onto the top of the stairs (door [30,33.5]); Luke's room is over the garage
    [[0, 30], [12, 30]], [[12, 33.5], [12, 41]],
    [[8, 41], [12, 41]], [[16, 41], [28, 41]],
  ],
];

// Label the side of the doorway the walker is on. Areas are [x1, d1, x2, d2]
// in plan feet. The landing point alone can be closer through a wall.
export const roomSpots: { name: string; at: Point; areas: Footprint[] }[][] = [
  [
    { name: 'Kids playroom', at: [5, 5], areas: [[0,0,16,10.5],[10.25,10.5,16,14]] },
    { name: 'Kitchen', at: [5.5, 16], areas: [[0,10.5,10.25,14],[0,14,16,21]] },
    { name: 'Dining', at: [6.75, 27], areas: [[0,21,12,32]] },
    { name: 'Theater room', at: [23.7, 29], areas: [[12,21,28,34]] },
    { name: 'Entry', at: spawn, areas: [[0,32,12,41]] },
    { name: 'Stairs', at: stairs[0], areas: [[12,34,19,41],[24,34,28,41]] },
    { name: 'Powder room', at: [21, 37], areas: [[19,34,24,41]] },
    { name: 'Garage', at: [18, 50], areas: [[8,41,28,60]] },
    { name: 'Porch', at: goal, areas: [[16,8,38,21]] },
  ],
  [
    { name: 'Primary bedroom', at: [9, 5.6], areas: [[0,0,16,11]] },
    { name: 'Walk-in closet', at: [5.5, 13], areas: [[0,11,10,15]] },
    { name: 'Primary bath', at: [5.5, 17.5], areas: [[0,15,10,21]] },
    { name: 'Hall', at: [13, 16], areas: [[10,11,16,21]] },
    { name: 'Loft playroom', at: [11, 26], areas: [[0,21,17,30]] },
    { name: 'Kids bath', at: [21, 25.5], areas: [[17,21,28,28],[23,28,28,33]] },
    { name: 'Laundry', at: [19, 30.5], areas: [[17,28,23,33]] },
    { name: 'Girls bedroom', at: [7.5, 36], areas: [[0,30,12,41]] },
    { name: 'Luke bedroom', at: [22, 47], areas: [[8,41,28,51],[19,39,28,41]] },
    { name: 'Stairs', at: stairs[1], areas: [[12,30,17,33],[12,33,19,41]] },
  ],
];

// The last of the three seats extends toward the TV, beside the stair rail.
export const sectional: Footprint = [15.75, 23, 18.65, 32];
export const chaise: Footprint = [sectional[2], 29, 21.5, sectional[3]];
export const desk: Footprint = [13.9, 3.2, 16, 8];
export const deskDepth = (desk[1] + desk[3]) / 2;
export const furnishings: Footprint[][] = [
  [
    // Playroom TV console, cabinets, island, dining table, sectional, coffee table, theater TV console, vanity
    [14.45, .65, 15.75, 4.65], [0, 10.5, 2.25, 21], [7.25, 12, 10.25, 18.25], [1.75, 23.5, 4.75, 30],
    sectional, [20.5, 25, 22.5, 27.75], [26, 23.5, 27.75, 31.5], [19.5, 39.25, 24, 41],
  ],
  [
    // Primary bed, primary tub, loft sofa, kids' vanity, girls' bed, Luke's bed
    [.5, deskDepth - 2.8, 7, deskDepth + 2.8], [0, 15.5, 2.5, 20.5], [1, 22, 3.5, 28], [18, 21, 23, 23],
    [0.5, 32, 4, 39], [23.5, 42, 27.5, 49],
  ],
];

/** Smaller props drawn separately in model.ts. Keep these out of the indexed
 * furnishing list, whose order determines the construction of the large pieces. */
export const secondaryBlockers: Footprint[][] = [
  [
    // Dining chairs, chaise and powder-room toilet
    [0.69, 24.07, 1.99, 29.43], [4.51, 24.07, 5.81, 29.43],
    chaise, [21.77, 34.27, 23.23, 36.19],
    // Porch seating, tool bench and bikes
    [19.95, 9.26, 22.05, 11.3], [22.95, 9.26, 25.05, 11.3],
    [29.95, 9.26, 32.05, 11.3], [32.95, 9.26, 35.05, 11.3],
    [18.6, 41.33, 26.6, 43.19], [9.11, 45.72, 10.89, 50.28], [9.11, 50.72, 10.89, 55.28],
    // Plant pots
    [0.85, 31.6, 1.85, 32.6], [2.5, 38, 3.5, 39],
    [35.36, 9.22, 36.64, 10.5], [35.5, 18.76, 36.5, 19.76],
  ],
  [
    // Double vanity, toilets, kids' tub and loft table
    [4, 18.94, 9.5, 21], [8.3, 15.2, 9.8, 16.9], [24.89, 30.28, 26.35, 32.2],
    [25.5, 21.2, 28, 26.5], [6.16, 22.72, 9.12, 25.68],
    // Work corner desk, closet rods, loft homework nook and stacked washer
    desk, [13.25, deskDepth - .68, 14.55, deskDepth + .68],
    [8.4, 11.2, 10, 15], [5, 28.8, 11, 30], [21.2, 28.2, 23, 30.4],
    // Laundry bifolds parked against the ends of the opening
    [17, 28, 18, 28.26], [17, 31.74, 18, 32],
    // Bedside tables and plant pots
    [.87, .85, 2.33, 2.31], [4.63, 33.03, 6.09, 34.49], [21.29, 42.45, 22.75, 43.91],
    [13.8, 1.3, 14.8, 2.3], [13.76, 22.6, 14.76, 23.6], [9.41, 47.5, 10.41, 48.5],
  ],
];

const RADIUS = 0.7;
const floors = [[shells[0], garage, entry, porch], [shells[1]]];
// Each wall is axis aligned. A wall behaves like a zero-width furniture box.
const obstacles: Footprint[][] = walls.map((segments, level) => [
  ...furnishings[level], ...secondaryBlockers[level],
  ...segments.map(([[x, y], [u, v]]): Footprint =>
    [Math.min(x, u), Math.min(y, v), Math.max(x, u), Math.max(y, v)]),
]);

function inside([x, d]: Point, polygon: Point[]) {
  let result = false;
  for (let i = 0, j = polygon.length - 1; i < polygon.length; j = i++) {
    const [a, b] = polygon[i], [c, e] = polygon[j];
    if ((b > d) !== (e > d) && x < a + (c - a) * (d - b) / (e - b)) result = !result;
  }
  return result;
}

export function walkable(level: Level, p: Point): boolean {
  if (!floors[level].some(polygon => inside(p, polygon))) return false;
  const [x, d] = p;
  for (const [left, back, right, front] of obstacles[level]) {
    const dx = Math.max(left - x, 0, x - right);
    const dd = Math.max(back - d, 0, d - front);
    if (dx * dx + dd * dd < RADIUS * RADIUS) return false;
  }
  return true;
}

/** Sweep the body between two valid points. The collision boundary of each
 * rectangle is two widened strips plus four round corners. This also prevents
 * the path simplifier from shaving door jambs or crossing a thin wall. */
function clear(level: Level, [x, d]: Point, [u, v]: Point) {
  const dx = u - x, dd = v - d, length2 = dx * dx + dd * dd;
  if (!length2) return true;
  const minX = Math.min(x, u), maxX = Math.max(x, u), minD = Math.min(d, v), maxD = Math.max(d, v);
  function hits(left: number, back: number, right: number, front: number) {
    if (maxX < left || minX > right || maxD < back || minD > front) return false;
    // The remaining separating axis is perpendicular to the path.
    const side = dx * (back + front - 2 * d) - dd * (left + right - 2 * x);
    return Math.abs(side) <= Math.abs(dx) * (front - back) + Math.abs(dd) * (right - left);
  }
  function near(a: number, b: number) {
    const t = Math.max(0, Math.min(1, ((a - x) * dx + (b - d) * dd) / length2));
    return (a - x - t * dx) ** 2 + (b - d - t * dd) ** 2 < RADIUS * RADIUS;
  }
  for (const [a, b, c, e] of obstacles[level]) {
    if (maxX < a - RADIUS || minX > c + RADIUS || maxD < b - RADIUS || minD > e + RADIUS) continue;
    if (hits(a - RADIUS, b, c + RADIUS, e) || hits(a, b - RADIUS, c, e + RADIUS) ||
        near(a, b) || near(a, e) || near(c, b) || near(c, e)) return false;
  }
  return true;
}

function distance2(a: Point, b: Point) {
  return (a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2;
}

type Cell = { at: Point; neighbors: number[] };
const grids: Cell[][] = [];
/** Build the half-foot navigation grid only on the first detour on a floor. */
function grid(level: Level): Cell[] {
  if (grids[level]) return grids[level];
  const vertices = floors[level].flat();
  const width = 1 + Math.ceil(2 * Math.max(...vertices.map(p => p[0])));
  const height = 1 + Math.ceil(2 * Math.max(...vertices.map(p => p[1])));
  const cells: Cell[] = [];
  for (let row = 0; row < height; row++) {
    for (let col = 0; col < width; col++) {
      // Sample the centers of half-foot cells. A 1.5 ft gap leaves a narrow
      // but usable centerline at 0.75 ft for the 1.4 ft diameter character.
      const at: Point = [(col + 0.5) / 2, (row + 0.5) / 2];
      if (!walkable(level, at)) continue;
      const id = col + row * width;
      cells[id] = { at, neighbors: [] };
      for (const neighbor of [id - width, id - 1]) {
        if (!cells[neighbor] || !clear(level, at, cells[neighbor].at)) continue;
        cells[neighbor].neighbors.push(id);
        cells[id].neighbors.push(neighbor);
      }
    }
  }
  return grids[level] = cells;
}

/** Returns floor-local waypoints, omitting the start. A blocked tap resolves
 * to the closest reachable grid point. Only the stair control changes floors. */
export function route(level: Level, from: Point, to: Point): Point[] {
  if (!walkable(level, from) || !to.every(Number.isFinite) || !distance2(from, to)) return [];
  const exact = walkable(level, to);
  if (exact && clear(level, from, to)) return [[...to]];
  const cells = grid(level);
  let start = -1, distance = Infinity;
  cells.forEach((cell, id) => {
    const delta = distance2(cell.at, from);
    if (delta < distance) {
      start = id;
      distance = delta;
    }
  });
  if (start < 0) return [];
  if (!clear(level, from, cells[start].at)) {
    // Near a rounded corner the closest sample may be around the other side.
    distance = Infinity;
    cells.forEach((cell, id) => {
      const delta = distance2(cell.at, from);
      if (delta < distance && clear(level, from, cell.at)) {
        start = id;
        distance = delta;
      }
    });
    if (!Number.isFinite(distance)) return [];
  }

  const queue = [start];
  const parent = new Int32Array(cells.length).fill(-1);
  parent[start] = start;
  let best = start;
  for (let i = 0; i < queue.length; i++) {
    const id = queue[i], cell = cells[id];
    const delta = distance2(cell.at, to);
    if (delta < distance2(cells[best].at, to)) best = id;
    if (delta === 0) break;
    for (const next of cell.neighbors) {
      if (parent[next] !== -1) continue;
      parent[next] = id;
      queue.push(next);
    }
  }

  // A tap close to a rounded corner can be hidden from its nearest sample.
  // Prefer another reachable approach that can actually finish at the tap.
  if (exact && !clear(level, cells[best].at, to)) {
    let closest = Infinity;
    for (const id of queue) {
      const delta = distance2(cells[id].at, to);
      if (delta < closest && clear(level, cells[id].at, to)) {
        closest = delta;
        best = id;
      }
    }
  }
  const path = [cells[best].at];
  for (let id = best; id !== start; ) {
    id = parent[id];
    path.push(cells[id].at);
  }
  path.reverse();
  if (exact && distance2(cells[best].at, to) && clear(level, cells[best].at, to)) path.push(to);
  const result: Point[] = [];
  let current = from;
  for (let i = 0; i < path.length; ) {
    let end = path.length - 1;
    while (end > i && !clear(level, current, path[end])) end--;
    if (distance2(current, path[end])) result.push([...path[end]]);
    current = path[end];
    i = end + 1;
  }
  return result;
}
