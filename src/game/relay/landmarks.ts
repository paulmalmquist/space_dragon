import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import type { Scene } from '@babylonjs/core/scene';
import { createKit, glowMaterial, softDotTexture, spriteMaterial } from '../world/kit';

const TAU = 2 * Math.PI;
type Point = [number, number, number];

function metal(scene: Scene, name: string, tint: string, polish: number) {
  const material = new StandardMaterial('relay.' + name, scene);
  material.diffuseColor = Color3.FromHexString(tint);
  material.specularColor = new Color3(polish, polish, polish);
  material.specularPower = 48;
  return material;
}

/** An open collar reads as a piece of equipment even when viewed straight on. */
function collar(scene: Scene, name: string, radius: number, thickness: number, from: number, to: number) {
  const segments = Math.max(5, Math.ceil((to - from) * 6));
  const path = Array.from({ length: segments + 1 }, (_, index) => {
    const a = from + (to - from) * index / segments;
    return new Vector3(radius * Math.cos(a), radius * Math.sin(a), 0);
  });
  return MeshBuilder.CreateTube(name, { path, radius: thickness, tessellation: 6, cap: Mesh.CAP_ALL }, scene);
}

function dress(mesh: Mesh, material: StandardMaterial, caster = false) {
  mesh.material = material;
  mesh.isPickable = false;
  mesh.receiveShadows = true;
  if (caster) mesh.metadata = { caster: true };
  return mesh;
}

function signMaterial(scene: Scene) {
  const texture = new DynamicTexture('relay.facade.sign', { width: 1024, height: 160 }, scene, true);
  const ctx = texture.getContext();
  ctx.fillStyle = '#172e32'; ctx.fillRect(0, 0, 1024, 160);
  ctx.fillStyle = '#f49f4f'; ctx.fillRect(0, 0, 12, 160);
  for (let index = 0; index < 11; index++) {
    ctx.fillRect(36 + index * 11, 78 - 42 * Math.abs(Math.sin(index * 0.95)), 5, 10 + 74 * Math.abs(Math.sin(index * 0.95)));
  }
  ctx.fillStyle = '#fff0cf'; ctx.font = 'bold 84px sans-serif'; ctx.fillText('RELAY ARRAY', 198, 106);
  ctx.fillStyle = '#88dfd8'; ctx.font = 'bold 26px monospace'; ctx.fillText('FIELD STATION', 201, 141);
  ctx.fillStyle = '#f49f4f'; ctx.font = 'bold 72px monospace'; ctx.fillText('03', 895, 108);
  texture.update();
  const material = metal(scene, 'facade.ink', '#ffffff', 0.05);
  material.diffuseTexture = texture;
  material.emissiveColor = new Color3(0.07, 0.075, 0.07);
  material.backFaceCulling = false;
  return material;
}

/** A cut cluster of three pitched crystal reeds, with independent light and dark facets. */
function crystal(scene: Scene, name: string, material: StandardMaterial) {
  const positions: number[] = [], indices: number[] = [], normals: number[] = [], colors: number[] = [];
  const tones = ['#ffeab3', '#ffbd4a', '#e66e1d', '#ffda70', '#ffefc1'];
  function face(a: Point, b: Point, c: Point, tint: string) {
    const offset = positions.length / 3;
    positions.push(...a, ...b, ...c); indices.push(offset, offset + 1, offset + 2);
    const color = Color3.FromHexString(tint);
    for (let i = 0; i < 3; i++) colors.push(color.r, color.g, color.b, 1);
  }
  for (const [x, bottom, top, width] of [[-0.21, -0.42, 0.35, 0.145], [0.02, -0.60, 0.68, 0.19], [0.22, -0.32, 0.49, 0.12]]) {
    const tip: Point = [x + 0.09, top, 0], heel: Point = [x - 0.05, bottom, 0];
    const rim: Point[] = [];
    for (let i = 0; i < 5; i++) rim.push([x + width * Math.cos(i * TAU / 5), bottom * 0.15, width * Math.sin(i * TAU / 5)]);
    for (let i = 0; i < rim.length; i++) {
      const next = (i + 1) % rim.length;
      face(tip, rim[i], rim[next], tones[i]);
      face(heel, rim[next], rim[i], tones[(i + 2) % tones.length]);
    }
  }
  const mesh = new Mesh(name, scene);
  VertexData.ComputeNormals(positions, indices, normals);
  const data = new VertexData();
  data.positions = positions; data.indices = indices; data.normals = normals; data.colors = colors;
  data.applyToMesh(mesh);
  return dress(mesh, material);
}

