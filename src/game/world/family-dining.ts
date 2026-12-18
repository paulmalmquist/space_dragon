import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { Scene } from '@babylonjs/core/scene';
import { HOME_FLOOR as floor } from '../traversal/home-block';
import { easedBox } from './interior-forms';
import { glowMaterial, softDotTexture, type Kit } from './kit';

type Point = [number, number, number];
const tx = -10.4, tz = -1.43, top = floor + .76;
const tau = Math.PI * 2;

function enamelDial(scene: Scene) {
  const dial = new DynamicTexture('family.enamel', 512, scene, true);
  const ctx = dial.getContext() as unknown as CanvasRenderingContext2D;
  ctx.fillStyle = '#e4dfd7'; ctx.fillRect(0, 0, 512, 512);
  ctx.translate(256, 256);
  // Cool, mottled wash through the centre of the dial.
  for (let i = 0; i < 700; i++) {
    const u = 248 * Math.sin(i * 7.031), v = 51 * Math.cos(i * .67) - .19 * u;
    ctx.fillStyle = i % 2 ? '#47586916' : '#f9faf526';
    ctx.beginPath(); ctx.arc(u, v, 3 + (i % 21), 0, tau); ctx.fill();
  }
  ctx.strokeStyle = '#524d48'; ctx.lineWidth = 2;
  ctx.beginPath(); ctx.arc(0, 0, 240, 0, tau); ctx.stroke();
  ctx.font = 'bold 68px serif'; ctx.textAlign = 'center'; ctx.fillStyle = '#26252a';
  const labels = ['XII', 'I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI'];
  for (let i = 0; i < 60; i++) {
    ctx.fillRect(-1.8, -252, 3.6, i % 5 ? 8 : 15);
    if (!(i % 5)) ctx.fillText(labels[i / 5], 0, -164, 69);
    ctx.rotate(tau / 60);
  }
  // Disc UVs increase downwards.
  dial.update(false);
  return dial;
}

/** A continuous sheet. Cloth beyond the slab drops down the sides, with
 * deeper hanging corners and a fluted hem. */
function tablecloth(scene: Scene) {
  const mesh = new Mesh('family.linen', scene);
  const data = new VertexData();
  const positions: number[] = [], normals: number[] = [], uvs: number[] = [], colors: number[] = [], indices: number[] = [];
  for (let j = -22; j <= 22; j++) for (let i = -38; i <= 38; i++) {
    const u = i * (1.2 / 38), v = j * (.70 / 22);
    const dx = Math.max(0, Math.abs(u) - .95), dz = Math.max(0, Math.abs(v) - .455);
    const drop = Math.hypot(dx, dz);
    const ripple = .014 * Math.sin(46 * u + 39 * v) + .008 * Math.cos(32 * v - 23 * u);
    const fold = .025 + ripple * drop * 3.4;
    const x = u - Math.sign(u) * (dx - Math.min(dx, fold));
    const z = v - Math.sign(v) * (dz - Math.min(dz, fold));
    const k = positions.length / 3;
    positions.push(tx + x, top - .98 * drop + .0015 * Math.sin(32 * u + 45 * v), tz + z);
    uvs.push(u * 2, v * 2);
    const tone = 1 - drop * (.88 - 32 * ripple);
    colors.push(tone, tone, tone, 1);
    if (j < 22 && i < 38) indices.push(k, k + 1, k + 77, k + 1, k + 78, k + 77);
  }
  VertexData.ComputeNormals(positions, indices, normals);
  Object.assign(data, { positions, normals, indices, uvs, colors });
  data.applyToMesh(mesh);
  return mesh;
}

function linenPrint(scene: Scene) {
  const fabric = new DynamicTexture('family.crimson', 512, scene, true);
  const ctx = fabric.getContext() as unknown as CanvasRenderingContext2D;
  ctx.fillStyle = '#501021'; ctx.fillRect(0, 0, 512, 512);
  for (let i = 0; i < 40; i++) {
    const c = Math.cos(i * 8.63), s = Math.sin(i * 8.63);
    ctx.strokeStyle = ['#be3850', '#992538', '#e76060', '#260d14'][i % 4];
    ctx.lineWidth = i % 3 + 1;
    // Wrap each irregular thread at both repeat boundaries.
    for (const ox of [-512, 0, 512]) for (const oy of [-512, 0, 512]) {
      ctx.beginPath();
      ctx.moveTo(ox + 256 + 250 * c, oy + 256 + 250 * s);
      ctx.lineTo(ox + 256 - 370 * s, oy + 256 + 380 * c);
      ctx.stroke();
    }
  }
  fabric.update();
  fabric.anisotropicFilteringLevel = 4;
  return fabric;
}

