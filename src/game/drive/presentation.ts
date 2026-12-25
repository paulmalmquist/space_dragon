import { DEFAULT_DRIVE_CONFIG, DRIVE_STEP } from './config.ts';
import { MINIVAN_DRIVER_EYE } from './minivan-config.ts';

/** A visual sample only. Never pass this pose back into driving or save logic. */
export interface DrivePresentationPose { x: number; z: number; yaw: number; speed: number }
export interface DrivePoseSample extends DrivePresentationPose { elapsedSeconds: number }
export interface DrivePresentationOptions { paused?: boolean; snap?: boolean }
export interface DriveCameraPoint { x: number; y: number; z: number }

const clamp = (value: number, low: number, high: number) => Math.max(low, Math.min(high, value));
const angleDelta = (to: number, from: number) => Math.atan2(Math.sin(to - from), Math.cos(to - from));
const copyPose = (pose: Readonly<DrivePresentationPose>): DrivePresentationPose =>
  ({ x: pose.x, z: pose.z, yaw: pose.yaw, speed: pose.speed });

/** Interpolate the two most recent fixed ticks, with one tick of visual latency.
 * Callers reset their previous sample on deliberate reset, resume or inspection.
 * Discontinuity checks also catch automatic recovery without sliding across town.
 */
export function interpolateDrivePose(previous: Readonly<DrivePoseSample>, current: Readonly<DrivePoseSample>,
  alpha: number, options: Readonly<DrivePresentationOptions> = {}): DrivePresentationPose {
  const elapsed = current.elapsedSeconds - previous.elapsedSeconds;
  const travel = Math.hypot(current.x - previous.x, current.z - previous.z);
  const maximumTravel = Math.max(2, Math.max(Math.abs(previous.speed), Math.abs(current.speed)) * DRIVE_STEP * 2 + .5);
  const angle = angleDelta(current.yaw, previous.yaw);
  if (options.paused || options.snap || elapsed <= 0 || elapsed > DRIVE_STEP * 1.5 ||
    travel > maximumTravel || Math.abs(angle) > .5) return copyPose(current);
  const amount = Number.isFinite(alpha) ? clamp(alpha, 0, 1) : 1;
  return {
    x: previous.x + (current.x - previous.x) * amount,
    z: previous.z + (current.z - previous.z) * amount,
    yaw: previous.yaw + angle * amount,
    speed: previous.speed + (current.speed - previous.speed) * amount,
  };
}

/** Damping acts on visual steering only, never on semantic input or car handling. */
export function smoothDriveSteering(previous: number, desired: number, dt: number, paused = false): number {
  if (paused) return previous;
  const elapsed = Number.isFinite(dt) ? clamp(dt, 0, .1) : 0;
  const target = Number.isFinite(desired) ? clamp(desired, -1, 1) : 0;
  return previous + (target - previous) * (1 - Math.exp(-elapsed * 14));
}

/** Camera and body use the identical displayed pose. Only local framing/look may
 * ease; independently damping world position makes the car swim at uneven FPS.
 */
export function driveCameraFrame(pose: Readonly<DrivePresentationPose>, mode: 'chase' | 'dashboard',
  lookYaw = 0, lookPitch = 0, chaseDistance = 8.2): { position: DriveCameraPoint; target: DriveCameraPoint } {
  const forwardX = Math.sin(pose.yaw); const forwardZ = Math.cos(pose.yaw);
  const dashboard = mode === 'dashboard';
  const position = dashboard ? {
    x: pose.x + Math.cos(pose.yaw) * MINIVAN_DRIVER_EYE.x + forwardX * MINIVAN_DRIVER_EYE.z,
    y: MINIVAN_DRIVER_EYE.y,
    z: pose.z - Math.sin(pose.yaw) * MINIVAN_DRIVER_EYE.x + forwardZ * MINIVAN_DRIVER_EYE.z,
  } : { x: pose.x - forwardX * chaseDistance, y: 3.55, z: pose.z - forwardZ * chaseDistance };
  const heading = pose.yaw + lookYaw;
  const reach = dashboard ? 20 : chaseDistance + 8;
  return { position, target: {
    x: position.x + Math.sin(heading) * reach,
    y: dashboard ? position.y + Math.tan(lookPitch - .035) * 20 : 1.05 + lookPitch * 5,
    z: position.z + Math.cos(heading) * reach,
  } };
}

