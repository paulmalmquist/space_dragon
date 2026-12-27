// Use live Windows LateUpdate intervals. Never read a movie or simulated game time.
import assert from 'node:assert/strict';
import { lstatSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { summarize } from './measure.mjs';

const names = ['Arrival', 'Countdown', 'Walk out', 'Lift', 'Shield', 'Climb',
  'Puddle', 'Unfold', 'Flight', 'Home', 'Goodnight'];
const normalized = id => String(id).toLowerCase().replaceAll('-', '');
const nonzero = n => Number.isFinite(n) && n > 0;

function section(frames) {
  const {peaks, stride, ...stats} = summarize(frames.map(f => f.ms));
  const worst = frames.find(f => f.ms === stats.worst);
  return { ...stats, worstFrame: worst.frame, worstBeat: names[worst.beat],
    minScale: frames.reduce((min, f) => Math.min(min, f.scale), Infinity) };
}

export function measureHum(raw, expectedGuid) {
  const {build, platform, renderer, graphics, width, height, frames, cap, vsync} = raw;
  assert.match(normalized(build), /^(?!0{32}$)[a-f0-9]{32}$/);
  assert.equal(normalized(build), normalized(expectedGuid), 'Wrong chapter build');
  assert.ok(platform === 'WindowsPlayer' && typeof renderer === 'string' && renderer.trim() &&
    typeof graphics === 'string' && graphics && graphics !== 'Null', 'Expected a Windows graphics device');
  assert.ok(raw.invalid === false && Number.isInteger(cap) && Number.isInteger(vsync) &&
    Number.isInteger(width) && width > 0 && Number.isInteger(height) && height > 0,
    'Capture, pause or settings change invalidated the live run');
  assert.ok(Array.isArray(frames) && frames.length > 0, 'Missing chapter frames');
  const beats = names.map(() => []);
  let lastBeat = 0, lastFrame, elapsed = 0, minuteEnd;
  for (const [i, f] of frames.entries()) {
    assert.ok(Number.isInteger(f.frame) && f.frame > 0 && (!i || f.frame === lastFrame + 1) &&
      nonzero(f.ms) && nonzero(f.scale), 'Invalid or skipped chapter frame');
    assert.ok(Number.isInteger(f.beat) && f.beat < beats.length &&
      (f.beat === lastBeat || f.beat === lastBeat + 1), 'Unexpected chapter order');
    lastBeat = f.beat;
    lastFrame = f.frame;
    beats[f.beat].push(f);
    elapsed += f.ms;
    if (minuteEnd === undefined && elapsed >= 60000) minuteEnd = i + 1;
  }
  assert.ok(minuteEnd && beats.every(group => group.length >= 2), 'Expected all eleven beats and a full minute');
  const route = section(frames);
  const minute = section(frames.slice(0, minuteEnd));
  // The first shot starts outside. Use the three indoor beats only, keeping
  // every frame of each. The pacing sample is the first continuous minute.
  const indoors = section([...beats[1], ...beats[9], ...beats[10]]);
  const software = /basic render|software|swiftshader|llvmpipe|\bwarp\b/i.test(renderer);
  const comparable = !software && width === 1366 && height === 768 && route.minScale >= 1;
  return {
    build: normalized(build), platform, graphics, renderer, width, height, cap, vsync,
    clock: 'Unity LateUpdate wall time', route, minute, indoors,
    beats: beats.map((frames, i) => ({ name: names[i], ...section(frames) })),
    software, comparable,
    result: !comparable ? 'REFERENCE ONLY' :
      indoors.p95 < 16.7 && minute.over33 === 0 && minute.p99 < 25 ? 'MEETS' : 'BELOW'
  };
}

export function writeHumReport(folder, guid) {
  const path = join(folder, 'saves', 'hum-frames.json');
  const file = lstatSync(path);
  assert.ok(file.isFile() && file.size < 64 * 1024 * 1024, 'Invalid timing evidence');
  const result = measureHum(JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, '')), guid);
  writeFileSync(join(folder, 'hum-timing.json'), JSON.stringify(result, null, 2) + '\n', {flag:'wx'});
  return result;
}

if (import.meta.main) writeHumReport(process.argv[2], process.argv[3]);
