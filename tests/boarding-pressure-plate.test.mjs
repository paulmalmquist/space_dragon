// Exercise the same signed, quantised stream TripoHullLibrary reads. No
// Tripo connection, GLB source, Editor or renderer is required.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import sharp from 'sharp';

const path = new URL('../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoHull/pressure.bytes', import.meta.url);

test('the pressure plate fits the moving lock and has an intact painted surface', async () => {
  const data = readFileSync(path);
  let offset = 4;
  function nextInt() {
    const start = offset;
    offset += 4;
    return data.readInt32LE(start);
  }
  function image() {
    const size = nextInt();
    assert.ok(size >= 0 && size <= data.length - offset);
    offset += size;
    return data.subarray(offset - size, offset);
  }

  assert.equal(data.toString('ascii', 0, 4), 'SDP1');
  const paint = await sharp(image()).metadata();
  assert.deepEqual([paint.format, paint.width, paint.height], ['jpeg', 512, 512]);
  const count = nextInt();
  const indices = nextInt();
  assert.ok(count > 0 && count <= 65535);
  assert.ok(indices > 0 && indices <= 6500 * 3 && indices % 3 === 0);
  const points = [];
  const radius = [0, 0, 0];
  for (let i = 0; i < count; i++, offset += 16) {
    const xyz = [0, 2, 4].map(k => data.readInt16LE(offset + k));
    const normal = [6, 8, 10].map(k => data.readInt16LE(offset + k));
    assert.ok(Math.abs(Math.hypot(...normal) - 32767) < 1);
    xyz.forEach((v, k) => { radius[k] = Math.max(radius[k], Math.abs(v) / 32767); });
    points.push(xyz);
  }
  // The thin axis faces the player along -Y. XY or YZ would stand on edge.
  assert.ok(radius[0] > .97 && radius[2] > .97 && radius[1] > 0 && radius[1] < .6);
  for (let i = 0; i < indices; i += 3, offset += 6) {
    const [a, b, c] = [0, 2, 4].map(k => points[data.readUInt16LE(offset + k)]);
    assert.ok(a && b && c, 'triangle index outside vertex stream');
    const [x, y, z] = b.map((v, k) => v - a[k]);
    const [u, v, w] = c.map((n, k) => n - a[k]);
    assert.ok(Math.hypot(y*w - z*v, z*u - x*w, x*v - y*u) > 0, 'collapsed triangle');
  }
  const finish = image();
  if (finish.length) {
    const mask = await sharp(finish).metadata();
    assert.deepEqual([mask.format, mask.channels], ['png', 4]);
  }
  assert.equal(offset, data.length);
});
