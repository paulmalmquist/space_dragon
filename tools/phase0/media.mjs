// Local, post-capture QA. A movie's cadence never measures gameplay performance.
import { spawnSync } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { closeSync, constants, copyFileSync, existsSync, lstatSync, mkdirSync, openSync, readFileSync,
  readSync, renameSync, rmSync, writeFileSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';

export const mediaFiles = [
  'Highlights/00-Space-Dragon-Phase-0-Highlights.mp4',
  'Videos/01-First-Contact.mp4', 'Videos/02-Town-Drive.mp4', 'Videos/03-Lukes-Playground.mp4',
  'Videos/04-Lukes-Arena.mp4', 'Videos/05-Relay-Run.mp4', 'Videos/06-Dogfight.mp4',
  'Videos/07-LaunchLab.mp4', 'Videos/08-OrbitLab.mp4',
];
const index = 'Logs/media.json';
const poster = path => 'Screenshots/' + basename(path, '.mp4') + '.jpg';
const load = file => JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
const requireThat = (ok, message) => { if (!ok) throw new Error(message); };

function regular(file) {
  return lstatSync(dirname(file), { throwIfNoEntry: false })?.isDirectory() &&
    lstatSync(file, { throwIfNoEntry: false })?.isFile();
}
function digest(file) {
  requireThat(regular(file), 'Expected a regular local file.');
  const hash = createHash('sha256'), buffer = Buffer.allocUnsafe(1024 * 1024), fd = openSync(file, 'r');
  try {
    for (let n; (n = readSync(fd, buffer)) > 0;) hash.update(buffer.subarray(0, n));
    return hash.digest('hex');
  } finally { closeSync(fd); }
}
function save(root, rows) {
  const output = join(root, index), tmp = output + '.' + randomUUID();
  writeFileSync(tmp, JSON.stringify(rows, null, 2) + '\n', { flag: 'wx' });
  renameSync(tmp, output);
}
function records(root) {
  const file = join(root, index);
  if (!regular(file)) return [];
  const rows = load(file);
  requireThat(Array.isArray(rows), 'Invalid media index. Archive the file and run inspection again.');
  return rows;
}

// Only return local, fixed paths. A replacement clip cannot inherit another clip's review.
export function readMedia(root) {
  const rows = records(root);
  return mediaFiles.map((path, i) => {
    const file = join(root, path), row = rows[i];
    if (!regular(file)) return { path, status: 'missing' };
    if (row?.path === path && row.sha256 === digest(file)) {
      if (row.status === 'invalid') return { path, status: 'invalid', reason: row.reason };
      if (row.thumbnail === poster(path) && regular(join(root, row.thumbnail)) &&
          digest(join(root, row.thumbnail)) === row.thumbnailSha256) {
        if (row.status === 'ready' && row.reviewed && /^[a-f0-9]{40}$/.test(row.revision) && row.buildId) return row;
        return { ...row, status: 'unchecked', reason: 'Needs visual and privacy review' };
      }
    }
    return { path, status: 'unchecked', reason: 'Run media inspection' };
  });
}

function run(tool, args) {
  const result = spawnSync(process.env[tool.toUpperCase() + '_PATH'] || tool, ['-v', 'error', ...args],
    { windowsHide: true, maxBuffer: 64 * 1024 * 1024 });
  if (result.error) throw result.error;
  requireThat(result.status === 0, tool + ' failed. ' + result.stderr.toString().slice(-500));
  return result.stdout;
}
const ffmpeg = args => run('ffmpeg', ['-nostdin', '-xerror', '-n', ...args]);
function probe(file) {
  requireThat(regular(file), 'Expected a local movie.');
  const info = JSON.parse(run('ffprobe', ['-protocol_whitelist', 'file', '-show_streams',
    '-show_format', '-of', 'json', file]));
  const v = info.streams.find(s => s.codec_type === 'video');
  const a = info.streams.find(s => s.codec_type === 'audio');
  requireThat(v?.codec_name === 'h264' && (!a || a.codec_name === 'aac') &&
    info.streams.length === (a ? 2 : 1), 'Use H.264 video with at most one AAC game audio track.');
  const [n, d] = v.avg_frame_rate.split('/').map(Number);
  const duration = Number(v.duration ?? info.format.duration);
  requireThat(v.width && v.height && n > 0 && d > 0 && Number.isFinite(duration) && duration > 0, 'Invalid track data.');
  return { duration, width: v.width, height: v.height, fps: n / d, audio: !!a, frames: Number(v.nb_frames),
    colorSpace: v.color_space || 'unspecified', comment: info.format.tags?.comment };
}

function inspectClip(root, path) {
  const file = join(root, path);
  if (!regular(file)) return { path, status: 'missing' };
  const sha256 = digest(file);
  try {
    const { comment, ...info } = probe(file);
    // Decode the full streams. Inspect downsampled luma for repeated visible changes.
    const samples = ffmpeg(['-protocol_whitelist', 'file', '-i', file, '-map', '0:v:0', '-vf', 'fps=2,scale=64:36:flags=area',
      '-pix_fmt', 'gray', '-f', 'rawvideo', 'pipe:1', ...(info.audio ? ['-map', '0:a:0', '-f', 'null', '-'] : [])]);
    const size = 64 * 36;
    requireThat(Math.abs(samples.length / size - info.duration * 2) <= 2, 'Incomplete video timeline.');
    let changes = 0;
    for (let i = size; i < samples.length; i += size) {
      let diff = 0;
      for (let j = i; j < i + size; j++) diff += Math.abs(samples[j] - samples[j - size]);
      if (diff / size >= 1) changes++;
    }
    requireThat(changes >= 2, 'Too little visible movement. Inspect the capture.');
    if (path === mediaFiles[0]) requireThat(info.duration >= 120 && info.duration <= 240, 'Reel must run 120–240 seconds.');
    const thumbnail = poster(path), output = join(root, thumbnail), tmp = output + '.' + randomUUID() + '.jpg';
    try {
      ffmpeg(['-ss', String(info.duration / 3), '-protocol_whitelist', 'file', '-i', file,
        '-frames:v', '1', '-vf', 'scale=640:-2', '-q:v', '3', tmp]);
      renameSync(tmp, output);
    } finally { rmSync(tmp, { force: true }); }
    return { path, sha256, ...info, thumbnail, thumbnailSha256: digest(output), status: 'unchecked' };
  } catch (error) { return { path, sha256, status: 'invalid', reason: error.message }; }
}

function folders(root) {
  for (const name of ['Highlights', 'Videos', 'Screenshots', 'Logs']) {
    const dir = join(root, name);
    mkdirSync(dir, { recursive: true });
    requireThat(lstatSync(dir).isDirectory(), 'Use plain directories for private media.');
  }
}
export function inspect(root) {
  folders(root);
  const previous = readMedia(root);
  const rows = mediaFiles.map((path, i) => {
    const row = inspectClip(root, path), old = previous[i];
    if (row.status === 'unchecked' && old.status === 'ready' && old.sha256 === row.sha256)
      Object.assign(row, { status: 'ready', revision: old.revision, buildId: old.buildId, reviewed: old.reviewed });
    return row;
  });
  save(root, rows);
  return rows;
}

export function reviewed(root, scene, revision, buildId) {
  requireThat(Number.isInteger(scene) && mediaFiles[scene] && /^[a-f0-9]{40}$/.test(revision) &&
    typeof buildId === 'string' && /^[a-zA-Z0-9_.-]{1,100}$/.test(buildId), 'Expected scene 0–8, full revision and build ID.');
  const rows = readMedia(root), row = rows[scene];
  requireThat(row.status === 'unchecked' && row.thumbnailSha256 && row.sha256, 'Inspect the clip before signing off.');
  Object.assign(row, { status: 'ready', revision, buildId, reviewed: new Date().toISOString() });
  delete row.reason;
  save(root, rows);
}

// Never overwrite an existing recording. Remove incomplete temporary encodes.
function encode(root, scene, args, expected) {
  folders(root);
  const path = mediaFiles[scene], output = join(root, path), tmp = output + '.' + randomUUID() + '.mp4';
  requireThat(!existsSync(output), 'Archive the previous output before encoding another clip.');
  try {
    ffmpeg([...args, '-map_metadata', '-1', '-movflags', '+faststart', tmp]);
    requireThat(Math.abs(probe(tmp).duration - expected) < 0.5, 'Unexpected render duration.');
    copyFileSync(tmp, output, constants.COPYFILE_EXCL);
  } finally { rmSync(tmp, { force: true }); }
  const row = inspectClip(root, path), rows = records(root);
  rows[scene] = row;
  save(root, rows);
  requireThat(row.status === 'unchecked', row.reason || 'Check the output clip.');
  return row;
}

export function town(root, evidence) {
  const [movie, journey, build] = ['movie', 'journey', 'town-drive-build-receipt'].map(n => load(join(evidence, n + '.json')));
  const guid = v => String(v).replaceAll('-', '').toLowerCase();
  const id = guid(build.buildGuid);
  requireThat(/^[0-9a-f]{32}$/.test(id) && id !== '0'.repeat(32) && build.result === 'Succeeded' &&
    build.scene === 'Assets/SpaceDragon/TownDrive/Generated/TownDrive.unity' && build.target === 'StandaloneWindows64' &&
    build.developmentBuild === true && journey.success === true && movie.fps === 30 &&
    [journey, build, movie].every(r => guid(r.buildGuid) === id && r.unityVersion === '6000.6.7f1'),
    'The Town Drive receipts do not identify one passing Unity Windows rehearsal.');
  const names = ['01-From-home.mp4', '02-Neighborhood.mp4', '03-Home-Depot.mp4', '04-Return.mp4'];
  const marks = [0, movie.street, movie.turnIn, movie.walkBack, movie.frames];
  const dir = join(evidence, 'movies'), list = join(dir, randomUUID() + '.txt');
  for (const [i, file] of names.entries()) {
    const v = probe(join(dir, file));
    requireThat(guid(v.comment?.match(/Windows player ([a-fA-F0-9-]+)/)?.[1]) === id && v.fps === 30 && v.width === 1280 && v.height === 720 &&
      v.frames === marks[i + 1] - marks[i] && v.audio === (movie.samples > 0), 'Mismatched rehearsal clip ' + file);
  }
  // AAC packets include encoder priming. Trim each decoded segment to its video span
  // and encode the joined audio once, leaving the original player video untouched.
  const inputs = ['-f', 'concat', '-safe', '1', '-protocol_whitelist', 'file', '-i', list];
  const tracks = ['-map', '0:v', '-c:v', 'copy'];
  if (movie.samples > 0) {
    const filters = names.map((file, i) => {
      inputs.push('-protocol_whitelist', 'file', '-i', join(dir, file));
      const length = (marks[i + 1] - marks[i]) / 30;
      return '[' + (i + 1) + ':a]apad,atrim=duration=' + length + ',asetpts=PTS-STARTPTS[a' + i + ']';
    });
    filters.push('[a0][a1][a2][a3]concat=n=4:v=0:a=1[a]');
    tracks.push('-filter_complex', filters.join(';'), '-map', '[a]', '-c:a', 'aac', '-b:a', '192k');
  }
  writeFileSync(list, names.map(name => 'file ' + name).join('\n') + '\n', { flag: 'wx' });
  try {
    return encode(root, 2, [...inputs, ...tracks,
      '-metadata', 'comment=Unity Windows player ' + id + ', fixed capture clock'], movie.frames / 30);
  } finally { rmSync(list, { force: true }); }
}

export function highlights(root, edit) {
  const rows = readMedia(root), inputs = [], filters = [], streams = [];
  requireThat(edit.approved === true && Array.isArray(edit.cuts), 'Expected approved source ranges.');
  let duration = 0;
  for (const [i, { scene, start, end, sha256 }] of edit.cuts.entries()) {
    const row = rows[scene], length = end - start;
    requireThat(Number.isInteger(scene) && scene > 0 && row?.status === 'ready' && row.revision === edit.revision &&
      row.sha256 === sha256, 'Missing review or mismatched source for cut ' + i);
    requireThat(Number.isFinite(start) && Number.isFinite(end) && start >= 0 && length > 0 && end <= row.duration,
      'Invalid source range for cut ' + i);
    duration += length;
    inputs.push('-ss', String(start), '-t', String(length), '-protocol_whitelist', 'file', '-i', join(root, row.path));
    filters.push('[' + i + ':v]scale=1280:720:force_original_aspect_ratio=decrease,pad=1280:720:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=30,setpts=PTS-STARTPTS[v' + i + ']');
    const sound = row.audio ? '[' + i + ':a]aresample=48000,aformat=channel_layouts=stereo,apad' : 'anullsrc=r=48000:cl=stereo';
    filters.push(sound + ',atrim=duration=' + length + ',asetpts=PTS-STARTPTS[a' + i + ']');
    streams.push('[v' + i + '][a' + i + ']');
  }
  requireThat(duration >= 120 && duration <= 240, 'Reel must run 120–240 seconds.');
  requireThat(rows.every((row, scene) => !scene || row.status !== 'ready' || row.revision !== edit.revision ||
    edit.cuts.some(c => c.scene === scene)), 'Include a reviewed range for each ready scene on this revision.');
  filters.push(streams.join('') + 'concat=n=' + streams.length + ':v=1:a=1[v][a]');
  return encode(root, 0, [...inputs, '-filter_complex', filters.join(';'), '-map', '[v]', '-map', '[a]',
    '-r', '30', '-c:v', 'libx264', '-crf', '18', '-preset', 'veryfast', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k'], duration);
}

if (import.meta.main) {
  const root = resolve(import.meta.dirname, '../../artifacts/phase-0-review');
  const [action, arg, revision, buildId] = process.argv.slice(2);
  if (action === 'inspect') {
    const rows = inspect(root);
    console.table(rows.map(({ path, status, width, height, fps, audio, reason }) => ({ path, status, width, height, fps, audio, reason })));
    if (rows.some(r => r.status === 'invalid')) process.exitCode = 1;
  } else if (action === 'reviewed') reviewed(root, Number(arg), revision, buildId);
  else if (action === 'town') console.log(town(root, resolve(arg)));
  else if (action === 'highlights') console.log(highlights(root, load(arg)));
  else throw new Error('Expected inspect, reviewed, town or highlights. See tools/phase0/media.md.');
}
