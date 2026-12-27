import type { Scene } from '@babylonjs/core/scene';
import type { Kit } from './kit';
import { glowMaterial } from './kit';
import { FrontageForms, streetFinish } from './frontage-forms';
import type { Point } from './frontage-forms';
import { addSubdivision } from './home-street';
import { HOME_FLOOR, HOUSES, ROOF_THICKNESS } from '../traversal/home-block';

export { addStreetCars } from './street-cars';

const stucco = '#e7d8be', cream = '#fff5e2', sand = '#c5ac90', shade = '#877769';
const bronze = '#443327', steel = '#242e32', brass = '#cd9357';
const front = HOUSES[0].minX;

/** The filmed court gives us color and proportions. Both entrances line up
 * with the playable apertures, whose dimensions remain an estimate. */
export function addHomeFrontage(scene: Scene, kit: Kit, roofKit: Kit = kit) {
  const wall = new FrontageForms(), paving = new FrontageForms();
  const lights = new FrontageForms();
  const finish = streetFinish(scene, 'limestone', .84);
  const lamp = glowMaterial(scene, 'block.lamp.entry', '#ffda9c', 1.28);
  const box = wall.box.bind(wall);
  for (const [lo, hi] of [[-3.1, -.1], [1.5, 3.75], [7.9, 9.1]]) {
    const z = (lo + hi) / 2, width = hi - lo;
    box([front - .013, 1.22, z], [.03, 2.44, width], stucco);
    box([front - .04, .17, z], [.085, .34, width], sand);
    box([front - .056, .34, z], [.123, .072, width], cream);
  }
  // Projecting shadow lines, return at each corner and a vent in the gable.
  box([front - .023, 2.59, 3], [.067, .34, 12.2], stucco);
  box([front - .066, 2.71, 3], [.145, .051, 12.2], shade);
  box([front - .07, 2.76, 3], [.16, .091, 12.22], cream);
  for (const z of [-2.96, 8.96]) {
    box([front - .075, 1.42, z], [.16, 2.72, .26], cream);
    for (let i = 0; i < 8; i++) box([front - .109, .25 + .319 * i, z], [.115, .298, .31], stucco);
  }
  addEntry(wall, lights);
  const roof = new FrontageForms();
  addRoof(roof);
  roof.submit(scene, roofKit, finish, 'home-upper');
  windowCase(wall, -1.79, 1.38);
  windowCase(wall, 2.62, .7);
  for (const z of [-.48, 1.88, 3.35, 8.3]) lantern(wall, lights, z);
  // Garage storm frame and stepped lintel. Keep rails and the raised
  // sectional inside the garage continuous with the outdoor channel.
  for (const [z, sign] of [[3.75, -1], [7.9, 1]]) {
    box([front - .042, 1.218, z + .084 * sign], [.115, 2.426, .168], cream);
    box([front - .104, 1.228, z + .163 * sign], [.047, 2.456, .029], sand);
    box([front + .021, 1.235, z + .016 * sign], [.05, 2.38, .031], steel);
    box([front - .069, .231, z + .11 * sign], [.16, .46, .216], sand);
  }
  box([front - .059, 2.5, 5.825], [.147, .16, 4.52], cream);
  box([front - .091, 2.584, 5.825], [.187, .057, 4.61], sand);
  box([front - .142, 2.63, 5.825], [.172, .054, 4.73], cream);
  box([front - .158, 2.524, 5.825], [.072, .213, .269], stucco);

  // Running bond aprons meet the threshold, walk and sidewalk at grade.
  const bond = (lo: number, hi: number, top: number, rows: number) => {
    const length = hi - lo;
    for (let row = 0; row < rows; row++) {
      const x = front - (row + .5) * 2.9 / rows;
      for (let q = -(row % 2) * .174; q < length - .01; q += .348) {
        const a = Math.max(q, 0), b = Math.min(q + .348, length);
        if (b - a < .02) continue;
        const tint = .90 + .10 * Math.cos(row * 16.1 + q * 31);
        const col = row === rows - 1 || q < .01 || b > length - .01 ? '#ac7967' : '#d7b7a3';
        paving.face(col, [[x - .5 * 2.9 / rows + .003, top, lo + a + .003], [x - .5 * 2.9 / rows + .003, top, lo + b - .003],
        [x + .5 * 2.9 / rows - .003, top, lo + b - .003], [x + .5 * 2.9 / rows - .003, top, lo + a + .003]], tint);
      }
    }
  };
  bond(3.6, 8, .042, 15);
  bond(-.17, 1.57, .037, 13);
  paving.box([front - .46, .063, .7], [.92, .12, 1.787], shade);
  paving.box([front - .46, .128, .7], [.92, .027, 1.836], stucco);
  paving.box([front - .09, HOME_FLOOR - .004, .7], [.18, .011, 1.49], brass);
  // Coir doormat, two narrow woven borders.
  paving.box([front - .52, .148, .7], [.519, .012, .91], '#48302a');
  paving.box([front - .52, .155, .7], [.49, .004, .874], '#b68149');
  paving.box([front - .52, .158, .7], [.446, .003, .833], '#64442a');
  paving.box([front - .52, .161, .7], [.43, .005, .818], '#ae7a43');
  wall.submit(scene, kit, finish, 'home-upper');
  lights.submit(scene, kit, lamp, 'home-upper');
  paving.submit(scene, kit, finish, 'world');
  addSubdivision(scene, kit, finish);
}