/** Layer curled petal fans around a darker heart. All blossoms share a single vertex buffer. */
function bouquet(scene: Scene, heads: Vector3[]) {
  const data = new VertexData(), mesh = new Mesh('family.marigolds', scene);
  const positions: number[] = [], normals: number[] = [], indices: number[] = [], colors: number[] = [], uvs: number[] = [];
  for (const head of heads) {
    const axis = head.subtract(new Vector3(tx - .19, top + .35, tz)).normalize();
    const right = Vector3.Cross(axis, Vector3.Right()).normalize(), up = Vector3.Cross(axis, right);
    for (let i = 0; i < 24; i++) {
      const a = i * 2.39996, extent = .059 * Math.sqrt(1 - i / 26);
      const out = right.scale(Math.cos(a)).add(up.scale(Math.sin(a)));
      const across = Vector3.Cross(axis, out);
      for (let row = 0; row < 3; row++) for (const col of [-1, 0, 1]) {
        const r = row / 2;
        const p = head.add(out.scale(r * extent)).add(across.scale(col * extent * [.07, .36, .28][row]))
          .add(axis.scale(.028 * r * r + .019 * i / 24 - .006 * col * col + .004 * Math.sin(i * 7)));
        const k = positions.length / 3;
        positions.push(p.x, p.y, p.z); uvs.push(r, col);
        colors.push(.42 + .58 * r, .045 + (.37 + .19 * Math.cos(i * 4)) * r, .008, 1);
        if (row < 2 && col < 1) indices.push(k, k + 1, k + 3, k + 1, k + 4, k + 3);
      }
    }
  }
  VertexData.ComputeNormals(positions, indices, normals);
  Object.assign(data, { positions, indices, normals, colors, uvs });
  data.applyToMesh(mesh);
  return mesh;
}

// A pair of original landscape prints in the format of the filmed panels.
// The two pieces look out over a single coast. No family photos are textures.
function coastPrints(scene: Scene, kit: Kit) {
  const map = new DynamicTexture('family.coast', { width: 768, height: 512 }, scene, true);
  const ctx = map.getContext() as unknown as CanvasRenderingContext2D;
  const gradient = ctx.createLinearGradient(0,0,0,512);
  for (const [level,color] of [[0,'#86adca'],[.34,'#f6e3c3'],[.35,'#6c9eae'],[.64,'#c2d4d0'],[1,'#3e7165']] as const)
    gradient.addColorStop(level,color);
  ctx.fillStyle = gradient;
  ctx.fillRect(0,0,768,512);
  // Headlands recede toward the horizon. Dry brush marks pick out foam.
  let seed = 84;
  const random = () => (seed = seed * 16807 % 2147483647) / 2147483647;
  for (let x = 0; x < 768; x++) {
    const cape = Math.max(0, 182 - x*.29 + 15*Math.sin(x*.017) + 4*random());
    ctx.fillStyle = '#7696a0';
    ctx.fillRect(x, 179-cape*.48,1, cape*.53);
    ctx.fillStyle = '#3a5d65';
    ctx.fillRect(x, 185-cape*.35,1,cape*.63);
    const beach = 266 + 91*Math.sin(x*.006) + 3*random();
    ctx.fillStyle = '#fff9e6';
    ctx.fillRect(x,beach,1,26);
    ctx.fillStyle = '#dabd98';
    ctx.fillRect(x,beach+10+6*random(),1,350);
    ctx.fillStyle = '#738251';
    ctx.fillRect(x,beach+68+14*random()+32*Math.sin(x*.025),1,300);
  }
  for (let i=0; i<4700; i++) {
    const x=random()*768, y=random()*512;
    const meadow = y > 370 + 89*Math.sin(x*.006);
    ctx.fillStyle = meadow ? ['#324935','#536638','#8e984a','#ffc452','#476444'][i%5] : '#fffaf042';
    ctx.fillRect(x,y,meadow ? 3+5*random() : 10*random(),meadow ? 2+7*random() : .7);
  }
  map.update();
  const m = new PBRMaterial('family.coast',scene);
  m.albedoTexture=map; m.roughness=.8; m.metallic=0;
  for (let i=0; i<2; i++) {
    const plane = MeshBuilder.CreatePlane('coast', {width:.725, height:1.035},scene);
    plane.position.set(-13.206,1.76,-1.76 + i*.91);
    plane.rotation.y=-Math.PI/2;
    const uv=plane.getVerticesData(VertexBuffer.UVKind)!;
    for (let k=0;k<uv.length;k+=2) uv[k]=(uv[k]+i)/2;
    plane.setVerticesData(VertexBuffer.UVKind,uv);
    kit.add(plane,m,'world',false);
  }
}