/** Transparent, tapered shaft fading out vertically. Vertex alpha avoids a hard upper edge. */
function lightColumn(scene: Scene, material: StandardMaterial) {
  const p: number[] = [], indices: number[] = [], colors: number[] = [];
  const sections = [[0, 0.45, 0], [1.6, 0.38, 0.82], [14, 0.24, 0.45], [38, 0.53, 0]];
  for (const [height, radius, alpha] of sections) {
    for (let i = 0; i < 14; i++) {
      const angle = i * TAU / 14;
      p.push(radius * Math.cos(angle), height, radius * Math.sin(angle));
      colors.push(1, 1, 1, alpha);
    }
  }
  for (let level = 0; level < sections.length - 1; level++) {
    for (let i = 0; i < 14; i++) {
      const a = level * 14 + i, b = level * 14 + (i + 1) % 14;
      indices.push(a, b, b + 14, a, b + 14, a + 14);
    }
  }
  const data = new VertexData(), normals: number[] = [];
  VertexData.ComputeNormals(p, indices, normals);
  data.positions = p; data.indices = indices; data.colors = colors; data.normals = normals;
  const mesh = new Mesh('relay.signal.column', scene);
  data.applyToMesh(mesh); mesh.hasVertexAlpha = true;
  mesh.position.set(0, 6.12, 80);
  return dress(mesh, material);
}

