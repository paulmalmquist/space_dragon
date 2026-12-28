import test from 'node:test';
import assert from 'node:assert/strict';
import { checkPlaygroundRun, clipIndex, comparisonWindow, encodeArgs, sideBySideArgs } from '../tools/clip/clip.mjs';

test('local previews keep the default links, while launch and orbit have distinct rows', () => {
  const clip = { scene: 'review', engine: 'Unity Windows', codeWord: 'GRAVITY', commit: 'd'.repeat(40),
    madeAt: '2026-12-28T12:00:00Z', frames: 900, fps: 30, audio: true,
    video: 'review.mp4', sha256: 'c'.repeat(64) };
  const entries = ['earth','travel','breakup','night','countdown','story-looks','houses-cars','family-figures','launch','orbit'].map(subject =>
    ({...clip, folder: subject + '-folder', subject}));
  const index = clipIndex(entries, 'owner/project');
  for (const e of entries) assert.ok(index.includes(e.folder + '/review.mp4'));
  assert.match(index, /Dogfight .*No Unity video/);
  assert.match(index, /Luke’s Playground .*No Unity video/);
  assert.match(index, /Launch Lab .*launch-folder\/review.mp4/);
  assert.match(index, /Orbit Lab .*orbit-folder\/review.mp4/);
  for (const change of [{ subject: 'unknown' }, { frames: 0 }, { fps: 15 }, { sha256: '' }, { video: '../x.mp4' }])
    assert.throws(() => clipIndex([{ ...entries[0], ...change }], 'owner/project'), /Unknown/);
});

test('boarding recordings and both halves keep the 60 fps capture clock', () => {
  const p = { start: 0, seconds: 36, fps: 60, beforeLabel: 'l.txt', afterLabel: 'r.txt' };
  const raw = encodeArgs(p);
  assert.equal(raw[raw.indexOf('-framerate') + 1], '60');
  assert.match(raw[raw.indexOf('-vf') + 1], /^fps=60,/);
  const pair = sideBySideArgs(p);
  assert.equal(pair[pair.indexOf('-filter_complex') + 1].match(/fps=60,/g).length, 2);
  for (const build of [encodeArgs, sideBySideArgs])
    assert.throws(() => build({ ...p, fps: 7 }), /30 or 60/);
});

test('same-player comparisons align on the countdown or the street and reject mixed builds', () => {
  for (const hands of [true, false]) {
    const build = { codeWord: 'TEST', commit: 'f'.repeat(40) };
    const entry = { ...build, scene: hands ? 'first-contact' : 'town-drive', width: 960, height: 540,
      frames: 9600, markers: [{ name: hands ? 'title' : 'hall', frame: 0 },
        { name: hands ? 'opening-room' : 'street', frame: 120 }, { name: 'tower-built', frame: 1105 }] };
    const take = { build, route: hands ? 'the-hum' : 'town-drive', playerSha256: 'a'.repeat(64) };
    const old = { entry, take: { ...take, comparison: hands ? 'hands' : 'street' } };
    const current = structuredClone({ entry, take });
    current.entry.markers[1].frame = 125;
    assert.deepEqual(comparisonWindow(old, current).starts, [120, 125]);
    assert.throws(() => comparisonWindow(current, old));
    assert.throws(() => comparisonWindow(old, { entry, take: { ...take, playerSha256: 'b'.repeat(64) } }));
    current.entry.frames = 1000;
    assert.throws(() => comparisonWindow(old, current));
  }
});

const run = {
  recording: true, fixedStep: true, complete: true, pictures: 1840, pictureFps: 30,
  events: ['[Phase0Luke] PG-03 smoothing=on', 'PASS north across raised step',
    'PASS south across raised step', 'PASS south oak to far palm and land',
    'PASS tether grip gap', '[P0] SEGMENT dock', '[Phase0Luke] failures=0 movement=Land', '[P0] DONE'],
};

test('the Playground minute needs every checkpoint and the fixed film clock', () => {
  checkPlaygroundRun(run, frame => String(frame));
  assert.throws(() => checkPlaygroundRun(run, () => 'same blank image'), /Frozen/);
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
  const paired = { ...movie, comparison: { video: 'side-by-side.mp4', sha256: 'd'.repeat(64) } };
  assert.match(clipIndex([paired], 'owner/project'), /arm swing.*minute\/side-by-side.mp4/);
  assert.throws(() => clipIndex([{ ...paired, comparison: { video: '../a.mp4' } }], 'owner/project'), /Invalid Playground/);
  for (const change of [{ fps: 60 }, { sha256: '' }, { frames: 1 }, { video: '../another.mp4' }])
    assert.throws(() => clipIndex([{ ...movie, ...change }], 'owner/project'), /Unknown/);
});

test('a Town highlights reel survives indexing without replacing the full drive', () => {
  const reel = { engine: 'Unity Windows', route: 'Town Drive v001', video: 'town-drive.mp4',
    frames: 900, fps: 30, framesEach: 90, excerptStarts: Array.from({length: 10}, (_, i) => 100 * i),
    sourceFrames: 990, codeWord: 'STARDUST', commit: 'b'.repeat(40), sha256: 'f'.repeat(64), folder: 'reel' };
  const index = clipIndex([reel], 'owner/project');
  assert.match(index, /reel\/town-drive.mp4/);
  assert.match(index, /Town Drive .*No Unity video/);
  assert.throws(() => clipIndex([{ ...reel, sourceFrames: 989 }], 'owner/project'), /Unknown/);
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
