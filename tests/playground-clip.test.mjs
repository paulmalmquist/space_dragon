import test from 'node:test';
import assert from 'node:assert/strict';
import { checkPlaygroundRun, clipIndex } from '../tools/clip/clip.mjs';

const run = {
  recording: true, fixedStep: true, complete: true, pictures: 1840, pictureFps: 30,
  events: ['[Phase0Luke] PG-03 smoothing=on', 'PASS north across raised step',
    'PASS south across raised step', 'PASS south oak to far palm and land',
    'PASS tether grip gap', '[P0] SEGMENT dock', '[Phase0Luke] failures=0 movement=Land', '[P0] DONE'],
};

test('the Playground minute needs every checkpoint and the fixed film clock', () => {
  checkPlaygroundRun(run);
  for (const change of [{ pictures: 1799 }, { fixedStep: false }, { recording: false },
    { pictureFps: 60 }, { events: [...run.events, 'FAIL'] },
    ...run.events.map((_, i) => ({ events: run.events.filter((_, j) => j !== i) }))])
    assert.throws(() => checkPlaygroundRun({ ...run, ...change }), /Incomplete/);
});

test('a short Playground film keeps its own index row, clock and audio status', () => {
  const movie = { scene: 'playground', engine: 'Unity Windows', codeWord: 'METEOR',
    commit: 'e'.repeat(40), madeAt: '2026-12-28T00:00:00Z', folder: 'minute',
    fps: 30, frames: 1800, video: 'playground.mp4', sha256: 'b'.repeat(64), audio: false };
  const index = clipIndex([movie], 'owner/project');
  assert.match(index, /Luke’s Playground .*minute\/playground.mp4/);
  assert.match(index, /30 fps · silent/);
  for (const change of [{ fps: 60 }, { sha256: '' }, { frames: 1 }, { video: '../another.mp4' }])
    assert.throws(() => clipIndex([{ ...movie, ...change }], 'owner/project'), /Unknown/);
});

test('the boarding rehearsal does not replace the normal flight', () => {
  const film = { engine: 'Unity Windows', scene: 'boarding', video: 'boarding.mp4',
    fps: 60, frames: 2171, codeWord: 'METEOR', commit: 'a'.repeat(40),
    madeAt: '2026-12-28T00:00:00Z', folder: 'returns', sha256: 'd'.repeat(64),
    framing: { offScreen: 0 }, camera: { comparable: true, underTestBound: true } };
  const index = clipIndex([film], 'owner/project');
  assert.match(index, /Boarding .*returns\/boarding.mp4/);
  assert.match(index, /Dogfight .*No Unity video/);
  assert.throws(() => clipIndex([{ ...film, framing: { offScreen: 1 } }], 'owner/project'), /Unknown/);
});