function addEntry(wall: FrontageForms, lights: FrontageForms) {
  const box = wall.box.bind(wall);
  const mahogany = '#794126', recess = '#553123';
  // Door leaf at full travel, aligned to the occupied space behind the hinge.
  const door = -16.67, leaf = -.115;
  box([door, 1.271, leaf], [1.38, 2.218, .057], mahogany);
  for (const side of [-1, 1]) {
    const z = leaf + side * .033;
    for (const x of [door - .322, door + .322]) for (const [y, h] of [[.523, .478], [1.531, 1.29]]) {
      box([x, y, z], [.549, h, .013], recess);
      box([x, y, z + .01 * side], [.505, h - .05, .017], '#a06036');
      box([x, y, z + .021 * side], [.456, h - .096, .015], mahogany);
    }
    box([-16.073, 1.13, z + .012 * side], [.067, .29, .026], bronze);
    wall.bar([-16.073, 1.104, z], [-16.073, 1.104, z + .083 * side], .037, brass, 12);
    wall.bar([-16.073, 1.104, z + .083 * side], [-16.209, 1.104, z + .083 * side], .021, bronze, 9);
  }
  for (const y of [.443, 1.283, 2.137]) wall.bar([-17.354, y - .072, leaf], [-17.354, y + .072, leaf], .035, brass);
  for (const [z, sign] of [[-.1, -1], [1.5, 1]]) {
    box([front + .04, 1.258, z], [.249, 2.267, .097], mahogany);
    box([front - .09, 1.34, z + .117 * sign], [.18, 2.412, .236], cream);
    box([front - .14, 1.329, z + .13 * sign], [.126, 2.189, .148], stucco);
    for (const [y, w, h] of [[.22, .302, .39], [.432, .337, .076], [2.354, .287, .097], [2.424, .343, .06]]) {
      box([front - .117, y, z + .122 * sign], [w, h, w], cream);
    }
    // Corbels support the small vaulted eyebrow without posts in the path.
    box([front - .388, 2.486, z + .122 * sign], [.746, .096, .162], sand);
    wall.bar([front - .174, 2.098, z + .122 * sign], [front - .606, 2.484, z + .122 * sign], .077, cream, 4);
  }
  box([front + .032, 2.411, .7], [.236, .074, 1.551], mahogany);
  box([front - .19, 2.523, .7], [.401, .137, 1.624], cream);
  lights.bar([front - .445, 2.563, .7], [front - .445, 2.536, .7], .103, '#ffffff', 16);
  // Continuous segmental arch with stone voussoirs and clay barrel coping.
  const arch = (u: number, x: number, r: number): Point =>
    [front - x, 1.727 + r * Math.cos(u), .70 + r * Math.sin(u)];
  for (let i = 0; i < 18; i++) {
    const a = -.921 + i * .10233, b = a + .10233;
    const block = (x: number, r: number, h: number): Point[] =>
      [arch(a, x, r), arch(b, x, r), arch(b, x, r + h), arch(a, x, r + h)];
    wall.extrusion(block(.02, 1.205, .148), block(.819, 1.205, .148), stucco);
    wall.extrusion(block(.812, 1.15, .208), block(.876, 1.15, .208), cream, true, i % 2 ? .96 : 1);
    wall.bar(arch(a, .016, 1.357), arch(a, .917, 1.357), .066, '#9f5238', 10, .082);
  }
  box([front - .885, 2.983, .7], [.08, .287, .178], sand);
  // A dark bead around the fanlight below the projecting edge.
  for (let i = 0; i < 18; i++) {
    const a = -.767 + i * .0852;
    const b = a + .0852;
    const x = front - .217, p = arch(a, .217, 1.125), q = arch(b, .217, 1.125);
    wall.face('#345164', [[x, 2.435, p[2]], p, q, [x, 2.435, q[2]]]);
    wall.bar(p, q, .026, cream, 6);
    if (i % 3 === 0) wall.bar([x - .012, 2.439, .70], p, .012, cream, 5);
  }
}

