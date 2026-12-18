import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { ArcRotateCamera } from '@babylonjs/core/Cameras/arcRotateCamera.js';
import { Vector3 } from '@babylonjs/core/Maths/math.vector.js';
import { contactDrawing, createDragonSignal } from '../src/game/visual/dragon-signal.ts';

test('the projected hull has finite geometry in the pod envelope and one source across players', () => {
  const source = readFileSync(new URL('../src/game/visual/dragon-signal.json', import.meta.url));
  const resource = readFileSync(new URL('../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Resources/ContactDragon.json', import.meta.url));
  assert.ok(source.equals(resource), 'copy the edited dragon-signal.json into Unity as Resources/ContactDragon.json');
  const { positions, colors, normals, uvs, indices } = contactDrawing();
  const count = positions.length / 3;
  assert.ok(count > 0 && count < 4096);
  for (const buffer of [positions, colors, normals, uvs, indices]) assert.ok(buffer.every(Number.isFinite));
  assert.equal(indices.length % 3, 0);
  assert.ok(indices.every(i => Number.isInteger(i) && i >= 0 && i < count));
  assert.equal(normals.length, 3 * count);
  assert.equal(colors.length, 4 * count);
  assert.equal(uvs.length, 2 * count);
  for (let i = 0; i < count; i++) {
    assert.ok(Math.abs(positions[3 * i]) < 1.8 && Math.abs(positions[3 * i + 2]) < 1.8);
    assert.ok(positions[3 * i + 1] >= -1.58 && positions[3 * i + 1] <= 1);
    assert.ok(Math.abs(Math.hypot(...normals.slice(3 * i, 3 * i + 3)) - 1) < 1e-5);
  }
});

test('Core wakes, orbits independently of camera, answers scan once, and respects reduced motion', () => {
  const engine = new NullEngine();
  const scene = new Scene(engine);
  try {
    const camera = new ArcRotateCamera('review', -1.3, 1.2, 6, new Vector3(3.5, 1.9, 0), scene);
    scene.activeCamera = camera;
    const projection = createDragonSignal(scene);
    const mesh = scene.getMeshByName('core.stored-dragon-design')!;
    const state = () => mesh.material!.serialize().vectors4.signalState as number[];
    assert.equal(mesh.isEnabled(), false);
    assert.equal(mesh.isPickable, false);
    projection.update(0.04, true, false, false);
    assert.equal(mesh.isEnabled(), true);
    assert.ok(state()[1] < 0);
    const yaw = mesh.rotation.y;
    assert.equal(mesh.scaling.x, 1);
    camera.viewport.width = 0.48 / engine.getAspectRatio(camera);
    projection.update(0, true, false, false);
    assert.ok(mesh.scaling.x < 0.65);
    assert.ok(mesh.position.y > 2.15 && mesh.position.y < 2.72);
    camera.viewport.width = 1;
    camera.setPosition(new Vector3(5, 2, 4));
    projection.update(0, true, false, false);
    assert.equal(mesh.rotation.y, yaw);
    projection.update(1, true, false, false);
    assert.ok(state()[1] >= 1);
    projection.update(0.05, true, true, false);
    const pulse = state();
    assert.ok(pulse[2] < -1);
    assert.equal(pulse[3], 1);
    projection.update(0.9, true, true, false);
    assert.ok(state()[2] > 1);
    projection.update(0, true, true, true);
    const still = state();
    const fixedYaw = mesh.rotation.y;
    projection.update(1, true, true, true, 2);
    assert.deepEqual(state(), still);
    assert.equal(mesh.rotation.y, fixedYaw);
    projection.update(0, false, false, false);
    assert.equal(mesh.isEnabled(), false);
    projection.update(0.02, true, false, false);
    assert.ok(state()[1] < 0);
    assert.equal(state()[3], 0);
    assert.equal(scene.meshes.length, 1);
  } finally {
    scene.dispose();
    engine.dispose();
  }
});
