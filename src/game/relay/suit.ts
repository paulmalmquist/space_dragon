import type { Scene } from '@babylonjs/core/scene';
import { Color3 } from '@babylonjs/core/Maths/math.color';
import { Vector3 } from '@babylonjs/core/Maths/math.vector';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { HERO_EVENT, type HeroState } from '../traversal/hero';

type Ring = [height: number, radiusX: number, radiusZ: number, centerZ?: number, centerX?: number];
type Point = [x: number, y: number, z: number];
type Geometry = { positions: number[]; colors: number[]; indices: number[] };

const tau = 2 * Math.PI;
const limit = (n: number, lo = 0, hi = 1) => Math.max(lo, Math.min(hi, n));
const mix = (a: number, b: number, t: number) => a + (b - a) * t;
const ease = (t: number) => t * t * (3 - 2 * t);
const damp = (rate: number, dt: number) => 1 - Math.exp(-rate * dt);
const wrap = (a: number) => Math.atan2(Math.sin(a), Math.cos(a));
const blue = '#2157ae', brightBlue = '#387be1', red = '#e74338', oxblood = '#8a2830';
const navy = '#14243b', rubber = '#222c39', alloy = '#98afbd', pearl = '#e1eced', visor = '#183c53';

/** Moulded elliptical sections, with their centre and width changing along the body. */
function shell(g: Geometry, shade: Color3, rings: Ring[], sides = 16, roundness = 0.8) {
  const offset = g.positions.length / 3;
  for (const [y, rx, rz, cz = 0, cx = 0] of rings) {
    for (let i = 0; i < sides; i++) {
      const s = Math.sin(i * tau / sides), c = Math.cos(i * tau / sides);
      g.positions.push(cx + rx * Math.sign(s) * Math.pow(Math.abs(s), roundness), y,
        cz + rz * Math.sign(c) * Math.pow(Math.abs(c), roundness));
      g.colors.push(shade.r, shade.g, shade.b, 1);
    }
  }
  for (let row = 0; row < rings.length - 1; row++) {
    for (let i = 0; i < sides; i++) {
      const a = offset + row * sides + i, b = offset + row * sides + (i + 1) % sides;
      g.indices.push(a, a + sides, b, b, a + sides, b + sides);
    }
  }
  const last = offset + (rings.length - 1) * sides;
  for (let i = 1; i < sides - 1; i++) {
    g.indices.push(offset, offset + i, offset + i + 1, last, last + i + 1, last + i);
  }
}

/** A convex stamped panel with a raised centre. All coordinates are in the receiving bone's frame. */
function stamp(g: Geometry, color: Color3, points: Point[], relief: number) {
  const start = g.positions.length / 3;
  let x = 0, y = 0, z = 0, area = 0;
  for (let i = 0; i < points.length; i++) {
    const p = points[i], q = points[(i + 1) % points.length];
    x += p[0]; y += p[1]; z += p[2]; area += p[0] * q[1] - q[0] * p[1];
    g.positions.push(...p);
    g.colors.push(color.r, color.g, color.b, 1);
  }
  const center = start + points.length;
  g.positions.push(x / points.length, y / points.length, z / points.length + relief);
  g.colors.push(color.r, color.g, color.b, 1);
  for (let i = 0; i < points.length; i++) {
    const a = start + i, b = start + (i + 1) % points.length;
    if (area * relief > 0) g.indices.push(center, b, a);
    else g.indices.push(center, a, b);
  }
}

