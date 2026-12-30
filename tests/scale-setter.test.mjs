import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

test('scale setter SDR1 fits the port rib and leaves the hull glass clear', () => {
    const data = readFileSync('unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoHull/setter.bytes');
    assert.equal(data.toString('ascii', 0, 4), 'SDR1');
    const start = 16 + data.readUInt32LE(4);
    const vertices = data.readUInt32LE(8), indices = data.readUInt32LE(12);
    assert.equal(data.readUInt16BE(16), 0xffd8);
    assert.ok(vertices > 0 && vertices < 65536);
    assert.ok(indices > 0 && indices % 3 === 0 && indices <= 14500 * 3);
    const end = start + 16 * vertices;
    assert.equal(end + 2 * indices, data.length);
    for (let i = end; i < data.length; i += 2) assert.ok(data.readUInt16LE(i) < vertices);
    const extent = [0, 0, 0];
    for (let i = start; i < end; i += 16) {
        for (let k = 0; k < 3; k++)
            extent[k] = Math.max(extent[k], Math.abs(data.readInt16LE(i + 2*k) / 32767));
        const n = Math.hypot(...[6,8,10].map(offset => data.readInt16LE(i + offset) / 32767));
        assert.ok(n > .98 && n < 1.02);
    }
    assert.ok(.82 - extent[0] * .49 > .66);
    assert.ok(extent[1] * .49 < .26);
    assert.ok(1.48 + .107 - extent[2] * .29 >= 1.55);
});
