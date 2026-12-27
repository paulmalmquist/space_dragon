import { test } from 'node:test';
import assert from 'node:assert/strict';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { Camera } from '@babylonjs/core/Cameras/camera.js';
import { Vector3 } from '@babylonjs/core/Maths/math.vector.js';
import { CreateBox } from '@babylonjs/core/Meshes/Builders/boxBuilder.js';
import { DirectionalLight } from '@babylonjs/core/Lights/directionalLight.js';
import { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator.js';
import '@babylonjs/core/Lights/Shadows/shadowGeneratorSceneComponent.js';
import '@babylonjs/core/Meshes/instancedMesh.js';
import {
  createDrivePerformance, createFrameBudget, createFrameGate, inMirror, mirror,
  plantTiers, secondaryDetail, secondaryDistance, vehicleDetail,
} from '../src/game/drive/drive-performance.ts';

test('the main view retains full-resolution detail while shadows and mirror use mid-tier geometry', () => {
  const engine = new NullEngine(), scene = new Scene(engine);
  const driver = new Camera('driver', Vector3.Zero(), scene);
  scene.activeCamera = driver;
  const sun = new DirectionalLight('sun', new Vector3(-1,-1,-1), scene);
  const shadows = new ShadowGenerator(1024, sun);
  const budget = createDrivePerformance(engine, scene, shadows);
  const reflection = secondaryDetail(scene, 'mirror');
  try {
    for (const {near,mid} of [...Object.values(plantTiers), {near: vehicleDetail, mid:310}]) {
      assert.ok(near < secondaryDistance && secondaryDistance < mid);
      const hero = CreateBox('hero', {}, scene);
      const simplified = CreateBox('simplified', {}, scene);
      hero.addLODLevel(near, simplified).addLODLevel(mid, null);
      const instance = hero.createInstance('nearby');
      instance.position.z = 5; instance.computeWorldMatrix(true);
      assert.equal(instance.getLOD(driver), hero);
      assert.equal(instance.getLOD(shadows.getShadowMap()!.cameraForLOD!), simplified);
      assert.equal(instance.getLOD(reflection), simplified);
      assert.equal(instance.getLOD(driver), hero);
    }
    assert.equal(scene.activeCamera, driver);
    assert.equal(budget.metrics().drawn, 0);
    budget.dispose();
    assert.equal(shadows.getShadowMap()!.cameraForLOD, null);
    assert.equal(scene.activeCamera, driver);
  } finally {
    reflection.dispose(); scene.dispose(); engine.dispose();
  }
});

test('mirror clips behind the glass, retains edge-crossing cars and road strips in every direction', () => {
  const depth = 16;
  const edge = depth * Math.tan(mirror.fov/2) * mirror.width / mirror.height;
  for (let i=0;i<64;i++) {
    const angle = i*Math.PI/32, x=Math.sin(angle), z=Math.cos(angle);
    const visible = (d: number, side: number, up: number, r: number) =>
      inMirror(d*x+side*z, up, d*z-side*x, r, x, z);
    assert.equal(visible(depth, 0, 0, 2.5), true);
    assert.equal(visible(-depth, 0, 0, 2.5), false);
    assert.equal(visible(depth, 0, 16, 1), false);
    assert.equal(visible(depth, edge+1, 0, 2.5), true);
    assert.equal(visible(depth, -edge-1, 0, 2.5), true);
    assert.equal(visible(depth, edge+5, 0, 2.5), false);
    assert.equal(visible(20, 0, .5, .04), false);
    assert.equal(visible(220, 0, .5, 2), false);
    assert.equal(visible(220, 0, .5, 125), true);
  }
});

test('a slow GPU drops redundant submissions without blocking, leaking fences or stalling on a failed fence', () => {
  const busy = 0x911B, failed = 0x911D;
  let status: number = busy, submitted=0, deleted=0;
  const gate = createFrameGate({
    SYNC_GPU_COMMANDS_COMPLETE: 0x9117, TIMEOUT_EXPIRED: busy, WAIT_FAILED: failed,
    clientWaitSync(_sync, flags, timeout){ assert.equal(flags,0); assert.equal(timeout,0); return status; },
    deleteSync(){ ++deleted; },
    fenceSync(){ ++submitted; return {} as WebGLSync; },
  });
  assert.ok(gate.available());
  gate.submit();
  for (let i=0;i<60;i++) assert.equal(gate.available(),false);
  assert.equal(submitted,1); assert.equal(deleted,0);
  status=0x911A;
  assert.equal(gate.available(),true);
  gate.submit();
  status=failed;
  assert.equal(gate.available(),true);
  gate.submit(); gate.dispose();
  assert.equal(submitted,2); assert.equal(deleted,submitted);
  assert.equal(createFrameGate(null).available(),true);
});

test('resolution resists a single spike, reacts to sustained load and recovers in stages',()=>{
  const budget=createFrameBudget(false);
  const measure=()=>budget.scale(1440,900);
  assert.equal(measure(),1);
  budget.sample(400);budget.sample(55);
  for(let i=0;i<120;i++) budget.sample(16);
  assert.equal(measure(),1);
  for(let i=0;i<120;i++) budget.sample(32);
  assert.ok(measure()>1);
  for(let i=0;i<600;i++) budget.sample(46);
  assert.equal(measure(),1/.75);
  for(let i=0;i<60;i++) budget.sample(16);
  assert.ok(measure()>1);
  for(let i=0;i<500;i++) budget.sample(16);
  assert.equal(measure(),1);
  assert.equal(budget.scale(3840,2400),2);
  const soft=createFrameBudget(true);
  assert.equal(soft.scale(840,526),1);
  assert.ok(soft.scale(1920,1080)>2);
});
