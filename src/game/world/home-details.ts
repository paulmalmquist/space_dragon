import { Texture } from '@babylonjs/core/Materials/Textures/texture';
import { easedBox, foliage, sofaThrow } from './interior-forms';
import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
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

type Point = [number, number, number];
type Surface = (material: PBRMaterial, source: string, repeatU: number, repeatV?: number) => void;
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
    bevel: (size: Point, at: Point, color: string, radius: number) =>
      tint(kit.add(easedBox(scene, size, at, radius), paint), color),
    ring(diameter: number, thickness: number, at: Point, color: string) {
      const mesh = MeshBuilder.CreateTorus('home.ring', { diameter, thickness, tessellation: 22 }, scene);
      mesh.position.set(...at);
      return tint(kit.add(mesh, paint), color);
    },
    cable(points: Point[], radius: number, color: string) {
      const path = points.map(p => new Vector3(...p));
      const mesh = MeshBuilder.CreateTube('home.cord', { path, radius, tessellation: 6 }, scene);
      return tint(kit.add(mesh, paint), color);
    },
    leaves(at: Point, scale: number) { kit.add(foliage(scene, at, scale), paint); },
    throwOverSeat() { kit.add(sofaThrow(scene, F), paint); },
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

const ivory = '#f0e6ce', amber = '#c99054', walnut = '#794930', iron = '#252b33';
const books = ['#745468', '#dbb072', '#6a978d', '#ebd1a3', '#b9694a', '#596b7c'];

