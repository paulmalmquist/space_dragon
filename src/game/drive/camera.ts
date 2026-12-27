import type { DepartureFrame } from './departure';
import { FreeCamera } from '@babylonjs/core/Cameras/freeCamera';
import { ArcRotateCamera } from '@babylonjs/core/Cameras/arcRotateCamera';
import { Vector3 } from '@babylonjs/core/Maths/math';
import type { Scene } from '@babylonjs/core/scene';
import { driveCameraFrame, driveChaseFrame, updateDriveChase } from './presentation';
import type { DriveChaseMotion } from './presentation';

export type DriveCameraMode = 'chase' | 'dashboard' | 'orbit';
export interface DriveCameraPose { x: number; z: number; yaw: number; speed: number }

export function createDriveCamera(scene: Scene, canvas: HTMLCanvasElement, reducedMotion = false) {
  const follow = new FreeCamera('drive.camera.follow', new Vector3(10, 5, 0), scene);
  follow.inputs.clear();
  follow.minZ = 0.08;
  follow.maxZ = 620;
  const orbit = new ArcRotateCamera('drive.camera.orbit', -Math.PI / 2, 0.65, 25, new Vector3(), scene);
  orbit.lowerRadiusLimit = 5;
  orbit.upperRadiusLimit = 120;
  orbit.lowerBetaLimit = 0.15;
  orbit.upperBetaLimit = 1.48;
  orbit.minZ = 0.15;
  orbit.maxZ = 620;
  orbit.panningSensibility = 0;
  orbit.inputs.removeByType('ArcRotateCameraKeyboardMoveInput');
  let mode: DriveCameraMode = 'chase';
  let chase: DriveChaseMotion | undefined;
  let lookInput = 0;
  let lookYaw = 0;
  let lookPitch = 0;
  let dragYaw = 0;
  let dragPitch = 0;
  let dragPointer: number | null = null;
  let pointerX = 0;
  let pointerY = 0;
  const clamp = (value: number, low: number, high: number) => Math.max(low, Math.min(high, value));
  const stopLooking = () => {
    if (dragPointer !== null && canvas.hasPointerCapture(dragPointer)) canvas.releasePointerCapture(dragPointer);
    dragPointer = null; dragYaw = 0; dragPitch = 0; lookInput = 0;
  };
  const pointerDown = (event: PointerEvent) => {
    if (mode === 'orbit' || event.button !== 0 || dragPointer !== null) return;
    dragPointer = event.pointerId; pointerX = event.clientX; pointerY = event.clientY;
    canvas.setPointerCapture(event.pointerId); canvas.focus();
  };
  const pointerMove = (event: PointerEvent) => {
    if (event.pointerId !== dragPointer) return;
    dragYaw = clamp(dragYaw + (event.clientX - pointerX) * .006, -1.72, 1.72);
    dragPitch = clamp(dragPitch - (event.clientY - pointerY) * .004, -.55, .35);
    pointerX = event.clientX; pointerY = event.clientY;
  };
  const pointerUp = (event: PointerEvent) => { if (event.pointerId === dragPointer) stopLooking(); };
  canvas.addEventListener('pointerdown', pointerDown);
  canvas.addEventListener('pointermove', pointerMove);
  canvas.addEventListener('pointerup', pointerUp);
  canvas.addEventListener('pointercancel', pointerUp);
  canvas.addEventListener('lostpointercapture', pointerUp);
  window.addEventListener('blur', stopLooking);
  scene.activeCamera = follow;
  function setMode(next: DriveCameraMode) {
    mode = next;
    follow.minZ = .08;
    chase = undefined;
    stopLooking(); lookYaw = 0; lookPitch = 0;
    orbit.detachControl();
    if (mode === 'orbit') { scene.activeCamera = orbit; orbit.attachControl(canvas, true); }
    else scene.activeCamera = follow;
  }
  function update(pose: DriveCameraPose, dt: number, snap = false, paused = false) {
    const elapsed = Number.isFinite(dt) ? clamp(dt, 0, .1) : 0;
    if (mode === 'orbit') { orbit.target.set(pose.x, 0.6, pose.z); return; }
    const lookWeight = snap ? 1 : 1 - Math.exp(-elapsed * 14);
    lookYaw += (clamp(lookInput * 1.48 + dragYaw, -1.72, 1.72) - lookYaw) * lookWeight;
    lookPitch += (dragPitch - lookPitch) * lookWeight;
    let frame;
    if (mode === 'dashboard') {
      frame = driveCameraFrame(pose, 'dashboard', lookYaw, lookPitch);
      follow.fov = 1.12;
    } else {
      chase = updateDriveChase(chase, pose, elapsed, { snap, paused, reducedMotion });
      frame = driveChaseFrame(chase, lookYaw, lookPitch, scene.getEngine().getAspectRatio(follow));
      follow.fov = frame.fov;
    }
    const { position, target } = frame;
    follow.position.set(position.x, position.y, position.z);
    // Babylon setTarget nudges position.z by 1 mm for an east-west gaze.
    // Aim directly so crossing a cardinal heading cannot disturb either mount.
    const dx = target.x - position.x, dz = target.z - position.z;
    follow.rotation.set(Math.atan2(position.y - target.y, Math.hypot(dx, dz)), Math.atan2(dx, dz), 0);
  }
  return {
    get mode() { return mode; },
    get camera() { return mode === 'orbit' ? orbit : follow; },
    get look() { return { yaw: lookYaw, pitch: lookPitch }; },
    setLookInput(value: number) { lookInput = clamp(value, -1, 1); },
    releaseLook: stopLooking,
    setReducedMotion(value: boolean) { reducedMotion = value; },
    setMode,
    cycle() { setMode(mode === 'chase' ? 'dashboard' : mode === 'dashboard' ? 'orbit' : 'chase'); return mode; },
    update,
    onFoot(eye:DepartureFrame) {
      follow.position.set(eye.x,eye.y,eye.z);
      follow.rotation.set(eye.pitch-lookPitch,eye.yaw+lookYaw,0);
      follow.fov=eye.fov;
      follow.minZ=.04;
    },
    snap(pose: DriveCameraPose) { update(pose, 0, true); },
    dispose() {
      stopLooking(); canvas.removeEventListener('pointerdown', pointerDown); canvas.removeEventListener('pointermove', pointerMove);
      canvas.removeEventListener('pointerup', pointerUp); canvas.removeEventListener('pointercancel', pointerUp);
      canvas.removeEventListener('lostpointercapture', pointerUp);
      window.removeEventListener('blur', stopLooking); orbit.detachControl(); orbit.dispose(); follow.dispose();
    },
  };
}
