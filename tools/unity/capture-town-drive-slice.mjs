// Four matched video targets using a separate camera, never player teleportation.
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { argumentsOf, openReviewClient, playerState, defaultCamera } from './town-drive-review-client.mjs';
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const options = argumentsOf(process.argv.slice(2));
assert(options.targets && options.output && options.stage, 'Provide --targets <json>, --output <directory>, --stage <label>.');
const configPath = path.resolve(root, options.targets), sourceConfig = JSON.parse(await readFile(configPath, 'utf8'));
const config={...sourceConfig,schema:sourceConfig.schema??sourceConfig.schemaVersion,viewport:sourceConfig.viewport??[1280,720],
  targets:sourceConfig.targets.map(target=>({...target,referenceImage:target.referenceImage??target.cropPath,pose:{...target.pose,id:target.id}}))};
assert.equal(config.schema, 1); assert.equal(config.targets.length, 4); assert.deepEqual(config.viewport, [1280, 720]);
const client = await openReviewClient({ output: path.resolve(root, options.output),
  buildRoot: path.resolve(root, options['build-root'] || 'unity/SpaceDragon/Builds/TownDriveWeb'),
  url: options.url || 'http://127.0.0.1:5208/space-dragon-town-drive/', webgl2: Boolean(options.webgl2), stage: options.stage,
  scope: 'Installed Chrome; fixed 1280x720 video-comparison camera in a Development player. Player pose/time/checkpoints and default camera are unchanged during captures. This is visual registration, not driving or performance evidence.' });
const { report, tap, waitState, snapshot, send, capture, close } = client;
let failure;
try {
  report.targetsPath = configPath; report.targetConfig = config;
  await tap('Escape');
  const paused = await waitState(s => s.paused, 'pause before camera comparison');
  const stable = await waitState(s => s.frames >= paused.frames + 30, 'settled paused presentation');
  const initialState = playerState(stable), initialCamera = defaultCamera(stable);
  report.frozenState = initialState; report.defaultCameraBefore = initialCamera;
  for (const target of config.targets) {
    assert.equal(target.pose.id, target.id); assert(Math.abs(target.pose.aspect-1280/720)<.005,'Reference outdoor crop must be approximately16:9; exact crop aspect is preserved.');
    await send('SetReviewCamera', JSON.stringify(target.pose));
    const set = await waitState(s => s.reviewCameraActive && s.reviewCameraId === target.id, `camera ${target.id}`);
    const warm = await waitState(s => s.frames >= set.frames + 90, `render warmup for ${target.id}`);
    // The frozen v004 instrumentation predates the optional renderer counters.
    // Its separate-camera and state/pose invariants remain mandatory.
    if(Object.hasOwn(warm,'playerCameraEnabled'))assert.equal(warm.playerCameraEnabled, false);
    if(Object.hasOwn(warm,'reviewHiddenPlayerRenderers'))assert(warm.reviewHiddenPlayerRenderers > 0);
    assert.deepEqual(playerState(warm), initialState); assert.deepEqual(defaultCamera(warm), initialCamera);
    const shot = await capture(target.id, { target, registrationScope: 'Explicit camera pose; the filmed position/lens fit remains an estimate, not a surveyed calibration.' });
    assert.deepEqual(playerState(shot.state), initialState); assert.deepEqual(defaultCamera(shot.state), initialCamera);
    assert(Math.abs(shot.state.reviewCameraFieldOfView - target.pose.verticalFov) < .001);
    assert(Math.abs(shot.state.reviewCameraPosition.x - target.pose.x) < .001);
    assert(Math.abs(shot.state.reviewCameraPosition.y - target.pose.height) < .001);
    assert(Math.abs(shot.state.reviewCameraPosition.z - target.pose.z) < .001);
    console.log(`Captured ${options.stage}: ${target.id}`);
  }
  await send('StopReviewCamera');
  const restored = await waitState(s => !s.reviewCameraActive && (!Object.hasOwn(s,'playerCameraEnabled')||s.playerCameraEnabled), 'restore normal player camera');
  if(Object.hasOwn(restored,'reviewHiddenPlayerRenderers'))assert.equal(restored.reviewHiddenPlayerRenderers, 0);
  assert.deepEqual(playerState(restored), initialState); assert.deepEqual(defaultCamera(restored), initialCamera);
  report.restored = restored;
  report.rendererCounterCoverage = Object.hasOwn(restored,'playerCameraEnabled')?'Counters verified':'Frozen baseline predates optional renderer counters; state/camera invariants and restored rendered control image recorded.';
  await capture('restored-player-control'); report.result = 'CAPTURED';
} catch (error) { failure = error; process.exitCode = 1; console.error(error); }
finally { await send('StopReviewCamera').catch(() => {}); await close(failure); }