function windowCase(wall: FrontageForms, z: number, width: number) {
  const box = wall.box.bind(wall);
  box([front - .056, 1.53, z], [.095, 1.48, width + .18], shade);
  box([front - .104, 1.53, z], [.062, 1.39, width + .11], cream);
  box([front - .144, 1.53, z], [.042, 1.26, width], steel);
  box([front - .106, .802, z], [.243, .076, width + .243], cream);
  box([front - .115, 2.263, z], [.24, .092, width + .193], cream);
  box([front - .123, 2.331, z], [.267, .041, width + .245], sand);
  // Thin blades mostly close over the diffused light behind the blinds.
  box([front - .17, 1.53, z], [.009, 1.20, width - .077], '#fff2dc');
  for (let i = 0; i < 16; i++) box([front - .186, .967 + i * .075, z], [.022, .063, width - .064], '#8a7761', .71 + .2 * Math.cos(.3 * i));
  box([front - .198, 1.53, z], [.032, .044, width], cream);
  box([front - .20, 1.53, z], [.03, 1.26, .04], cream);
  if (width > 1) for (const sign of [-1, 1]) {
    const center = z + sign * (width / 2 + .227);
    box([front - .059, 1.53, center], [.072, 1.35, .241], '#33443f');
    for (let i = 0; i < 15; i++) box([front - .105, .957 + .081 * i, center], [.034, .045, .199], '#556056');
  }
}

function lantern(wall: FrontageForms, lights: FrontageForms, z: number) {
  const x = front - .27;
  wall.box([front - .063, 1.87, z], [.092, .324, .139], bronze);
  wall.box([x + .079, 2.047, z], [.227, .04, .045], bronze);
  lights.box([x, 1.87, z], [.117, .26, .12], '#ffffff');
  for (const y of [1.721, 2.019]) wall.box([x, y, z], [.19, .039, .193], bronze);
  for (const i of [-1, 1]) for (const j of [-1, 1]) {
    wall.box([x + .072 * i, 1.87, z + .072 * j], [.014, .272, .014], bronze);
  }
  wall.bar([x, 2.035, z], [x, 2.118, z], .147, bronze, 4, .033);
  wall.bar([x, 2.108, z], [x, 2.162, z], .023, brass, 8);
}

function addRoof(wall: FrontageForms) {
  const home = HOUSES[0], mid = (home.minZ + home.maxZ) / 2;
  const run = (home.maxZ - home.minZ) / 2;
  const pitch = (home.ridge - home.wall - ROOF_THICKNESS) / run;
  const edge = home.ridge - (run + home.overhang) * pitch;
  const first = front - home.overhang;
  // Shaded gable end with barge boards, a drip edge and a circular louvre.
  wall.face(stucco, [[front - .024, 2.78, home.minZ], [front - .024, home.ridge - .126, mid], [front - .024, 2.78, home.maxZ]], .82);
  const ring = (angle: number, r: number): Point => [front - .09, 3.593 + r * Math.cos(angle), mid + r * Math.sin(angle)];
  for (let i = 0; i < 32; i++) {
    const a = i * Math.PI / 16, b = (i + 1) * Math.PI / 16;
    wall.face(steel, [[front - .09, 3.593, mid], ring(a, .448), ring(b, .448)]);
    wall.bar(ring(a, .455), ring(b, .455), .055, cream, 6);
  }
  for (let i = -4; i <= 4; i++) wall.box([front - .113, 3.593 + i * .084, mid], [.053, .041, 2 * Math.sqrt(.163 - (i * .084) ** 2)], sand);
  for (const side of [-1, 1]) {
    const z = mid + (run + home.overhang) * side;
    for (const [x, y, r, color] of [[first, 0, .069, cream], [first - .015, -.103, .029, sand]] as const) {
      wall.bar([x, home.ridge + y - .039, mid], [x, edge + y - .039, z], r, color, 6);
    }
    // Barrel ridges share one clay batch. Color changes between tile runs.
    for (let i = 0; i < 65; i++) {
      const x = first + .099 + i * .281;
      wall.bar([x, home.ridge + .013, mid], [x, edge + .013, z], .063, ['#ab654c', '#9e5641', '#935040', '#b16a4d'][i % 4], 6);
    }
    for (let i = 1; i < 16; i++) {
      const s = (run + home.overhang) * i / 16;
      wall.bar([first, home.ridge - pitch * s + .008, mid + side * s], [home.maxX + .59, home.ridge - pitch * s + .008, mid + side * s], .017, '#653d33', 4);
    }
    wall.bar([first - .02, edge - .1, z + side * .064], [home.maxX + .589, edge - .1, z + side * .064], .077, cream, 10);
    const drain = mid + side * (run + .149);
    wall.bar([front - .087, edge - .116, z + side * .064], [front - .087, 2.336, drain], .049, cream, 9);
    wall.bar([front - .087, .224, drain], [front - .087, 2.336, drain], .049, cream, 9);
    wall.bar([front - .087, .224, drain], [front - .307, .094, drain], .054, cream, 9);
    for (const y of [.47, 1.97]) wall.box([front - .087, y, drain], [.117, .031, .117], sand);
  }
}