/** All response is in the local lens, boom length and aim. The displayed
 * chassis remains the one world-space anchor, including on uneven frames. */
export interface DriveChaseMotion {
  pose: DrivePresentationPose;
  pace: number;
  reverse: number;
  load: number;
  lead: number;
  leadRate: number;
}

function smoothStep(fraction: number) {
  const t = clamp(fraction, 0, 1);
  return t * t * (3 - 2 * t);
}

/** Use the van's actual turn, so controller, keyboard, assist and a player
 * choosing another street all get the same preview. No route or input reads. */
export function updateDriveChase(previous: Readonly<DriveChaseMotion> | undefined,
  pose: Readonly<DrivePresentationPose>, dt: number,
  options: Readonly<DrivePresentationOptions & { reducedMotion?: boolean }> = {}): DriveChaseMotion {
  const elapsed = Number.isFinite(dt) ? clamp(dt, 0, .1) : 0;
  const pace = clamp(pose.speed / DEFAULT_DRIVE_CONFIG.topSpeed, 0, 1);
  // The brief zero crossing during braking should not trigger parking framing.
  const reverse = smoothStep((-pose.speed - .2) / 2.2);
  const sample = copyPose(pose);
  const neutral = options.paused || options.reducedMotion;
  const turn = previous ? angleDelta(pose.yaw, previous.pose.yaw) : 0;
  const jumped = previous && Math.hypot(pose.x - previous.pose.x, pose.z - previous.pose.z) >
    Math.max(2, Math.max(Math.abs(previous.pose.speed), Math.abs(pose.speed)) * elapsed * 2 + .5);
  if (!previous || options.snap || neutral || jumped || Math.abs(turn) > .5) {
    return { pose: sample, pace: neutral ? 0 : pace, reverse: neutral ? 0 : reverse, load: 0, lead: 0, leadRate: 0 };
  }
  if (!elapsed) return { ...previous, pose: sample };

  const blend = (from: number, to: number, rate: number) => to + (from - to) * Math.exp(-elapsed * rate);
  const acceleration = (pose.speed - previous.pose.speed) / elapsed;
  // Off-road speed caps and collision corrections are discontinuities. Ignore
  // them for weight transfer rather than inventing a jolt from a single frame.
  const scale = acceleration > 0 ? DEFAULT_DRIVE_CONFIG.acceleration : DEFAULT_DRIVE_CONFIG.braking;
  const load = Math.abs(acceleration) > 20 ? 0 : clamp(acceleration / scale, -1, 1) * smoothStep(pose.speed / 4);

  // Exact critically damped response to a constant target over this frame.
  // A quick tap eases in, while sustained steering leads by at most 4.6 degrees.
  const target = .08 * Math.tanh(turn / elapsed / .5) * smoothStep((pose.speed - 1) / 7);
  const rate = 11;
  const error = previous.lead - target;
  const movement = (previous.leadRate + rate * error) * elapsed;
  const decay = Math.exp(-rate * elapsed);
  return {
    pose: sample, pace: blend(previous.pace, pace, 7), reverse: blend(previous.reverse, reverse, 5),
    load: blend(previous.load, load, 6),
    lead: target + (error + movement) * decay,
    leadRate: (previous.leadRate - rate * movement) * decay,
  };
}

/** Reverse exposes the road behind the bumper without spinning the camera.
 * Explicit looks take priority. The turn preview shrinks on narrow displays. */
export function driveChaseFrame(motion: Readonly<DriveChaseMotion>, lookYaw = 0, lookPitch = 0, aspect = 16 / 9) {
  const { pose, pace, reverse, load, lead } = motion;
  const distance = 8.2 + pace * 1.4 + load * .18 + reverse * 2.45;
  const fov = .88 + pace * .08 + reverse * .105;
  const automatic = 1 - smoothStep(Math.hypot(lookYaw / .35, lookPitch / .22));
  const yaw = lookYaw + automatic * lead * clamp(aspect / 1.2, 0, 1);
  // The chase target rises five metres per unit of manual pitch.
  const pitch = lookPitch + automatic * (load * .025 - reverse * .34);
  return { ...driveCameraFrame(pose, 'chase', yaw, pitch, distance), fov };
}