export function buildLandmarks(scene: Scene): (seconds: number, mask: number, won: boolean) => void {
  const kit = createKit(scene);
  const concrete = metal(scene, 'ceramic', '#decfb0', 0.12);
  const plate = metal(scene, 'petrol', '#315659', 0.35);
  const shade = metal(scene, 'inset', '#1c3037', 0.30);
  const rim = metal(scene, 'titanium', '#98a6a0', 0.58);
  const copper = metal(scene, 'copper', '#cd773c', 0.55);
  const teal = glowMaterial(scene, 'relay.teal', '#66f7ec', 1.22);
  const amber = glowMaterial(scene, 'relay.amber', '#ffb746', 1.25);
  const shardMaterial = metal(scene, 'crystal', '#fff0b5', 0.75);
  shardMaterial.emissiveColor = new Color3(0.22, 0.12, 0.025);
  shardMaterial.backFaceCulling = false;
  const dot = softDotTexture(scene, 'relay.halo', [255, 167, 44]);
  const shimmer = spriteMaterial(scene, 'relay.shimmer', dot, 0.8);

  function box(size: Point, center: Point, material: StandardMaterial, casts = true) {
    return kit.box(size, center, material, 'world', 2, casts);
  }
  function strut(a: Point, b: Point, width: number, depth: number, material: StandardMaterial, casts = true) {
    // All struts lie in transverse (XY) planes.
    const dx = b[0] - a[0], dy = b[1] - a[1];
    const beam = box([width, Math.hypot(dx, dy), depth], [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, a[2]], material, casts);
    beam.rotation.z = -Math.atan2(dx, dy);
  }
  function disk(radius: number, height: number, pos: Point, material: StandardMaterial) {
    return kit.cylinder(height, radius * 2, radius * 2, pos, material, 'world', 48, false);
  }
  function ring(name: string, diameter: number, thickness: number, material: StandardMaterial) {
    return dress(MeshBuilder.CreateTorus(name, { diameter, thickness, tessellation: 40 }, scene), material);
  }

  // A recessed full-width climbing facade sits immediately behind the simulation's wall plane.
  box([14, 5.78, 13], [0, 2.89, 79.5], concrete);
  box([14, 0.22, 13], [0, 5.89, 79.5], plate);
  box([13.98, 0.34, 0.13], [0, 0.24, 73], shade);
  for (let bay = -3; bay <= 3; bay++) {
    const x = bay * 1.88;
    box([1.68, 4.7, 0.11], [x, 2.73, 72.99], plate);
    box([1.43, 3.91, 0.08], [x, 2.71, 72.905], shade);
    for (let level = 0; level < 7; level++) {
      const y = 1.05 + level * 0.55;
      const gripX = x + (level % 2 === 0 ? -0.14 : 0.14);
      box([0.93, 0.10, 0.14], [gripX, y, 72.83], rim, false);
      box([0.21, 0.05, 0.025], [gripX - 0.28, y, 72.75], copper, false);
    }
    box([0.09, 5.00, 0.11], [x + 0.87, 2.76, 72.93], rim, false);
    if (bay % 2 === 0) {
      for (const y of [1.52, 3.72]) {
        strut([x - 0.46, y - 0.18, 72.72], [x, y + 0.13, 72.72], 0.09, 0.025, teal, false);
        strut([x, y + 0.13, 72.72], [x + 0.46, y - 0.18, 72.72], 0.09, 0.025, teal, false);
      }
    }
  }
  box([13.98, 0.24, 0.14], [0, 5.68, 72.99], rim);
  for (const x of [-5.72, -3.86, 3.86, 5.72]) box([1.44, 0.095, 0.045], [x, 5.70, 72.89], teal, false);
  const sign = MeshBuilder.CreatePlane('relay.station.sign', {width: 5.0, height: 0.78}, scene);
  sign.position.set(0, 5.40, 72.76);
  dress(sign, signMaterial(scene));
  for (const side of [-1, 1]) {
    for (let i = 0; i < 5; i++) {
      const z = 74.45 + 2.5 * i;
      box([0.12, 4.3, 1.9], [side * 7.01, 2.8, z], plate);
      for (let j = 0; j < 5; j++) box([0.15, 0.12, 1.5], [side * 7.1, 1.68 + j * 0.41, z], shade, false);
    }
    box([0.19, 0.54, 9.0], [side * 6.76, 6.30, 80.4], concrete);
    box([0.32, 0.11, 9.1], [side * 6.76, 6.59, 80.4], copper);
    // Paired tuning-fork pylons hold a segmented celestial instrument clear of the pad.
    const x = side * 5.8;
    box([1.59, 0.44, 2.3], [x, 6.22, 82.5], shade);
    strut([x, 6.42, 82.5], [side * 5.28, 12.05, 82.5], 0.72, 1.05, plate);
    strut([side * 5.28, 12.05, 82.5], [side * 2.92, 16.7, 82.5], 0.64, 0.84, concrete);
    strut([side * 5.36, 12.00, 81.93], [side * 2.99, 16.66, 81.93], 0.16, 0.10, copper);
    strut([side * 5.24, 11.95, 81.87], [side * 3.67, 15.04, 81.87], 0.065, 0.05, teal, false);
    for (let i = 0; i < 3; i++) box([0.88, 0.12, 1.14], [x - side * (0.14 + i * 0.05), 8.18 + 0.54 * i, 82.5], rim);
  }
  for (let i = 0; i < 4; i++) {
    const arc = collar(scene, 'relay.crown.armour', 4.16, 0.18, i * TAU / 4 + 0.09, (i + 1) * TAU / 4 - 0.09);
    arc.position.set(0, 14.1, 82.5); kit.add(arc, copper);
    const light = collar(scene, 'relay.crown.edge', 3.98, 0.065, i * TAU / 4 + 0.18, (i + 1) * TAU / 4 - 0.18);
    light.position.set(0, 14.1, 82.25); kit.add(light, teal, 'world', false);
  }
  disk(3.25, 0.06, [0, 6.03, 80], rim);
  disk(3.04, 0.055, [0, 6.075, 80], shade);
  disk(2.41, 0.045, [0, 6.11, 80], plate);
  const deckLight = ring('relay.pad.rim', 5.56, 0.095, amber);
  deckLight.position.set(0, 6.124, 80); kit.add(deckLight, amber, 'world', false);
  for (let i = 0; i < 32; i++) {
    const a = i * TAU / 32;
    const mark = box([0.065, 0.023, i % 4 === 0 ? 0.40 : 0.16], [2.66 * Math.sin(a), 6.132, 80 + 2.66 * Math.cos(a)], i % 4 === 0 ? amber : rim, false);
    mark.rotation.y = a;
  }
  const crown = new TransformNode('relay.crown.resonator', scene);
  crown.position.set(0, 14.12, 82.5);
  const orbits = [ring('relay.crown.orbit.a', 5.15, 0.16, rim), ring('relay.crown.orbit.b', 4.42, 0.12, amber)];
  for (const orbit of orbits) orbit.parent = crown;
  const heart = crystal(scene, 'relay.crown.heart', shardMaterial);
  heart.parent = crown; heart.scaling.setAll(2.05);
  const shaftMaterial = glowMaterial(scene, 'relay.signal.haze', '#9fffe6', 1, {alpha: 0.42, additive: true});
  const shaft = lightColumn(scene, shaftMaterial);

  // Port hardware faces the approaching player. Its illuminated center is exactly the tether endpoint.
  for (const z of [19, 51]) {
    box([2.08, 0.20, 1.0], [0, 10.57, z], shade);
    for (const side of [-1, 1]) {
      strut([side * 0.83, 10.50, z], [side * 0.49, 9.96, z], 0.20, 0.44, copper);
      box([0.64, 0.065, 0.11], [side * 1.09, 10.42, z - 0.31], teal, false);
    }
    const mount = kit.cylinder(0.32, 0.81, 0.81, [0, 10, z], shade, 'world', 16);
    mount.rotation.x = Math.PI / 2;
    const loop = ring('relay.tether.socket', 0.98, 0.13, teal);
    loop.rotation.x = Math.PI / 2; loop.position.set(0, 10, z - 0.19); kit.add(loop, teal, 'world', false);
    const pin = kit.sphere([0.39, 0.39, 0.39], [0, 10, z], teal, 'world', 8, false); pin.scaling.z = 1.2;
    for (const side of [-1, 1]) {
      const tip = collar(scene, 'relay.tether.bracket', 0.81, 0.057, (side > 0 ? 0 : Math.PI) - 0.53, (side > 0 ? 0 : Math.PI) + 0.53);
      tip.position.set(0, 10, z - 0.22); kit.add(tip, teal, 'world', false);
    }
  }
  for (const shadowCaster of kit.finish().casters) shadowCaster.metadata = { caster: true };

  const pickups = ([[0, 10], [-3, 34], [3, 62]] as const).map(([x, z], index) => {
    const node = new TransformNode('relay.note.' + index, scene);
    node.position.set(x, 1.3, z);
    const reed = crystal(scene, 'relay.note.reeds', shardMaterial); reed.parent = node;
    const arc = collar(scene, 'relay.note.halo', 0.69, 0.046, -1.05, 3.96);
    dress(arc, amber); arc.parent = node;
    const ground = dress(MeshBuilder.CreateGround('relay.note.shimmer', {width: 2.6, height: 2.6}, scene), shimmer);
    ground.position.set(x, 0.105, z);
    return {node, reed, arc, ground, collectedAt: -Infinity};
  });
  const pulses = Array.from({length: 3}, (_, index) => {
    const pulse = ring('relay.wave.' + index, 3.7, 0.095, teal);
    pulse.position.set(0, 6.15, 80); pulse.setEnabled(false);
    return pulse;
  });
  let previousMask: number | undefined, previousTime = -Infinity, victoryAt = -Infinity, wasWon = false;

  return (seconds, mask, won) => {
    const reset = seconds < previousTime;
    for (const [i, pickup] of pickups.entries()) {
      const collected = (mask & (1 << i)) !== 0;
      if (reset || !collected) pickup.collectedAt = -Infinity;
      else if (previousMask !== undefined && (previousMask & (1 << i)) === 0) pickup.collectedAt = seconds;
      const age = seconds - pickup.collectedAt;
      const visible = !collected || age < 0.55;
      pickup.node.setEnabled(visible);
      pickup.ground.setEnabled(visible);
      if (!visible) continue;
      const t = collected ? Math.min(1, age / 0.55) : 0;
      pickup.node.position.y = 1.3 + 0.11 * Math.sin(seconds * 2.55 + i) + 1.5 * t;
      pickup.node.scaling.setAll(1 - t * t);
      pickup.reed.rotation.y = seconds * 1.45 + i + t * 5;
      pickup.arc.rotation.set(0.2 + Math.sin(seconds * 1.6 + i) * 0.13, 0.58 * Math.sin(seconds + i), 0.34 + seconds * 0.70 + t * 4);
      pickup.ground.scaling.setAll(0.93 + 0.07 * Math.sin(seconds * 2.55 + i) + t * 0.9);
      pickup.ground.visibility = 0.65 * (1 - t);
    }
    if (won && (!wasWon || reset)) victoryAt = seconds;
    if (!won) victoryAt = -Infinity;
    let charge = 0;
    for (let i = 0; i < 3; i++) if ((mask & (1 << i)) !== 0) charge++;
    const surge = won ? Math.max(0, 1 - (seconds - victoryAt) / 1.4) : 0;
    const phase = seconds * 0.47;
    orbits[0].rotation.set(0.87 + 0.24 * Math.sin(phase), phase, 0.51);
    orbits[1].rotation.set(1.30, -phase * 1.3, 0.76 + 0.24 * Math.cos(phase));
    heart.rotation.y = phase * 1.9; heart.position.y = 0.17 * Math.sin(phase * 2.4);
    heart.scaling.setAll(1.55 + charge * 0.22 + surge * 0.5);
    const beamWidth = 0.55 + 0.24 * charge + (won ? 0.15 : 0) + surge * 0.9 + 0.07 * Math.sin(seconds * 2.1);
    shaft.scaling.x = shaft.scaling.z = beamWidth;
    shaftMaterial.alpha = 0.16 + charge * 0.032 + surge * 0.14;
    for (let i = 0; i < pulses.length; i++) {
      const pulse = pulses[i];
      const age = seconds - victoryAt - i * 0.22;
      const visible = won && age >= 0 && age < 1.6;
      pulse.setEnabled(visible);
      if (visible) {
        pulse.position.y = 6.15 + age * (2.2 + i * 1.45);
        pulse.scaling.setAll(0.25 + age * 3.4);
        pulse.visibility = 1 - (age / 1.6) ** 2;
      }
    }
    previousMask = mask; previousTime = seconds; wasWon = won;
  };
}
