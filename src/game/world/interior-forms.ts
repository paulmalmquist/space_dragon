import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import type { Scene } from '@babylonjs/core/scene';

type Point = [number, number, number];

/** A folded throw draped across the near seat and arm. The cloth follows a
 * rounded quarter turn over the front edge and hangs within the sofa bounds. */
export function sofaThrow(scene: Scene, floor: number) {
  const mesh = new Mesh('home.throw', scene);
  const positions: number[] = [], indices: number[] = [], normals: number[] = [], uvs: number[] = [], colors: number[] = [];
  const palette = ['#e8dacf', '#bd5061', '#ffb456'].map(c => Color3.FromHexString(c).toLinearSpace());
  const steps = 42, rows = 30;
  for (let i = 0; i <= rows; i++) {
    const v = i / rows;
    const turn = Math.min(1, Math.max(0, (v - .5) * 6)) * Math.PI / 2;
    for (let j = 0; j <= steps; j++) {
      const u = j / steps;
      const x = -4.032 + .77 * u + .021 * Math.sin(9 * v + u * 2) + .016 * Math.sin(4 * u + 2 * v);
      const arm = .20 * Math.min(1, Math.max(0, (x + 3.656) / .192));
      const fold = .014 * Math.sin(39 * u + 1.6 * Math.sin(6 * v)) + .009 * Math.cos(82 * u + 3 * v);
      const crown = (.061 + fold * 2) * Math.sin(2.9 * u + 2.8 * v) ** 2 + .025 * Math.sin(20 * v + 7 * u);
      const hang = Math.max(0, v - 2 / 3) * (.82 + .12 * Math.sin(7 * u) + .06 * Math.sin(25 * u));
      const y = .573 + arm + (.116 + crown) * Math.cos(turn) - hang;
      const z = -1.854 + .99 * Math.min(v, .5) + (.081 + fold) * Math.sin(turn);
      positions.push(x, y + floor, z);
      uvs.push(u * .8, v);
      const stripe = i < 29 && i > 25 ? (i === 27 ? 2 : 1) : 0;
      const light = (.73 + 6 * fold) * (j === 0 || j === steps || i === rows ? .68 : 1);
      const color = palette[stripe];
      colors.push(color.r * light, color.g * light, color.b * light, 1);
      if (i < rows && j < steps) {
        const a = i * (steps + 1) + j, b = a + steps + 1;
        indices.push(a, a + 1, b, b, a + 1, b + 1);
      }
    }
  }
  VertexData.ComputeNormals(positions, indices, normals);
  VertexData._ComputeSides(Mesh.DOUBLESIDE, positions, indices, normals, uvs);
  const data = new VertexData();
  data.positions = positions; data.indices = indices; data.normals = normals;
  data.uvs = uvs; data.colors = [...colors, ...colors];
  data.applyToMesh(mesh);
  return mesh;
}

/**
 * Project the outer ring of each face onto a rounded edge. A small bevel can
 * catch an entire strip of window light without tessellating the flat panels.
 */
export function easedBox(scene: Scene, dimensions: Point, at: Point, radius: number) {
  const mesh = new Mesh('home.joinery', scene);
  const r = Math.min(radius, Math.min(...dimensions) * 0.49);
  const half = dimensions.map(v => v / 2);
  const knots = half.map(h => [-h, -h + r, h - r, h]);
  const data = new VertexData();
  const positions: number[] = [], indices: number[] = [], normals: number[] = [], uvs: number[] = [];
  for (let face = 0; face < 3; face++) {
    const a = (face + 1) % 3, b = (face + 2) % 3;
    for (const sign of [-1, 1]) {
      const start = positions.length / 3;
      for (const v of knots[b]) for (const u of knots[a]) {
        const p = [0, 0, 0];
        p[face] = sign * half[face]; p[a] = u; p[b] = sign * v;
        const core = p.map((value, i) => Math.min(half[i] - r, Math.max(r - half[i], value)));
        const n = new Vector3(p[0] - core[0], p[1] - core[1], p[2] - core[2]).normalize();
        positions.push(core[0] + r * n.x, core[1] + r * n.y, core[2] + r * n.z);
        normals.push(n.x, n.y, n.z);
        // Metre UVs on upholstery. Run oak grain along the longest edge on top.
        if (face === 1) uvs.push(p[0] + half[0], p[2] + half[2]);
        else uvs.push(u + half[a], v + half[b]);
      }
      for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) {
        const k = start + i * 4 + j;
        indices.push(k, k + 4, k + 1, k + 1, k + 4, k + 5);
      }
    }
  }
  data.positions = positions; data.normals = normals; data.indices = indices; data.uvs = uvs;
  data.applyToMesh(mesh);
  mesh.position.set(...at);
  return mesh;
}

/** A basal rosette. Each leaf has a folded midrib, tapered point and hanging tip. */
export function foliage(scene: Scene, at: Point, scale: number) {
  const mesh = new Mesh('home.rosette', scene);
  const data = new VertexData();
  const positions: number[] = [], indices: number[] = [], normals: number[] = [], uvs: number[] = [], colors: number[] = [];
  const hues = ['#577540', '#83a754', '#afbd63', '#61954e'].map(h => Color3.FromHexString(h).toLinearSpace());
  for (let l = 0; l < 18; l++) {
    const start = positions.length / 3;
    const spread = (l + 1) / 18;
    const color = hues[(l * 3) % hues.length];
    for (let j = 0; j <= 9; j++) {
      const t = j / 9, a = l * 2.39996 + 0.24 * t * Math.sin(l);
      const radius = 0.033 * spread + (0.05 + 0.18 * spread) * t ** 1.39;
      const width = 0.037 * Math.sin(Math.PI * (0.13 + 0.87 * t)) ** 0.68 + 0.0002;
      const height = t * (0.39 + 0.043 * Math.sin(l * 1.74) - 0.11 * spread) - 0.23 * spread * t ** 3;
      for (const cross of [-1, -0.06, 0.06, 1]) {
        const side = cross * width;
        const x = radius * Math.cos(a) - side * Math.sin(a), z = radius * Math.sin(a) + side * Math.cos(a);
        positions.push(x * scale, (height + width * Math.abs(cross) * 0.42) * scale, z * scale);
        uvs.push(cross * 0.5 + 0.5, t);
        const tint = (0.21 + 0.82 * Math.sqrt(t)) * (Math.abs(cross) < 0.1 ? 1.42 : 1);
        colors.push(color.r * tint, color.g * tint, color.b * tint, 1);
      }
    }
    for (let i = 0; i < 9; i++) for (let j = 0; j < 3; j++) {
      const k = start + i * 4 + j;
      indices.push(k, k + 4, k + 1, k + 1, k + 4, k + 5);
    }
  }
  VertexData.ComputeNormals(positions, indices, normals);
  VertexData._ComputeSides(Mesh.DOUBLESIDE, positions, indices, normals, uvs);
  data.positions = positions; data.indices = indices; data.normals = normals; data.uvs = uvs;
  data.colors = [...colors, ...colors];
  data.applyToMesh(mesh);
  mesh.position.set(...at);
  return mesh;
}
