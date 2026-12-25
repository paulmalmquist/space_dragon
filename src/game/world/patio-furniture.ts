import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { Scene } from '@babylonjs/core/scene';
import { PATIO } from '../traversal/home-block';
import { easedBox } from './interior-forms';
import { glowMaterial, softDotTexture, type Kit } from './kit';

type Point = [number, number, number];

/** Alternate the strand on top at each crossing. Mipmaps resolve the fine
 * pattern into one even colour when looking out through the house. */
function basketWeave(scene: Scene) {
  const texture = new DynamicTexture('home.reed', 128, scene, true);
  const ctx = texture.getContext();
  ctx.fillStyle = '#433c39';
  ctx.fillRect(0, 0, 128, 128);
  for (let i = 0; i < 16; i++) for (let j = 0; j < 16; j++) {
    const across = (i + j) % 2 === 0;
    for (let k = 0; k < 7; k++) {
      const tone = Math.round(120 + 105 * Math.sin(Math.PI * (k + .5) / 7) + 14 * Math.cos(i * 3 + j * 5));
      ctx.fillStyle = `rgb(${tone},${tone},${tone})`;
      if (across) ctx.fillRect(i * 8, j * 8 + k, 8, 1);
      else ctx.fillRect(i * 8 + k, j * 8, 1, 8);
    }
  }
  texture.update(false);
  texture.uScale = texture.vScale = 5;
  texture.anisotropicFilteringLevel = 4;
  return texture;
}

