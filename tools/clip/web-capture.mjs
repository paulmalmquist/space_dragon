// Publication is deliberately narrower than the local report. Only a successful
// First Contact WebGL run's fixed canvas PNGs and optional silent recording can leave it.
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { lstatSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const legacyShots = ['home.png', 'arrival.png', 'reveal.png', 'pod-open-play.png', 'home-map-linked.png'];
export const humViews = Object.freeze({
  'title.png': 'Title', 'living-room.png': 'Living room', 'pod.png': 'Pod opened', 'map.png': 'Map revealed',
  'flight.png': 'Flight', 'goodnight.png': 'Goodnight', 'day-two.png': 'Day 2 sunrise', 'blocks-map.png': 'Day 2 map',
});
const video = 'pod-to-map.webm';
export const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');

export function webStamp(stamp, expectedCommit) {
  const { codeWord, commit } = stamp ?? {};
  if (typeof codeWord !== 'string' || !/^[A-Z]{3,12}$/.test(codeWord) ||
      typeof commit !== 'string' || !/^[a-f0-9]{40}$/.test(commit))
    throw new Error('Expected a code word and full source revision from the WebGL player.');
  if (expectedCommit && commit !== expectedCommit) throw new Error('WebGL player revision differs from the requested build.');
  return { codeWord, commit };
}

function fileBytes(folder, name) {
  const path = join(folder, name);
  if (!lstatSync(path).isFile()) throw new Error('Expected a regular capture file: ' + name);
  return readFileSync(path);
}

// Sample decoded luma instead of comparing compressed frames. A blank canvas,
// one static image or an unexpected extra track must stay in local diagnostics.
function checkPixels(name, data) {
  const moving = name === video;
  const input = ['-v', 'error', '-f', moving ? 'webm' : 'png_pipe', '-i', 'pipe:0'];
  const options = { input: data, windowsHide: true };
  if (moving) {
    const streams = execFileSync(process.env.FFPROBE_PATH || 'ffprobe',
      [...input, '-count_frames', '-show_entries', 'stream=codec_type', '-of', 'csv=p=0'], options);
    if (streams.toString().trim() !== 'video') throw new Error('Expected one silent canvas video.');
  }
  const frames = execFileSync(process.env.FFMPEG_PATH || 'ffmpeg',
    ['-xerror', ...input, '-vf', (moving ? 'fps=2,' : '') + 'scale=64:36,format=gray', '-f', 'rawvideo', 'pipe:1'], options);
  const size = 64 * 36;
  if (!moving && frames.length !== size) throw new Error('Expected one canvas still: ' + name);
  let visible = false, changed = false;
  for (let i = 0; i < frames.length; i += size) {
    const frame = frames.subarray(i, i + size);
    if (Math.max(...frame) - Math.min(...frame) > 12) visible = true;
    if (i && frame.some((pixel, j) => Math.abs(frames[j] - pixel) > 24)) changed = true;
  }
  if (!visible || (moving && !changed)) throw new Error('Blank or frozen capture: ' + name);
}

// The Hum returns to the title before reloading. The map is visible only
// after selecting Play again, so check both the saved title and the next scene.
function verifiedHum(report) {
  const { initial, samples, pod, map, completed, restored, blocks } = report;
  const tomorrow = s => s?.story === true && s.day === 2 && s.next === 'Blocks' && s.pieces === 1 &&
    s.notes === 1 && s.controlsReady === true && s.saveFailed === false;
  const title = s => tomorrow(s) && s.scene === 'FrontDoor' && s.panel === 'Title' && s.dayCard === true;
  // Older archives have no stamp probe. For new ones require the actual
  // first playable beat after reload, and the map on a second cold launch.
  if (initial && 'stampOnly' in initial) {
    const flight = s => s?.scene === 'FirstContact' && s.controlsReady === true && s.stampOnly === true &&
      s.panel === 'Playing' && s.beat === 8 && s.day === 1 && s.pieces === 0 && s.notes === 0 &&
      s.podOpened === true && s.mapOnline === true && s.saveFailed === false;
    if (!initial.stampOnly || !flight(report.resumedFlight) || !flight(report.aloft) ||
        !(report.aloft.beatSeconds > 32) || !tomorrow(report.reopened) ||
        report.reopened.dayCard !== false || report.reopened.atMap !== true) return false;
  }
  return initial?.story === true && initial.scene === 'FrontDoor' && initial.panel === 'Title' &&
    initial.day === 1 && initial.next === 'Opening' && initial.pieces === 0 && initial.notes === 0 &&
    Array.isArray(samples) && samples.length === 11 && samples.every((s, i) => s?.beat === i &&
      s.measurement?.beat === i && s.measurement.scene === 'FirstContact' && s.measurement.panel === 'Playing' &&
      s.measurement.day === 1 && s.measurement.notes === 0 && s.measurement.saveFailed === false) &&
    pod?.beat === 7 && pod.podOpened === true && pod.mapOnline === false &&
    map?.beat === 7 && map.podOpened === true && map.mapOnline === true &&
    title(completed) && title(restored) && tomorrow(blocks) && blocks.scene === 'FirstContact' &&
    blocks.panel === 'Playing' && blocks.dayCard === false && blocks.podOpened === true &&
    blocks.mapOnline === true && blocks.atMap === true;
}

export function webCapture(folder, expectedCommit) {
  const report = JSON.parse(fileBytes(folder, 'report.json').toString('utf8'));
  const { unityVersion, graphicsApi, platform } = report.initial?.performance ?? {};
  const hum = report.route === 'The Hum';
  const restored = hum ? verifiedHum(report) : report.route === undefined && report.initial?.story !== true &&
    report.restored?.podRewardCount === 1 && report.restored.scanStored === true && report.restored.mapOnline === true;
  if (report.result !== 'PASS' || report.forceWebGL !== true || graphicsApi !== 'OpenGLES3' ||
      platform !== 'WebGLPlayer' || typeof unityVersion !== 'string' || !/^\d+\.\d+\.\d+[abfp]\d+$/.test(unityVersion) ||
      !Array.isArray(report.errors) || report.errors.length || !Array.isArray(report.externalRequests) || report.externalRequests.length ||
      !restored)
    throw new Error('Expected a passing Unity WebGL First Contact run through the map reload.');
  const { codeWord, commit } = webStamp(report.build, expectedCommit);
  const { madeAt } = report;
  if (!Number.isFinite(Date.parse(madeAt)) || new Date(madeAt).toISOString() !== madeAt)
    throw new Error('Missing capture time.');
  const variants = [];
  const comparisons = [];
  const prefix = `${codeWord}-Unity-WebGL-${commit.slice(0, 12)}-`;
  const shots = hum ? Object.keys(humViews) : legacyShots;
  if (hum && (report.comparisons !== undefined || report.clip !== undefined ||
      new Set(shots.map(file => report.sha256?.[file])).size !== shots.length))
    throw new Error('Expected eight distinct The Hum stills only.');
  if (report.comparisons !== undefined) {
    const slots = ['sofa', 'tv', 'desk', 'shelves'];
    if (!Array.isArray(report.comparisons) || report.comparisons.length !== slots.length)
      throw new Error('Incomplete set of furniture comparisons.');
    for (const [i, slot] of slots.entries()) {
      const a = 'home.' + slot + '.v0.png', b = 'home.' + slot + '.v1.png';
      const pair = report.comparisons[i];
      if (pair?.slot !== slot || pair.v0 !== a || pair.v1 !== b || report.sha256?.[a] === report.sha256?.[b])
        throw new Error('Missing or identical furniture views for ' + slot);
      variants.push(a, b);
      comparisons.push({ slot, original: prefix + a, candidate: prefix + b });
    }
  }
  const expected = [...shots, ...variants];
  if (!Array.isArray(report.screenshots) || report.screenshots.length !== expected.length ||
      !expected.every((file, i) => hum ? report.screenshots[i] === file : report.screenshots.includes(file)))
    throw new Error(hum ? 'Expected eight ordered The Hum stills.' :
      'Expected five First Contact stills and only the declared comparison pairs.');
  // Never pick up a recording left over in a reused output directory. A
  // declared recording must still pass all checks before any file can leave.
  const recorded = report.clip !== undefined;
  if (recorded && (report.clip?.file !== video || report.clip.audio !== false))
    throw new Error('Expected a silent pod-to-map.webm.');

  const name = madeAt.replace(/[:.]/g, '-') + '-' + prefix + 'first-contact';
  const files = new Map(), hashes = {};
  for (const file of recorded ? [...expected, video] : expected) {
    const bytes = fileBytes(folder, file);
    const digest = sha256(bytes);
    if (digest !== report.sha256?.[file] || (file === video && report.clip.bytes !== bytes.length))
      throw new Error('Capture differs from the verified run: ' + file);
    checkPixels(file, bytes);
    files.set(prefix + file, bytes);
    hashes[prefix + file] = digest;
  }
  const entry = { madeAt, codeWord, commit, scene: 'first-contact', engine: 'Unity WebGL', unityVersion, graphicsApi,
    ...(hum ? { route: 'The Hum' } : {}),
    ...(recorded ? { video: prefix + video } : {}),
    screenshots: shots.map(file => prefix + file), comparisons, sha256: hashes };
  return { name, entry, files };
}
