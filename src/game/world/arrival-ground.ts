import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { Scene } from '@babylonjs/core/scene';
import type { createFirstContactVisuals } from '../visual/first-contact-visuals';
import { SHORE_X, TRAMPOLINE } from '../traversal/home-block';

type Presentation = ReturnType<typeof createFirstContactVisuals>;
const TAU = 2 * Math.PI;
const podX = 3.5;

/** Horizontal footprints shared with the paver geometry. Width follows X and depth follows Z. */
export const YARD_PAVERS = [
  ...Array.from({ length: 5 }, (_, i) => ({ x: 1.3 + i * 1.2, z: -2.75, width: .62, depth: .9 })),
  ...Array.from({ length: 5 }, (_, i) => ({ x: 5.4 + i * .92, z: .4 + (i % 2) * .12, width: .9, depth: .62 })),
] as const;

const trampolineX = (TRAMPOLINE.minX + TRAMPOLINE.maxX) / 2;
const trampolineZ = (TRAMPOLINE.minZ + TRAMPOLINE.maxZ) / 2;

/** Build directly into static buffers. No individual meshes or shadow casters for grass and grit. */
function batch() {
  const positions: number[] = [], indices: number[] = [], colors: number[] = [];
  const normals: number[] = [], uvs: number[] = [];
  function vertex(x: number, y: number, z: number, red: number, green: number, blue: number) {
    colors.push(red, green, blue, 1);
    return positions.push(x, y, z) / 3 - 1;
  }
  function finish(scene: Scene, name: string, material: PBRMaterial) {
    const data = new VertexData();
    if (!normals.length) VertexData.ComputeNormals(positions, indices, normals);
    data.positions = positions;
    data.indices = indices;
    data.normals = normals;
    data.colors = colors;
    if (uvs.length) data.uvs = uvs;
    const mesh = new Mesh(name, scene);
    data.applyToMesh(mesh);
    mesh.material = material;
    mesh.receiveShadows = true;
    mesh.isPickable = false;
    mesh.freezeWorldMatrix();
  }
  return { vertex, indices, normals, uvs, finish };
}

const clamp = (value: number) => Math.max(0, Math.min(1, value));
const patches = (x: number, z: number) =>
  Math.sin(1.5 * x + Math.cos(2 * z)) * Math.sin(2.5 * z - x) * .7 + Math.sin(4 * x - 6 * z) * .3;

function clearance(x: number, z: number) {
  // Signed distance in the horizontal plane. Fade into the edge of the walk, not across it.
  let gap = Math.min(Math.max(x - 2.7, Math.abs(z) - 1.5), Math.max(Math.abs(x - 6), Math.abs(z + 2.8)) - .425);
  for (const pad of YARD_PAVERS) {
    gap = Math.min(gap, Math.max(Math.abs(x - pad.x) - pad.width / 2, Math.abs(z - pad.z) - pad.depth / 2));
  }
  return gap;
}

function shadeAt(x: number, z: number, gap: number) {
  const border = Math.min(Math.abs(5.18 - Math.abs(z)), Math.abs(x + .4), Math.abs(10 - x));
  const canopy = Math.hypot(x - trampolineX, z - trampolineZ);
  return (1 - .62 * clamp(1 - border * 2.1)) * (1 - .62 * clamp(1.65 - canopy)) * (.45 + .55 * clamp(gap * 4.8));
}

/** Keep the original continuous ground plane and spend the extra vertices only near the house.
 * The 2.5 m grass scan is naturally dry. Tint it to living sod, leaving scattered warm patches. */
export function createYardLawn(scene: Scene, grass: PBRMaterial) {
  const lawn = batch();
  const xs = [SHORE_X - 160, ...Array.from({ length: 75 }, (_, i) => -1 + i * .16), SHORE_X];
  const zs = [-75, ...Array.from({ length: 75 }, (_, i) => -5.92 + i * .16), 75];
  for (let row = 0; row < zs.length; row++) {
    for (let col = 0; col < xs.length; col++) {
      const x = xs[col], z = zs[row];
      const near = clamp(Math.min(x + 1, 10.84 - x, 5.92 - Math.abs(z)) * 2);
      const shade = 1 - near * (1 - shadeAt(x, z, clearance(x, z)));
      const variation = near * patches(x, z);
      const i = lawn.vertex(x, 0, z, shade * (.27 + .12 * variation), shade * (.88 + .1 * variation), shade * .59);
      lawn.uvs.push((x - SHORE_X + 160) / 160, (z + 75) / 150);
      lawn.normals.push(0, 1, 0);
      if (row && col) {
        lawn.indices.push(i - xs.length - 1, i - xs.length, i, i - xs.length - 1, i, i - 1);
      }
    }
  }
  lawn.finish(scene, 'block.lawn', grass);
}

/** Ragged boundary shared by the torn earth, the displaced sod and the bent grass. */
function rim(angle: number) {
  return 1.22 + .14 * Math.sin(angle * 3) + .09 * Math.cos(angle * 7) + .056 * Math.sin(angle * 19);
}

