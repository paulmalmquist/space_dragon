import { Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { Scene } from '@babylonjs/core/scene';

export interface RoofSpan {
  left: number; right: number; front: number; back: number;
  eave: number; pitch: number;
}

type Vertex = [position: Vector3, u: number, v: number];

/** One local-space mesh for all of the house's clay roofs. Trim each run to
 * its nearest hip and keep the ceramic texture at eight tiles per repeat. */
export function homeRoof(scene: Scene, spans: RoofSpan[]) {
  const positions: number[] = [], normals: number[] = [], indices: number[] = [], uvs: number[] = [];
  function face(...corners: Vertex[]) {
    const base = positions.length / 3;
    for (const [p, u, v] of corners) {
      positions.push(p.x, p.y, p.z);
      uvs.push(u, v);
    }
    for (let j = 2; j < corners.length; j++) indices.push(base, base + j, base + j - 1);
  }

  // A continuous cap covers the diagonal cuts and the ridge between them.
  function cap(a: Vector3, b: Vector3) {
    const axis = b.subtract(a), length = axis.length();
    const side = Vector3.Cross(axis, Vector3.Up()).normalize().scale(.089);
    const up = Vector3.Cross(axis.normalize(), side);
    const edge = (p: Vector3, i: number): Vertex => {
      const t = i * Math.PI / 4;
      return [p.add(side.scale(Math.cos(t))).add(up.scale(Math.sin(t))), i / 32, p === a ? 0 : length / 3];
    };
    for (let i = 0; i < 8; i++) {
      face(edge(a, i), edge(a, i + 1), edge(b, i + 1), edge(b, i));
    }
  }

  for (const { left, right, front, back, eave, pitch } of spans) {
    const inset = Math.min(right - left, back - front) / 2;
    const corners = [[left, front], [left, back], [right, back], [right, front]];
    for (let i = 0; i < 4; ++i) {
      const [x, z] = corners[i], [endX, endZ] = corners[(i + 1) % 4];
      const length = Math.hypot(endX - x, endZ - z);
      const dx = (endX - x) / length, dz = (endZ - z) / length;
      const point = (run: number, slope: number, lift: number) =>
        new Vector3(x + dx * run + dz * slope, eave + slope * pitch + lift, z + dz * run - dx * slope);
      const count = Math.max(2, Math.round(length / .265));
      const vertex = (j: number, top: boolean): Vertex => {
        const run = j * length / (count * 4);
        const slope = top ? Math.min(run, length - run, inset) : 0;
        const lift = [0, .029, .044, .029][j % 4];
        return [point(run, slope, lift), j / 32, slope * Math.hypot(1, pitch) / 2.8];
      };
      // Shallow barrel profiles give even the distant eaves a scalloped edge.
      for (let j = 0; j < count * 4; j++) {
        const strip = [vertex(j, false), vertex(j + 1, false)];
        if (j + 1 < count * 4) strip.push(vertex(j + 1, true));
        if (j > 0) strip.push(vertex(j, true));
        face(...strip);
      }
      const peak = point(inset, inset, .042);
      cap(point(0, 0, .028), peak);
      if (i < 2 && length > 2 * inset + .01) cap(peak, point(length - inset, inset, .042));
    }
  }
  VertexData.ComputeNormals(positions, indices, normals);
  const mesh = new Mesh('drive.home.exterior-hip-roof', scene);
  Object.assign(new VertexData(), { positions, indices, uvs, normals }).applyToMesh(mesh);
  return mesh;
}
