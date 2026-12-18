import { Color3 } from '@babylonjs/core/Maths/math';
import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import type { Mesh } from '@babylonjs/core/Meshes/mesh';
import type { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import type { Scene } from '@babylonjs/core/scene';
import { createKit } from './kit';
import type { Kit } from './kit';
import { HOME_FLOOR as F } from '../traversal/home-block';
import type { FenceSpec } from '../traversal/home-block';

type Point = [number, number, number];
type Paint = (name: string, color: string, emissive?: string, roughness?: number, metallic?: number) => PBRMaterial;

// A separate batch per wall lets a high camera hide only what it looks through.
// Vertex tints keep the books, hardware, rails and trim in one draw per wall.
function detailBatch(scene: Scene, paint: PBRMaterial) {
  const kit = createKit(scene);
  function tint(mesh: Mesh, hex: string) {
    const c = Color3.FromHexString(hex).toLinearSpace();
    const colors = new Float32Array(mesh.getTotalVertices() * 4);
    for (let i = 0; i < colors.length; i += 4) {
      colors[i] = c.r; colors[i + 1] = c.g; colors[i + 2] = c.b; colors[i + 3] = 1;
    }
    mesh.setVerticesData(VertexBuffer.ColorKind, colors);
    return mesh;
  }
  return {
    box: (size: Point, at: Point, color: string) => tint(kit.box(size, at, paint), color),
    round: (size: Point, at: Point, color: string) => tint(kit.sphere(size, at, paint, 'world', 5), color),
    cushion(size: Point, at: Point, color: string) {
      const mesh = kit.sphere([2, 2, 2], at, paint, 'world', 10);
      // Soft square upholstery. Warp the unit sphere and its normals separately.
      const pos = mesh.getVerticesData(VertexBuffer.PositionKind)!;
      const normal = mesh.getVerticesData(VertexBuffer.NormalKind)!;
      for (let i = 0; i < pos.length; i++) {
        const radius = size[i % 3] / 2, t = pos[i];
        pos[i] = Math.sign(t) * Math.pow(Math.abs(t), 0.42) * radius;
        normal[i] = Math.sign(t) * Math.pow(Math.abs(t), 1.58) / radius;
      }
      for (let i = 0; i < normal.length; i += 3) {
        const distance = Math.hypot(normal[i], normal[i + 1], normal[i + 2]);
        for (let j = 0; j < 3; j++) normal[i + j] /= distance;
      }
      mesh.setVerticesData(VertexBuffer.PositionKind, pos);
      mesh.setVerticesData(VertexBuffer.NormalKind, normal);
      return tint(mesh, color);
    },
    cylinder: (height: number, top: number, base: number, at: Point, color: string) =>
      tint(kit.cylinder(height, top, base, at, paint, 'world', 14), color),
    finish() { return kit.finish().merged.world[0]; },
  };
}

const ivory = '#f0e6ce', amber = '#c99054', walnut = '#794930', iron = '#252b33', navy = '#293f54';
const books = ['#745468', '#dbb072', '#6a978d', '#ebd1a3', '#b9694a', '#596b7c'];

function sprig(batch: ReturnType<typeof detailBatch>, at: Point, scale: number) {
  const [x, y, z] = at;
  batch.cylinder(0.2 * scale, 0.24 * scale, 0.17 * scale, [x, y + 0.10 * scale, z], ivory);
  batch.cylinder(0.01 * scale, 0.21 * scale, 0.21 * scale, [x, y + 0.2 * scale, z], walnut);
  for (let i = 0; i < 9; i++) {
    const a = i * 2.4;
    const radius = (0.06 + 0.013 * i) * scale;
    const leaf = batch.round([0.09 * scale, 0.39 * scale, 0.036 * scale],
      [x + Math.cos(a) * radius, y + scale * (0.4 - i * 0.011), z + Math.sin(a) * radius], i % 2 ? '#58804f' : '#70944f');
    leaf.rotation.z = -0.3 - i * 0.1;
    leaf.rotation.y = -a;
  }
}

/** A luminous, readable instrument face with no text or per-frame canvas uploads. */
function distressDisplay(scene: Scene) {
  const texture = new DynamicTexture('home.sos', { width: 512, height: 288 }, scene, true);
  const ctx = texture.getContext() as unknown as CanvasRenderingContext2D;
  const gradient = ctx.createRadialGradient(256, 144, 8, 256, 144, 310);
  gradient.addColorStop(0, '#135878'); gradient.addColorStop(1, '#041125');
  ctx.fillStyle = gradient; ctx.fillRect(0, 0, 512, 288);
  ctx.strokeStyle = '#255270'; ctx.lineWidth = 1;
  ctx.beginPath();
  for (let i = 0; i < 512; i += 24) { ctx.moveTo(i, 0); ctx.lineTo(i, 288); ctx.moveTo(0, i); ctx.lineTo(512, i); }
  ctx.stroke();
  for (let r = 43; r < 140; r += 22) {
    ctx.lineWidth = r === 87 ? 3 : 1;
    ctx.strokeStyle = r === 87 ? '#6de4ef' : '#36839d';
    ctx.beginPath(); ctx.arc(256, 143, r, 0, 2 * Math.PI); ctx.stroke();
  }
  ctx.fillStyle = '#87e9fa';
  // A nine-part Morse pulse, visible even before audio starts.
  const widths = [8, 8, 8, 25, 25, 25, 8, 8, 8];
  let x = 256 - (123 + 8 * 8 + 2 * 10) / 2;
  widths.forEach((w, i) => {
    ctx.fillStyle = w > 8 ? '#ffc877' : '#bdfaff';
    ctx.fillRect(x, 257, w, 7);
    x += w + 8 + (i === 2 || i === 5 ? 10 : 0);
  });
  ctx.lineWidth = 4; ctx.strokeStyle = '#adfaff'; ctx.shadowBlur = 12; ctx.shadowColor = '#50f1ff';
  ctx.beginPath();
  for (let i = 0; i < 480; i += 2) {
    const u = i - 240;
    const signal = Math.sin(u * 0.17) * (3 + 74 * Math.exp(-((u / 31) ** 2)) + 19 * Math.exp(-(((u + 128) / 24) ** 2)));
    ctx.lineTo(i + 16, 144 - signal);
  }
  ctx.stroke();
  texture.update();
  const material = new StandardMaterial('block.screen', scene);
  material.disableLighting = true;
  material.diffuseColor = Color3.Black(); material.specularColor = Color3.Black();
  material.emissiveTexture = texture;
  const screen = MeshBuilder.CreatePlane('computer.signal-screen', { width: 1.5, height: 0.84 }, scene);
  screen.position.set(-4, F + 1.78, 1.303);
  screen.material = material; screen.isPickable = false;
  const launch = new DynamicTexture('home.launch', { width: 512, height: 288 }, scene, true);
  const feed = launch.getContext() as unknown as CanvasRenderingContext2D;
  const dusk = feed.createLinearGradient(0, 0, 0, 288);
  dusk.addColorStop(0, '#09152c'); dusk.addColorStop(0.63, '#395675'); dusk.addColorStop(0.97, '#fc9468');
  feed.fillStyle = dusk; feed.fillRect(0, 0, 512, 288);
  for (let i = 1; i <= 43; i++) {
    feed.fillStyle = '#e2f5ff';
    feed.fillRect((i * 71) % 512, (i * i * 41) % 160, i % 3 + 1, i % 3 + 1);
  }
  feed.fillStyle = '#0e2034';
  feed.fillRect(0, 249, 512, 39);
  feed.fillRect(176, 235, 157, 20);
  feed.fillRect(192, 53, 9, 186); feed.fillRect(214, 53, 6, 186);
  for (let i = 0; i < 8; i++) {
    feed.fillRect(192, 53 + i * 23, 28, 5);
    feed.save(); feed.translate(193, 55 + i * 23); feed.rotate(Math.PI / 4); feed.fillRect(0, 0, 31, 3); feed.restore();
  }
  feed.fillRect(216, 85, 42, 6); feed.fillRect(216, 151, 42, 6);
  feed.fillStyle = '#f7e8cf'; feed.fillRect(244, 76, 32, 141);
  feed.beginPath(); feed.moveTo(244, 77); feed.quadraticCurveTo(242, 44, 260, 26);
  feed.quadraticCurveTo(278, 44, 276, 77); feed.fill();
  feed.fillStyle = '#6e8192'; feed.fillRect(269, 77, 7, 140);
  feed.fillStyle = '#1b2f41'; feed.fillRect(244, 115, 32, 12); feed.fillRect(247, 217, 26, 19);
  feed.fillStyle = '#e78546'; feed.fillRect(244, 80, 32, 5);
  for (let i = 0; i < 2; i++) {
    feed.fillStyle = '#f0d9b6'; feed.fillRect(228 + i * 49, 136, 15, 86);
    feed.fillStyle = '#182f47'; feed.fillRect(228 + i * 49, 218, 15, 11);
  }
  feed.fillStyle = '#ff8252'; feed.beginPath(); feed.arc(26, 25, 7, 0, Math.PI * 2); feed.fill();
  feed.fillStyle = '#edf4fe'; feed.font = 'bold 14px sans-serif'; feed.fillText('LIVE', 43, 30);
  launch.update();
  material.emissiveTexture = launch;
  let live = false;
  let map: DynamicTexture | undefined;
  const townMap = () => {
    if (map) return map;
    map = new DynamicTexture('home.town-map', { width: 512, height: 288 }, scene, true);
    const c = map.getContext() as unknown as CanvasRenderingContext2D;
    c.fillStyle = '#0a2f3b'; c.fillRect(0, 0, 512, 288);
    c.strokeStyle = '#326575'; c.lineWidth = 3; c.beginPath();
    for (let i = -40; i < 580; i += 52) { c.moveTo(i, 0); c.lineTo(i - 41, 288); }
    for (let i = 0; i < 380; i += 33) { c.moveTo(0, i); c.lineTo(512, i - 46); }
    c.stroke();
    c.beginPath(); c.moveTo(512, 0);
    for (let i = 0; i < 294; i += 3) c.lineTo(428 + 22 * Math.sin(i * 0.049), i);
    c.lineTo(512, 288); c.fillStyle = '#08527d'; c.fill();
    const stops = [[97, 227], [175, 151], [264, 151], [345, 74], [407, 74]];
    c.strokeStyle = '#90f5ff'; c.lineWidth = 6; c.lineJoin = 'round'; c.beginPath();
    for (const [x, y] of stops) c.lineTo(x, y);
    c.stroke();
    stops.forEach(([x, y], i) => {
      c.strokeStyle = c.fillStyle = i === 0 || i === stops.length - 1 ? '#ffc34e' : '#90f5ff';
      c.lineWidth = 3; c.beginPath(); c.arc(x, y, 17, 0, Math.PI * 2); c.stroke();
      c.beginPath(); c.arc(x, y, 10, 0, Math.PI * 2); c.fill();
    });
    map.update();
    return map;
  };
  let online = false;
  const refresh = () => {
    const layer = online ? townMap() : live ? texture : launch;
    if (material.emissiveTexture !== layer) material.emissiveTexture = layer;
  };
  return {
    screen,
    setSignalActive(value: boolean) { if (live !== value) { live = value; refresh(); } },
    setMapActive(value: boolean) { if (online !== value) { online = value; refresh(); } },
    update(time: number, still: boolean) {
      const beat = still ? 0 : Math.max(0, Math.sin(time * 4.7)) ** 4;
      texture.level = live ? 1.1 + beat * 0.35 : 0.76;
    },
    dispose() { texture.dispose(); launch.dispose(); map?.dispose(); },
  };
}

/** Warm square tile, woven runner and baked contact beneath the two pieces of furniture. */
function tileFloor(scene: Scene, paint: Paint) {
  const tile = new DynamicTexture('home.stoneware', { width: 896, height: 768 }, scene, true);
  const ctx = tile.getContext() as unknown as CanvasRenderingContext2D;
  // The ground runs west to east in U and north to south in canvas Y.
  const colors = ['#b98a6b', '#be9575', '#bc8e70', '#b68664', '#b4886d'];
  ctx.fillStyle = '#76604d'; ctx.fillRect(0, 0, 896, 768);
  for (let row = 0; row < 12; row++) for (let col = 0; col < 14; col++) {
    ctx.fillStyle = colors[(col * 13 + row * 7 + col * row * 3) % colors.length];
    ctx.fillRect(col * 64 + 1, row * 64 + 1, 63, 63);
  }
  const shaded = (x: number, z: number, w: number, d: number, blur: number) => {
    ctx.save(); ctx.shadowBlur = blur; ctx.shadowColor = 'rgba(28,13,14,.90)';
    ctx.fillStyle = '#382421'; ctx.fillRect((x + 7.5) * 128, (3 - z) * 128, 128 * w, 128 * d); ctx.restore();
  };
  ctx.fillStyle = '#384c54'; ctx.fillRect(232, 330, 452, 207);
  for (const [inset, width] of [[6, 3], [13, 1], [22, 2]]) {
    ctx.strokeStyle = '#dfad72'; ctx.lineWidth = width;
    ctx.strokeRect(232 + inset, 330 + inset, 452 - 2 * inset, 207 - 2 * inset);
  }
  for (let i = 0; i < 6; i++) {
    ctx.fillStyle = i % 2 ? '#98634e' : '#987753';
    ctx.save(); ctx.translate(288 + i * 68, 433); ctx.rotate(Math.PI / 4);
    ctx.fillRect(-20, -20, 40, 40); ctx.fillStyle = '#40535a'; ctx.fillRect(-14, -14, 28, 28); ctx.restore();
  }
  shaded(-5.92, -1.31, 2.64, 0.98, 54);
  shaded(-5.18, 1.47, 0.41, 0.94, 40); shaded(-3.23, 1.47, 0.41, 0.94, 40);
  for (const [x, y, w, h] of [[0, 0, 10, 768], [0, 0, 896, 10], [0, 758, 896, 10], [886, 0, 10, 259], [886, 509, 10, 259]]) {
    ctx.save(); ctx.shadowBlur = 35; ctx.shadowColor = '#29181b'; ctx.fillStyle = '#35201b'; ctx.fillRect(x, y, w, h); ctx.restore();
  }
  tile.update();
  const finish = paint('home.tile', '#ffffff', undefined, 0.66);
  finish.albedoTexture = tile;
  const floor = MeshBuilder.CreateGround('home.tile', { width: 7, height: 6 }, scene);
  floor.position.set(-4, F + 0.003, 0); floor.isPickable = false;
  floor.receiveShadows = true; floor.material = finish; floor.freezeWorldMatrix();
  return tile;
}

/** Keep the walkable floor, sofa, computer and doorway inside their existing gameplay extents. */
export function furnishHome(scene: Scene, kit: Kit, paint: Paint, sofa: PBRMaterial, lamp: StandardMaterial) {
  const finish = paint('home.details', '#ffffff', undefined, 0.69);
  const screen = distressDisplay(scene);
  const tile = tileFloor(scene, paint);
  const desk = detailBatch(scene, finish);
  // Counter with open knee space, inset drawer fronts, brass pulls and keyboard.
  desk.box([2.60, 0.07, 1.10], [-4, F + 1.145, 1], '#c3956e');
  // Single baked surface to ground every small object without dynamic light passes.
  const worktop = new DynamicTexture('home.worktop', { width: 832, height: 352 }, scene, true);
  const grain = worktop.getContext() as unknown as CanvasRenderingContext2D;
  grain.fillStyle = '#cfaf8b'; grain.fillRect(0, 0, 832, 352);
  for (let y = 0; y < 352; y += 2) {
    grain.fillStyle = y % 3 ? 'rgba(63,30,22,.04)' : 'rgba(246,218,193,.14)';
    grain.fillRect(y * 71 % 83, y, 589 + y * 23 % 245, 1);
  }
  for (const [x, z, w, d] of [[-4.88, .78, .12, .118], [-3, 1.12, .245, .23], [-4, 1.36, .51, .214],
    [-4.09, .73, .712, .246], [-3.55, .78, .088, .135]]) {
    grain.save(); grain.shadowBlur = 16; grain.shadowColor = '#26150f'; grain.shadowOffsetX = 8; grain.shadowOffsetY = -6;
    grain.fillStyle = '#583921'; grain.beginPath();
    grain.roundRect((x + 5.30 - w / 2) * 320, (1.55 - z - d / 2) * 320, w * 320, d * 320, w > .32 ? 4 : 32);
    grain.fill(); grain.restore();
  }
  worktop.update();
  const wood = paint('home.worktop', '#ffffff', undefined, .59);
  wood.albedoTexture = worktop;
  const counter = MeshBuilder.CreateGround('home.counter', { width: 2.6, height: 1.1 }, scene);
  counter.position.set(-4, F + 1.182, 1); counter.isPickable = false;
  counter.material = wood; counter.receiveShadows = true; counter.freezeWorldMatrix();
  for (const x of [-4.99, -3.01]) {
    desk.box([0.57, 1.10, 1.04], [x, F + 0.56, 1], navy);
    for (let i = 0; i < 4; i++) {
      desk.box([0.51, 0.23, 0.04], [x, F + 0.17 + i * 0.26, 0.483], '#3b5867');
      desk.box([0.21, 0.016, 0.03], [x, F + 0.24 + i * 0.26, 0.457], amber);
    }
  }
  desk.box([1.61, 0.943, 0.082], [-4, F + 1.78, 1.35], iron);
  desk.box([0.10, 0.22, 0.12], [-4, F + 1.29, 1.41], iron);
  desk.box([0.43, 0.023, 0.21], [-4, F + 1.192, 1.36], iron);
  desk.box([0.71, 0.03, 0.24], [-4.09, F + 1.2, 0.73], iron);
  for (let row = 0; row < 4; row++) {
    for (let i = 0; i < 13; i++) desk.box([0.042, 0.016, 0.037], [-4.39 + i * 0.05, F + 1.22, 0.67 + row * 0.047], '#879298');
  }
  desk.round([0.09, 0.064, 0.16], [-3.55, F + 1.20, 0.78], iron);
  desk.cylinder(0.15, 0.125, 0.106, [-4.88, F + 1.255, 0.78], '#e7904a');
  desk.cylinder(0.008, 0.104, 0.104, [-4.88, F + 1.33, 0.78], walnut);
  for (let i = 0; i < 9; i++) {
    const t = Math.PI * (i / 8 - 0.5);
    desk.box([.015, .022, .016], [-4.937 - Math.cos(t) * .052, F + 1.257 + .051 * Math.sin(t), .78], '#e7904a')
      .rotation.z = -t;
  }
  sprig(desk, [-3, F + 1.18, 1.12], 1.33);
  const station = desk.finish();
  const lounge = detailBatch(scene, finish);
  kit.box([2.76, 0.37, 1.04], [-4.6, F + 0.28, -1.8], sofa, 'home-lower');
  kit.box([2.8, 0.75, 0.23], [-4.6, F + 0.64, -2.22], sofa, 'home-lower');
  for (const x of [-5.88, -3.32]) kit.box([0.22, 0.41, 1.04], [x, F + 0.58, -1.8], sofa, 'home-lower');
  for (const x of [-5.38, -4.6, -3.82]) {
    kit.box([0.755, 0.157, 0.78], [x, F + 0.543, -1.69], sofa, 'home-lower');
    kit.box([0.754, 0.53, 0.19], [x, F + 0.793, -2.02], sofa, 'home-lower').rotation.x = -0.19;
    lounge.box([0.7, 0.013, 0.013], [x, F + 0.56, -1.296], '#c8bdaa');
  }
  for (const [i, x] of [-5.52, -5.25, -3.68].entries()) {
    const pillow = lounge.cushion([0.427, 0.43, 0.202], [x, F + 0.808, i === 1 ? -1.686 : -1.823], ['#cb8048', '#7c4d69', '#4b888b'][i]);
    pillow.rotation.set(-0.22, 0.06, i === 1 ? 0.35 : -0.21);
  }
  lounge.finish();

  // Each wall remains on the far side of the viewer, including in the roof-off view.
  const north = detailBatch(scene, finish);
  const west = detailBatch(scene, finish);
  const south = detailBatch(scene, finish);
  const east = detailBatch(scene, finish);
  const plaster = '#a8a8a0';
  for (const [side, sign] of [[north, 1], [south, -1]] as const) {
    side.box([6.8, 2.15, 0.045], [-4, F + 1.27, sign * 2.90], plaster);
    side.box([6.8, 0.095, 0.075], [-4, F + 2.32, sign * 2.85], ivory);
    side.box([6.8, 0.14, 0.067], [-4, F + 0.074, sign * 2.87], ivory);
  }
  // Recessed bookcases and a shaded window behind the workstation.
  north.box([2.31, 1.83, 0.075], [-4, 1.53, 2.817], ivory);
  north.box([2.12, 1.675, 0.049], [-4, 1.53, 2.764], '#65829d');
  for (let i = 0; i < 17; i++) north.box([2.107, 0.079, 0.035], [-4, 0.75 + i * 0.098, 2.717], '#c1c7bd').rotation.x = -0.41;
  for (const x of [-6.05, -1.95]) {
    north.box([1.389, 2.23, 0.047], [x, F + 1.121, 2.846], '#4a4a47');
    north.box([1.38, 0.74, 0.22], [x, F + 0.37, 2.751], ivory);
    for (const dx of [-0.68, 0.68]) north.box([0.063, 2.27, 0.22], [x + dx, F + 1.135, 2.75], ivory);
    for (let i = 0; i < 4; i++) north.box([1.327, 0.052, 0.245], [x, F + 0.75 + i * 0.5, 2.732], ivory);
    for (let i = 0; i < 3; i++) {
      for (let b = 0; b < 7; b++) {
        const h = 0.21 + (b * 3 + i * 5) % 8 * 0.026;
        const mid = x + (i === 1 ? 0.127 : -0.572) + b * 0.075;
        north.box([0.072, h, 0.162], [mid, F + 0.777 + i * 0.5 + h / 2, 2.708], books[(b + i) % books.length]);
      }
    }
    sprig(north, [x + 0.337, F + 0.777, 2.682], 0.757);
    north.round([0.24, 0.24, 0.185], [x - 0.366, F + 1.408, 2.71], amber);
    north.cylinder(0.23, 0.09, 0.179, [x + 0.284, F + 1.893, 2.707], '#8aaba8');
  }
  // The stair run is a shallow relief behind the couch, never an extra traversal path.
  south.box([3.74, 0.66, 0.12], [-4.79, 0.495, -2.807], '#d5cec2');
  for (let i = 0; i < 13; i++) {
    const x = -6.5 + i * 0.292, h = 0.737 + i * 0.114;
    south.box([0.292, h, 0.32], [x, h / 2 + F, -2.705], '#c2b8a9');
    south.box([0.30, 0.047, 0.382], [x, F + h, -2.706], walnut);
    for (const dx of [-0.07, 0.07]) {
      const railHeight = Math.min(0.762 + dx * 0.39, 2.36 - h);
      south.cylinder(railHeight, 0.022, 0.022, [x + dx, F + h + railHeight / 2, -2.54], iron);
    }
  }
  south.box([2.52, 0.073, 0.093], [-5.48, F + 1.901, -2.54], walnut).rotation.z = Math.atan2(0.114, 0.292);
  south.box([0.095, 1.43, 0.11], [-6.664, F + 0.715, -2.543], walnut);
  south.box([1.534, 1.128, 0.085], [-1.79, 1.58, -2.764], walnut);
  south.box([1.476, 1.074, 0.04], [-1.79, 1.58, -2.699], ivory);
  south.box([1.333, 0.905, 0.028], [-1.79, 1.58, -2.663], '#355564');
  south.cylinder(.013, .362, .362, [-1.983, 1.701, -2.636], '#f9ac64').rotation.x = Math.PI / 2;
  for (let i = 0; i < 9; i++) {
    south.box([1.322, .038, .013], [-1.79, 1.158 + .046 * i, -2.619], i % 3 ? '#679392' : '#d5a66d');
  }
  west.box([0.043, 2.373, 5.87], [-7.392, 1.333, 0], plaster);
  west.box([0.065, 0.14, 5.83], [-7.35, F + 0.07, 0], ivory);
  west.box([0.092, 0.091, 5.83], [-7.347, F + 2.31, 0], ivory);
  for (let i = 0; i < 3; i++) {
    const z = -1.2 + i * 1.2;
    west.box([0.036, 1.2, 0.824], [-7.347, 1.523, z], walnut);
    west.box([0.015, 1.122, 0.746], [-7.317, 1.523, z], ivory);
    west.box([0.009, 0.925, 0.571], [-7.305, 1.523, z], ['#44757c', '#ad705a', '#626d88'][i]);
    west.cylinder(0.014, 0.293, 0.293, [-7.289, 1.697, z], '#f2c176').rotation.z = Math.PI / 2;
  }
  // Two posts frame the sliding doors. A slender groove marks the actual step.
  for (const sign of [-1, 1]) {
    east.box([0.205, 0.524, 1.91], [-0.5, 2.281, sign * 1.961], plaster);
    for (const z of [1.127, 2.766]) east.box([0.205, 2.202, 0.178], [-0.50, 1.415, sign * z], plaster);
    east.box([0.285, 2.288, 0.087], [-0.5, 1.283, sign * 1.042], ivory);
    east.box([0.263, 0.107, 1.55], [-0.5, 0.832, sign * 1.943], ivory);
    east.box([0.23, 1.287, 0.043], [-0.5, 1.416, sign * 1.943], ivory);
    for (let i = 0; i < 11; i++) east.box([0.274, 0.033, 1.457], [-0.5, 2.343 - i * 0.047, sign * 1.943], '#b3b2a8');
    east.box([0.30, 0.152, 1.6], [-0.5, 0.248, sign * 1.943], ivory);
    east.box([0.32, 0.267, 0.037], [-0.5, 1.205, sign * 1.15], iron);
  }
  east.box([0.285, 0.12, 2.22], [-0.5, 2.48, 0], ivory);
  for (const dx of [-0.091, 0.033]) kit.box([0.017, 0.013, 1.89], [-0.501 + dx, F + 0.014, 0], finish, 'home-lower', 2, false);
  const back = north.finish(), stairs = south.finish(), side = west.finish(), entry = east.finish();

  const porch = detailBatch(scene, finish);
  // Shallow soffit and folding shade. Keep the pod clear even from the desk.
  porch.box([1.242, 0.097, 5.4], [0.199, 2.763, 0], '#c5bca6');
  porch.box([0.075, 0.155, 5.49], [0.833, 2.716, 0], ivory);
  for (const z of [-2.456, 2.456]) {
    porch.box([0.173, 2.668, 0.173], [-0.286, 1.336, z], ivory);
    porch.box([1.10, 0.11, 0.087], [0.238, 2.641, z], walnut);
  }
  porch.cylinder(0.193, 0.168, 0.234, [0.247, 2.607, 0], iron);
  for (let i = 0; i < 5; i++) {
    const t = i * Math.PI * 0.4;
    porch.box([0.42, 0.026, 0.124], [0.247 + 0.27 * Math.cos(t), 2.529, 0.27 * Math.sin(t)], walnut).rotation.y = -t;
  }
  const shade = porch.finish();
  const lid = detailBatch(scene, finish);
  lid.box([6.94, 0.072, 6.014], [-4, 2.537, 0], '#d7c6ab');
  const ceiling = lid.finish();
  const porchLights = createKit(scene);
  for (const z of [-2.456, 2.456]) porchLights.box([0.083, 0.263, 0.115], [-0.175, 2.056, z], lamp);
  const sconces = porchLights.finish().merged.world[0];

  return {
    screen: screen.screen,
    setSignalActive: screen.setSignalActive,
    setMapActive: screen.setMapActive,
    update(cut: boolean, time: number, still: boolean) {
      const camera = scene.activeCamera;
      if (camera) {
        const { x, z, y } = camera.position;
        const inRoom = cut || (x > -7.4 && Math.abs(z) < 2.89 && y < 2.55);
        ceiling.setEnabled(cut && y < 2.4 && x < -0.4 && x > -7.37 && Math.abs(z) < 2.89);
        back.setEnabled(inRoom && z < 2.41);
        stairs.setEnabled(inRoom && z > -2.41);
        side.setEnabled(inRoom && x > -7.25);
        entry.setEnabled(!cut || x < -0.81);
        shade.setEnabled(!cut || y < 2.3);
        sconces.setEnabled(shade.isEnabled());
        // Keep a view of the family when the cutaway camera goes behind the workstation.
        station.setEnabled(!cut || z <= 1.2 || x < -5.62 || x > -2.38 || y > 3);
        screen.screen.setEnabled(station.isEnabled());
        counter.setEnabled(station.isEnabled());
      }
      screen.update(time, still);
    },
    dispose() { screen.dispose(); tile.dispose(); worktop.dispose(); },
  };
}

/**
 * The reference's translucent pool barrier replaces one solid fence panel. Keep
 * the existing fence collision, the landing lane and every practice anchor.
 * Outside the fence the pool is closed with a slatted cover at lawn grade.
 */
export function addPoolDeck(scene: Scene, kit: Kit, paint: Paint, fence: FenceSpec, h: number) {
  const deck = detailBatch(scene, paint('home.pool-deck', '#ffffff', undefined, 0.57));
  const z = (fence.minZ + fence.maxZ) / 2, size = fence.maxX - fence.minX, mid = (fence.maxX + fence.minX) / 2;
  for (let i = 0; i <= 10; i++) deck.cylinder(h, 0.045, 0.045, [fence.minX + i * size / 10, h / 2, z], iron);
  for (const y of [0.055, h - 0.03]) deck.box([size, 0.041, 0.046], [mid, y, z], iron);
  const mesh = paint('home.pool-mesh', '#243038', undefined, 1);
  mesh.alpha = 0.41;
  mesh.backFaceCulling = false;
  const barrier = MeshBuilder.CreatePlane('home.pool-fence', { width: size, height: h - 0.08 }, scene);
  barrier.position.set(mid, h / 2, z);
  kit.add(barrier, mesh, 'world', false);
  deck.box([8.73, 0.043, 4.026], [4.331, 0.001, -7.45], '#bca894');
  // A rounded pool silhouette with a taut roller cover and a light stone rim.
  for (let i = -20; i <= 20; i++) {
    const u = i / 20.5;
    const depth = 1.8 + Math.sqrt(1 - u * u) * 1.56;
    const x = 4.205 + i * 0.179;
    deck.box([0.176, 0.012, depth], [x, 0.032, -7.46], ['#457d90', '#2b8095', '#4c91a4'][Math.abs(i) % 3]);
    for (const sign of [-1, 1]) deck.box([0.177, 0.019, 0.166], [x, 0.031, -7.46 + sign * (depth / 2 + 0.082)], ivory);
  }
  for (const x of [0.43, 7.97]) {
    deck.box([0.152, 0.019, 2.4], [x, 0.031, -7.46], ivory);
    for (const zOff of [-1, 0, 1]) sprig(deck, [x, 0, -9.9 + zOff * 0.193], 1.6 + (zOff + 1) * 0.57);
  }
  deck.finish();
}