export function addFamilyDining(scene: Scene, kit: Kit, partition: Kit): void {
  function paint(name: string, roughness: number, metallic = 0) {
    const m = new PBRMaterial('family.' + name, scene);
    m.roughness = roughness; m.metallic = metallic;
    return m;
  }
  const ivory = '#faf4ec', trim = '#f9f6eb', black = '#212029';
  const finish = paint('dining', .54), chrome = paint('cantilevers', .21, .86);
  finish.backFaceCulling = false; finish.twoSidedLighting = true;
  const shade = glowMaterial(scene, 'family.dining-contact', '#060406', 1, { alpha: .77 });
  shade.opacityTexture = softDotTexture(scene, 'family.occlusion');
  shade.disableDepthWrite = true;
  function shadow(x: number, y: number, z: number, width: number, height: number) {
    const ground = MeshBuilder.CreateGround('family.contact', { width, height }, scene);
    ground.position.set(x, y + .004, z);
    kit.add(ground, shade, 'world', false);
  }
  function tint(mesh: Mesh, hex: string) {
    const c = Color3.FromHexString(hex).toLinearSpace();
    const colors = new Float32Array(mesh.getTotalVertices() * 4);
    for (let i = 0; i < colors.length; i += 4) {
      colors[i] = c.r; colors[i + 1] = c.g; colors[i + 2] = c.b; colors[i + 3] = 1;
    }
    mesh.setVerticesData(VertexBuffer.ColorKind, colors);
    return mesh;
  }
  const shapes = (target: Kit) => ({
    block: (size: Point, at: Point, color: string, r = .007) =>
      tint(target.add(easedBox(scene, size, at, r), finish), color),
    round: (h: number, d: number, base: number, at: Point, color: string, sides = 22) =>
      tint(target.cylinder(h, d, base, at, finish, 'world', sides), color),
  });
  function tube(path: Vector3[], radius: number, color: string, material = finish) {
    const mesh = MeshBuilder.CreateTube('family.rod', { path, radius, tessellation: 7 }, scene);
    return tint(kit.add(mesh, material), color);
  }

  // The prints, wall mouldings and dial disappear with the cutaway wall.
  const wall = shapes(partition);
  // Shaker panels, chair rail and a stepped cornice on the south wall.
  wall.block([5.85, .81, .012], [-10.475, .555, -2.872], '#ebe6df');
  for (const [y, h, d] of [[.21, .12, .064], [.28, .035, .048], [.964, .086, .042],
    [1.017, .022, .062], [2.485, .052, .036], [2.525, .042, .068], [2.557, .035, .109]]) {
    wall.block([5.85, h, d], [-10.475, y, -2.88 + d / 2], trim);
  }
  for (let i = 0; i <= 8; i++) wall.block([.068, .66, .033], [-13.36 + i * .721, .602, -2.856], trim);
  // Return the wainscoting along the picture wall.
  wall.block([.025, .81, 2.86], [-13.26, .555, -1.41], '#ebe6df');
  wall.block([.062, .084, 2.86], [-13.244, .977, -1.41], trim);
  for (let i=0; i<=4; i++) wall.block([.052,.67,.064],[-13.247,.6,-2.78+i*.688],trim);
  for (const z of [-1.76, -.85]) {
    wall.block([.044,1.126,.808],[-13.242,1.76,z],ivory);
    for (const side of [-1,1]) {
      wall.block([.081,1.147,.029],[-13.227,1.76,z+.396*side],trim);
      wall.block([.081,.029,.804],[-13.227,1.76+.56*side,z],trim);
    }
  }
  coastPrints(scene, partition);
  const cx = -11.04, cy = 1.786;
  const dial = paint('clock', .34);
  dial.albedoTexture = enamelDial(scene);
  wall.round(.053, .903, .903, [cx, cy, -2.851], '#5e5955', 64).rotation.x = Math.PI / 2;
  const disc = MeshBuilder.CreateDisc('family.dial', { radius: .445, tessellation: 64 }, scene);
  disc.position.set(cx, cy, -2.823); disc.rotation.y = Math.PI;
  partition.add(disc, dial, 'world', false);
  for (const [angle, length, width] of [[8.35 * tau / 12, .209, .017], [21 * tau / 60, .309, .012]]) {
    wall.block([width, length, .009], [cx - .41 * length * Math.sin(angle), cy + .41 * length * Math.cos(angle), -2.81], black).rotation.z = angle;
  }
  wall.round(.031, .04, .04, [cx, cy, -2.805], '#453630').rotation.x = Math.PI / 2;

  const { block, round } = shapes(kit);
  const wood = '#452d2a';
  block([1.9, .052, .91], [tx, top - .033, tz], wood, .018);
  for (const sx of [-1, 1]) for (const sz of [-1, 1]) {
    block([.082, .71, .082], [tx + .84 * sx, floor + .355, tz + .35 * sz], wood);
  }
  const linen = paint('linen', .88);
  linen.albedoTexture = linenPrint(scene); linen.backFaceCulling = false; linen.twoSidedLighting = true;
  kit.add(tablecloth(scene), linen);
  shadow(tx, floor, tz, 3.17, 1.95);

  function chair(x: number, z: number, angle: number) {
    const c = Math.cos(angle), s = Math.sin(angle);
    const at = (u: number, y: number, v: number): Point => [x + u * c + v * s, floor + y, z + v * c - u * s];
    block([.463, .078, .46], at(0, .432, 0), ivory, .036).rotation.y = angle;
    const back = block([.463, .601, .074], at(0, .715, -.244), ivory, .036);
    back.rotation.set(-.155, angle, 0);
    block([.457, .013, .074], at(0, .948, -.281), '#e5dccd').rotation.y = angle;
    // One continuous polished U-shaped sled, folded up at the front edge.
    const rail = (side: number) => [[-.17, .398], [.143, .398], [.184, .375], [.191, .328],
      [.183, .064], [.176, .031], [.15, .014], [-.176, .014], [-.207, .014]]
      .map(([v, y]) => new Vector3(...at(.185 * side, y, v)));
    tube([...rail(-1), ...rail(1).reverse()], .014, '#c9c7c5', chrome);
    shadow(x, floor, z, .92, .83);
  }
  for (const side of [-1, 1]) {
    chair(tx + side * .477, tz - .674, side * .036);
    chair(tx + side * .477, tz + .713, Math.PI + side * .085);
    chair(tx + side * 1.143, tz, -side * Math.PI / 2);
  }

  const vx = tx - .19;
  shadow(vx, top, tz, .43, .38);
  for (const [y, h, d, base, color] of [[.04, .08, .158, .121, '#4b5059'], [.134, .112, .162, .158, '#74757c'],
    [.213, .047, .114, .162, '#514c52'], [.251, .03, .123, .114, '#393538']] as const) {
    round(h, d, base, [vx, top + y, tz], color);
  }
  const heads: Vector3[] = [];
  for (let i = 0; i < 9; i++) {
    const a = i * 2.4, r = .15 * Math.sqrt(i / 8);
    const head = new Vector3(vx + r * Math.cos(a), top + .505 - .014 * i, tz + r * Math.sin(a));
    heads.push(head);
    tube([new Vector3(vx, top + .18, tz), head], .005, '#50602b');
    const leaf = tint(kit.sphere([.12, .023, .046], [vx + .109 * Math.cos(a), top + .33 + .024 * Math.sin(i), tz + .109 * Math.sin(a)], finish, 'world', 4), '#58702e');
    leaf.rotation.set(.2, -a, -.32);
  }
  kit.add(bouquet(scene, heads), finish);

  // Painted pumpkin cut-outs on little wood stands, beside the flowers.
  for (const [dx, dz, paint] of [[-.255, .197, '#af3641'], [-.008, -.212, '#d37241']] as const) {
    const x = tx + dx, z = tz + dz;
    block([.166, .015, .059], [x, top + .009, z], '#ca9766');
    for (const i of [-2, -1, 0, 1, 2]) {
      const lobe = tint(kit.sphere([.089, .185 - .015 * Math.abs(i), .033],
        [x + i * .042, top + .097, z - .003 * Math.abs(i)], finish, 'world', 5), paint);
      lobe.rotation.z = -.072 * i;
    }
    block([.025, .063, .02], [x + .012, top + .202, z], '#8e4e38').rotation.z = -.37;
    shadow(x, top, z, .36, .16);
  }
  block([.174, .012, .154], [tx - .684, top + .007, tz - .089], '#30363c', .004).rotation.y = -.24;
  block([.041, .006, .158], [tx - .684, top + .016, tz - .089], '#cea457', .002).rotation.y = -.24;
  const roll = tx + .133;
  round(.239, .127, .127, [roll, top + .12, tz - .087], '#fff9eb');
  round(.004, .04, .04, [roll, top + .24, tz - .087], '#776457');
  shadow(roll, top, tz - .087, .28, .28);
  for (const [dx, dz, color] of [[-.52, .212, '#ca8982'], [.32, .171, '#69a5ac'], [.654, -.107, '#8096b5']] as const) {
    const x = tx + dx, z = tz + dz;
    round(.094, .088, .074, [x, top + .047, z], color);
    round(.005, .089, .089, [x, top + .095, z], ivory);
    round(.003, .077, .077, [x, top + .098, z], '#554134');
    tube([.078, .08, .069, .037, .024, .028].map((y, i) =>
      new Vector3(x + [.04, .063, .073, .069, .053, .035][i], top + y, z)), .006, color);
    shadow(x, top, z, .234, .19);
  }
}
