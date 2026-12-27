import { Camera } from '@babylonjs/core/Cameras/camera.js';
import { Vector3 } from '@babylonjs/core/Maths/math.vector.js';
import type { Engine } from '@babylonjs/core/Engines/engine';
import type { Scene } from '@babylonjs/core/scene';
import type { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator';

// Metres from the camera. Small hedges occupy few pixels much sooner
// than a palm crown. All secondary views can use the middle tier.
export const plantTiers = {
  palm:   { near: 68, mid: 154 },
  canopy: { near: 56, mid: 148 },
  hedge:  { near: 32, mid: 115 },
} as const;
export const vehicleDetail = 55;
export const secondaryDistance = 100;

// A 110 m shadow map at 1024 px resolves 10.7 cm. The mirror is only 288 px wide.
// Ask Babylon for the middle plant / vehicle meshes in these passes. Its
// orthographic LOD selector uses minZ as the constant split distance. This
// camera is never used to draw and cannot replace the player's active camera.
export function secondaryDetail(scene: Scene, pass: string) {
  const selector = new Camera('drive.lod.' + pass, Vector3.Zero(), scene, false);
  selector.mode = Camera.ORTHOGRAPHIC_CAMERA;
  selector.minZ = secondaryDistance; // past all near tiers, before any mid-tier cutoff
  return selector;
}

// The mirror has an explicit draw list. Babylon will not frustum-cull
// entries in that list again. Clip the whole bounding sphere, so long
// road ribbons and vehicles entering the reflection remain on screen.
export const mirror = { width: 288, height: 80, fov: .355, slope: .052 };
const upSlope = Math.tan(mirror.fov * .5);
const sideSlope = upSlope * mirror.width / mirror.height;
const upRadius = Math.hypot(1, upSlope);
const sideRadius = Math.hypot(1, sideSlope);
const normalize = 1 / Math.hypot(1, mirror.slope);
export function inMirror(dx: number, dy: number, dz: number, radius: number, x: number, z: number) {
  if (radius < .085) return false;
  const limit = radius + (radius < 1 ? 40 : 130);
  if (dx*dx + dy*dy + dz*dz > limit*limit) return false;
  const along = dx*x + dz*z;
  const depth = (along - dy*mirror.slope) * normalize;
  const up = (dy + along*mirror.slope) * normalize;
  return depth + radius > 0 &&
    Math.abs(dx*z - dz*x) <= depth * sideSlope + radius * sideRadius &&
    Math.abs(up) <= depth * upSlope + radius * upRadius;
}

// Preserve a native-resolution HUD and choose the scene resolution independently.
// Use sustained costs and a separate recovery band to avoid oscillating after
// shader compilation, changing camera or switching back to a background tab.
const steps = [1, .91, .82, .75];
export function createFrameBudget(software: boolean) {
  let tier = 0, count = 0, elapsed = 0, strained = 0, spare = 0;
  function sample(ms: number) {
    if (software || ms <= 0 || ms > 160) return;
    ++count;
    elapsed += ms;
    if (ms > 23) ++strained;
    if (ms < 18) ++spare;
    if (count < 36 || elapsed < 1500) return;
    if (strained > count * .6 && tier < steps.length - 1) ++tier;
    else if (spare > count * .9 && tier > 0) --tier;
    count = elapsed = strained = spare = 0;
  }
  function scale(w: number, h: number) {
    const pixelBudget = software ? 880 * 560 : 1920 * 1200;
    const maxScale = Math.max(1, Math.sqrt(w * h / pixelBudget));
    return maxScale / steps[tier];
  }
  return { sample, scale };
}

type FrameSync = Pick<WebGL2RenderingContext, 'fenceSync' | 'clientWaitSync' | 'deleteSync' |
  'SYNC_GPU_COMMANDS_COMPLETE' | 'TIMEOUT_EXPIRED' | 'WAIT_FAILED'>;

// SwiftShader can otherwise enqueue many seconds of stale views before a
// readback, resize or reload. Never block the event loop on GPU completion.
// The main loop still processes controls, HUD, audio and the fixed-step sim.
export function createFrameGate(gl: FrameSync | null) {
  let pending: WebGLSync | null = null;
  function dispose() {
    if (pending) gl?.deleteSync(pending);
    pending = null;
  }
  function available() {
    if (!gl || !pending) return true;
    const state = gl.clientWaitSync(pending, 0, 0);
    if (state === gl.TIMEOUT_EXPIRED) return false;
    dispose();
    if (state === gl.WAIT_FAILED) gl = null;
    return true;
  }
  function submit() {
    if (!gl) return;
    dispose();
    pending = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
  }
  return { available, submit, dispose };
}

export function createDrivePerformance(engine: Engine, scene: Scene, shadows: ShadowGenerator) {
  const shadow = shadows.getShadowMap();
  const detail = secondaryDetail(scene, 'shadows');
  if (shadow) shadow.cameraForLOD = detail;
  const canvas = engine.getRenderingCanvas();
  const software = /swiftshader|llvmpipe|lavapipe|software rasterizer|microsoft basic render/i.test(engine.getGlInfo().renderer);
  const sync = software && engine.webGLVersion >= 2 ? canvas?.getContext('webgl2') : null;
  const gate = createFrameGate(sync ?? null);
  const budget = createFrameBudget(software);
  let sizeCheck = -Infinity, samplingMs = 0, submissions = 0;
  let cssWidth = 0, cssHeight = 0;
  let submittedHz: number | null = null;
  let last = -Infinity, drawn = 0, deferred = 0, scale = engine.getHardwareScalingLevel();
  function resize() {
    if (!canvas) return;
    cssWidth = canvas.clientWidth; cssHeight = canvas.clientHeight;
    const next = budget.scale(cssWidth, cssHeight);
    if (Math.abs(scale - next) < .005) return;
    engine.setHardwareScalingLevel(next);
    scale = next;
  }
  function render(interactive = false, playing = true) {
    if (interactive && !gate.available()) { ++deferred; return false; }
    const now = performance.now();
    // An intentionally static menu or a paused scene is never a load sample.
    // This counts accepted scene submissions, not animation callbacks.
    if (interactive && playing && Number.isFinite(last)) {
      const ms = now - last;
      budget.sample(ms);
      samplingMs += ms;
      ++submissions;
      if (samplingMs >= 1000) {
        submittedHz = submissions * 1000 / samplingMs;
        samplingMs = submissions = 0;
      }
    }
    last = interactive && playing ? now : -Infinity;
    if (now - sizeCheck > 500) { resize(); sizeCheck = now; }
    scene.render();
    if (interactive) gate.submit();
    ++drawn;
    return true;
  }
  return {
    render,
    // Measure the screen drawing buffer even during a mirror or shadow pass.
    // The compositor may resample it independently of the WebGL resolution.
    metrics: () => ({
      software, drawn, deferred, submittedHz, scale,
      width: engine.getRenderWidth(true), height: engine.getRenderHeight(true),
      canvasWidth: canvas?.width, canvasHeight: canvas?.height,
      cssWidth, cssHeight, dpr: globalThis.devicePixelRatio ?? 1,
    }),
    dispose() {
      gate.dispose();
      if (shadow?.cameraForLOD === detail) shadow.cameraForLOD = null;
      detail.dispose();
    },
  };
}
