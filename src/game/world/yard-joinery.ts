import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { CreateBoxVertexData } from '@babylonjs/core/Meshes/Builders/boxBuilder';
import type { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { Scene } from '@babylonjs/core/scene';
import { FENCES, FENCE_HEIGHT, GARAGE, GATE, PATIO } from '../traversal/home-block';
import { YARD_PAVERS } from './arrival-ground';
import { easedBox } from './interior-forms';
import type { Kit } from './kit';

type Finishes = Record<'fence' | 'stone' | 'trim' | 'dark' | 'wood' | 'garage' | 'glass', PBRMaterial>;

/** Stamp cut boards into a single static mesh so individual slats don't create
 * any temporary Babylon meshes. Vertical oak grain, pale wash, weathered foot. */
function fenceBoards(scene: Scene, kit: Kit, m: Finishes) {
  const cube = CreateBoxVertexData({});
  const positions: number[] = [], normals: number[] = [], indices: number[] = [];
  const uvs: number[] = [], colors: number[] = [];
  let serial = 0;
  function panel(x: number, z: number, angle: number, length: number, bottom: number, top: number) {
    const count = Math.round(length / .145), pitch = length / count;
    const c = Math.cos(angle), s = Math.sin(angle);
    for (let i = 0; i < count; i++) {
      const offset = (i + .5) * pitch - length / 2, base = positions.length / 3;
      const tint = .92 + .13 * Math.cos(3.7 * ++serial);
      for (let k = 0; k < cube.positions!.length; k += 3) {
        const u = cube.positions![k] * (pitch - .009), w = cube.positions![k + 2] * .039;
        const y = cube.positions![k + 1] > 0 ? top : bottom;
        const nx = cube.normals![k], ny = cube.normals![k + 1], nz = cube.normals![k + 2];
        positions.push(x + (u + offset) * c + w * s, y, z - (u + offset) * s + w * c);
        normals.push(nx * c + nz * s, ny, -nx * s + nz * c);
        uvs.push((nx ? w : u) + (serial * .618) % 1, (ny ? w : y) + (serial * .273) % 1);
        const shade = tint * (y === bottom ? .41 : 1);
        colors.push(shade * 1.35, shade * 1.84, shade * 2.65, 1);
      }
      for (const index of cube.indices!) indices.push(index + base);
    }
    for (const y of [bottom, top]) {
      kit.box([length, .081, .074], [x, y, z], m.trim, 'world', 1, false).rotation.y = angle;
    }
  }
  // Painted pickets on the water side keep the lake visible at child height.
  function railing(x: number, z: number, angle: number, length: number, top: number) {
    const count = Math.ceil(length / .132);
    const c = Math.cos(angle), s = Math.sin(angle);
    for (let i = 0; i < count; i++) {
      const along = length * ((i + .5) / count - .5);
      kit.box([.033, top - .095, .033], [x + along*c, (top + .095) / 2, z - along*s], m.trim, 'world', 2, false).rotation.y = angle;
    }
    for (const y of [.115, top - .015]) {
      kit.box([length, .052, .067], [x, y, z], m.trim, 'world', 2, false).rotation.y = angle;
    }
  }
  function finish() {
    const mesh = new Mesh('yard.boards', scene);
    const data = new VertexData();
    Object.assign(data, { positions, indices, normals, uvs, colors });
    data.applyToMesh(mesh);
    kit.add(mesh, m.fence);
  }
  return { panel, railing, finish };
}

export function buildYardJoinery(scene: Scene, kit: Kit, m: Finishes, paver: PBRMaterial) {
  // The running bond terminates at the collision slab edges and the sill.
  kit.extent(PATIO.minX, PATIO.maxX, -.2, PATIO.top - .021, PATIO.minZ, PATIO.maxZ, m.stone, 'world', 1, false);
  let serial = 0;
  function stone(x: number, z: number, w: number, d: number, patio: boolean) {
    const tile = easedBox(scene, [w, patio ? .034 : .06, d], [x, patio ? PATIO.top - .017 : .007, z], patio ? .005 : .011);
    // Offset the world-scale UVs to vary the stone grain across the bond.
    const uv = tile.getVerticesData(VertexBuffer.UVKind)!;
    const positions = tile.getVerticesData(VertexBuffer.PositionKind)!;
    const colors = new Float32Array(tile.getTotalVertices() * 4);
    const tint = .92 + .13 * Math.cos(3.7 * ++serial);
    for (let i = 0; i < tile.getTotalVertices(); i++) {
      uv[i * 2] += (serial * .618) % 1;
      uv[i * 2 + 1] += (serial * .273) % 1;
      const shade = tint * (positions[i * 3 + 1] < 0 ? .44 : 1);
      colors.set([shade, shade, shade, 1], 4 * i);
    }
    tile.setVerticesData(VertexBuffer.UVKind, uv);
    tile.setVerticesData(VertexBuffer.ColorKind, colors);
    kit.add(tile, paver, 'world', false);
  }
  for (let row = 0; row < (PATIO.maxZ - PATIO.minZ) * 2; row++) {
    for (let start = PATIO.minX - (row % 2) * .4; start < PATIO.maxX - .01; start += .8) {
      const left = Math.max(PATIO.minX, start), right = Math.min(PATIO.maxX, start + .8);
      stone((left + right) / 2, PATIO.minZ + row * .5 + .25, right - left - .008, .492, true);
    }
  }
  for (const pad of YARD_PAVERS) stone(pad.x, pad.z, pad.width, pad.depth, false);

  // Cap and kick rails fit between the masonry piers. The gate is a separate
  // run of boards in its open pose, with all fittings clear of the exit.
  const { panel, railing, finish } = fenceBoards(scene, kit, m);
  for (const fence of FENCES) {
    if (fence.id === 'yard-south') continue; // Separate pool screen.
    const axisX = fence.maxX - fence.minX > fence.maxZ - fence.minZ;
    const length = axisX ? fence.maxX - fence.minX : fence.maxZ - fence.minZ;
    const spans = Math.max(1, Math.round(length / 1.7));
    const width = length / spans;
    for (let i = 0; i <= spans; i++) {
      const x = axisX ? fence.minX + i * width : (fence.minX + fence.maxX) / 2;
      const z = axisX ? (fence.minZ + fence.maxZ) / 2 : fence.minZ + i * width;
      if (i < spans && fence.id.startsWith('yard-east')) {
        railing(x, z + width / 2, -Math.PI / 2, width - .095, FENCE_HEIGHT - .074);
      } else if (i < spans) {
        panel(x + (axisX ? width / 2 : 0), z + (axisX ? 0 : width / 2),
          axisX ? 0 : -Math.PI / 2, width - .095, .1, FENCE_HEIGHT - .074);
      }
      // The two lantern piers at the dock have their own geometry.
      if (!axisX && x === GATE.x && (Math.abs(z - GATE.maxZ) < .001 || Math.abs(z - GATE.minZ) < .001)) continue;
      kit.box([.114, FENCE_HEIGHT - .04, .114], [x, (FENCE_HEIGHT - .04) / 2, z], m.trim);
      kit.box([.153, .04, .153], [x, FENCE_HEIGHT - .02, z], m.trim, 'world', 1, false);
    }
  }
  const a = -.95;
  railing(GATE.x + .08 + .75 * Math.cos(a), GATE.maxZ + .08 - .75 * Math.sin(a), a, 1.5, 1.2);
  finish();

  // The garage stays a flat traversable roof. Give its yard-facing edge
  // a thin metal coping, a timber soffit, recessed door panels and transoms.
  const { minX, maxX, minZ, maxZ, top } = GARAGE;
  const mid = (minX + maxX) / 2, centre = (minZ + maxZ) / 2;
  const detail = (w: number, h: number, d: number, x: number, y: number, z: number, surface: PBRMaterial) =>
    kit.box([w, h, d], [x, y, z], surface, 'world', 1, false);
  detail(maxX - minX + .32, .038, maxZ - minZ + .32, mid, top - .019, centre, m.dark);
  detail(maxX - minX + .29, .085, maxZ - minZ + .29, mid, top - .078, centre, m.wood);
  for (let i = 0; i <= 10; i++) {
    detail(.021, .022, maxZ - minZ + .28, minX + i * .4, top + .006, centre, m.dark);
  }
  for (const side of [-1, 1]) {
    detail(.087, 2.43, .139, mid + side * 1.48, 1.215, minZ - .055, m.trim);
    detail(.064, 3.12, .077, mid + side * 1.93, 1.56, minZ - .051, m.trim);
  }
  detail(3.08, .107, .15, mid, 2.42, minZ - .07, m.trim);
  detail(2.9, 2.36, .04, mid, 1.18, minZ - .021, m.dark);
  for (let row = 0; row < 5; row++) {
    const y = (row + .5) * .472;
    detail(2.89, .458, .042, mid, y, minZ - .048, m.garage);
    for (let i = 0; i < 4; i++) {
      const x = mid + (i - 1.5) * .69;
      detail(.619, .326, .021, x, y, minZ - .078, m.trim);
      detail(.56, .26, .016, x, y, minZ - .094, row === 4 ? m.glass : m.garage);
    }
  }
}
