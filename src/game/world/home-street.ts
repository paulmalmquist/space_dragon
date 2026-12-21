import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { Color3 } from '@babylonjs/core/Maths/math';
import type { Material } from '@babylonjs/core/Materials/material';
import type { Scene } from '@babylonjs/core/scene';
import { FrontageForms } from './frontage-forms';
import type { Point } from './frontage-forms';
import type { Kit } from './kit';
import { HOUSES, POLES } from '../traversal/home-block';

const light = '#f4eee0', curb = '#cbc8bb', seam = '#696b6a', iron = '#3c454c';
const hydrantRed = '#d62e19';

/** The court footage at 00:10–00:20 shows bare asphalt, shallow rolled
 * gutters, a white stop post and a red hydrant. The view down this block
 * uses those cues. The junction beyond the walking limit is scenic. */
export function addSubdivision(scene: Scene, kit: Kit, finish: Material) {
  const street = new FrontageForms();
  const box = street.box.bind(street);
  for (const sign of [-1, 1]) {
    const edge = -26 + sign * 4;
    for (let z = -27; z < 33; z += 1.5) {
      const offset = (s: number) => edge + sign * s;
      box([offset(.8), .062, z], [1.59, .006, .018], seam);
      box([offset(-.141), .02, z], [.285, .006, .019], seam);
      const roll = [[-.334, .017], [-.245, .023], [-.156, .025], [-.102, .032], [-.068, .052], [-.024, .071], [.078, .071], [.144, .059]];
      for (let i = 1; i < roll.length; i++) {
        const [x0, y0] = roll[i - 1], [x1, y1] = roll[i];
        const a = offset(x0), b = offset(x1);
        street.face(i === 2 ? '#968e82' : curb, [[a, y0, z + .009], [a, y0, z + 1.491], [b, y1, z + 1.491], [b, y1, z + .009]], .97 + .07 * Math.cos(z));
      }
    }
    for (const z of [-24, 12, 24]) {
      box([edge - .176 * sign, .033, z], [.291, .013, .755], iron);
      for (let i = -5; i <= 5; i++) box([edge - .176 * sign, .043, z + i * .063], [.28, .017, .021], '#757674');
    }
  }

  // A transverse road covers the continuation of the old training asphalt.
  // The rounded curb returns and boundary wall close the view beyond it.
  const pavement = scene.getMaterialByName('block.asphalt');
  const concrete = scene.getMaterialByName('block.concrete');
  if (pavement) kit.box([71, .063, 6.27], [-20, .043, -31.15], pavement, 'world', 3, false);
  else box([-20, .043, -31.15], [71, .063, 6.27], '#6c7075');
  box([-26, .084, -28.37], [4.86, .01, .139], '#ede9d8');
  for (const sign of [-1, 1]) {
    const bend = (t: number, r: number): Point => [-26 + sign * (5.4 - r * Math.cos(t)), .079, -26.57 - r * Math.sin(t)];
    for (let i = 0; i < 12; i++) {
      const a = i * Math.PI / 24, b = (i + 1) * Math.PI / 24;
      const p = bend(a, 1.5), q = bend(b, 1.5);
      street.face('#777779', [[-26 + sign * 3.81, .08, -28.1], p, q]);
      street.bar(p, q, .067, curb, 6);
    }
  }
  box([-26, .106, -34.38], [40, .19, .43], curb);
  box([-26, .948, -35.67], [42, 1.8, .18], '#dfd7c4');
  box([-26, 1.852, -35.67], [42, .12, .247], light);
  for (let i = -5; i <= 5; i++) {
    const x = -26 + i * 3.6;
    box([x, 1.034, -35.67], [.35, 2.07, .35], '#e8ddd0');
    box([x, 2.083, -35.67], [.42, .12, .42], light);
    box([x, 2.171, -35.67], [.29, .06, .29], curb);
    if (i % 2 === 0) {
      box([x, 1.846, -35.445], [.196, .312, .147], iron);
      box([x, 1.852, -35.384], [.132, .227, .046], '#fff4d9', 2.4);
      box([x, 2.002, -35.438], [.249, .046, .199], iron);
    }
  }
  // The pale house behind the wall is outside player bounds. Vary the
  // skyline here without invalidating the playable ridge/anchor heights.
  box([-26, 2.9, -42.8], [11.4, 5.8, 8.6], '#ece1c8');
  for (const y of [3.03, 5.72]) box([-26, y, -38.46], [11.9, .167, .29], light);
  for (const x of [-30, -27, -25, -22]) {
    box([x, 4.34, -38.41], [1.47, 1.705, .18], light);
    box([x, 4.34, -38.31], [1.246, 1.48, .071], '#42586a');
    box([x, 4.34, -38.25], [.041, 1.46, .05], light);
    box([x, 4.34, -38.25], [1.25, .052, .05], light);
  }
  street.extrusion([[-32.4, 5.8, -37.74], [-32.4, 5.8, -47.83], [-32.4, 7.98, -42.8]],
    [[-19.6, 5.8, -37.74], [-19.6, 5.8, -47.83], [-19.6, 7.98, -42.8]], '#824635');

  // Flanking drive aprons, recessed door panels and raised boxed trim.
  for (const h of HOUSES.slice(1)) {
    const garage = h.minZ + 3.4, x = h.minX, door = h.maxZ - 2;
    if (concrete) kit.box([1.54, .077, 4], [x - .75, -.002, garage], concrete, 'world', 1.1, false);
    else box([x - .75, -.002, garage], [1.54, .077, 4], curb);
    box([x - .157, 1.116, garage], [.131, 2.244, 3.66], curb);
    box([x - .231, 1.132, garage], [.041, 2.22, 3.459], '#a4a49d');
    for (let row = 0; row < 4; row++) for (let bay = 0; bay < 5; bay++) {
      const z = garage + (bay - 2) * .685, y = .292 + row * .552;
      box([x - .264, y, z], [.03, .531, .663], light);
      box([x - .285, y, z], [.022, .367, .54], row === 3 ? '#38424c' : '#dedbd2');
    }
    for (const side of [-1, 1]) {
      box([x - .261, 1.197, garage + side * 1.843], [.197, 2.4, .201], light);
      box([x - .128, 1.1, door + side * .54], [.184, 2.2, .097], light);
    }
    box([x - .272, 2.367, garage], [.22, .172, 3.956], light);
    box([x - .437, 2.48, door], [.912, .153, 2.09], '#8d5344');
    box([x - 2.17, .015, door], [4.39, .044, 1.11], curb);
    box([x - .105, 1.047, door], [.071, 2.067, .97], '#594134');
    for (const sy of [.54, 1.51]) box([x - .149, sy, door], [.018, .776, .732], '#855a3e');
  }

  // Low curved edging follows the three front planting pockets. Narrow
  // crowns keep the driveway and wheelchair-width path clear at the sill.
  for (const [lo, hi, depth] of [[-4.77, -.24, 1.89], [1.66, 3.51, 1.42], [8.11, 10.38, 1.36]]) {
    const bed = (t: number): Point => [-17.5 - depth * Math.sin(Math.PI * t) ** .60, .045, lo + t * (hi - lo)];
    for (let i = 0; i < 22; i++) {
      const a = bed(i / 22), b = bed((i + 1) / 22);
      const fill: Point[] = [[-17.5, .024, a[2]], [a[0], .024, a[2]], [b[0], .024, b[2]], [-17.5, .024, b[2]]];
      if (i === 0) fill.shift();
      if (i === 21) fill.pop();
      street.face('#583b2e', fill, .75 + .11 * Math.cos(i * .7));
      street.bar(a, b, .047, '#bcab98', 7);
    }
  }
  for (const z of [2.37, 13.4, -11]) {
    const x = -20.172;
    box([x, .637, z], [.145, 1.268, .145], light);
    box([x, .145, z], [.224, .287, .224], curb);
    for (const y of [.297, .379, 1.231, 1.303]) box([x, y, z], [.202, .046, .202], light);
    street.bar([x, 1.327, z], [x, 1.441, z], .143, light, 4, .018);
    box([x - .17, .868, z], [.659, .096, .14], light);
    street.bar([x, .455, z], [x - .368, .864, z], .057, light, 4);
    box([x - .327, 1.018, z], [.51, .193, .247], iron);
    street.bar([x - .575, 1.095, z], [x - .074, 1.095, z], .124, iron, 16);
    box([x - .36, 1.108, z + .131], [.201, .022, .02], hydrantRed);
    box([x - .269, 1.134, z + .131], [.062, .067, .024], hydrantRed);
  }

  // Galvanized sleeves and strapped service conduits break up the poles
  // without moving the traversal anchors for the overhead wires.
  for (const pole of POLES) {
    const { x, z } = pole;
    street.bar([x, .062, z], [x, .27, z], .181, iron, 10, .154);
    for (const y of [.27, .65, .79, 1.74, 3.52]) {
      street.bar([x, y, z], [x, y + .046, z], .161 - y * .004, curb, 10);
    }
    street.bar([x - .113, .066, z + .109], [x - .093, 3.9, z + .095], .022, '#889097', 6);
    box([x - .162, 1.317, z + .018], [.082, .287, .183], '#868783');
    box([x - .207, 1.388, z + .015], [.017, .041, .099], '#eabe66');
  }
  // Broad, ribbed leaves beneath the shrubs cover the mulch near the sill.
  for (const [x, z, h] of [[-18.41, -.68, .38], [-18.85, -2.03, .41], [-18.37, 1.951, .34],
  [-18.76, 2.71, .44], [-18.11, 3.29, .34], [-18.83, 9.15, .46], [-18.28, 9.91, .38]]) {
    for (let i = 0; i < 14; i++) {
      const a = i * 2.4 + x + z, r = h * (.66 + .27 * Math.cos(i));
      const stem: Point = [x, .039, z];
      const point = (d: number, y: number, w = 0): Point =>
        [x + r * d * Math.cos(a) + w * Math.sin(a), .039 + h * y, z + r * d * Math.sin(a) - w * Math.cos(a)];
      const mid = point(.46, .74), tip = point(1, .72 + .26 * Math.sin(i * 1.24));
      for (const side of [-1, 1]) {
        const edge = point(.38, .64, side * .053);
        const color = side < 0 ? '#88aa58' : '#73974d';
        street.face(color, [stem, mid, edge], .72);
        street.face(color, [edge, mid, tip]);
      }
    }
  }

  // Roadside markers in the positions used by the practice collision model.
  const hx = -20.08, hz = -25.42;
  const nozzle = (y0: number, y1: number, r: number, end = r, c = hydrantRed) =>
    street.bar([hx, y0, hz], [hx, y1, hz], r, c, 12, end);
  nozzle(0, .294, .11); nozzle(.286, .353, .14); nozzle(.347, .683, .114);
  nozzle(.681, .731, .145); nozzle(.731, .815, .116, .043); nozzle(.811, .848, .043);
  street.bar([hx - .17, .504, hz], [hx + .149, .504, hz], .08, hydrantRed, 12);
  street.bar([hx - .172, .504, hz], [hx - .213, .504, hz], .083, '#bd382b', 8);
  for (const d of [-1, 1]) street.bar([hx, .56, hz], [hx, .56, hz + d * .157], .065, hydrantRed);
  const sx = -20.15, sz = -26.4;
  street.bar([sx, 0, sz], [sx, 2.82, sz], .057, light, 8);
  street.bar([sx, 0, sz], [sx, .279, sz], .096, light, 8, .061);
  const angle = 2.79;
  const outline = (d: number): Point[] => Array.from({ length: 8 }, (_, i) => {
    const a = (i + .5) * Math.PI / 4, u = .461 * Math.cos(a);
    return [sx + Math.cos(angle) * u - Math.sin(angle) * d, 2.466 + .461 * Math.sin(a), sz - Math.sin(angle) * u - Math.cos(angle) * d];
  });
  street.extrusion(outline(.072), outline(.042), light);
  // The sign is angled toward vehicles approaching the bend. A transparent
  // plane keeps the type crisp, while the back plate has a solid silhouette.
  const tex = new DynamicTexture('street.sign', 256, scene, true);
  const ctx = tex.getContext() as unknown as CanvasRenderingContext2D;
  ctx.clearRect(0, 0, 256, 256);
  ctx.beginPath();
  for (let i = 0; i < 8; i++) {
    const t = (i + .5) * Math.PI / 4;
    ctx.lineTo(128 + 124 * Math.cos(t), 128 + 124 * Math.sin(t));
  }
  ctx.closePath(); ctx.fillStyle = '#c32219'; ctx.fill();
  ctx.lineWidth = 6; ctx.strokeStyle = '#fff7eb'; ctx.stroke();
  ctx.fillStyle = '#fff7eb'; ctx.textAlign = 'center';
  ctx.font = 'bold 65px sans-serif'; ctx.fillText('STOP', 128, 151, 190);
  tex.hasAlpha = true; tex.update();
  const sign = new StandardMaterial('street.stop', scene);
  sign.diffuseTexture = tex; sign.emissiveTexture = tex; sign.emissiveColor = new Color3(.33, .28, .26); sign.useAlphaFromDiffuseTexture = true;
  const face = MeshBuilder.CreatePlane('street.stop', { size: .93 }, scene);
  face.rotation.y = angle; face.position.set(sx - Math.sin(angle) * .079, 2.466, sz - Math.cos(angle) * .079);
  kit.add(face, sign, 'world', false);
  street.submit(scene, kit, finish, 'world');
}
