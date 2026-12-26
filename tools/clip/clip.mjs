// Before-and-after build clip. Films the Dogfight's fixed 30-second flight on the built
// Windows player, keeps one clip per commit, and puts the previous build and this one side
// by side, each half labeled with its build code word and commit.
//
//   node tools/clip/clip.mjs film              Windows only: film this build's clip
//   node tools/clip/clip.mjs compare [old new]  Side by side of the newest two clips (or two clip folders)
//   node tools/clip/clip.mjs both              film, then compare
//   node tools/clip/clip.mjs list              The clips on this machine, newest first
//
// Clips stay in the ignored artifacts/clips folder. Set SPACE_DRAGON_CLIP_SHARE to a folder
// (for example one that syncs to a phone) to get a copy of each side by side there.
// Needs ffmpeg and ffprobe on PATH, or FFMPEG_PATH and FFPROBE_PATH.
import { execFileSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { createHash } from 'node:crypto';
import { copyFileSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const repo = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
export const archive = () => process.env.SPACE_DRAGON_CLIP_ARCHIVE || join(repo, 'artifacts/clips');
const player = () => process.env.SPACE_DRAGON_DOGFIGHT_EXE ||
  join(repo, 'unity/SpaceDragon/Builds/DogfightWindows/SpaceDragonDogfight.exe');
const ffmpeg = () => process.env.FFMPEG_PATH || 'ffmpeg';
const ffprobe = () => process.env.FFPROBE_PATH || 'ffprobe';
const load = file => JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
const save = (file, value) => writeFileSync(file, JSON.stringify(value, null, 2) + '\n');
const sha = file => createHash('sha256').update(readFileSync(file)).digest('hex');
const fail = why => { throw new Error(why); };
const git = (...args) => execFileSync('git', args, { cwd: repo, encoding: 'utf8' }).trim();
const tryGit = (...args) => { try { return git(...args); } catch { return null; } };

// {codeWord, commit} written by Editor/BuildStamp/BuildStampWriter.cs after each build.
export function readStamp(folder) {
  const file = join(folder, 'build-code-word.json');
  if (!existsSync(file)) return null;
  try {
    const data = load(file);
    return typeof data.codeWord === 'string' ? { codeWord: data.codeWord, commit: typeof data.commit === 'string' ? data.commit : null } : null;
  } catch { return null; }
}

export const CLIP_SECONDS = 30;
export const FPS = 30;

// The probe stamps each event with its fixed-step film time: "<seconds> [P0] ...".
// route 'dogfight' is the older reactive pilot, for a first "before" from a player built
// without the clip path. It aims at enemies, so the two halves only roughly line up.
export function trimWindow(events, route = 'clip') {
  const segment = route === 'dogfight' ? '[P0] SEGMENT combat' : '[P0] SEGMENT clip';
  const startIndex = events.findIndex(e => e.endsWith(segment));
  const start = startIndex < 0 ? NaN : Number(events[startIndex].split(' ')[0]);
  const later = events.slice(startIndex + 1).filter(e => e.endsWith('[P0] SEGMENT transition'));
  // The reactive pilot marks each restart as a transition too; its flight ends at the last one.
  const after = route === 'dogfight' ? later.at(-1) : later[0];
  const end = after === undefined ? NaN : Number(after.split(' ')[0]);
  if (!(start >= 0) || !(end > start)) fail('The player never flew the clip path. Check the clip pilot in the player log.');
  if (route === 'dogfight') return { start, seconds: Math.min(CLIP_SECONDS, end - start), path: 'reactive-pilot', restarts: events.filter(e => e.includes('[P0] DOGFIGHT restart')).length };
  const path = events.find(e => e.includes('[P0] CLIP path='));
  const restarts = events.filter(e => e.includes('[P0] CLIP restart')).length;
  return { start, seconds: Math.min(CLIP_SECONDS, end - start), path: path?.match(/path=(\w+)/)?.[1] ?? null, restarts };
}

// Code word for a commit. The build code word work writes it beside the build; until it
// lands, or for an older build, the short commit stands in.
export function codeWordFor(commit, { env = process.env, root = repo } = {}) {
  if (env.SPACE_DRAGON_CODE_WORD) return env.SPACE_DRAGON_CODE_WORD.trim().toUpperCase();
  for (const file of [
    'unity/SpaceDragon/Builds/DogfightWindows/build-code-word.json',
    'unity/SpaceDragon/Builds/build-code-word.json',
    'docs/builds/code-words.json',
  ]) {
    const path = join(root, file);
    if (!existsSync(path)) continue;
    try {
      const data = load(path);
      const word = data.commit && commit && data.commit.startsWith(commit.slice(0, 7)) ? data.codeWord
        : data.codeWords?.[commit] ?? data.codeWords?.[commit?.slice(0, 7)] ?? (data.commit ? null : data.codeWord);
      if (word) return String(word).trim().toUpperCase();
    } catch { /* a malformed note falls back to the commit */ }
  }
  return null;
}

export function labelLines(side, clip) {
  const word = clip.codeWord || 'NO CODE WORD';
  const date = (clip.filmedAt || '').slice(0, 10);
  return [`${side}  ${word}`, `${clip.commit.slice(0, 7)}${date ? '  ' + date : ''}`].join('\n');
}

// ffmpeg filter options: a backslash path or a drive colon would end the option early.
export function filterPath(path) {
  return path.replaceAll('\\', '/').replaceAll(':', '\\:').replaceAll("'", "\\'").replaceAll(',', '\\,');
}

export function defaultFont(platform = process.platform) {
  if (process.env.SPACE_DRAGON_CLIP_FONT) return process.env.SPACE_DRAGON_CLIP_FONT;
  const candidates = platform === 'win32'
    ? ['C:/Windows/Fonts/segoeuib.ttf', 'C:/Windows/Fonts/arialbd.ttf', 'C:/Windows/Fonts/arial.ttf']
    : ['/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',
       '/System/Library/Fonts/Supplemental/Arial Bold.ttf'];
  return candidates.find(existsSync) ?? null;
}

// Both halves at 960x540, side by side at 1920x540, labels top left, the new build's sound.
export function sideBySideArgs({ before, after, beforeLabel, afterLabel, out, font, seconds = CLIP_SECONDS, beforeAudio = false, afterAudio = true }) {
  const text = label => [
    font ? `fontfile=${filterPath(font)}` : null, `textfile=${filterPath(label)}`, 'reload=0',
    'x=22', 'y=20', 'fontsize=30', 'line_spacing=8', 'fontcolor=white', 'box=1', 'boxcolor=black@0.6', 'boxborderw=12',
  ].filter(Boolean).join(':');
  const half = (input, label, name) =>
    `[${input}:v]fps=${FPS},scale=960:540:force_original_aspect_ratio=decrease,pad=960:540:(ow-iw)/2:(oh-ih)/2,setsar=1,drawtext=${text(label)}[${name}]`;
  const graph = [half(0, beforeLabel, 'l'), half(1, afterLabel, 'r'), '[l][r]hstack=inputs=2:shortest=1,format=yuv420p[v]'];
  const audio = afterAudio ? ['-map', '1:a:0'] : beforeAudio ? ['-map', '0:a:0'] : [];
  return ['-nostdin', '-n', '-v', 'error', '-i', before, '-i', after, '-filter_complex', graph.join(';'),
    '-map', '[v]', ...audio, '-t', String(seconds),
    '-c:v', 'libx264', '-crf', '20', '-preset', 'medium', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
    ...(audio.length ? ['-c:a', 'aac', '-b:a', '160k'] : []), '-movflags', '+faststart', out];
}

export function encodeArgs({ start, seconds, audio, rate, channels, out }) {
  const input = ['-framerate', String(FPS), '-i', '%06d.jpg'];
  if (audio) input.push('-f', 'f32le', '-ar', String(rate), '-ac', String(channels), '-i', audio);
  return ['-nostdin', '-n', '-v', 'error', '-xerror', ...input, '-ss', start.toFixed(5), '-t', seconds.toFixed(5),
    '-vf', `fps=${FPS},scale=in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p`,
    '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
    '-c:v', 'libx264', '-crf', '17', '-preset', 'veryfast', ...(audio ? ['-c:a', 'aac', '-b:a', '192k'] : []),
    '-movflags', '+faststart', out];
}

// Every clip folder holds clip.json and dogfight.mp4. Newest first.
export function listClips(root = archive()) {
  if (!existsSync(root)) return [];
  return readdirSync(root)
    .map(name => join(root, name, 'clip.json'))
    .filter(existsSync)
    .map(file => ({ ...load(file), folder: dirname(file) }))
    .filter(clip => existsSync(join(clip.folder, 'dogfight.mp4')))
    .sort((a, b) => (b.filmedAt || '').localeCompare(a.filmedAt || ''));
}

// The clip to compare against: the newest from another commit that flew the same path.
export function previousClip(clips, current) {
  const others = clips.filter(c => c.commit !== current.commit && c.folder !== current.folder);
  return others.find(c => c.path && c.path === current.path) ?? null;
}

export async function film(route = process.env.SPACE_DRAGON_CLIP_ROUTE || 'clip') {
  if (!['clip', 'dogfight'].includes(route)) fail('SPACE_DRAGON_CLIP_ROUTE is clip or dogfight.');
  if (process.platform !== 'win32') fail('Film on the Windows machine that built the Dogfight player.');
  const exe = player();
  if (!existsSync(exe)) fail('No Dogfight player at ' + exe + '. Build it with tools/unity/run-dogfight.ps1 -Action windows.');
  const receiptPath = join(dirname(exe), 'build-receipt.json');
  if (!existsSync(receiptPath)) fail('The Dogfight player has no build receipt.');
  const receipt = load(receiptPath);
  if (receipt.developmentBuild !== true) fail('The clip pilot is in development builds only. Rebuild with run-dogfight.ps1.');
  // The build stamp writes build-code-word.json beside each player. It names the commit the
  // player was built from, which beats HEAD for an older player set aside by next.mjs --fresh.
  const stamp = readStamp(dirname(exe));
  const stamped = stamp?.commit && stamp.commit !== 'local' ? tryGit('rev-parse', '--verify', stamp.commit + '^{commit}') : null;
  const commit = process.env.SPACE_DRAGON_CLIP_COMMIT ? git('rev-parse', process.env.SPACE_DRAGON_CLIP_COMMIT) : stamped ?? git('rev-parse', 'HEAD');
  if (stamp?.commit === 'local') console.warn('The player was built without Git; the clip is labeled with HEAD.');
  if (!process.env.SPACE_DRAGON_CLIP_COMMIT && !stamped && git('status', '--porcelain', '--', 'unity/SpaceDragon/Assets')) console.warn('Unity sources differ from HEAD; the clip is labeled with HEAD.');
  const folder = join(archive(), `${new Date().toISOString().slice(0, 10)}-${commit.slice(0, 7)}`);
  if (existsSync(join(folder, 'dogfight.mp4'))) fail('This commit already has a clip: ' + folder + '. Move it aside to film again.');
  mkdirSync(folder, { recursive: true });
  const frames = mkdtempSync(join(folder, 'frames-'));
  const args = ['-logFile', join(frames, 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
    '-phase0Probe', '-phase0Route', route, '-phase0Film'];
  if (route === 'clip' && process.env.SPACE_DRAGON_CLIP_PATH) args.push('-phase0Path', resolve(process.env.SPACE_DRAGON_CLIP_PATH));
  console.log('Filming the Dogfight clip into', frames);
  const child = spawn(exe, args, { env: { ...process.env, SD_PHASE0_OUTPUT: frames }, cwd: dirname(exe), timeout: 1200000, stdio: 'ignore' });
  const [status] = await once(child, 'close');
  if (status !== 0) fail('The player stopped with ' + status + '. See ' + join(frames, 'player.log'));
  const run = load(join(frames, 'run.json'));
  if (!run.complete || !run.recording || !run.fixedStep) fail('The film did not finish at a fixed step. See ' + frames);
  const errors = readFileSync(join(frames, 'player.log'), 'utf8').match(/^(?:.*?Exception:|Shader error in).*$/gm) ?? [];
  const window = trimWindow(run.events, route);
  const mix = join(frames, 'mix.f32le');
  const audio = existsSync(mix) && statSync(mix).size > 0 ? 'mix.f32le' : null;
  const out = join(folder, 'dogfight.mp4');
  execFileSync(ffmpeg(), encodeArgs({ ...window, audio, rate: run.rate, channels: run.channels, out }),
    { cwd: frames, windowsHide: true, stdio: 'inherit' });
  const clip = {
    commit, codeWord: process.env.SPACE_DRAGON_CODE_WORD?.trim().toUpperCase() || stamp?.codeWord?.trim().toUpperCase() || codeWordFor(commit), filmedAt: new Date().toISOString(), route, seconds: window.seconds, path: window.path,
    restarts: window.restarts, resolution: run.resolution, backend: run.backend, gpu: run.gpu, quality: run.quality,
    buildCreatedUtc: receipt.createdUtc ?? null, buildReceiptSha256: sha(receiptPath), sound: Boolean(audio),
    playerErrors: errors.slice(0, 20), video: basename(out), videoSha256: sha(out), frames: basename(frames),
  };
  save(join(folder, 'clip.json'), clip);
  console.log('Clip:', out);
  if (errors.length) console.warn(errors.length + ' player errors; listed in clip.json.');
  return { ...clip, folder };
}

export function compare(before, after) {
  if (!before || !after) fail('Need two clips. Film the old build and the new build first.');
  if (before.path !== after.path) console.warn('The two clips flew different paths; the halves only roughly line up.');
  const font = defaultFont();
  if (!font) console.warn('No font file found; set SPACE_DRAGON_CLIP_FONT if ffmpeg cannot draw the labels.');
  const name = word => (word || 'build').toLowerCase().replace(/[^a-z0-9]+/g, '-');
  const out = join(after.folder, `side-by-side-${name(before.codeWord || before.commit.slice(0, 7))}-to-${name(after.codeWord || after.commit.slice(0, 7))}.mp4`);
  if (existsSync(out)) fail('Already made: ' + out);
  const beforeLabel = join(after.folder, 'label-before.txt');
  const afterLabel = join(after.folder, 'label-after.txt');
  writeFileSync(beforeLabel, labelLines('BEFORE', before));
  writeFileSync(afterLabel, labelLines('AFTER', after));
  const hasAudio = file => {
    try { return execFileSync(ffprobe(), ['-v', 'error', '-select_streams', 'a', '-show_entries', 'stream=index', '-of', 'csv=p=0', file], { encoding: 'utf8' }).trim().length > 0; }
    catch { return false; }
  };
  const beforeVideo = join(before.folder, 'dogfight.mp4');
  const afterVideo = join(after.folder, 'dogfight.mp4');
  execFileSync(ffmpeg(), sideBySideArgs({
    before: beforeVideo, after: afterVideo, beforeLabel, afterLabel, out, font,
    seconds: Math.min(before.seconds ?? CLIP_SECONDS, after.seconds ?? CLIP_SECONDS),
    afterAudio: hasAudio(afterVideo), beforeAudio: hasAudio(beforeVideo),
  }), { stdio: 'inherit', windowsHide: true });
  const record = { before: { commit: before.commit, codeWord: before.codeWord }, after: { commit: after.commit, codeWord: after.codeWord },
    madeAt: new Date().toISOString(), video: basename(out), videoSha256: sha(out) };
  save(join(after.folder, 'side-by-side.json'), record);
  console.log('Side by side:', out);
  const share = process.env.SPACE_DRAGON_CLIP_SHARE;
  if (share) {
    mkdirSync(share, { recursive: true });
    const copy = join(share, `${(after.filmedAt || '').slice(0, 10)}-${basename(out)}`);
    copyFileSync(out, copy);
    console.log('Copied to', copy);
    record.shared = copy;
    save(join(after.folder, 'side-by-side.json'), record);
  }
  return { ...record, out };
}

const folderClip = folder => ({ ...load(join(resolve(folder), 'clip.json')), folder: resolve(folder) });

async function main([command, ...rest]) {
  if (command === 'film') return film();
  if (command === 'list') {
    for (const c of listClips()) console.log(c.filmedAt, c.codeWord ?? '-', c.commit.slice(0, 7), c.path, c.folder);
    return;
  }
  if (command === 'compare') {
    if (rest.length === 2) return compare(folderClip(rest[0]), folderClip(rest[1]));
    const clips = listClips();
    return compare(previousClip(clips, clips[0] ?? {}), clips[0]);
  }
  if (command === 'both') {
    const after = await film();
    const before = previousClip(listClips(), after);
    if (!before) { console.log('First clip on this machine. The next build gets a side by side.'); return; }
    return compare(before, after);
  }
  fail('Use film, compare, both or list.');
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2)).catch(error => { console.error(error.message); process.exit(1); });
}
