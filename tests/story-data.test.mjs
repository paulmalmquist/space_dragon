// Chapter one's files match the code that reads them. It doesn't play anything.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

const data = 'unity/SpaceDragon/StoryData', code = 'unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story';
const files = new Set(readdirSync(data));
const sources = readdirSync(code).filter(name => name.endsWith('.cs')).map(name => readFileSync(join(code, name), 'utf8')).join('\n');

test('the yard shell clears the kitchen opening and still encloses the upper floor', () => {
  // Room-only stills omit the yard. Probe its front wall at the playroom end
  // of the island, once at eye level and once directly above the ceiling.
  const yard = readFileSync(join(data, 'yard.sds'));
  assert.equal(yard.toString('ascii', 0, 4), 'SDT1');
  let at = 4;
  function readInt() { const n = yard.readInt32LE(at); at += 4; return n; }
  const groups = readInt(), crossings = [];
  for (let g = 0; g < groups; g++) {
    at += 1 + yard[at]; // length-prefixed part name
    const vertices = readInt(), submeshes = readInt(), positions = at;
    at += vertices * (12 + 4 + 4); // positions, packed normals and UVs
    for (let s = 0; s < submeshes; s++) {
      const indices = readInt();
      assert.equal(indices % 3, 0);
      for (let i = 0; i < indices; i += 3) {
        const a = positions + readInt() * 12, b = positions + readInt() * 12, c = positions + readInt() * 12;
        if (Math.abs(yard.readFloatLE(a) + 7.6) > .001 || Math.abs(yard.readFloatLE(b) + 7.6) > .001 ||
            Math.abs(yard.readFloatLE(c) + 7.6) > .001) continue;
        const side = (i, j, height) => (yard.readFloatLE(j + 4) - yard.readFloatLE(i + 4)) * (.72 - yard.readFloatLE(i + 8))
          - (yard.readFloatLE(j + 8) - yard.readFloatLE(i + 8)) * (height - yard.readFloatLE(i + 4));
        for (const h of [1.35, 4.3]) {
          const edges = [side(a, b, h), side(b, c, h), side(c, a, h)];
          if (Math.min(...edges) >= 0 || Math.max(...edges) <= 0) crossings.push(h);
        }
      }
    }
  }
  assert.equal(at, yard.length);
  assert.ok(crossings.includes(4.3), 'missing upper facade');
  assert.ok(!crossings.includes(1.35), 'yard wall across the kitchen');
});

test('every file the chapter opens by name is there, and small enough for GitHub', () => {
  const named = [...sources.matchAll(/"([a-z0-9_]+\.(?:sds|sda|sdm|suit|snd|dat|reel|jpg|png|txt))"/g)].map(m => m[1])
    .filter(name => name[0] !== '_' && !['cues.txt', 'sound.txt'].includes(name)); // endings, and two files the checks write
  assert.ok(named.length > 15, 'found ' + named.length);
  for (const name of named) assert.ok(files.has(name), 'missing ' + name);
  for (const name of files) assert.ok(statSync(join(data, name)).size < 50e6, name);
});

test('every line anybody speaks was recorded', () => {
  const recorded = new Set(readFileSync(join(data, 'lines.txt'), 'utf8').trim().split('\n').map(line => line.split('\t')[0]));
  const spoken = [...sources.matchAll(/\b(?:Say|Talk)\("([a-z0-9]+)"/g)].map(m => m[1]);
  assert.ok(spoken.length > 40, 'found ' + spoken.length);
  for (const id of spoken) assert.ok(recorded.has(id), 'no recording for ' + id);
});

test("the family's address isn't in the files or the tools that make them", () => {
  const tools = readdirSync('tools/story', { recursive: true }).filter(name => /\.(py|sh|json|md|txt|c)$/.test(name)).map(name => join('tools/story', name));
  for (const name of [...tools, join(data, 'NOTICE.md'), join(data, 'lines.txt')])
    assert.doesNotMatch(readFileSync(name, 'utf8'), /\b2[5-9]\.\d{3,}\s*,\s*-(?:79|8[0-7])\.\d{3,}/, name);
});