function addTufts(scene: Scene, grass: PBRMaterial, random: () => number) {
  const blades = batch();
  grass.backFaceCulling = false;
  for (let i = 0; i < 3800; i++) {
    const x = -.3 + random() * 10.1, z = (random() - .5) * 10;
    const gap = clearance(x, z);
    const angle = Math.atan2(z, x - podX);
    const edge = Math.hypot(x - podX, z) - rim(angle);
    if (gap < .065 || edge < -.06 || Math.hypot(x - trampolineX, z - trampolineZ) < 1.13) continue;
    const patch = patches(x, z);
    const shade = shadeAt(x, z, gap);
    const press = clamp(1 - edge * 2.8);
    const height = (.035 + random() * .049) * (1 + patch * .35) * (1 - .63 * press);
    const sway = Math.sin(x + z * 3) * .022;
    const count = 3 + Math.floor(random() * 4);
    for (let j = 0; j < count; j++) {
      const turn = TAU * (j + random()) / count;
      const dx = Math.cos(turn), dz = Math.sin(turn);
      const spread = random() * .036, lean = .011 + random() * .044;
      const bx = x + dx * spread, bz = z + dz * spread;
      const tx = bx + dx * lean + sway + Math.cos(angle) * press * .068;
      const tz = bz + dz * lean + Math.sin(angle) * press * .068;
      if (gap < .2 && clearance(tx, tz) < .01) continue;
      const width = .005 + random() * .006;
      const light = shade * (.54 + random() * .56);
      const warm = .095 + .036 * patch + .1 * press + (random() < .07 ? .16 : 0);
      const first = blades.vertex(bx - dz * width, .001, bz + dx * width, .015 * light, .032 * light, .009 * light);
      blades.vertex(bx + dz * width, .001, bz - dx * width, .015 * light, .032 * light, .009 * light);
      blades.vertex(tx, height * (.67 + random() * .63), tz, warm * light, .25 * light, .062 * light);
      // Point both sides predominantly upward to blend with the scanned base at grazing angles.
      for (let k = 0; k < 3; k++) blades.normals.push(.28 * dx, .96, .28 * dz);
      blades.indices.push(first, first + 1, first + 2);
    }
  }
  blades.finish(scene, 'yard.batched-grass', grass);
}

/** A pressed bed under the pod and a low torn lip, sliding below the sod along its outer edge.
 * Both of these meshes follow the existing signal/arrival visibility switch in scene.ts. */
function addImpact(scene: Scene, soil: PBRMaterial, random: () => number) {
  const bed = batch();
  const spokes = 128;
  bed.vertex(podX, .006, 0, .12, .07, .04);
  bed.uvs.push(0, 0);
  for (let row = 1; row <= 14; row++) {
    const t = row / 14;
    for (let j = 0; j < spokes; j++) {
      const a = TAU * j / spokes;
      const radius = rim(a) * t + (random() - .5) * .046 * t;
      const x = radius * Math.cos(a), z = radius * Math.sin(a);
      const lip = clamp(1 - Math.abs(radius - rim(a) + .16) * 3);
      const lift = lip * (.016 + random() * .042);
      const height = row === 14 ? -.004 : .006 + lift;
      const light = (.14 + .24 * t + lift * 8) * (.62 + random() * .63);
      const i = bed.vertex(podX + x, height, z, light, light * .56, light * .34);
      bed.uvs.push(x, z);
      const next = j === spokes - 1 ? i - j : i + 1;
      if (row === 1) bed.indices.push(0, i, next);
      else bed.indices.push(i - spokes, i, next, next, next - spokes, i - spokes);
    }
  }
  bed.finish(scene, 'arrival.landing-mark', soil);

  const grit = batch();
  for (let cluster = 0; cluster < 29; cluster++) {
    const a = TAU * random();
    for (let j = 0; j < 6; j++) {
      const angle = a + (random() - .5) * .31;
      const radius = rim(angle) - .18 + random() * .45 + j * .068;
      const x = podX + radius * Math.cos(angle), z = radius * Math.sin(angle);
      const size = (.022 + .063 * random()) / (1 + j * .54);
      if (clearance(x, z) < size) continue;
      const top = .007 + size * (.62 + random() * .8);
      const light = .35 + random() * .54;
      const peak = grit.vertex(x + .2 * size, top, z, light, light * .65, light * .45);
      grit.uvs.push(x, z);
      for (let side = 0; side < 6; side++) {
        const start = angle + side * TAU / 6;
        const span = size * (.72 + random() * .46);
        const sx = x + Math.cos(start) * span, sz = z + Math.sin(start) * span;
        const i = grit.vertex(sx, -.002, sz, .12, .07, .047);
        grit.uvs.push(sx, sz);
        grit.indices.push(peak, i, side === 5 ? peak + 1 : i + 1);
      }
    }
  }
  grit.finish(scene, 'arrival.batched-stones', soil);
}

/** Static dressing, seeded for comparable screenshots across saves and quality presets. */
export function addArrivalGroundDetail(scene: Scene, material: Presentation['material'], surface: Presentation['surface']) {
  let seed = 731;
  const random = () => { seed = (1664525 * seed + 1013904223) >>> 0; return seed / 4294967296; };
  addTufts(scene, material('yard.grass-blades', '#ffffff', undefined, 1), random);
  const soil = material('arrival.disturbed-soil', '#ffffff', undefined, 1);
  // A close crop of the existing CC0 aggregate map supplies grit and broken highlights.
  surface(soil, 'concrete', 1.4);
  addImpact(scene, soil, random);
}
