import type { Scene } from '@babylonjs/core/scene';
import { garage, shells } from '../home/blueprint';
import type { HouseSpec } from '../traversal/home-block';
import { FrontageForms, streetFinish, type Point } from './frontage-forms';
import { createKit, glowMaterial } from './kit';

const plaster = '#ebdbc3', trim = '#fff3dc', stone = '#c9ad8e';
const bronze = '#302b2a', shutter = '#334943';
const tile = ['#aa6148', '#a7563f', '#b16b4f', '#904433', '#b46645'];

/** The upper outline is scaled to the existing block, independently along
 * each axis. Heights, roof pitch and window dressings are estimates. No
 * walkable surfaces are created here. Only the outside tour uses these forms. */
export function buildTourUpper(scene: Scene, house: HouseSpec) {
  const kit = createKit(scene);
  const wall = new FrontageForms(), light = new FrontageForms();
  const plan = shells[1];
  const width = Math.max(...garage.map(p => p[0]));
  const depth = Math.max(...garage.map(p => p[1]));
  const x = (d: number) => house.maxX - d * (house.maxX - house.minX) / depth;
  const z = (w: number) => house.minZ + w * (house.maxZ - house.minZ) / width;
  const eave = house.wall + 2.8;
  for (let i = 0; i < plan.length; i++) {
    const [w, d] = plan[i], [u, v] = plan[(i + 1) % plan.length];
    const dx = Math.abs(x(d) - x(v)), dz = Math.abs(z(w) - z(u));
    const a = (x(d) + x(v)) / 2, b = (z(w) + z(u)) / 2;
    wall.box([a, eave - 1.4, b], [dx + .08, 2.8, dz + .08], plaster);
    wall.box([a, eave - .21, b], [dx + .15, .1, dz + .15], stone);
    wall.box([a, eave - .14, b], [dx + .19, .078, dz + .19], trim);
    wall.box([x(d), eave - 1.4, z(w)], [.17, 2.8, .17], trim);
  }

  // Pair the front windows over the garage setback. The smaller wing is
  // recessed over the entry. Alternating shades soften the view at night.
  for (const [w, d, face, span, warm] of [
    [4, 41, -1, 1.22, false],
    [12, 51, -1, 1.36, true], [18, 51, -1, 1.45, true], [24, 51, -1, 1.36, false],
    [4.6, 0, 1, 1.48, true], [11.4, 0, 1, 1.48, false], [21.1, 21, 1, 1.51, true],
  ] as const) {
    sash(wall, light, x(d), eave - 1.17, z(w), face, span, warm);
  }

  // Preserve the entire existing lower storey under a shallow skirt roof.
  // Two intersecting hips then cover the long wing and the front bedrooms.
  hip(wall, house.minX - .43, house.maxX + .43, house.minZ - .41, house.maxZ + .41, house.wall + .15, .166);
  hip(wall, x(41) - .44, x(0) + .44, z(0) - .44, z(16) + .44, eave, .29);
  hip(wall, x(51) - .44, x(21) + .44, z(8) - .44, z(28) + .44, eave + .026, .29);
  wall.submit(scene, kit, streetFinish(scene, 'upper-stucco', .84), 'home-upper');
  light.submit(scene, kit, glowMaterial(scene, 'tour.window-light', '#fff3df', .61), 'home-upper');
  return kit.finish().merged['home-upper'];
}

function sash(wall: FrontageForms, light: FrontageForms, x: number, y: number, z: number,
              side: number, width: number, warm: boolean) {
  const frame = (offset: number, low: number, along: number, depth: number, h: number, w: number, color: string) =>
    wall.box([x + side * offset, y + low, z + along], [depth, h, w], color);
  frame(.074, 0, 0, .076, 1.58, width + .23, '#8e755e');
  frame(.115, 0, 0, .083, 1.49, width + .14, trim);
  frame(.151, 0, 0, .036, 1.36, width, bronze);
  frame(.142, -.778, 0, .26, .094, width + .32, trim);
  frame(.146, .764, 0, .224, .103, width + .282, trim);
  frame(.152, .84, 0, .266, .059, width + .35, stone);
  light.box([x + side * .181, y, z], [.01, 1.29, width - .076],
    warm ? '#ffc389' : '#879fc3', warm ? .87 : .39);
  // Venetian blinds behind the sash, one room still lit.
  for (let i = 0; i < 14; ++i) {
    frame(.194, -.594 + i * .091, 0, .019, warm ? .046 : .067, width - .062, warm ? '#ceae84' : '#586878');
  }
  frame(.211, .06, 0, .048, .058, width, trim);
  frame(.213, 0, 0, .049, 1.36, .057, trim);
  for (const sign of [-1, 1]) {
    const at = (width / 2 + .29) * sign;
    frame(.088, 0, at, .086, 1.45, .309, shutter);
    for (let j = 0; j < 14; j++) frame(.141, -.617 + .094 * j, at, .033, .047, .25, '#627466');
  }
}

/** Each barrel stops at its hip. Short rows at the corners are trimmed to
 * that line, avoiding gaps, intersecting end caps and warped tile widths. */
function hip(wall: FrontageForms, x0: number, x1: number, z0: number, z1: number, y: number, pitch: number) {
  const inset = Math.min(x1 - x0, z1 - z0) / 2;
  const corners = [[x0, z0], [x0, z1], [x1, z1], [x1, z0]];
  wall.box([(x0 + x1) / 2, y - .094, (z0 + z1) / 2], [x1 - x0, .17, z1 - z0], trim, .88);
  for (let i = 0; i < 4; ++i) {
    const [x, z] = corners[i], [a, b] = corners[(i + 1) % 4];
    const length = Math.hypot(a - x, b - z), dx = (a - x) / length, dz = (b - z) / length;
    const point = (run: number, rise = 0, lift = 0): Point =>
      [x + run * dx + rise * dz, y + pitch * rise + lift, z + run * dz - rise * dx];
    const plane = [point(0), point(length), point(length - inset, inset)];
    if (length > inset * 2 + .01) plane.push(point(inset, inset));
    wall.face('#803c30', plane);
    const count = Math.ceil(length / .235);
    for (let j = 0; j < count; ++j) {
      const t = (j + .5) * length / count, distance = Math.min(inset, t, length - t);
      wall.bar(point(t, 0, .013), point(t, distance, .013), .068, tile[(j * 13 + i) % tile.length], 6);
    }
    for (let t = .33; t < inset - .03; t += .33) {
      wall.bar(point(t, t, .013), point(length - t, t, .013), .014, '#673729', 4);
    }
    wall.bar(point(0, 0, .063), point(inset, inset, .063), .104, '#ae6244', 8);
    if (i < 2 && length > inset * 2 + .01) {
      wall.bar(point(inset, inset, .075), point(length - inset, inset, .075), .109, '#a4563e', 8);
    }
    wall.bar(point(0, 0, -.044), point(length, 0, -.044), .067, trim, 8);
    wall.bar(point(0, 0, -.159), point(length, 0, -.159), .027, stone, 6);
  }
}
