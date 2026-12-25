import { FreeCamera } from '@babylonjs/core/Cameras/freeCamera.js';
import { Vector3 } from '@babylonjs/core/Maths/math.js';
import type { Scene } from '@babylonjs/core/scene';
import { HOME_BLOCK } from './traversal/home-block.ts';
import { STORY_HOME } from './contact-walk.ts';
import { HERO_EVENT } from './traversal/hero.ts';
import type { HeroState } from './traversal/hero.ts';
import { clipBoom } from './traversal/world.ts';
import type { TraversalWorld } from './traversal/world.ts';

export interface CameraSubject {
  hero: HeroState;
  /** Interpolated feet position. */
  x: number; y: number; z: number;
  events: number;
  /** The player's house is drawn cut open; the boom may rise over its low walls. */
  cutaway: boolean;
  /** Extra metres of boom a scene asks for while something big needs to stay in frame. */
  pull?: number;
}

const BASE_FOV = 1.03;
// The 1.43 m stand-in walks through a 2 m opening. Keeping the shoulder within
// the jamb allows the whole passage to play in a single shot with the roof on.
const APPROACH_PITCH = 0.226;
const APPROACH_REACH = 2.61;
const SHOULDER = 0.715;
const LENS_CLEARANCE = 0.16;
const armDamping = (dt: number) => 1 - Math.exp(-6 * dt);

// Add the monitor, the visible trim and the lid overhang to the camera
// sweep only. Preserve the original walking and interaction footprints.
const contactWorld: TraversalWorld = {
  ...STORY_HOME,
  solids: [...STORY_HOME.solids,
    { id: 'pod-lid', kind: 'prop', minX: 2.555, maxX: 4.445, minY: 1.03, maxY: 2.21, minZ: -0.64, maxZ: 0.64 },
    { id: 'monitor', kind: 'prop', minX: -4.64, maxX: -3.36, minY: 1.02, maxY: 1.90, minZ: 1.27, maxZ: 1.43 },
    ...[-1.04, 1.04].map(z => ({ id: 'trim-' + z, kind: 'wall' as const,
      minX: -0.66, maxX: -0.34, minY: 0.15, maxY: 2.44, minZ: z - 0.06, maxZ: z + 0.06 })),
  ],
};
/** Framing for a lab that needs to see more of the floor around the hero. */
export interface CameraFraming { distance?: number; pitch?: number; autoTurn?: boolean; }
/**
 * Above an ordinary run (4.6 m/s) and an ordinary jump (5.2 m/s): only sprints, hops, bounces
 * and swings turn the camera. Otherwise a jump while strafing would rotate the view, and with
 * it the meaning of "right", curving the hero.
 */
const FOLLOW_SPEED = 5.6;

/**
 * A damped chase camera. Mouse and keyboard turn it; while the hero runs on suit power,
 * flies or swings it eases behind the direction of travel, widens with speed and never
 * passes through the level. It observes the hero and owns no gameplay state.
 */
