// Chapter one's files match the code that reads them. It doesn't play anything.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

const data = 'unity/SpaceDragon/StoryData', code = 'unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story';
const files = new Set(readdirSync(data));
const sources = readdirSync(code).filter(name => name.endsWith('.cs')).map(name => readFileSync(join(code, name), 'utf8')).join('\n');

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