export function addPatioFurniture(scene: Scene, kit: Kit): void {
  const wicker = new PBRMaterial('home.wicker', scene);
  wicker.albedoTexture = basketWeave(scene);
  wicker.metallic = 0;
  wicker.roughness = .64;
  wicker.backFaceCulling = false;
  wicker.twoSidedLighting = true;
  const frame = new PBRMaterial('home.courtyard-metal', scene);
  frame.metallic = .18;
  frame.roughness = .44;
  const clear = new PBRMaterial('home.hoop-glass', scene);
  clear.albedoColor = new Color3(.53, .76, .83);
  clear.alpha = .19;
  clear.roughness = .14;
  clear.metallic = 0;
  const shade = glowMaterial(scene, 'home.patio-contact', '#05040a', 1, { alpha: .83 });
  shade.opacityTexture = softDotTexture(scene, 'home.patio-falloff');
  shade.disableDepthWrite = true;
  shade.zOffset = -1;
  function contact(x: number, y: number, z: number, width: number, height: number) {
    const mesh = MeshBuilder.CreateGround('patio.contact', { width, height }, scene);
    mesh.position.set(x, y + .005, z);
    kit.add(mesh, shade, 'world', false);
  }

  // Give trim, fittings and cords their own colours within one opaque batch.
  const iron = '#323337', cane = '#624d43', binding = '#483b38', red = '#ef3927';
  function tint(mesh: Mesh, hex: string) {
    const c = Color3.FromHexString(hex).toLinearSpace();
    const colors = new Float32Array(mesh.getTotalVertices() * 4);
    for (let i = 0; i < colors.length; i += 4) {
      colors[i] = c.r; colors[i + 1] = c.g; colors[i + 2] = c.b; colors[i + 3] = 1;
    }
    mesh.setVerticesData(VertexBuffer.ColorKind, colors);
    return mesh;
  }
  const part = (size: Point, at: Point, color = iron, radius = .009) =>
    tint(kit.add(easedBox(scene, size, at, radius), frame), color);
  const tube = (path: Vector3[], radius: number, color: string, tessellation = 6) =>
    tint(kit.add(MeshBuilder.CreateTube('patio.tube', { path, radius, tessellation }, scene), frame), color);
  const floor = PATIO.top;

  function chair(x: number, z: number, yaw: number) {
    const c = Math.cos(yaw), s = Math.sin(yaw);
    const at = (u: number, y: number, v: number) => new Vector3(x + c * u + s * v, floor + y, z - s * u + c * v);
    // Curved, tensioned panels between the narrow uprights, open underneath.
    function panel(edge: (t: number, top: boolean) => Vector3) {
      const data = new VertexData();
      const positions: number[] = [], uvs: number[] = [], indices: number[] = [], normals: number[] = [];
      const hem: Vector3[] = [], rim: Vector3[] = [];
      for (let i = 0; i <= 10; i++) {
        const a = edge(i / 10, false), b = edge(i / 10, true);
        hem.push(a); rim.push(b);
        positions.push(a.x, a.y, a.z, b.x, b.y, b.z);
        uvs.push(i * .06, a.y, i * .06, b.y);
        const n = 2 * i;
        if (i < 10) indices.push(n, n + 1, n + 2, n + 1, n + 3, n + 2);
      }
      VertexData.ComputeNormals(positions, indices, normals);
      Object.assign(data, { positions, indices, normals, uvs });
      const mesh = new Mesh('patio.slings', scene);
      data.applyToMesh(mesh);
      tint(kit.add(mesh, wicker), cane);
      tube(rim, .013, binding);
      tube(hem, .009, binding);
    }
    const rake = (height: number) => -.29 - .05 * (height - .17) / (.94 - .17);
    for (const side of [-1, 1]) {
      panel((t, top) => {
        const bow = 4 * t * (1 - t);
        const height = top ? .71 - .055 * bow : .17 + .055 * bow;
        return at(side * (.3 - .016 * bow), height, .29 + t * (rake(height) - .29));
      });
      for (const end of [-1, 1]) {
        const foot = at(.3 * side, 0, .29 * end);
        const rail = end < 0
          ? [foot, at(.3 * side, .17, -.29), at(.3 * side, .94, rake(.94))]
          : [foot, at(.3 * side, .71, .29)];
        tube(rail, .015, binding);
        contact(foot.x, floor, foot.z, .19, .19);
      }
    }
    panel((t, top) => {
      const bow = 4 * t * (1 - t);
      const height = top ? .94 - .024 * bow : .17 + .055 * bow;
      return at(.6 * t - .3, height, rake(height) - .04 * bow);
    });
    const seat = easedBox(scene, [.59, .067, .6], [x, floor + .436, z], .027);
    seat.rotation.y = yaw;
    tint(kit.add(seat, wicker), '#53443d');
    contact(x, floor, z, 1.22, .92);
  }
  chair(1.35, 2.06, .15);
  chair(.52, 2.78, 1.47);
  chair(1.28, 3.535, 2.98);
  const tx = 1.45, tz = 2.797;
  for (const side of [-1, 1]) for (const end of [-1, 1]) {
    part([.045, .45, .045], [tx + side * .34, floor + .225, tz + end * .25], binding);
  }
  for (const h of [.15, .46]) {
    tint(kit.add(easedBox(scene, [.77, .062, .59], [tx, floor + h, tz], .017), wicker), cane);
  }
  kit.box([.79, .014, .61], [tx, floor + .5, tz], clear, 'world', 1, false);
  contact(tx, floor, tz, 1.46, 1.23);
  const bottle = (y: number, h: number, upper: number, lower: number, color: string) =>
    tint(kit.cylinder(h, upper, lower, [tx + .17, floor + y, tz - .07], frame, 'world', 14), color);
  bottle(.608, .202, .077, .083, '#19a8bb');
  bottle(.721, .024, .046, .077, '#77ced0');
  bottle(.748, .03, .05, .05, iron);

  // Ballasted junior hoop facing the house, clear of the route to the gate.
  const ball = tint(kit.sphere([.218, .218, .218], [6.42, .109, 2.94], frame, 'world', 10), '#345493');
  for (const angle of [-.57, .57]) {
    const seam = MeshBuilder.CreateTorus('patio.ball-seam', { diameter: .217, thickness: .009, tessellation: 15 }, scene);
    seam.position.copyFrom(ball.position);
    seam.rotation.set(angle, .31, -.4);
    tint(kit.add(seam, frame), angle > 0 ? '#faf8eb' : '#ef3b43');
  }
  contact(ball.position.x, 0, ball.position.z, .43, .43);
  const pole = 7.25, z = 2.35, board = pole - .18, hoop = board - .26;
  const point = (x: number, y: number, offset = 0) => new Vector3(x, y, z + offset);
  contact(pole + .21, 0, z, 1.78, 1.19);
  part([.85, .142, .56], [pole + .21, .075, z], iron, .052);
  part([.46, .058, .44], [pole + .3, .15, z], '#424346', .027);
  tint(kit.cylinder(1.42, .066, .078, [pole, .85, z], frame), iron);
  tint(kit.cylinder(.67, .057, .057, [pole, 1.863, z], frame), '#56585a');
  tint(kit.cylinder(.083, .082, .082, [pole, 1.53, z], frame), iron);
  for (const side of [-1, 1]) {
    tube([point(pole + .49, .16, .18 * side), point(pole, .78)], .014, iron);
    tube([point(pole, 2.14), point(board, 2.32, side * .31)], .017, iron);
    part([.05, .68, .043], [board, 2.115, z + side * .494]);
    part([.012, .32, .033], [board - .02, 2.03, z + side * .194], red);
    part([.05, .043, 1.02], [board, 2.115 + side * .327, z]);
    part([.012, .034, .42], [board - .02, 2.03 + side * .16, z], red);
  }
  kit.box([.018, .63, .95], [board, 2.115, z], clear, 'world', 1, false);
  part([.31, .066, .139], [board + .051, 1.84, z], red);
  const rim = MeshBuilder.CreateTorus('patio.rim', { diameter: .398, thickness: .024, tessellation: 26 }, scene);
  rim.position.set(hoop, 1.872, z);
  tint(kit.add(rim, frame), red);
  // Two families of diagonal cords meet at matching knots as the net narrows.
  for (let i = 0; i < 12; i++) for (const direction of [-1, 1]) {
    const strand = [.198, .174, .136, .106, .097, .106].map((r, row) => {
      const a = (i + row * direction * .5) * Math.PI / 6;
      return point(hoop + r * Math.cos(a), 1.868 - row * .074, r * Math.sin(a));
    });
    tube(strand.slice(0, 5), .0045, '#fff3db', 4);
    tube(strand.slice(4), .0045, '#b62d37', 4);
  }
}