export function createThirdPersonCamera(scene: Scene, world: TraversalWorld = HOME_BLOCK, framing: CameraFraming = {}) {
  const BASE_DISTANCE = framing.distance ?? 3.8;
  const BASE_PITCH = framing.pitch ?? 0.39;
  const camera = new FreeCamera('navigation.follow-camera', new Vector3(0, 2.4, -4), scene);
  camera.inputs.clear();
  camera.minZ = 0.08;
  camera.maxZ = 900;
  camera.fov = BASE_FOV;
  let yaw = 0;
  let pitch = BASE_PITCH;
  let yawError = 0;
  let pitchError = 0;
  let turnProgress = 1, remainingTurn = 0, turnDuration = 0.18;
  let approach = false;
  let insideAvatar = false;
  let lateral = SHOULDER;
  let distance = BASE_DISTANCE;
  let boom = BASE_DISTANCE;
  let manual = 0;
  let dip = 0;
  let clipped = false;
  let initialized = false;
  const focus = new Vector3();
  const pivot = new Vector3();
  const probe = new Vector3();
  const wrap = (angle: number) => Math.atan2(Math.sin(angle), Math.cos(angle));
  // Test the arm from a point on the actor, never from an offset focus
  // that could already be on the wrong side of a thin wall.
  const shoulderView = (subject: CameraSubject, heading: number, angle: number, dt: number, instant: boolean) => {
    const height = subject.y + 1.24;
    pivot.set(subject.x, instant ? height : pivot.y + (height - pivot.y) * (1 - Math.exp(-16 * dt)), subject.z);
    const rightX = Math.cos(heading), rightZ = -Math.sin(heading);
    const forwardX = -rightZ * Math.cos(angle), forwardZ = rightX * Math.cos(angle);
    const down = Math.sin(angle);
    const point = (reach: number, side: number) => probe.set(
      pivot.x - forwardX * reach + rightX * side,
      pivot.y + down * reach,
      pivot.z - forwardZ * reach + rightZ * side,
    );
    const sweep = (reach: number, side: number) => clipBoom(world === HOME_BLOCK ? contactWorld : world, pivot,
      point(reach, side), false, LENS_CLEARANCE);
    const recover = instant ? 1 : armDamping(dt);
    const reach = instant ? APPROACH_REACH : boom + (APPROACH_REACH - boom) * recover;
    const side = instant ? SHOULDER : lateral + (SHOULDER - lateral) * recover;
    const clear = sweep(reach, side);
    // Ease back out from obstacles, but tuck in immediately. Near a jamb
    // prefer losing shoulder width to a sudden close-up. With a pod behind
    // the actor keep lateral clearance even as the arm retracts.
    boom = reach;
    lateral = side;
    if (clear < 1) {
      const central = sweep(reach, 0);
      if (central >= clear) {
        boom = reach * central;
        lateral = Math.min(side, boom * 0.63);
        if (sweep(boom, lateral) < 1) {
          let lo = 0, hi = lateral;
          for (let i = 0; i < 5; i++) {
            const mid = (lo + hi) / 2;
            if (sweep(boom, mid) < 1) hi = mid; else lo = mid;
          }
          lateral = lo;
        }
      } else {
        boom *= clear;
        lateral *= clear;
      }
    }
    clipped = boom < APPROACH_REACH - 0.01 || lateral < SHOULDER - 0.01;
    camera.position.copyFrom(point(boom, lateral));
    // The aim stays almost parallel to travel. Looking straight at the
    // player would put their head over the signal as they approach it.
    const offset = lateral * 0.72;
    if (boom < 0.001) focus.set(pivot.x + forwardX, pivot.y - down, pivot.z + forwardZ);
    else focus.set(pivot.x + rightX * offset, pivot.y, pivot.z + rightZ * offset);
    camera.fov = BASE_FOV;
  };
  return {
    camera,
    get insideAvatar() { return insideAvatar; },
    setApproach(value: boolean) {
      if (approach === value) return;
      approach = value;
      pitch = approach ? APPROACH_PITCH : BASE_PITCH;
      yawError = pitchError = manual = dip = remainingTurn = 0;
      turnProgress = 1;
      initialized = insideAvatar = false;
    },
    get yaw() { return yaw; },
    rotate(deltaYaw: number, deltaPitch = 0) {
      if (!Number.isFinite(deltaYaw) || !Number.isFinite(deltaPitch)) return;
      yaw = wrap(yaw + deltaYaw);
      pitch = approach ? Math.max(-0.1, Math.min(0.78, pitch + deltaPitch)) : Math.max(0.12, Math.min(1.05, pitch + deltaPitch));
      manual = 1.6;
    },
    recenter(player: { yaw: number }) {
      if (!Number.isFinite(player.yaw)) return;
      // Steering changes immediately. Only the visible orbit eases along the
      // shortest arc, so holding forward after R does not curve the path.
      yawError = wrap(yaw + yawError * remainingTurn - player.yaw);
      yaw = wrap(player.yaw);
      const level = approach ? APPROACH_PITCH : BASE_PITCH;
      pitchError = pitchError * remainingTurn + pitch - level;
      turnDuration = 0.18 + 0.14 * Math.max(Math.abs(yawError), Math.abs(pitchError));
      turnProgress = 0;
      remainingTurn = 1;
      pitch = level;
      manual = 0;
    },
    update(subject: CameraSubject, delta: number, reducedMotion: boolean, snap = false) {
      const { hero } = subject;
      const dt = Number.isFinite(delta) ? Math.max(0, delta) : 0;
      // Start and finish with zero angular speed, including a full turn
      // back toward the desk. Manual input remains available throughout.
      turnProgress = !initialized || snap || reducedMotion ? 1 : Math.min(1, turnProgress + dt / turnDuration);
      remainingTurn = 1 - turnProgress * turnProgress * (3 - 2 * turnProgress);
      const inclination = pitch + pitchError * remainingTurn;
      if (approach) {
        shoulderView(subject, yaw + yawError * remainingTurn, inclination, dt, !initialized || snap);
        insideAvatar = Math.hypot(boom, lateral) < (insideAvatar ? 0.50 : 0.38);
        camera.setTarget(focus);
        initialized = true;
        return;
      }
      const flat = Math.hypot(hero.vx, hero.vz);
      const speed = Math.hypot(flat, hero.vy);
      const fast = Math.max(0, Math.min(1, (flat - 5) / 9));
      manual = Math.max(0, manual - dt);
      // Ease behind the direction of travel only for deliberate fast movement, so a walk
      // with plain keys keeps a steady frame and camera-relative keys stay predictable.
      const driven = hero.mode !== 'ground' || hero.powerHeld;
      if (framing.autoTurn !== false && driven && manual <= 0 && flat > FOLLOW_SPEED && !snap) {
        const follow = (1.1 + fast * 1.5) * (hero.mode === 'swing' ? 1.25 : 1);
        yaw = wrap(yaw + wrap(Math.atan2(hero.vx, hero.vz) - yaw) * (1 - Math.exp(-follow * dt)));
      }
      if (subject.events & HERO_EVENT.land) dip = Math.min(0.5, hero.impact * 0.02);
      dip = Math.max(0, dip - dt * 1.9);
      const lead = reducedMotion ? 0 : Math.min(1.5, flat * 0.1);
      const target = new Vector3(
        subject.x + (flat > 0.01 ? hero.vx / flat * lead : 0),
        subject.y + 1.4 - (reducedMotion ? 0 : dip),
        subject.z + (flat > 0.01 ? hero.vz / flat * lead : 0));
      if (!initialized || snap) focus.copyFrom(target);
      else {
        const side = 1 - Math.exp(-12 * dt);
        const rise = 1 - Math.exp(-(hero.mode === 'ground' ? 14 : 8) * dt);
        focus.x += (target.x - focus.x) * side;
        focus.z += (target.z - focus.z) * side;
        focus.y += (target.y - focus.y) * rise;
      }
      const wantDistance = BASE_DISTANCE + fast * 1.6 + (hero.mode === 'swing' ? 0.9 : 0) + Math.max(0, subject.pull ?? 0);
      distance = !initialized || snap ? wantDistance : distance + (wantDistance - distance) * (1 - Math.exp(-3 * dt));
      // Look slightly up the arc while rising and down while falling fast.
      const tilt = reducedMotion ? 0 : Math.max(-0.14, Math.min(0.2, -hero.vy * 0.008));
      const angle = Math.max(0.1, Math.min(1.1, inclination + tilt));
      const orbit = yaw + yawError * remainingTurn;
      const horizontal = Math.cos(angle) * distance;
      const desired = { x: focus.x - Math.sin(orbit) * horizontal, y: focus.y + Math.sin(angle) * distance, z: focus.z - Math.cos(orbit) * horizontal };
      const clear = clipBoom(world, focus, desired, subject.cutaway);
      clipped = clear < 0.999;
      const allowed = Math.max(0.01, distance * clear);
      // Pull in at once, ease back out, so the camera never rests inside a wall.
      boom = !initialized || snap || allowed < boom ? allowed : boom + (allowed - boom) * (1 - Math.exp(-5 * dt));
      insideAvatar = boom < (insideAvatar ? 0.5 : 0.38);
      const scale = boom / distance;
      camera.position.set(focus.x + (desired.x - focus.x) * scale, focus.y + (desired.y - focus.y) * scale, focus.z + (desired.z - focus.z) * scale);
      camera.setTarget(focus);
      const wantFov = reducedMotion ? BASE_FOV : BASE_FOV + Math.min(0.24, Math.max(0, speed - 5.5) * 0.022);
      camera.fov = !initialized || snap ? wantFov : camera.fov + (wantFov - camera.fov) * (1 - Math.exp(-4 * dt));
      initialized = true;
    },
    snapshot: () => ({ yaw, pitch, clipped, distance: boom, fov: camera.fov, position: { x: camera.position.x, y: camera.position.y, z: camera.position.z }, focus: { x: focus.x, y: focus.y, z: focus.z } }),
  };
}
