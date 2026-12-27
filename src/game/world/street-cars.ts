import type { Scene } from '@babylonjs/core/scene';
import type { Kit } from './kit';
import { FrontageForms, streetFinish } from './frontage-forms';
import type { Point } from './frontage-forms';
import { CARS } from '../traversal/home-block';

const rubber = '#171c23', smoked = '#233747', steel = '#c0c7c9';
const brake = '#d62815', reflector = '#ff6631';

/** Parked, unbranded silhouettes on the two existing traversal footprints.
 * Local longitudinal coordinate s goes from rear (-1) to nose (+1).
 * The silver wagon has an upright tail and roof rails, the coupe slopes. */
export function addStreetCars(scene: Scene, kit: Kit) {
  const body = new FrontageForms(), glass = new FrontageForms(), trim = new FrontageForms();
  for (const car of CARS) {
    const [cx, cz] = [(car.minX + car.maxX) / 2, (car.minZ + car.maxZ) / 2];
    const dx = car.maxX - car.minX, dz = car.maxZ - car.minZ;
    const wagon = dx > dz, length = Math.max(dx, dz) / 2, width = Math.min(dx, dz) / 2;
    const y0 = wagon ? .046 : .018;
    const pos = (s: number, y: number, w: number): Point => wagon
      ? [cx + length * s, y0 + y, cz + width * w] : [cx - width * w, y0 + y, cz + length * s];
    const size = (l: number, h: number, w: number): Point => wagon ? [l, h, w] : [w, h, l];
    const paint = car.color;
    // Cross sections at bumper, wheel wells, doors, bonnet and nose.
    const stations = [
      [-1, .84, .756], [-.965, .945, .827], [-.86, .983, .85], [-.59, .998, .855],
      [.26, .996, .825], [.6, .992, .819], [.845, .975, .775], [.967, .911, .721], [1, .762, .666],
    ];
    const section = ([s, w, h]: number[]) => [
      pos(s, .193, -.8 * w), pos(s, .197, .8 * w), pos(s, .251, .964 * w),
      pos(s, .421, w), pos(s, h - .07, .988 * w), pos(s, h, .914 * w), pos(s, h + .02, .711 * w),
      pos(s, h + .029, 0), pos(s, h + .02, -.711 * w), pos(s, h, -.914 * w), pos(s, h - .07, -.988 * w),
      pos(s, .421, -w), pos(s, .251, -.964 * w),
    ];
    for (let i = 1; i < stations.length; i++) {
      const before = section(stations[i - 1]), after = section(stations[i]);
      body.extrusion(before, after, paint, false);
      if (i === 1) body.face(paint, before.reverse());
      if (i === stations.length - 1) body.face(paint, after);
    }
    const lowTail = wagon ? -.946 : -.78, topTail = wagon ? -.787 : -.484;
    const greenHouse = (s: number, t: number, a: number, h: number) => [
      pos(s, a, -.91), pos(s, a, .91), pos(t, h, .728), pos(t, h + .018, .56),
      pos(t, h + .023, 0), pos(t, h + .018, -.56), pos(t, h, -.728),
    ];
    const top = wagon ? 1.314 : 1.26;
    const rear = greenHouse(lowTail, topTail, .83, top);
    const front = greenHouse(.633, .226, .814, top - .008);
    glass.extrusion(rear, front, smoked);
    const roof = (s: number, y: number, w: number): Point[] =>
      [pos(s, y, -w), pos(s, y, w), pos(s, y + .037, w - .082), pos(s, y + .056, 0), pos(s, y + .037, -w + .082)];
    body.extrusion(roof(topTail - .026, top - .014, .75), roof(.224, top - .012, .744), paint);

    for (const side of [-1, 1]) {
      const p = (s: number, y: number, w: number) => pos(s, y, w * side);
      // Belt trim and pillars follow the two window planes, including the rear quarter glass.
      trim.bar(p(lowTail, .848, .924), p(.631, .825, .922), .018, rubber, 6);
      trim.bar(p(lowTail, .826, .931), p(.631, .801, .932), .012, steel, 5);
      body.bar(p(.631, .82, .905), p(.222, top - .009, .721), .044, paint, 7);
      body.bar(p(lowTail, .841, .907), p(topTail, top, .732), .059, paint, 7);
      trim.bar(p(-.077, .835, .923), p(-.115, top, .74), .047, rubber, 6);
      trim.bar(p(-.526, .837, .922), p(-.481, top, .74), .028, rubber, 6);
      trim.bar(p(-.437, .21, .941), p(.431, .21, .947), .041, rubber, 6);
      trim.bar(p(-.454, .269, .972), p(.437, .269, .978), .011, steel, 6);
      for (const s of [-.45, -.078, .414]) trim.bar(p(s, .281, .982), p(s, .742, .991), .0056, '#253339', 5);
      for (const s of [-.395, .018]) {
        trim.box(p(s, .681, .99), size(.182, .046, .021), rubber);
        glass.box(p(s, .697, 1.001), size(.157, .024, .024), steel);
      }
      if (wagon) {
        trim.bar(p(topTail + .046, 1.368, .622), p(.153, 1.368, .622), .022, steel, 6);
        for (const s of [topTail + .073, -.293, .129]) trim.box(p(s, 1.347, .622), size(.134, .052, .068), rubber);
      }
      trim.bar(p(.425, .851, .88), p(.379, .92, 1.025), .03, rubber, 7);
      body.box(p(.368, .937, 1.036), size(.095, .085, .134), paint);
      glass.box(p(.345, .939, 1.036), size(.013, .064, .105), smoked);
      // Four rubber sidewalls with alloy inserts and paired spokes.
      for (const s of [-.615, .635]) {
        const axle = (a: number, b: number, r: number, col: string, finish = trim) =>
          finish.bar(p(s, .308, a), p(s, .308, b), r, col, 24);
        axle(.793, .991, .357, '#111219');
        axle(.78, 1.004, .307, rubber);
        axle(1.003, 1.009, .218, steel, glass);
        axle(1.008, 1.012, .19, '#303338');
        axle(1.011, 1.022, .058, steel, glass);
        for (let i = 0; i < 10; i++) {
          const a = i * Math.PI / 5 + .075 * (i % 2);
          const point = (r: number, t: number) => p(s + r * Math.cos(t) / length, .308 + r * Math.sin(t), 1.017);
          glass.bar(point(.047, a), point(.201, a + .154), .011, steel, 4, .017);
        }
      }
      // Wrap around the rear corners. Raised borders pick up sky reflections.
      const tail = (s: number, w: number, y: number) => p(s, y, w);
      glass.face(brake, [tail(-1.006, .507, .587), tail(-1.006, .839, .575),
      tail(-1.006, .838, .732), tail(-1.006, .475, .742)]);
      glass.face(brake, [tail(-1.006, .839, .575), tail(-.884, .982, .603),
      tail(-.884, .982, .739), tail(-1.006, .838, .732)]);
      glass.box(p(-1.009, .662, .652), size(.012, .032, .281), '#ffe4cb');
      glass.box(p(-1.008, .721, .64), size(.012, .022, .32), reflector);
      glass.face('#d6dee3', [p(1.006, .519, .451), p(1.006, .558, .805), p(.913, .707, .927), p(.946, .668, .491)]);
      glass.bar(p(1.007, .565, .489), p(.919, .693, .911), .018, '#ffffff', 6);
      trim.box(p(-.995, .368, .631), size(.036, .047, .196), reflector);
    }
    // A fictional insignia and two game initials keep real plates out.
    trim.box(pos(-1.002, .533, 0), size(.046, .216, .453), '#36414a');
    trim.box(pos(-1.016, .545, 0), size(.016, .145, .322), '#fff7da', 2.2);
    trim.box(pos(-1.021, .602, 0), size(.008, .014, .308), '#bd742e');
    for (const side of [-1, 1]) {
      trim.box(pos(-1.021, .587, side * .097), size(.009, .009, .009), rubber);
      trim.box(pos(-1.021, .523, side * .108), size(.009, .008, .028), '#187262');
    }
    const initials = ['1110110', '1000101', '1110101', '0010101', '1110110'];
    for (const [row, line] of initials.entries()) {
      for (let i = 0; i < line.length; i++) if (line[i] === '1') {
        trim.box(pos(-1.021, .566 - row * .014, (3 - i) * .019), size(.009, .014, .019), '#145446');
      }
    }
    glass.bar(pos(-1.013, .739, -.376), pos(-1.013, .739, .376), .012, '#afbfc7', 5);
    glass.box(pos(-1.005, .702, 0), size(.033, .046, .867), steel);
    trim.box(pos(-.985, .247, 0), size(.083, .109, 1.574), rubber);
    trim.box(pos(.996, .43, 0), size(.038, .25, 1.119), rubber);
    for (const y of [.344, .396, .448, .500]) glass.box(pos(1.006, y, 0), size(.023, .012, 1.061), steel);
    trim.bar(pos(lowTail - .002, .88, -.332), pos(lowTail + .012, .908, .385), .017, rubber, 5);
    if (wagon) {
      body.box(pos(topTail - .028, top + .015, 0), size(.169, .051, 1.452), paint);
      glass.box(pos(topTail - .068, top + .007, 0), size(.014, .022, .529), brake);
    }
  }
  body.submit(scene, kit, streetFinish(scene, 'clearcoat', .274, .45), 'world', true);
  glass.submit(scene, kit, streetFinish(scene, 'tint', .116, .53), 'world');
  trim.submit(scene, kit, streetFinish(scene, 'tires', .66, .17), 'world');
}
