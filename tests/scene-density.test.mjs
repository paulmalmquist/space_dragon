import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Vector3 } from 'three';
import { readRoom, sampleTriangle, summarize, tileMetres } from '../tools/unity/measure-scene-density.mjs';

const face = [new Vector3(), new Vector3(1, 0, 0), new Vector3(0, 0, 1)];
const uv = [[0, 0], [1, 0], [0, 1]];

test('one metre spans 500 texels or 5 px/cm, including mirrored UVs and repeats', () => {
  const expected = { area: 0.5, density: 5 };
  assert.deepEqual(sampleTriangle(face, uv, 500, 500), expected);
  assert.deepEqual(sampleTriangle(face, [[0, 0], [0, 1], [-2, 0]], 250, 500), expected);
  assert.deepEqual(sampleTriangle(face, [...uv].reverse(), 250, 1000), expected);
});

test('surface area drives the median and coverage, including collapsed UVs', () => {
  const zero = sampleTriangle(face, [uv[0], uv[0], uv[0]], 500, 500);
  const tiny = sampleTriangle(face.map(v => v.clone().multiplyScalar(.5)), uv, 250, 250);
  const flat = sampleTriangle([face[0], face[1], face[0]], uv, 500, 500);
  assert.deepEqual(summarize([flat, tiny, zero, tiny], 5), {
    triangles: 3, degenerate: 1, squareMetres: .75, medianPxPerCm: 0, target: 5, percentAtTarget: 33.333333
  });
  assert.throws(() => summarize([flat], 5), /No measurable/);
});

test('SDT1 shares the atlas across parts and reads all submeshes after packed normals', () => {
  const data = Buffer.concat([
    Buffer.from('SDT1'), Buffer.from(new Uint32Array([1]).buffer), Buffer.from('\x0awalls+hall'),
    Buffer.from(new Uint32Array([3, 2]).buffer), Buffer.from(new Float32Array(face.flatMap(v => v.toArray())).buffer),
    Buffer.alloc(12, 127), Buffer.from(new Uint16Array(uv.flat().map(x => x * 65535)).buffer),
    Buffer.from(new Uint32Array([0, 3, 0, 1, 2]).buffer)
  ]);
  assert.deepEqual([...readRoom(data)], [{ sheet: 'walls', positions: face, uv, indices: [0, 1, 2] }]);
  assert.throws(() => [...readRoom(data.subarray(0, -1))]);
});

test('all material cases sharing a projection use its width in metres', () => {
  const tiles = tileMetres('case "a": case "b":\n return 2.08f; case "c": return 2f; default: return 0;');
  assert.deepEqual([...tiles], [['a', 2.08], ['b', 2.08], ['c', 2]]);
});