export function createSuit(scene: Scene) {
  const armor = new PBRMaterial('relay.suit.lacquer', scene);
  armor.albedoColor = Color3.White();
  armor.metallic = 0.21;
  armor.roughness = 0.34;
  armor.clearCoat.isEnabled = true;
  armor.clearCoat.intensity = 0.52;
  armor.clearCoat.roughness = 0.23;
  const lights = new StandardMaterial('relay.suit.emitters', scene);
  lights.disableLighting = true;
  lights.emissiveColor = new Color3(0.39, 1.0, 1.0);
  const materialColors = new Map<string, Color3>();
  const batches = new Map<TransformNode, [Geometry, Geometry]>();
  const geometry = (): Geometry => ({ positions: [], colors: [], indices: [] });
  function color(hex: string) {
    let cached = materialColors.get(hex);
    if (!cached) {
      cached = Color3.FromHexString(hex).toLinearSpace();
      materialColors.set(hex, cached);
    }
    return cached;
  }
  function bone(name: string, parent: TransformNode | null, x: number, y: number, z: number) {
    const node = new TransformNode('relay.suit.' + name, scene);
    node.parent = parent;
    node.position.set(x, y, z);
    batches.set(node, [geometry(), geometry()]);
    return node;
  }
  function mold(node: TransformNode, shade: string, rings: Ring[], sides = 16, roundness = 0.8) {
    shell(batches.get(node)![0], color(shade), rings, sides, roundness);
  }
  function panel(node: TransformNode, shade: string, points: Point[], relief: number, lit = false) {
    stamp(batches.get(node)![lit ? 1 : 0], color(shade), points, relief);
  }
  function mirrored(node: TransformNode, side: number, shade: string, points: Point[], relief: number, lit = false) {
    panel(node, shade, points.map(([x, y, z]) => [x * side, y, z]), relief, lit);
  }

  const root = bone('root', null, 0, 0, 0);
  const hipHeight = 0.757, thighLength = 0.401, shinLength = 0.391;
  const hips = bone('hips', root, 0, hipHeight, 0);
  const chest = bone('thorax', hips, 0, 0.035, 0);
  const head = bone('helmet', chest, 0, 0.53, 0.01);
  // Flexible belted waist, separate abdominal tiles, and offset neck seal.
  mold(hips, rubber, [[-0.075, 0.105, 0.095], [-0.025, 0.16, 0.117], [0.07, 0.17, 0.108], [0.14, 0.13, 0.095]]);
  mold(hips, navy, [[0.023, 0.164, 0.117], [0.032, 0.175, 0.126], [0.07, 0.167, 0.119]]);
  mold(chest, navy, [[0.018, 0.139, 0.103], [0.10, 0.148, 0.117], [0.17, 0.173, 0.121],
    [0.3, 0.216, 0.128], [0.40, 0.227, 0.113], [0.457, 0.135, 0.088]]);
  for (let i = 0; i < 3; i++) {
    const y = 0.077 + i * 0.045;
    mold(chest, i === 0 ? oxblood : blue, [[y, 0.13 + i * 0.009, 0.118], [y + 0.014, 0.149 + i * 0.009, 0.127],
      [y + 0.038, 0.142 + i * 0.009, 0.12]], 16);
  }
  mold(chest, rubber, [[0.422, 0.078, 0.076], [0.446, 0.085, 0.08], [0.543, 0.067, 0.064]]);
  // The diverging flight vanes and central illuminated keel are readable from the chase camera.
  for (const side of [-1, 1]) {
    mirrored(chest, side, blue, [[0.01, 0.218, -0.122], [0.176, 0.233, -0.109], [0.209, 0.378, -0.075],
      [0.139, 0.437, -0.082], [0.018, 0.399, -0.137]], -0.045);
    mirrored(chest, side, red, [[0.045, 0.264, -0.164], [0.155, 0.338, -0.141], [0.18, 0.401, -0.107],
      [0.094, 0.362, -0.155]], -0.013);
    mirrored(chest, side, pearl, [[0.052, 0.269, -0.168], [0.138, 0.323, -0.151],
      [0.146, 0.341, -0.149], [0.069, 0.298, -0.166]], -0.003);
    // Overlapping lumbar plates cover the flexible waist below the flight vanes.
    for (let i = 0; i < 2; i++) {
      const y = 0.076 + i * 0.053;
      mirrored(chest, side, i ? blue : navy, [[0.018, y + 0.004, -0.133], [0.116, y + 0.022, -0.102],
        [0.139, y + 0.063, -0.089], [0.025, y + 0.05, -0.13]], -0.013);
    }
    mirrored(chest, side, brightBlue, [[0.009, 0.235, 0.134], [0.149, 0.217, 0.116], [0.204, 0.337, 0.095],
      [0.143, 0.4, 0.107], [0.013, 0.355, 0.142]], 0.038);
    mirrored(chest, side, red, [[0.019, 0.333, 0.158], [0.14, 0.381, 0.134], [0.16, 0.417, 0.1],
      [0.039, 0.374, 0.14]], 0.008);
  }
  panel(chest, alloy, [[-0.039, 0.352, -0.151], [0, 0.393, -0.153], [0.039, 0.352, -0.151],
    [0.022, 0.202, -0.146], [0, 0.154, -0.128], [-0.022, 0.202, -0.146]], -0.023);
  panel(chest, pearl, [[-0.012, 0.334, -0.176], [0, 0.365, -0.175], [0.012, 0.334, -0.176],
    [0, 0.225, -0.164]], -0.003, true);
  panel(chest, alloy, [[-0.025, 0.34, 0.15], [0, 0.371, 0.157], [0.025, 0.34, 0.15], [0, 0.282, 0.155]], 0.006);

  // Helmet has a single continuous optical band, a mechanical jaw and an asymmetric red telemetry tag.
  mold(head, blue, [[-0.028, 0.071, 0.083, 0.013], [-0.007, 0.108, 0.108, 0.014],
    [0.052, 0.142, 0.137, 0.014], [0.126, 0.155, 0.146, 0.002], [0.194, 0.143, 0.138, -0.008],
    [0.24, 0.107, 0.11, -0.012], [0.264, 0.049, 0.061, -0.018], [0.267, 0.012, 0.018, -0.018]], 24);
  mold(head, visor, [[0.067, 0.132, 0.138, 0.019], [0.088, 0.155, 0.153, 0.018],
    [0.131, 0.159, 0.156, 0.011], [0.158, 0.15, 0.146, 0.002]], 24);
  for (const side of [-1, 1]) {
    mold(head, side > 0 ? red : brightBlue, [[0.065, 0.021, 0.04, -0.021, side * 0.138],
      [0.091, 0.025, 0.056, -0.022, side * 0.144], [0.155, 0.022, 0.049, -0.031, side * 0.141],
      [0.176, 0.013, 0.032, -0.031, side * 0.132]], 12);
    mirrored(head, side, brightBlue, [[0.014, 0.024, 0.129], [0.069, 0.017, 0.115], [0.112, 0.068, 0.113],
      [0.073, 0.082, 0.146], [0.027, 0.062, 0.153]], 0.013);
    mirrored(head, side, pearl, [[0.009, 0.135, 0.171], [0.121, 0.14, 0.13], [0.118, 0.127, 0.135],
      [0.021, 0.121, 0.173]], 0.005, true);
    mirrored(head, side, red, [[0.035, 0.194, -0.143], [0.077, 0.203, -0.121],
      [0.077, 0.238, -0.086], [0.046, 0.244, -0.102]], -0.008);
  }
  panel(head, pearl, [[-0.038, 0.092, -0.146], [0.038, 0.092, -0.146],
    [0.031, 0.101, -0.151], [-0.032, 0.101, -0.151]], -0.002, true);

  const arms = [-1, 1].map(side => {
    const shoulder = bone('shoulder' + side, chest, side * 0.221, 0.366, -0.002);
    const elbow = bone('elbow' + side, shoulder, 0, -0.25, 0);
    const wrist = bone('wrist' + side, elbow, 0, -0.212, 0);
    mold(shoulder, rubber, [[-0.245, 0.048, 0.05], [-0.181, 0.056, 0.061], [-0.084, 0.058, 0.074], [0.018, 0.066, 0.073]]);
    mold(shoulder, side === 1 ? red : blue, [[-0.122, 0.06, 0.074, 0, side * 0.009],
      [-0.088, 0.087, 0.093, 0, side * 0.01], [-0.004, 0.096, 0.098], [0.044, 0.077, 0.081],
      [0.069, 0.038, 0.049]], 16);
    mold(shoulder, side === 1 ? pearl : brightBlue, [[-0.092, 0.0875, 0.0935, 0, side * 0.01],
      [-0.08, 0.089, 0.095, 0, side * 0.01]], 16);
    mold(elbow, rubber, [[-0.207, 0.039, 0.044], [-0.117, 0.051, 0.055], [-0.035, 0.062, 0.057], [0.023, 0.049, 0.047]]);
    mold(elbow, blue, [[-0.196, 0.044, 0.053], [-0.169, 0.051, 0.062], [-0.084, 0.069, 0.074, -0.004],
      [-0.033, 0.065, 0.066], [-0.017, 0.055, 0.049]], 14);
    mirrored(elbow, side, brightBlue, [[0.012, -0.163, -0.065], [0.048, -0.12, -0.058],
      [0.056, -0.048, -0.05], [0.01, -0.07, -0.079]], -0.011);
    mold(elbow, red, [[-0.18, 0.051, 0.06], [-0.167, 0.054, 0.065], [-0.154, 0.054, 0.064]], 14);
    mold(wrist, rubber, [[-0.091, 0.032, 0.044, 0.016], [-0.077, 0.045, 0.056, 0.014],
      [-0.027, 0.05, 0.05], [0.019, 0.04, 0.043]], 12);
    mold(wrist, navy, [[-0.07, 0.015, 0.023, 0.044, side * -0.034], [-0.051, 0.022, 0.027, 0.042, side * -0.041],
      [-0.025, 0.019, 0.026, 0.024, side * -0.042]], 10);
    panel(wrist, pearl, [[-0.021, -0.06, 0.062], [0, -0.077, 0.065], [0.021, -0.06, 0.062],
      [0, -0.04, 0.058]], 0.004, true);
    return { side, shoulder, elbow, wrist };
  });
  const legs = [-1, 1].map(side => {
    const hip = bone('hip' + side, hips, side * 0.102, 0, 0);
    const knee = bone('knee' + side, hip, 0, -thighLength, 0);
    const ankle = bone('boot' + side, knee, 0, -shinLength, 0);
    mold(hip, navy, [[-0.37, 0.06, 0.066], [-0.295, 0.074, 0.079], [-0.139, 0.093, 0.101, -0.005],
      [-0.029, 0.089, 0.097], [0.032, 0.062, 0.067]], 16);
    mold(hip, blue, [[-0.299, 0.063, 0.065, 0.013], [-0.262, 0.081, 0.09, 0.011],
      [-0.12, 0.092, 0.103, 0.006], [-0.069, 0.078, 0.091, 0.002]], 16);
    mirrored(hip, side, brightBlue, [[0.019, -0.294, 0.068], [0.07, -0.232, 0.071],
      [0.073, -0.12, 0.085], [0.026, -0.157, 0.109]], 0.007);
    mirrored(hip, side, brightBlue, [[0.015, -0.269, -0.079], [0.069, -0.196, -0.064],
      [0.078, -0.099, -0.064], [0.029, -0.125, -0.104]], -0.009);
    mirrored(hip, side, alloy, [[0.035, -0.152, -0.099], [0.064, -0.13, -0.083],
      [0.066, -0.123, -0.082], [0.037, -0.144, -0.099]], -0.002);
    mold(knee, rubber, [[-0.365, 0.043, 0.05], [-0.241, 0.049, 0.06], [-0.159, 0.061, 0.075, -0.012],
      [-0.044, 0.073, 0.072], [0.032, 0.062, 0.064]], 14);
    mold(knee, blue, [[-0.307, 0.043, 0.049, 0.011], [-0.256, 0.054, 0.071, 0.009],
      [-0.135, 0.069, 0.084, -0.009], [-0.089, 0.066, 0.077, -0.005]], 14);
    mold(knee, red, [[-0.092, 0.052, 0.059, 0.015], [-0.062, 0.076, 0.074, 0.014],
      [0.011, 0.075, 0.076, 0.012], [0.041, 0.054, 0.054, 0.01]], 14);
    mold(ankle, navy, [[-0.079, 0.06, 0.119, 0.047], [-0.063, 0.069, 0.135, 0.047],
      [-0.023, 0.067, 0.136, 0.048], [0.007, 0.059, 0.084, 0.012], [0.036, 0.048, 0.06]], 16, 0.72);
    mold(ankle, blue, [[-0.038, 0.062, 0.129, 0.053], [-0.018, 0.066, 0.133, 0.056],
      [0.007, 0.057, 0.095, 0.037], [0.03, 0.052, 0.06, 0.006]], 16);
    panel(ankle, pearl, [[-0.033, -0.046, -0.084], [0.033, -0.046, -0.084],
      [0.026, -0.032, -0.084], [-0.026, -0.032, -0.084]], -0.004, true);
    return { side, hip, knee, ankle, footZ: 0, footY: 0.079 };
  });
  const palm = bone('tether-emitter', arms[1].wrist, 0, -0.059, 0.067);
  for (const [node, groups] of batches) {
    groups.forEach((group, index) => {
      if (!group.indices.length) return;
      const mesh = new Mesh(node.name + (index ? '.light' : '.plates'), scene);
      const data = new VertexData();
      data.positions = group.positions;
      data.indices = group.indices;
      data.colors = group.colors;
      data.normals = [];
      VertexData.ComputeNormals(group.positions, group.indices, data.normals);
      data.applyToMesh(mesh);
      mesh.material = index ? lights : armor;
      mesh.parent = node;
      mesh.isPickable = false;
      mesh.metadata = { caster: true };
      mesh.receiveShadows = true;
    });
  }
  const hand = new Vector3();
  let age = 0, phase = 0, climbPhase = 0, land = 0, flash = 0, yaw = 0, lastYaw = 0, initialized = false;
  let air = 0, swing = 0, climb = 0, catchWeight = 0, bank = 0;
  function update(hero: HeroState, events: number, dt: number) {
    dt = limit(dt, 0, 0.1);
    age += dt;
    const speed = Math.hypot(hero.vx, hero.vz);
    const run = limit(speed / 8.2);
    const ground = hero.mode === 'ground';
    const response = damp(14, dt);
    if (!initialized || (events & HERO_EVENT.recover)) {
      yaw = lastYaw = hero.yaw;
      initialized = true;
    }
    const turn = dt > 0 ? wrap(hero.yaw - lastYaw) / dt : 0;
    lastYaw = hero.yaw;
    yaw += wrap(hero.yaw - yaw) * damp(22, dt);
    bank = mix(bank, limit(-turn * 0.025, -0.19, 0.19) * run, damp(8, dt));
    root.position.set(hero.x, hero.y, hero.z);
    root.rotation.y = yaw;
    air = mix(air, hero.mode === 'air' ? 1 : 0, response);
    swing = mix(swing, hero.mode === 'swing' ? 1 : 0, response);
    climb = mix(climb, hero.mode === 'climb' ? 1 : 0, response);
    catchWeight = mix(catchWeight, hero.mode === 'catch' ? 1 : 0, response);
    if (events & (HERO_EVENT.land | HERO_EVENT.mantle)) land = limit(0.45 + hero.impact / 21);
    if (events & (HERO_EVENT.attach | HERO_EVENT.hop | HERO_EVENT.bounce)) flash = 1;
    land *= Math.exp(-9 * dt);
    flash *= Math.exp(-6 * dt);
    const cycle = 1.05 + 2.25 * run;
    const duty = 0.5 - 0.28 * run;
    if (ground) phase = (phase + speed * dt / cycle) % 1;
    if (hero.mode === 'climb') climbPhase += (Math.abs(hero.vy) + speed) * dt * 4.1;
    const gait = limit(speed / 0.85);
    const groundWeight = limit(1 - air - swing - climb - catchWeight);
    const beat = Math.cos(phase * tau);
    hips.position.y = hipHeight - land * 0.145 + groundWeight * gait * (0.012 - 0.023 * Math.cos(phase * tau * 2 - 1.2));
    chest.rotation.x = groundWeight * run * 0.24 + land * 0.47 - swing * 0.19 + climb * 0.06
      + air * limit(-hero.vy * 0.018, -0.16, 0.22);
    chest.rotation.z = bank + groundWeight * beat * gait * 0.038;
    chest.rotation.y = beat * gait * groundWeight * 0.13;
    chest.position.y = 0.035 + Math.sin(age * 2.1) * 0.005 * (1 - gait);
    head.rotation.x = -chest.rotation.x * 0.61 - swing * 0.16;
    head.rotation.y = limit(wrap(hero.yaw - yaw) * 0.53, -0.23, 0.23) - chest.rotation.y * 0.62;
    head.rotation.z = -chest.rotation.z * 0.57;
    const rising = limit(hero.vy / 7, -1, 1);
    for (const leg of legs) {
      const p = (phase + (leg.side > 0 ? 0 : 0.5)) % 1;
      const t = limit((p - duty) / (1 - duty));
      // Linear travel in stance cancels the controller's forward speed, even at 8.2 m/s.
      const stanceLength = cycle * duty;
      const travel = p < duty ? stanceLength * (0.5 - p / duty) : stanceLength * (ease(t) - 0.5);
      const lift = Math.sin(t * Math.PI);
      const swingLift = lift * lift * (0.11 + 0.23 * run);
      const wave = leg.side * Math.sin(climbPhase);
      const targetZ = travel * gait * groundWeight + air * (leg.side > 0 ? 0.21 : -0.12)
        + swing * (leg.side > 0 ? 0.16 : -0.22) + climb * (0.1 + wave * 0.053) + catchWeight * 0.07;
      const targetY = 0.08 + swingLift * gait * groundWeight + air * ((leg.side > 0 ? 0.21 : 0.11) + rising * 0.05)
        + swing * (leg.side > 0 ? 0.29 : 0.13) + climb * (0.24 + wave * 0.12) + catchWeight * 0.18;
      // Ground contact follows the exact stride. Blend only the free leg across movement modes.
      const blend = ground && groundWeight > 0.98 ? 1 : damp(24, dt);
      leg.footZ = mix(leg.footZ, targetZ, blend);
      leg.footY = mix(leg.footY, targetY, blend);
      const down = hips.position.y - leg.footY;
      const reach = limit(Math.hypot(down, leg.footZ), 0.085, thighLength + shinLength - 0.0001);
      const thighOffset = Math.acos(limit((thighLength ** 2 + reach ** 2 - shinLength ** 2) / (2 * thighLength * reach), -1, 1));
      leg.hip.rotation.x = -Math.atan2(leg.footZ, down) - thighOffset;
      leg.knee.rotation.x = Math.PI - Math.acos(limit((thighLength ** 2 + shinLength ** 2 - reach ** 2)
        / (2 * thighLength * shinLength), -1, 1));
      leg.ankle.rotation.x = -leg.hip.rotation.x - leg.knee.rotation.x + lift * gait * 0.32 * groundWeight
        + swing * 0.34 + climb * 0.25 + air * 0.22;
    }
    for (const { side, shoulder, elbow, wrist } of arms) {
      const forwardPump = side * beat * gait * (0.3 + 0.67 * run);
      const raised = side > 0;
      shoulder.rotation.x = groundWeight * (forwardPump - 0.08) + air * (raised ? -0.75 : 0.48)
        + swing * (raised ? -2.76 : 0.4) + climb * (-1.72 + side * Math.sin(climbPhase) * 0.61) - catchWeight * 0.52;
      shoulder.rotation.z = side * (0.10 + 0.07 * run + air * (0.25 - 0.13 * rising)
        + swing * (raised ? 0.08 : 0.27) + climb * 0.14 + catchWeight * 0.42);
      elbow.rotation.x = -0.26 - groundWeight * gait * (0.5 + 0.43 * run)
        - air * 0.45 - swing * (raised ? 0.07 : 0.72) - climb * (0.49 + side * Math.cos(climbPhase) * 0.28);
      wrist.rotation.y = side * (0.15 + swing * 0.36);
    }
    lights.emissiveColor.set(0.38 + flash * 0.4, 0.93 + flash * 0.45, 1.08 + flash * 0.45);
    palm.computeWorldMatrix(true);
    hand.copyFrom(palm.getAbsolutePosition());
  }
  return { update, hand };
}
