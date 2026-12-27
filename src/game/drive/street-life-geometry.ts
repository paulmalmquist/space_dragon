import { Matrix, Color3, Vector3 } from '@babylonjs/core/Maths/math.js';
import { VertexBuffer } from '@babylonjs/core/Buffers/buffer.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { CreateBoxVertexData } from '@babylonjs/core/Meshes/Builders/boxBuilder.js';
import { CreateSphereVertexData } from '@babylonjs/core/Meshes/Builders/sphereBuilder.js';
import { CreateCylinderVertexData } from '@babylonjs/core/Meshes/Builders/cylinderBuilder.js';
import type { Material } from '@babylonjs/core/Materials/material.js';
import type { Scene } from '@babylonjs/core/scene.js';

export type Point = readonly [number, number, number];

/** Build each articulated silhouette as one vertex-coloured draw. The
 * original coordinates never change, so posing cannot accumulate drift. */
export function figure() {
  const source: number[] = [], axis: number[] = [], colors: number[] = [], indices: number[] = [];
  let positions: Float32Array, normals: Float32Array;
  const m = Matrix.Identity();
  const p = Vector3.Zero(), n = Vector3.Zero();

  function append(data: VertexData, tint: string, x: number, y: number, z: number, pitch = 0, roll = 0, yaw = 0) {
    const first = source.length / 3;
    const color = Color3.FromHexString(tint).toLinearSpace();
    Matrix.RotationYawPitchRollToRef(yaw, pitch, roll, m);
    m.setTranslationFromFloats(x, y, z);
    for (let i = 0; i < data.positions!.length; i += 3) {
      const s = data.positions!, a = data.normals!;
      Vector3.TransformCoordinatesFromFloatsToRef(s[i], s[i + 1], s[i + 2], m, p);
      Vector3.TransformNormalFromFloatsToRef(a[i], a[i + 1], a[i + 2], m, n);
      source.push(p.x, p.y, p.z);
      axis.push(n.x, n.y, n.z);
      colors.push(color.r, color.g, color.b, 1);
    }
    for (const i of data.indices!) indices.push(first + i);
  }

  function oval(color: string, at: Point, w: number, h: number, d: number, pitch = 0, roll = 0, yaw = 0) {
    append(CreateSphereVertexData({ diameterX:w, diameterY:h, diameterZ:d, segments:3 }), color, ...at, pitch, roll, yaw);
  }
  function box(color: string, at: Point, w: number, h: number, d: number, pitch = 0, roll = 0, yaw = 0) {
    append(CreateBoxVertexData({width:w,height:h,depth:d}), color, ...at, pitch, roll, yaw);
  }
  function cylinder(color: string, at: Point, bottom: number, top: number, h: number, roll = 0, sides = 10) {
    append(CreateCylinderVertexData({ diameterBottom:bottom, diameterTop:top, height:h, tessellation:sides }), color, ...at, 0, roll);
  }

  function joint(build: () => void) {
    const start = source.length;
    build();
    const end = source.length;
    return (x: number, y: number, z: number, pitch = 0, roll = 0, yaw = 0, stretchY = 1, scale = 1) => {
      Matrix.RotationYawPitchRollToRef(yaw, pitch, roll, m);
      m.setTranslationFromFloats(x, y, z);
      for (let i = start; i < end; i += 3) {
        Vector3.TransformCoordinatesFromFloatsToRef(source[i]*scale, source[i+1]*scale*stretchY, source[i+2]*scale, m, p);
        Vector3.TransformNormalFromFloatsToRef(axis[i], axis[i+1], axis[i+2], m, n);
        positions[i] = p.x; positions[i+1] = p.y; positions[i+2] = p.z;
        normals[i] = n.x; normals[i+1] = n.y; normals[i+2] = n.z;
      }
    };
  }

  function link(color: string, bottom: number, top = bottom) {
    const angle = joint(() => cylinder(color, [0,.5,0], bottom, top, 1, 0, 6));
    return (a: Point, b: Point) => {
      const x=b[0]-a[0], y=b[1]-a[1], z=b[2]-a[2];
      angle(...a, Math.atan2(Math.hypot(x,z),y), 0, Math.atan2(x,z), Math.hypot(x,y,z));
    };
  }

  function finish(scene: Scene, label: string, mat: Material, moving = true) {
    const mesh = new Mesh('drive.street-life.' + label, scene);
    positions = new Float32Array(source);
    normals = new Float32Array(axis);
    Object.assign(new VertexData(), {positions, normals, colors, indices}).applyToMesh(mesh, moving);
    mesh.isPickable = false;
    mesh.receiveShadows = true;
    mesh.material = mat;
    mesh.metadata = {neighborhood:true, castShadow:true};
    function refresh() {
      mesh.updateVerticesData(VertexBuffer.PositionKind, positions, true);
      mesh.updateVerticesData(VertexBuffer.NormalKind, normals);
    }
    return { mesh, refresh };
  }
  return { oval, box, cylinder, joint, link, finish };
}
