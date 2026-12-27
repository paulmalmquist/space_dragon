import { Vector3 } from '@babylonjs/core/Maths/math.vector.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Scene } from '@babylonjs/core/scene.js';
import { assembly, bug, collar, enamel, foreleg, projector, rib } from './forge-parts.ts';
import { projection, radiance, threads } from './forge-light.ts';

const SEAT = 1.15; // the single SOS note, measured from the install action
const mix = (a: number, b: number, t: number) => a + (b - a) * t;
function ease(time: number, start: number, end: number) {
  const s = Math.max(0, Math.min(1, (time - start) / (end - start)));
  return s * s * (3 - 2 * s);
}

/** The presentation reads the mission stage. It never awards equipment, plays a
 * sound or advances time in the save. A restored save can seek to any pose. */
export function createForge(scene: Scene) {
  const root = new TransformNode('assembly.reunion', scene);
  root.setEnabled(false);
  const material = enamel(scene);
  const module = assembly(material), gimbal = collar(material), core = projector(material);
  const dragon = projection(scene), silk = threads(scene), glow = radiance(scene);
  for (const mesh of [module, core, dragon.mesh, silk.mesh, glow.mesh]) mesh.parent = root;
  gimbal.parent = module;

  const baseRib = rib(material);
  const ribs = Array.from({ length: 4 }, (_, i) => {
    const band = i ? baseRib.clone('assembly.rib.' + i) : baseRib;
    band.parent = dragon.mesh;
    band.position.set(.085 - i * .111, -.009 * i, 0);
    return band;
  });
  const bugs = Array.from({ length: 4 }, (_, i) => {
    const body = bug(material, i), arm = foreleg(material);
    body.parent = root;
    arm.parent = body;
    arm.position.set(-.081, -.023, -.076);
    return { body, arm };
  });

  // The first open amber collar in the original Core projection.
  const socket = new Vector3(.26, -.06, -.236);
  const destination = new Vector3(), lamp = new Vector3(.1, .43, .39);
  const start = new Vector3();
  core.position.set(.1, .14, .39);
  let elapsed = 0;

  function parade(age: number, clock: number) {
    bugs.forEach(({ body, arm }, i) => {
      const local = age - .25 - .125 * i;
      body.setEnabled(local > 0);
      if (local <= 0) return;
      const hatch = ease(local, 0, .33), line = ease(local, .05, 1.02);
      const salute = ease(age, 1.95, 2.17) - ease(age, 2.64, 2.98);
      const tidy = ease(local, 2.93, 3.35) - ease(local, 4.42, 4.94);
      const nap = ease(local, 4.86, 6.24);
      const lane = i - 1.5, wave = Math.sin(clock * 5 + i);
      const bounce = Math.sin(Math.PI * line) * .4;
      const x = lane * (.45 + .14 * tidy) + .095 * wave * tidy;
      const y = .935 + .034 * wave + .101 * salute - .26 * tidy;
      body.position.set(
        mix(mix(destination.x, x, line), .1 + lane * .235, nap),
        mix(mix(destination.y, y, line) + bounce, .522 + (i % 2) * .034, nap),
        mix(mix(destination.z - .14, -.67, line) - bounce, .12 + .14 * (i % 2), nap),
      );
      body.scaling.setAll(hatch * (1.37 - .37 * nap));
      body.rotation.set(-.16 + .26 * salute - .1 * nap, .18 * lane + wave * tidy,
        (1 - line) * lane * 1.45 + .12 * wave * (1 - .75 * nap) - .19 * salute + lane * .19 * nap);
      arm.rotation.z = 1.76 - 2.86 * salute + tidy * wave * .58;
    });
  }

  return {
    update(stage: string, time: number, dt: number, still: boolean, _placed: number) {
      const carry = stage === 'carry', complete = stage === 'complete';
      const active = carry || complete || stage === 'install';
      root.setEnabled(active);
      if (!active) return;
      if (!still) elapsed += Math.min(.1, dt);
      const clock = still ? 0 : elapsed;
      const frame = still ? 10 : time;
      const age = complete ? frame - SEAT : -SEAT;
      // A gentle pull, then a short mechanical snap over the last 110 ms.
      const approach = .89 * ease(age, -.79, -.115) + .11 * ease(age, -.11, 0);
      const lift = ease(age, -.015, .88);
      const hover = Math.sin(clock * 1.93);
      const yaw = .52 - .094 * lift + Math.sin(clock * .7) * .048;
      core.setEnabled(!carry);
      dragon.mesh.setEnabled(!carry);
      dragon.mesh.position.set(.1, 1.91 + .04 * lift + .034 * hover, .39);
      dragon.mesh.rotation.y = yaw;
      dragon.mesh.scaling.setAll(1.39);
      dragon.update(clock, lift, age);
      Vector3.TransformCoordinatesToRef(socket, dragon.mesh.computeWorldMatrix(true), destination);

      // The module meets the socket along a short arc before the wings open.
      // Keep it on the camera side of the hull for the whole approach.
      const arc = Math.sin(approach * Math.PI);
      const flourish = carry ? 1 - ease(frame, 0, .65) : 0;
      const size = carry ? 1.36 - .74 * flourish : mix(.84, .476, approach);
      if (carry) start.set(0, 1.59 + .073 * hover, -.46);
      else start.set(-1.22, .91 + .049 * hover, -.54);
      Vector3.LerpToRef(start, destination, approach, module.position);
      module.position.y += arc * .216;
      module.position.z -= arc * .285;
      module.rotation.set(.18 * (1 - approach), mix(-.26 + .23 * Math.sin(clock * .92), yaw, approach),
        flourish * 1.2 + (1 - approach) * Math.sin(clock) * .1 + arc * .28);
      module.scaling.setAll(size);
      gimbal.rotation.z = .54 * (clock - Math.max(0, age)) + .85 * approach;
      gimbal.rotation.x = Math.sin(clock) * .27 * (1 - approach);

      const reach = ease(age, -1.15, -.63);
      silk.update(clock, reach, ease(age, -1.15, -.97) - ease(age, -.31, -.085), module.position, destination);
      glow.update(clock, module.position, size, lamp, destination, age < 0 ? 1 : ease(age, 0, 1.05), !carry);
      ribs.forEach((band, i) => {
        const lock = ease(age, i * .086, i * .086 + .36);
        band.setEnabled(lock > 0);
        band.scaling.setAll(lock * (1 - i * .04));
        band.rotation.x = (1 - lock) * .8;
      });
      parade(age, clock);
    },
  };
}
