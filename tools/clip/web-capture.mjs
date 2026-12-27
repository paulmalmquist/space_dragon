// Publication is deliberately narrower than the local report. Only a successful
// First Contact WebGL run's fixed canvas PNGs and silent recording can leave it.
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { lstatSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

const shots = ['home.png', 'arrival.png', 'reveal.png', 'pod-open-play.png', 'home-map-linked.png'];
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
  let visible = false, changed = false;
  for (let i = 0; i < frames.length; i += size) {
    const frame = frames.subarray(i, i + size);
    if (Math.max(...frame) - Math.min(...frame) > 12) visible = true;
    if (i && frame.some((pixel, j) => Math.abs(frames[j] - pixel) > 24)) changed = true;
  }
  if (!visible || (moving && !changed)) throw new Error('Blank or frozen capture: ' + name);
}

export function webCapture(folder, expectedCommit) {
  const report = JSON.parse(fileBytes(folder, 'report.json').toString('utf8'));
  const { unityVersion, graphicsApi, platform } = report.initial?.performance ?? {};
  if (report.result !== 'PASS' || report.forceWebGL !== true || graphicsApi !== 'OpenGLES3' ||
      platform !== 'WebGLPlayer' || !/^\d+\.\d+\.\d+[abfp]\d+$/.test(unityVersion) ||
      report.errors?.length !== 0 || report.externalRequests?.length !== 0 ||
      report.restored?.podRewardCount !== 1 || report.restored.scanStored !== true || report.restored.mapOnline !== true)
    throw new Error('Expected a passing Unity WebGL First Contact run through the map reload.');
  const { codeWord, commit } = webStamp(report.build, expectedCommit);
  const { madeAt } = report;
  if (!Number.isFinite(Date.parse(madeAt)) || new Date(madeAt).toISOString() !== madeAt)
    throw new Error('Missing capture time.');
  const variants = [];
  const comparisons = [];
  const prefix = `${codeWord}-Unity-WebGL-${commit.slice(0, 12)}-`;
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
  if (report.clip?.file !== video || report.clip.audio !== false ||
      !Array.isArray(report.screenshots) || report.screenshots.length !== expected.length ||
      !expected.every(file => report.screenshots.includes(file)))
    throw new Error('Expected five First Contact stills and a silent pod-to-map.webm.');

  const name = madeAt.replace(/[:.]/g, '-') + '-' + prefix + 'first-contact';
  const files = new Map(), hashes = {};
  for (const file of [...expected, video]) {
    const bytes = fileBytes(folder, file);
    const digest = sha256(bytes);
    if (digest !== report.sha256?.[file] || (file === video && report.clip.bytes !== bytes.length))
      throw new Error('Capture differs from the verified run: ' + file);
    checkPixels(file, bytes);
    files.set(prefix + file, bytes);
    hashes[prefix + file] = digest;
  }
  // The software renderer may need a second per frame. Preserve the full
  // recording and offer the same decoded frames at 12 fps for phone review.
  let preview;
  if (report.software === true) {
    preview = prefix + 'pod-to-map-12fps.mp4';
    const bytes = execFileSync(process.env.FFMPEG_PATH || 'ffmpeg', [
      '-v', 'error', '-xerror', '-f', 'webm', '-i', 'pipe:0', '-an', '-vf', 'settb=1/12,setpts=N',
      '-r', '12', '-c:v', 'libx264', '-preset', 'fast', '-crf', '17', '-pix_fmt', 'yuv420p',
      '-movflags', 'frag_keyframe+empty_moov+default_base_moof', '-f', 'mp4', 'pipe:1',
    ], { input: files.get(prefix + video), maxBuffer: 32 * 1024 * 1024, windowsHide: true });
    files.set(preview, bytes);
    hashes[preview] = sha256(bytes);
  }
  const entry = { madeAt, codeWord, commit, preview, engine: 'Unity WebGL', unityVersion, graphicsApi,
    video: prefix + video, screenshots: shots.map(file => prefix + file), comparisons, sha256: hashes };
  return { name, entry, files };
}