function sprig(batch: ReturnType<typeof detailBatch>, at: Point, scale: number) {
  const [x, y, z] = at;
  batch.cylinder(0.2 * scale, 0.24 * scale, 0.17 * scale, [x, y + 0.10 * scale, z], ivory);
  batch.cylinder(0.01 * scale, 0.21 * scale, 0.21 * scale, [x, y + 0.2 * scale, z], walnut);
  batch.cylinder(.012 * scale, .212 * scale, .20 * scale, [x, y + .006 * scale, z], '#b09a80');
  batch.cylinder(.028 * scale, .245 * scale, .247 * scale, [x, y + .183 * scale, z], '#ddd3bd');
  batch.leaves([x, y + .18 * scale, z], scale);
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
  const screen = MeshBuilder.CreatePlane('computer.signal-screen', { width: 1.2, height: .675 }, scene);
  screen.position.set(-4, F + 1.36, 1.303);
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

/** Contact masks bake to the PBR ambient channel so the photograph retains its normal and roughness. */
function mask(scene: Scene, name: string, width: number, height: number, material: PBRMaterial) {
  const texture = new DynamicTexture(name, { width, height }, scene, true);
  texture.gammaSpace = false;
  texture.wrapU = texture.wrapV = DynamicTexture.CLAMP_ADDRESSMODE;
  texture.anisotropicFilteringLevel = 4;
  const ctx = texture.getContext() as unknown as CanvasRenderingContext2D;
  ctx.fillStyle = 'white'; ctx.fillRect(0, 0, width, height);
  material.ambientTexture = texture;
  material.ambientTextureImpactOnAnalyticalLights = 1;
  material.useAmbientInGrayScale = false;
  return { texture, ctx };
}

/** Lay out stoneware at 50 cm pitch and the woven runner over it. */
function tileFloor(scene: Scene, paint: Paint, surface: Surface) {
  const finish = paint('home.tile', '#ffdec3', undefined, 0.68);
  surface(finish, 'concrete', 3.5, 3);
  if (finish.bumpTexture) finish.bumpTexture.level = 0.12;
  const { texture: tile, ctx } = mask(scene, 'home.stoneware', 896, 768, finish);
  ctx.fillStyle = '#666563'; ctx.fillRect(0, 0, 896, 768);
  for (let row = 0; row < 12; row++) for (let col = 0; col < 14; col++) {
    const grey = 189 + (col * 13 + row * 7 + col * row * 3) % 66;
    ctx.fillStyle = `rgb(${grey},${grey - 22},${grey - 44})`;
    ctx.fillRect(col * 64 + 1, row * 64 + 1, 63, 63);
  }
  const shaded = (x: number, z: number, w: number, d: number, blur: number) => {
    ctx.save(); ctx.shadowBlur = blur; ctx.shadowColor = 'rgba(0,0,0,.9)';
    ctx.fillStyle = '#161616'; ctx.fillRect((x + 7.5) * 128, (3 - z) * 128, 128 * w, 128 * d); ctx.restore();
  };
  shaded(-5.92, -1.33, 2.64, 0.95, 54);
  shaded(-5.25, 1.47, 0.51, 0.94, 40); shaded(-3.26, 1.47, 0.51, 0.94, 40);
  shaded(-4.34, 1.21, 0.50, 0.48, 33);
  shaded(-5.77, 0.385, 3.54, 1.61, 9);
  for (const [x, y, w, h] of [[0, 0, 10, 768], [0, 0, 896, 10], [0, 758, 896, 10], [886, 0, 10, 259], [886, 509, 10, 259]]) {
    ctx.save(); ctx.shadowBlur = 35; ctx.shadowColor = '#161616'; ctx.fillStyle = '#151515'; ctx.fillRect(x, y, w, h); ctx.restore();
  }
  tile.update();
  const floor = MeshBuilder.CreateGround('home.tile', { width: 7, height: 6 }, scene);
  floor.position.set(-4, F + 0.003, 0); floor.isPickable = false;
  floor.receiveShadows = true; floor.material = finish; floor.freezeWorldMatrix();

  const thread = paint('home.runner', '#ffdfb4', undefined, 1);
  surface(thread, 'fabric', 7.3, 3.4);
  const { texture: runner, ctx: weave } = mask(scene, 'home.kilim', 1024, 480, thread);
  weave.fillStyle = '#283c44'; weave.fillRect(0, 0, 1024, 480);
  for (const [inset, width] of [[4, 7], [17, 3], [51, 4], [61, 2]]) {
    weave.strokeStyle = '#d5af76'; weave.lineWidth = width;
    weave.strokeRect(inset, inset, 1024 - 2 * inset, 480 - 2 * inset);
  }
  function rosette(x: number, y: number, r: number, tint: string) {
    weave.save(); weave.translate(x, y);
    for (let i = 0; i < 2; i++) {
      weave.rotate(Math.PI / 4);
      weave.fillStyle = tint; weave.fillRect(-r, -r, r * 2, r * 2);
    }
    weave.fillStyle = '#152f32'; weave.beginPath(); weave.arc(0, 0, r * 0.48, 0, 2 * Math.PI); weave.fill();
    weave.restore();
  }
  for (let i = 0; i < 29; i++) for (const y of [35, 445]) rosette(36 + i * 34, y, 8, '#c17348');
  for (let i = 0; i < 11; i++) for (const x of [36, 988]) rosette(x, 70 + i * 34, 8, '#c17348');
  for (let i = 0; i < 5; i++) {
    const x = 164 + 174 * i;
    rosette(x, 240, 62, '#0f232b'); rosette(x, 240, 55, i % 2 ? '#a2472a' : '#cca570');
    rosette(x, 240, 33, '#233938'); rosette(x, 240, 24, '#e8b68b');
    for (const y of [123, 357]) for (const dx of [-52, 0, 52]) rosette(x + dx, y, dx ? 10 : 20, dx ? '#8b6237' : '#141c24');
  }
  for (let i = 0; i < 480; i += 2) {
    weave.fillStyle = i % 8 ? 'rgba(245,230,209,.06)' : 'rgba(10,10,10,.14)';
    weave.fillRect(0, i, 1024, 1);
  }
  runner.update();
  const rug = MeshBuilder.CreateGround('home.runner', { width: 3.56, height: 1.63 }, scene);
  rug.position.set(-4, F + 0.011, -0.42); rug.isPickable = false;
  rug.receiveShadows = true; rug.material = thread; rug.freezeWorldMatrix();
  return { dispose() { tile.dispose(); runner.dispose(); } };
}

/** Keep the walkable floor, sofa, computer and doorway inside their existing gameplay extents. */
export function furnishHome(scene: Scene, kit: Kit, paint: Paint, sofa: PBRMaterial, lamp: StandardMaterial, surface: Surface) {
  const finish = paint('home.details', '#ffffff', undefined, 0.68);
  const screen = distressDisplay(scene);
  const tile = tileFloor(scene, paint, surface);
  const desk = detailBatch(scene, finish);
  const fittings = detailBatch(scene, paint('home.hardware', '#ffffff', undefined, 0.34, 0.72));

  // One oak slab with rounded edges and a contact map in actual desk coordinates.
  const wood = paint('home.worktop', '#f7e8cd', undefined, 0.72);
  surface(wood, 'wood', 0.55);
  const { texture: worktop, ctx: grain } = mask(scene, 'home.worktop.ambient', 832, 352, wood);
  worktop.uScale = 1 / 2.6; worktop.vScale = 1 / 1.1;
  const deskShade = (x: number, z: number, w: number, d: number, alpha = 0.96) => {
    grain.save(); grain.globalAlpha = alpha; grain.shadowBlur = 14; grain.shadowColor = '#261c17';
    grain.shadowOffsetX = 4; grain.shadowOffsetY = -6;
    grain.fillStyle = '#261c17'; grain.beginPath();
    grain.roundRect((x + 5.30 - w / 2) * 320, (1.55 - z - d / 2) * 320, w * 320, d * 320, w > .32 ? 5 : 34);
    grain.fill(); grain.restore();
  };
  deskShade(-4.89, .81, .14, .14);
  deskShade(-3.01, 1.12, .24, .23);
  deskShade(-4, 1.33, .46, .25);
  deskShade(-4, 1.39, 1.22, .12, .27);
  deskShade(-3.985, .768, 1.02, .45);
  deskShade(-5.012, 1.267, .243, .254);
  deskShade(-3.095, .722, .304, .21);
  worktop.update();
  const counter = easedBox(scene, [2.60, .07, 1.10], [-4, F + .835, 1], .012);
  counter.material = wood; counter.isPickable = false;
  counter.receiveShadows = true; counter.freezeWorldMatrix();

  // Painted drawers sit on a recessed plinth. The handles stand clear of
  // their drawer faces so the room lighting can pick up the return edges.
  for (const x of [-4.99, -3.01]) {
    desk.box([0.50, .083, .94], [x, F + .047, 1], '#182126');
    desk.bevel([.57, .72, 1.04], [x, F + .44, 1], '#aea699', .005);
    desk.box([.56, .017, 1.024], [x, F + .796, 1], '#423831');
    for (let i = 0; i < 3; i++) {
      const y = F + .205 + i * .231;
      desk.bevel([.547, .226, .034], [x, y, .477], ivory, .005);
      desk.bevel([.493, .173, .012], [x, y, .457], '#e5dcc7', .005);
      for (const dx of [-.095, .095]) fittings.cylinder(.032, .013, .013, [x + dx, y + .046, .446], '#805a35').rotation.x = Math.PI / 2;
      fittings.cylinder(.25, .016, .016, [x, y + .046, .429], '#e4ba77').rotation.z = Math.PI / 2;
    }
  }
  // Swivel drafting stool, tucked between the cabinets, wholly inside the
  // existing desk collider. It never extends into the family walk route.
  const sx = -4.09, sz = .902;
  fittings.cylinder(.048, .447, .483, [sx, F + .036, sz], iron);
  fittings.cylinder(.435, .047, .075, [sx, F + .26, sz], '#a3a1a1');
  fittings.ring(.373, .018, [sx, F + .207, sz], '#a3a1a1');
  for (let i = 0; i < 3; i++) {
    const a = i * 2 * Math.PI / 3;
    fittings.box([.192, .015, .015], [sx + .096 * Math.cos(a), F + .207, sz + .096 * Math.sin(a)], '#a3a1a1').rotation.y = -a;
  }
  desk.cylinder(.094, .47, .421, [sx, F + .482, sz], '#814830');
  desk.ring(.454, .018, [sx, F + .528, sz], '#ae6540');
  desk.cylinder(.009, .452, .452, [sx, F + .532, sz], '#a06140');

  // Gunmetal display, panel seam, base and routed lead.
  const black = '#14171c', steel = '#818689';
  const top = F + .87;
  fittings.bevel([1.258, .746, .076], [-4, F + 1.35, 1.35], iron, .013);
  desk.bevel([1.236, .72, .013], [-4, F + 1.354, 1.311], black, .006);
  fittings.box([1.226, .013, .007], [-4, F + .986, 1.309], steel);
  desk.round([.014, .005, .003], [-3.426, F + 1.008, 1.303], '#7ce4fe');
  fittings.bevel([.114, .29, .085], [-4, top + .152, 1.424], iron, .02);
  fittings.bevel([.472, .022, .252], [-4, top + .011, 1.337], iron, .01);
  desk.cable([[-4.15, top + .003, 1.06], [-4.07, top + .008, 1.122], [-4.135, top + .013, 1.182],
    [-4.275, top + .005, 1.28], [-4.28, top + .009, 1.433], [-4.21, top + .005, 1.56], [-4.19, top - .195, 1.57]], .004, black);

  // Desk blotter, stitched edge, a compact keyboard with staggered keys and a scroll wheel.
  desk.bevel([1.03, .006, .47], [-3.985, top + .003, .768], '#805942', .003);
  desk.bevel([1.013, .003, .456], [-3.985, top + .007, .768], '#28353b', .001);
  desk.bevel([.594, .023, .208], [-4.127, top + .02, .792], steel, .009);
  desk.bevel([.58, .009, .195], [-4.127, top + .033, .792], black, .004);
  for (let row = 0; row < 5; row++) {
    for (let i = 0; i < 15; i++) {
      if (row === 0 && i >= 4 && i <= 9) continue;
      const x = -4.395 + i * .0376 + .004 * (row % 3);
      const color = i === 0 && row === 4 ? '#d78e56' : i === 0 || i > 12 || row === 0 ? '#50575c' : '#a0a3a1';
      desk.box([.032, .012, .029], [x, top + .041, .718 + row * .037], color);
    }
  }
  desk.bevel([.217, .012, .029], [-4.15, top + .041, .718], '#949692', .004);
  desk.round([.088, .062, .142], [-3.646, top + .028, .765], '#2f3335');
  desk.box([.003, .008, .061], [-3.646, top + .052, .795], black);
  fittings.cylinder(.014, .024, .024, [-3.646, top + .056, .789], steel).rotation.z = Math.PI / 2;

  // Ceramic coffee cup with glazed rim, coffee surface and rounded handle.
  const mx = -4.89, mz = .81;
  desk.cylinder(.008, .154, .154, [mx, top + .004, mz], '#6c4132');
  desk.cylinder(.115, .105, .089, [mx, top + .066, mz], '#c96733');
  desk.cylinder(.028, .093, .088, [mx, top + .025, mz], '#f1c99a');
  desk.ring(.101, .006, [mx, top + .123, mz], ivory);
  desk.cylinder(.003, .096, .096, [mx, top + .123, mz], '#331d12');
  desk.ring(.070, .014, [mx - .054, top + .072, mz], '#c96733').rotation.x = Math.PI / 2;

  // A stack of notebooks, pencil and a ribbed ceramic plant pot.
  for (let i = 0; i < 3; i++) {
    const y = top + .011 + i * .022, tilt = i === 1 ? .11 : -.027;
    desk.bevel([.225, .022, .267], [-5.013, y, 1.267], books[4 - i], .006).rotation.y = tilt;
    desk.box([.226, .014, .253], [-5.015, y, 1.267], '#e3d7b8').rotation.y = tilt;
  }
  desk.bevel([.313, .013, .216], [-3.095, top + .007, .722], '#764230', .006).rotation.y = .16;
  desk.box([.303, .012, .21], [-3.095, top + .016, .722], ivory).rotation.y = .16;
  desk.cylinder(.18, .011, .011, [-3.084, top + .03, .744], '#efa335').rotation.set(.17, .3, 1.57);
  sprig(desk, [-3.01, top, 1.12], 1.22);
  const station = desk.finish(), hardware = fittings.finish();
  const lounge = detailBatch(scene, finish);
  // Rough linen follows the cushions over the rolled corners. Seams, inset
  // feet and the recessed base keep the silhouette clear even in shadow.
  sofa.albedoColor = Color3.FromHexString('#faf6f5').toLinearSpace();
  for (const tex of [sofa.albedoTexture, sofa.bumpTexture, sofa.metallicTexture]) {
    if (tex instanceof Texture) tex.uScale = tex.vScale = 2.3;
  }
  const padding = detailBatch(scene, sofa);
  const linen = '#bcbab5';
  for (const x of [-5.81, -3.39]) for (const z of [-2.18, -1.42]) {
    lounge.cylinder(.136, .081, .056, [x, F + .073, z], '#644636');
  }
  padding.bevel([2.71, .304, 1.014], [-4.6, F + .265, -1.813], '#b3b1a7', .048);
  padding.bevel([2.79, .699, .233], [-4.6, F + .622, -2.213], '#bbb7ae', .071);
  for (const x of [-5.88, -3.32]) {
    padding.bevel([.225, .604, 1.048], [x, F + .473, -1.807], linen, .054);
    padding.bevel([.245, .133, 1.053], [x, F + .733, -1.807], '#c4c1b9', .063);
  }
  for (const x of [-5.38, -4.6, -3.82]) {
    padding.bevel([.772, .194, .78], [x, F + .504, -1.688], linen, .071);
    padding.bevel([.771, .548, .217], [x, F + .782, -2.018], linen, .094).rotation.x = -.19;
    lounge.cable([[x - .382, F + .521, -1.51], [x - .38, F + .521, -1.347],
      [x - .337, F + .521, -1.296], [x + .337, F + .521, -1.296],
      [x + .38, F + .521, -1.347], [x + .382, F + .521, -1.51]], .005, '#aea498');
  }
  const violet = padding.cushion([.484, .39, .209], [-4.53, F + .778, -1.76], '#883269');
  violet.rotation.set(-.49, .17, -.20);
  const coral = padding.cushion([.442, .35, .225], [-4.17, F + .734, -1.62], '#ff7637');
  coral.rotation.set(-.97, .29, .12);
  padding.throwOverSeat();
  padding.finish(); lounge.finish();

  // Each wall remains on the far side of the viewer, including in the roof-off view.
  const north = detailBatch(scene, finish);
  const west = detailBatch(scene, finish);
  const south = detailBatch(scene, finish);
  const east = detailBatch(scene, finish);
  const plaster = '#bcbcb9';
  for (const [side, sign] of [[north, 1], [south, -1]] as const) {
    side.box([6.8, 2.15, 0.045], [-4, F + 1.27, sign * 2.90], plaster);
    side.box([6.8, 0.095, 0.075], [-4, F + 2.32, sign * 2.85], ivory);
    side.box([6.8, 0.036, 0.104], [-4, F + 2.33, sign * 2.84], ivory);
    side.box([6.8, 0.14, 0.067], [-4, F + 0.074, sign * 2.87], ivory);
  }
  // White workstation surround and lift-up bridge doors from the upstairs alcove.
  north.box([2.71, .426, .278], [-4, 2.226, 2.713], '#9b9182');
  north.bevel([2.734, .036, .321], [-4, 2.005, 2.693], ivory, .007);
  for (let i = 0; i < 3; i++) {
    const x = -4.899 + .899 * i;
    north.bevel([.89, .40, .041], [x, 2.224, 2.552], ivory, .007);
    north.bevel([.782, .295, .008], [x, 2.224, 2.531], '#e3dac6', .004);
    for (const dx of [-.093, .093]) north.box([.014, .014, .036], [x + dx, 2.058, 2.519], iron);
    north.cylinder(.222, .014, .014, [x, 2.058, 2.499], iron).rotation.z = Math.PI / 2;
  }
  for (const x of [-5.09, -2.91]) {
    north.box([.427, 1.04, .055], [x, 1.45, 2.838], '#84786a');
    for (const dx of [-.196, .196]) north.box([.032, 1.07, .24], [x + dx, 1.457, 2.732], ivory);
    for (let i = 0; i < 4; i++) north.box([.417, .026, .279], [x, .936 + i * .348, 2.723], ivory);
    for (let b = 0; b < 4; b++) {
      const h = .251 - .035 * (b % 3);
      north.box([.061, h, .147], [x - .139 + b * .07, 1.296 + h / 2, 2.70], books[b]);
    }
    sprig(north, [x, 1.646, 2.692], .61);
  }
  for (const x of [-4.453, -3.547]) {
    north.box([.099, .184, .022], [x, 1.703, 2.867], ivory);
    for (const y of [1.668, 1.738]) north.box([.054, .042, .014], [x, y, 2.849], '#d0c7b6');
  }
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
  // The rail turns at the small landing by the TV. The lower run and
  // diamond ironwork are a shallow relief behind the sectional.
  const woodRail = '#754331';
  const landingY = F + 1.38;
  const topX = -5.91;
  const run = 2.50, rise = 1.33, angle = Math.atan2(-rise, run);
  south.box([1.204, 1.377, .396], [-6.5, F + .687, -2.673], '#e5dfd0');
  south.box([1.214, .253, .046], [-6.504, landingY - .117, -2.449], woodRail);
  south.box([1.218, .074, .103], [-6.509, landingY + .864, -2.432], woodRail);
  for (let i = 0; i < 10; i++) {
    const h = 1.38 - rise * (i + 1) / 10, x = topX + (i + .5) * run / 10;
    south.box([run / 10, h, .368], [x, F + h / 2, -2.692], '#dbd2c1');
    south.box([.263, .036, .409], [x, F + h, -2.685], '#422d20');
  }
  for (const [dh, thick, depth] of [[-.095, .25, .066], [.86, .072, .093]]) {
    south.bevel([Math.hypot(run, rise) + .067, thick, depth], [topX + run / 2, landingY - rise / 2 + dh, -2.442], woodRail, .012).rotation.z = angle;
  }
  for (let i = -9; i <= 20; i++) {
    const x = topX + i * .125, y = landingY - Math.max(i, 0) * rise / 20;
    if (i === -9 || i === 20 || i === 0) {
      south.box([.095, .99, .105], [x, y + .409, -2.442], woodRail);
      south.bevel([.115, .052, .124], [x, y + .916, -2.442], walnut, .01);
    } else {
      south.cylinder(.819, .021, .021, [x, y + .421, -2.443], '#1b191b');
      if (i % 2) {
        south.cable([[x,y + .307,-2.443],[x - .041,y + .428,-2.443],[x,y + .549,-2.443],
          [x + .041,y + .428,-2.443],[x,y + .307,-2.443]], .008, iron);
        south.round([.041, .063, .041], [x, y + .428, -2.443], '#6e5538');
      }
    }
  }
  // Pale paneling and a small harvest still life by the switches.
  south.box([2.46, .834, .055], [-1.98, F + .545, -2.85], '#e7dfcb');
  south.box([2.48, .077, .11], [-1.98, F + .958, -2.806], ivory);
  for (let i = 0; i <= 3; i++) south.box([.069, .809, .046], [-3.165 + .79 * i, F + .516, -2.812], ivory);
  const cx = -1.896, cy = 1.748;
  south.bevel([.684, .668, .044], [cx, cy, -2.855], '#52342c', .008);
  south.box([.64, .624, .005], [cx, cy, -2.831], '#ead9bb');
  // Thin, overlapping dabs of colour share the wall's material and visibility.
  const dab = (x: number, y: number, w: number, h: number, layer: number, color: string) =>
    south.round([w, h, .002], [cx + x, cy + y, -2.827 + layer * .0013], color);
  dab(0, -.207, .574, .072, 0, '#b38d6e');
  for (const [x, y, layer, shade, mid, light] of [
    [.01, .099, 0, '#4c6758', '#718a67', '#99a581'],
    [.128, -.066, 4, '#bba88e', '#dec9a9', '#f9ebd0'],
    [-.137, -.087, 8, '#a3371e', '#d75724', '#ed8539'],
  ] as const) {
    dab(x - .013, y + .134, .022, .11, layer, '#60402f').rotation.z = .34;
    for (const i of [-2, -1, 0, 1, 2]) {
      const edge = Math.abs(i);
      dab(x + i * .047, y, .112, .263 - .027 * edge, layer + 3 - edge,
        edge === 2 ? shade : edge === 1 ? mid : light).rotation.z = -.093 * i;
    }
  }
  for (let i = 0; i < 11; i++) {
    const t = i * Math.PI * 2 / 11;
    dab(.02 + .043 * Math.cos(t), -.181 + .043 * Math.sin(t), .069, .027, 12, '#e7a737').rotation.z = t;
  }
  dab(.02, -.181, .065, .061, 13, '#633923');
  south.bevel([.268, .122, .012], [cx + .195, 1.292, -2.869], '#f4eee4', .005);
  for (let i = 0; i < 4; i++) south.bevel([.047, .077, .014], [cx + .105 + i * .06, 1.292, -2.857], ivory, .004);

  for (const [min,max] of [[-2.9,.84],[2.62,2.9]]) {
    west.box([.043,2.373,max-min],[-7.392,1.333,(min+max)/2],plaster);
    west.box([.065,.14,max-min],[-7.35,F+.07,(min+max)/2],ivory);
  }
  for (const z of [.795,2.665]) west.box([.102,2.29,.09],[-7.356,F+1.145,z],ivory);
  west.box([.102,.083,1.955],[-7.356,2.414,1.73],ivory);
  west.box([0.092, 0.091, 5.83], [-7.347, F + 2.31, 0], ivory);
  // Off television and sound bar. Keep the console shallow along the west wall.
  west.box([.13, .41, .64], [-7.309, 1.574, -.348], iron);
  west.bevel([.055, 1.119, 1.975], [-7.23, 1.56, -.348], '#111418', .013);
  const glass = paint('home.tv', '#181d27', undefined, .198, .40);
  glass.environmentIntensity = .16;
  const television = easedBox(scene, [.008, 1.078, 1.935], [-7.201, 1.56, -.348], .003);
  television.material = glass; television.isPickable = false; television.freezeWorldMatrix();
  west.bevel([.118, .088, 1.106], [-7.29, 2.215, -.348], '#17191c', .018);
  for (const z of [-1.004, .311]) {
    west.box([.037, .612, .031], [-7.154, F + .328, z], iron);
    west.cable([[-7.267,1.14,z],[-7.316,.836,z + .042],[-7.308,.713,z + .071],[-7.303,.39,z + .022]], .007, '#37343a');
  }
  for (const y of [F + .054, F + .613]) west.bevel([.236, .046, 1.402], [-7.234, y, -.349], '#523d35', .007);
  west.bevel([.191, .174, .315], [-7.213, F + .725, -.81], iron, .012);
  west.bevel([.205, .067, .444], [-7.21, F + .669, -.228], black, .012);
  west.bevel([.191, .029, .38], [-7.212, F + .703, -.228], '#dad4cc', .009);
  west.bevel([.189, .394, .232], [-7.207, F + .269, -.856], '#201f20', .012);
  for (let i = 0; i < 3; i++) {
    const z = -.558 + i * .199;
    west.round([.147, .139, .161], [-7.205, F + .144, z], ['#d7ad7f', '#f39028', '#b5321e'][i]);
    west.cylinder(.045, .012, .024, [-7.205, F + .223, z], walnut).rotation.x = -.19;
  }
  // Two posts frame the sliding doors. A slender groove marks the actual step.
  for (const sign of [-1, 1]) {
    east.box([0.205, 0.524, 1.91], [-0.5, 2.281, sign * 1.961], plaster);
    for (const z of [1.127, 2.766]) east.box([0.205, 2.202, 0.178], [-0.50, 1.415, sign * z], plaster);
    east.box([0.285, 2.288, 0.087], [-0.5, 1.283, sign * 1.042], ivory);
    east.box([0.263, 0.107, 1.55], [-0.5, 0.832, sign * 1.943], ivory);
    east.box([0.23, 1.287, 0.043], [-0.5, 1.416, sign * 1.943], ivory);
    // Broad ivory roller-shade stripes, with narrow bands of blue glass.
    const z = sign * 1.943;
    east.box([.119, .076, 1.489], [-.668, 2.308, z], ivory);
    for (let i = 0; i < 5; i++) {
      const y = 2.20 - i * .141;
      east.box([.014, .11, 1.457], [-.671, y, z], i % 2 ? '#ece0cc' : ivory);
      east.box([.013, .031, 1.457], [-.663, y - .071, z], '#a18b78');
    }
    east.box([.043, .025, 1.473], [-.67, 1.54, z], '#c0b8a9');
    east.box([0.30, 0.152, 1.6], [-0.5, 0.248, sign * 1.943], ivory);
    east.box([0.32, 0.267, 0.037], [-0.5, 1.205, sign * 1.15], iron);
  }
  east.box([0.285, 0.12, 2.22], [-0.5, 2.48, 0], ivory);
  for (const dx of [-0.091, 0.033]) kit.box([0.017, 0.013, 1.89], [-0.501 + dx, F + 0.014, 0], finish, 'home-lower', 2, false);
  const back = north.finish(), stairs = south.finish(), side = west.finish(), entry = east.finish();

  // The covered terrace frames the whole width of the room. Keep the
  // support columns at the outside corners, well away from the central path.
  const soffit = paint('home.soffit', '#ffffff', undefined, .87);
  const porch = detailBatch(scene, soffit);
  porch.box([3.09, .097, 8.06], [1.115, 2.763, 0], '#e2ded2');
  porch.bevel([.12, .173, 8.16], [2.61, 2.734, 0], ivory, .015);
  for (const sign of [-1, 1]) {
    const z = sign * 3.8;
    porch.box([.142, 2.644, .142], [2.38, 1.382, z], '#f6f4ec');
    porch.box([.196, .086, .196], [2.38, .104, z], ivory);
    porch.box([.178, .118, .178], [2.38, 2.615, z], ivory);
    porch.box([3.06, .142, .117], [1.096, 2.65, z], '#e4dfd3');
    porch.box([.173, 2.668, .173], [-.286, 1.336, sign*2.456], ivory);
    porch.cylinder(.032,.227,.225,[1.09,2.69,sign*2.61],ivory);
  }
  porch.box([.151, .147, 7.53], [2.38, 2.638, 0], '#e4dfd3');
  for (let i = -7; i <= 7; i++) {
    porch.box([2.71,.004,.009],[.953,2.714,i*.486],'#b1aa98');
  }
  // Broad, pale leaf blades like the porch fan in the walkthrough.
  porch.cylinder(.186,.123,.068,[1.06,2.624,0],iron);
  porch.cylinder(.093,.226,.181,[1.06,2.494,0],iron);
  porch.round([.186,.119,.186],[1.06,2.425,0],ivory);
  for (let i=0; i<5; i++) {
    const t = i * Math.PI * .4;
    porch.bevel([.63,.018,.168],[1.06 + .409*Math.cos(t),2.493,.409*Math.sin(t)], '#c5b49b', .008).rotation.y=-t;
  }
  const shade = porch.finish();
  let practicing = false;
  const lid = detailBatch(scene, finish);
  lid.box([6.94, 0.072, 6.014], [-4, 2.537, 0], '#d7c6ab');
  // The shade and opal diffuser cover the same source as home.light.
  lid.cylinder(.032, .275, .275, [-3.6, 2.487, -1.1], iron);
  lid.cylinder(.035, .111, .125, [-3.6, 2.457, -1.1], amber);
  for (const y of [2.442, 2.318]) lid.cylinder(.013, .594, .594, [-3.6, y, -1.1], '#875e3e');
  const ceiling = lid.finish();
  const fixture = createKit(scene);
  fixture.cylinder(.122, .574, .581, [-3.6, 2.38, -1.1], lamp, 'world', 40, false);
  fixture.sphere([.561, .059, .561], [-3.6, 2.322, -1.1], lamp, 'world', 15, false);
  const lampShade = fixture.finish().merged.world[0];
  const porchLights = createKit(scene);
  for (const z of [-2.456, 2.456]) porchLights.box([0.083, 0.263, 0.115], [-0.175, 2.056, z], lamp);
  for (const z of [-2.61, 2.61]) porchLights.cylinder(.012,.145,.147,[1.09,2.671,z],lamp,'world',18,false);
  const sconces = porchLights.finish().merged.world[0];

  return {
    setPractice(value: boolean) { practicing = value; },
    screen: screen.screen,
    setSignalActive: screen.setSignalActive,
    setMapActive: screen.setMapActive,
    update(cut: boolean, time: number, still: boolean) {
      const camera = scene.activeCamera;
      if (camera) {
        const { x, z, y } = camera.position;
        // Only the cutaway may remove a wall between camera and
        // avatar. The return walk sees the furnished room through the glass.
        const underCeiling = y < 2.45 && x < 2.8 && x > -13.41 && Math.abs(z) < 3.8;
        ceiling.setEnabled(!cut || underCeiling);
        lampShade.setEnabled(ceiling.isEnabled());
        back.setEnabled(!cut || z < 2.41);
        stairs.setEnabled(!cut || z > -2.41);
        side.setEnabled(!cut || x > -7.15);
        television.setEnabled(side.isEnabled());
        entry.setEnabled(!cut || x < -0.81 || underCeiling);
        shade.setEnabled(!practicing && (!cut || y < 2.3));
        sconces.setEnabled(shade.isEnabled());
        // Keep a view of the family when the cutaway camera goes behind the workstation.
        station.setEnabled(!cut || z <= 1.2 || x < -5.62 || x > -2.38 || y > 3);
        screen.screen.setEnabled(station.isEnabled());
        counter.setEnabled(station.isEnabled());
        hardware.setEnabled(station.isEnabled());
      }
      screen.update(time, still);
    },
    dispose() { screen.dispose(); tile.dispose(); worktop.dispose(); },
  };
}
