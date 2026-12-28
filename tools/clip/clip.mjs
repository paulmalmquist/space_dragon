// Before-and-after build clip. Films the Dogfight's fixed 30-second flight on the built
// Windows player, keeps one clip per commit, and puts the previous build and this one side
// by side, each half labeled with its build code word and commit.
//
//   node tools/clip/clip.mjs film              Windows only: film this build's clip
//   node tools/clip/clip.mjs compare [old new]  Side by side of the newest two clips (or two clip folders)
//   node tools/clip/clip.mjs both              film, then compare
//   node tools/clip/clip.mjs list              The clips on this machine, newest first
//   node tools/clip/clip.mjs publish RESULTS   Copy the newest side by side into a lenovo/results
//                                              worktree under docs/reports/clips, with a phone index
//   node tools/clip/clip.mjs publish-web RESULTS CAPTURE   Index the verified First Contact WebGL run
//   node tools/clip/clip.mjs verify-offline CAPTURE [COMMIT]   Validate one 60 fps Windows film
//   node tools/clip/clip.mjs publish-offline RESULTS CAPTURE [COMMIT]   Validate, copy and index it
//   node tools/clip/clip.mjs publish-playground RESULTS PLAYER_DIR TAKE   Verify and index the PG-03 minute
//   node tools/clip/clip.mjs pair-local RESULTS OLD CURRENT   Compare matching local captures after publish-offline
//
// Clips are made in the ignored artifacts/clips folder. Paul said on December 26 that privacy
// doesn't matter for them, so publish puts each side by side on the public repo's
// lenovo/results branch. Set SPACE_DRAGON_CLIP_SHARE to a folder to get a copy there too.
// Needs ffmpeg and ffprobe on PATH, or FFMPEG_PATH and FFPROBE_PATH.
import { execFileSync, spawn } from 'node:child_process';
import { once } from 'node:events';
import { createHash } from 'node:crypto';
import { copyFileSync, existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { humViews, webCapture } from './web-capture.mjs';
import { offlineCapture, sceneNames, verifyMovieHash } from './offline-capture.mjs';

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

// {codeWord, commit} written by Editor/BuildStamp/BuildStampWriter.cs after each build.
export function readStamp(folder) {
  const file = join(folder, 'build-code-word.json');
  if (!existsSync(file)) return null;
  try {
    const data = load(file);
    return typeof data.codeWord === 'string' ? { codeWord: data.codeWord, commit: typeof data.commit === 'string' ? data.commit : null } : null;
  } catch { return null; }
}

// A shelf copy can be older than the checkout, even in a shallow clone.
// Only an explicitly identified pre-stamp player may use a manual revision.
export function dogfightIdentity(folder, receipt, env = process.env) {
  if (receipt?.result !== 'Succeeded' || receipt.target !== 'StandaloneWindows64' ||
      receipt.scene !== 'Assets/SpaceDragon/Dogfight/Generated/Dogfight.unity')
    fail('Expected a successful Unity Windows Dogfight build receipt.');
  const commit = env.SPACE_DRAGON_CLIP_COMMIT?.trim();
  const codeWord = env.SPACE_DRAGON_CODE_WORD?.trim().toUpperCase();
  const full = /^[a-f0-9]{40}$/;
  if (!existsSync(join(folder, 'build-code-word.json'))) {
    if (!full.test(commit) || codeWord)
      fail('Unstamped player. Supply its full historical SPACE_DRAGON_CLIP_COMMIT without a code word, or rebuild.');
    return { commit, codeWord: null, identity: 'manual' };
  }
  const stamp = readStamp(folder);
  if (!stamp || !full.test(stamp.commit) || !/^[A-Z]{3,12}$/.test(stamp.codeWord))
    fail('Invalid Dogfight player stamp. Rebuild before recording.');
  if ((commit && commit !== stamp.commit) || (codeWord && codeWord !== stamp.codeWord))
    fail('Requested label differs from the Dogfight player stamp.');
  return { ...stamp, identity: 'player' };
}

export function verifyLoggedBuild(build, log) {
  const observed = /^Build stamp: (\S+) (\S+)\s*$/m.exec(log);
  if (build.identity === 'manual' ? /Build stamp:/.test(log) :
      observed?.[1] !== build.codeWord || observed?.[2] !== build.commit.slice(0, 7))
    fail('Player log and Dogfight build identity do not match. Check the executable and adjacent stamp.');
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

export function labelLines(side, clip) {
  const word = clip.identity === 'manual' ? 'MANUAL REVISION' : clip.codeWord || 'NO CODE WORD';
  const date = (clip.filmedAt || '').slice(0, 10);
  return [`${side}  ${word} · Dogfight · Unity Windows`, `${clip.commit.slice(0, 7)}${date ? '  ' + date : ''}`].join('\n');
}

// ffmpeg filter options: a backslash path or a drive colon would end the option early.
export function filterPath(path) {
  // The graph consumes one escape before drawtext parses its own option separators.
  return path.replaceAll('\\', '/').replaceAll(':', '\\\\:').replaceAll("'", "\\'").replaceAll(',', '\\,');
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
export function sideBySideArgs({ before, after, beforeLabel, afterLabel, out, font, seconds = CLIP_SECONDS, beforeAudio = false, afterAudio = true, fps = FPS }) {
  if (![30, 60].includes(fps)) fail('Expected a 30 or 60 fps comparison.');
  const text = label => [
    font ? `fontfile=${filterPath(font)}` : null, `textfile=${filterPath(label)}`, 'reload=0',
    'x=22', 'y=20', 'fontsize=30', 'line_spacing=8', 'fontcolor=white', 'box=1', 'boxcolor=black@0.6', 'boxborderw=12',
  ].filter(Boolean).join(':');
  const half = (input, label, name) =>
    `[${input}:v]fps=${fps},scale=960:540:force_original_aspect_ratio=decrease,pad=960:540:(ow-iw)/2:(oh-ih)/2,setsar=1,drawtext=${text(label)}[${name}]`;
  const graph = [half(0, beforeLabel, 'l'), half(1, afterLabel, 'r'), '[l][r]hstack=inputs=2:shortest=1,format=yuv420p[v]'];
  const audio = afterAudio ? ['-map', '1:a:0'] : beforeAudio ? ['-map', '0:a:0'] : [];
  return ['-nostdin', '-n', '-v', 'error', '-i', before, '-i', after, '-filter_complex', graph.join(';'),
    '-map', '[v]', ...audio, '-t', String(seconds),
    '-c:v', 'libx264', '-crf', '20', '-preset', 'medium', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
    ...(audio.length ? ['-c:a', 'aac', '-b:a', '160k'] : []), '-movflags', '+faststart', out];
}

// A small animated WebP of the side by side. GitHub shows it playing right in the clips list
// on a phone, while the MP4 link only downloads there. GitHub's image proxy stops near 5 MB.
export const PREVIEW_LIMIT = 4.8 * 1024 * 1024;
export function previewArgs({ video, out, quality = 50, width = 768, seconds = CLIP_SECONDS }) {
  return ['-nostdin', '-n', '-v', 'error', '-i', video, '-t', String(seconds), '-an',
    '-vf', `fps=10,scale=${width}:-2:flags=lanczos`, '-c:v', 'libwebp_anim', '-lossless', '0',
    '-q:v', String(quality), '-compression_level', '5', '-loop', '0', out];
}

function makePreview(video, out, seconds) {
  for (const [quality, width] of [[50, 768], [35, 640], [25, 512]]) {
    try {
      execFileSync(ffmpeg(), previewArgs({ video, out, quality, width, seconds }), { stdio: 'inherit', windowsHide: true });
    } catch (error) {
      console.warn('No animated preview (ffmpeg needs libwebp):', error.message);
      return null;
    }
    if (statSync(out).size <= PREVIEW_LIMIT) return out;
    rmSync(out);
  }
  console.warn('The preview stayed over 5 MB; the clips list will show the link only.');
  return null;
}

export function encodeArgs({ start, seconds, audio, rate, channels, out, fps = FPS }) {
  if (![30, 60].includes(fps)) fail('Expected a 30 or 60 fps recording.');
  const input = ['-framerate', String(fps), '-i', '%06d.jpg'];
  if (audio) input.push('-f', 'f32le', '-ar', String(rate), '-ac', String(channels), '-i', audio);
  return ['-nostdin', '-n', '-v', 'error', '-xerror', ...input, '-ss', start.toFixed(5), '-t', seconds.toFixed(5),
    '-vf', `fps=${fps},scale=in_range=full:out_range=tv:in_color_matrix=bt601:out_color_matrix=bt709,format=yuv420p`,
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

const flightLooks = new Set(['earth', 'travel', 'breakup']);

export async function film(route = process.env.SPACE_DRAGON_CLIP_ROUTE || 'clip', look = process.env.SPACE_DRAGON_CLIP_LOOK) {
  if (look && !flightLooks.has(look)) fail('Choose earth, travel or breakup for the flight preview.');
  if (!['clip', 'dogfight'].includes(route)) fail('SPACE_DRAGON_CLIP_ROUTE is clip or dogfight.');
  if (process.platform !== 'win32') fail('Film on the Windows machine that built the Dogfight player.');
  const exe = player();
  if (!existsSync(exe)) fail('No Dogfight player at ' + exe + '. Build it with tools/unity/run-dogfight.ps1 -Action windows.');
  const receiptPath = join(dirname(exe), 'build-receipt.json');
  if (!existsSync(receiptPath)) fail('The Dogfight player has no build receipt.');
  const receipt = load(receiptPath);
  if (receipt.developmentBuild !== true) fail('The clip pilot is in development builds only. Rebuild with run-dogfight.ps1.');
  const build = dogfightIdentity(dirname(exe), receipt);
  const { commit } = build;
  // Keep opt-in captures out of the chronological archive used by "both".
  const folder = join(look ? join(archive(), 'trials', look) : archive(),
    `${new Date().toISOString().slice(0, 10)}-${commit.slice(0, 7)}`);
  if (existsSync(join(folder, 'dogfight.mp4'))) fail('This commit already has a clip: ' + folder + '. Move it aside to film again.');
  mkdirSync(folder, { recursive: true });
  const frames = mkdtempSync(join(folder, 'frames-'));
  const args = ['-logFile', join(frames, 'player.log'), '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720',
    '-phase0Probe', '-phase0Route', route, '-phase0Film'];
  if (route === 'clip' && process.env.SPACE_DRAGON_CLIP_PATH) args.push('-phase0Path', resolve(process.env.SPACE_DRAGON_CLIP_PATH));
  if (look) args.push('-dogfightNewLooks', look);
  console.log('Filming the Dogfight clip into', frames);
  const child = spawn(exe, args, { env: { ...process.env, SD_PHASE0_OUTPUT: frames }, cwd: dirname(exe), timeout: 1200000, stdio: 'ignore' });
  const [status] = await once(child, 'close');
  if (status !== 0) fail('The player stopped with ' + status + '. See ' + join(frames, 'player.log'));
  const run = load(join(frames, 'run.json'));
  if (!run.complete || !run.recording || !run.fixedStep) fail('The film did not finish at a fixed step. See ' + frames);
  const log = readFileSync(join(frames, 'player.log'), 'utf8');
  verifyLoggedBuild(build, log);
  const errors = log.match(/^(?:.*?Exception:|Shader error in).*$/gm) ?? [];
  const window = trimWindow(run.events, route);
  const mix = join(frames, 'mix.f32le');
  const audio = existsSync(mix) && statSync(mix).size > 0 ? 'mix.f32le' : null;
  const out = join(folder, 'dogfight.mp4');
  execFileSync(ffmpeg(), encodeArgs({ ...window, audio, rate: run.rate, channels: run.channels, out }),
    { cwd: frames, windowsHide: true, stdio: 'inherit' });
  const clip = {
    ...build, scene: 'dogfight', engine: 'Unity Windows', filmedAt: new Date().toISOString(), route, seconds: window.seconds, path: window.path,
    restarts: window.restarts, resolution: run.resolution, backend: run.backend, gpu: run.gpu, quality: run.quality,
    buildCreatedUtc: receipt.createdUtc ?? null, buildReceiptSha256: sha(receiptPath), sound: Boolean(audio),
    playerErrors: errors.slice(0, 20), video: basename(out), videoSha256: sha(out), frames: basename(frames),
    ...(look ? { look } : {}),
  };
  save(join(folder, 'clip.json'), clip);
  console.log('Clip:', out);
  if (errors.length) console.warn(errors.length + ' player errors; listed in clip.json.');
  return { ...clip, folder };
}

function comparisonName(before, after) {
  // Several development builds can share a word on the same day.
  const word = c => (c.codeWord || c.commit.slice(0, 7)).toLowerCase().replace(/[^a-z0-9]+/g, '-');
  const label = word(before) === word(after) ? c => word(c) + '-' + c.commit.slice(0, 7) : word;
  return label(before) + '-to-' + label(after);
}

export function compare(before, after) {
  if (!before || !after) fail('Need two clips. Film the old build and the new build first.');
  if (before.path !== after.path) console.warn('The two clips flew different paths; the halves only roughly line up.');
  const font = defaultFont();
  if (!font) console.warn('No font file found; set SPACE_DRAGON_CLIP_FONT if ffmpeg cannot draw the labels.');
  const out = join(after.folder, `side-by-side-${comparisonName(before, after)}.mp4`);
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
  const seconds = Math.min(before.seconds ?? CLIP_SECONDS, after.seconds ?? CLIP_SECONDS);
  const preview = makePreview(out, out.replace(/\.mp4$/, '.webp'), seconds);
  const side = ({ commit, codeWord, identity }) => ({ commit, codeWord, identity: identity ?? 'historical' });
  const record = { scene: 'dogfight', engine: 'Unity Windows', before: side(before), after: side(after),
    sound: hasAudio(out),
    madeAt: new Date().toISOString(), video: basename(out), videoSha256: sha(out), preview: preview ? basename(preview) : null };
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

// Where the clips are listed for a phone: the GitHub page of docs/reports/clips on lenovo/results.
export const RESULTS_BRANCH = 'lenovo/results';
export const CLIPS_DIR = 'docs/reports/clips';

export function repoSlug(remote) {
  const match = /github\.com[:/]([^/\s]+\/[^/\s]+?)(?:\.git)?\/?$/.exec(remote || '');
  return match ? match[1] : 'paulmalmquist/space_dragon';
}

export const clipsPage = slug => `https://github.com/${slug}/tree/${RESULTS_BRANCH}/${CLIPS_DIR}`;
// GitHub serves an LFS video through /raw/, which a phone browser plays.
export const rawUrl = (slug, folder, file) => `https://github.com/${slug}/raw/${RESULTS_BRANCH}/${CLIPS_DIR}/${folder}/${file}`;

// Pre-stamp comparison receipts only have before/after. Never treat an
// unknown engine or an unfamiliar single-scene capture as a comparison.
// Windows review clips have their own index lines. A trial must never displace
// the default route in the latest-video table.
const reviews = new Map([
  ['earth', ['Dogfight · reflected Earth light', 'Default and Earth lighting']],
  ['travel', ['Dogfight · orbital movement', 'Default and moving ground']],
  ['breakup', ['Dogfight · close breakup', 'Default and thinner sparks']],
  ['night', ['Luke’s Playground · night lighting', 'Default and brighter night']],
  ['countdown', ['The Hum · opening excerpt', 'Countdown only · full take stopped at Day 2']],
  ['story-looks', ['The Hum · night effects', 'Default and preview moonlight, puddle and flames']],
  ['contact', ['The Hum · hand and foot contact', 'Previous motion and new motion']],
  ['family-figures', ['Family figures · motion review', 'Story and Tripo · idle and walk in place']],
  ['street-signs', ['Town Drive · signals and lettering', 'Default and revised signals and signs']],
  ['houses-cars', ['Town Drive · houses and street cars', 'Original and preview models']],
  ['launch', ['Launch Lab', 'Launch and video transition', 'Launch Lab']],
  ['orbit', ['Orbit Lab', 'Flight above Earth', 'Orbit Lab']],
  ['arena', ['Luke’s Arena', 'Arena rehearsal', 'Luke’s Arena']],
  ['relay', ['Relay Run', 'Relay rehearsal', 'Relay Run']],
  ['home', ['First Contact', 'Bedroom to the map', 'First Contact']],
  ['thrust', ['Dogfight · propulsion', 'Boost, braking and fuel exhaustion']],
]);

function captureKind(e) {
  const comparison = e.before || e.after;
  if (comparison && (e.engine === undefined || e.engine === 'Unity Windows') &&
      (e.scene === undefined || e.scene === 'dogfight') && e.video &&
      [e.before, e.after].every(s => /^[a-f0-9]{7,40}$/.test(s?.commit)))
    return 'comparison';
  if (!comparison && /^[a-f0-9]{40}$/.test(e.commit) && /^[A-Z]{3,12}$/.test(e.codeWord)) {
    if (e.scene === 'review' && e.engine === 'Unity Windows' && reviews.has(e.subject) &&
        e.video === 'review.mp4' && [30, 60].includes(e.fps) && Number.isInteger(e.frames) &&
        e.frames > 0 && typeof e.audio === 'boolean' && /^[a-f0-9]{64}$/.test(e.sha256) &&
        Number.isFinite(Date.parse(e.madeAt))) return 'review';
    const photographed = {
      'slot-review': ['traffic.sedan', 'traffic.suv', 'traffic.van', 'dogfight.fighter'],
      // Only the street props that the player has on.
      'street-review': ['street.mailbox', 'street.bin', 'street.pole', 'street.fence', 'garden.fence']
        .filter(slot => e.comparisons?.some(pair => pair?.slot === slot)),
    }[e.scene];
    if (photographed?.length && e.engine === 'Unity Windows' && !e.video &&
        e.comparisons?.length === photographed.length && photographed.every((slot,i) => {
          const pair = e.comparisons[i];
          const name = e.codeWord + '-Unity-Windows-' + e.commit.slice(0,12) + '-' + slot;
          return pair?.slot === slot && pair.original === name+'.v0.png' && pair.candidate === name+'.v1.png';
        })) return 'photos';
    if (e.engine === 'Unity Windows' && !e.scene && e.route === 'Town Drive v001' &&
        e.video === 'town-drive.mp4' && e.frames === 900 && e.fps === 30 && e.framesEach === 90 &&
        Array.isArray(e.excerptStarts) && e.excerptStarts.length === 10 &&
        Number.isInteger(e.sourceFrames) && e.excerptStarts.every(i =>
          Number.isInteger(i) && i >= 0 && i + e.framesEach <= e.sourceFrames) &&
        /^[a-f0-9]{64}$/.test(e.sha256)) return 'teaser';
    if (e.engine === 'Unity Windows' && e.scene === 'playground' && e.video === 'playground.mp4' &&
        e.frames === 1800 && e.fps === 30 && typeof e.audio === 'boolean' && /^[a-f0-9]{64}$/.test(e.sha256)) return 'playground';
    if (e.engine === 'Unity Windows' && e.scene === 'boarding' && e.video === 'boarding.mp4' &&
        e.fps === 60 && Number.isInteger(e.frames) && e.frames > 0 && e.framing?.offScreen === 0 &&
        e.camera?.comparable && e.camera.underTestBound && /^[a-f0-9]{64}$/.test(e.sha256)) return 'boarding';
    if (e.engine === 'Unity Windows' && sceneNames.has(e.scene) && e.video) return 'offline';
    if (e.engine === 'Unity WebGL' && (e.scene === undefined || e.scene === 'first-contact') &&
        e.screenshots?.length && (!e.preview || e.video)) return 'web';
  }
  fail('Unknown or inconsistent scene, engine or recording in ' + e.folder);
}

export function clipIndex(entries, slug) {
  const ordered = [...entries].sort((a, b) => (b.madeAt || '').localeCompare(a.madeAt || ''));
  const kinds = new Map(ordered.map(entry => [entry, captureKind(entry)]));
  const latest = new Map();
  const chapter = e => e.scene === 'first-contact' && e.markers?.[0]?.name === 'title';
  const afternoon = e => e.scene === 'town-drive' && e.markers?.[0]?.name === 'afternoon';
  for (const e of ordered) {
    // Both routes use the same Unity scene. Keep a direct link to the
    // bedroom-to-map trip even when a newer chapter starts at the title.
    const scene = chapter(e) ? 'The Hum' : afternoon(e) ? 'The afternoon' : e.engine === 'Unity WebGL' ? 'First Contact' :
      e.after ? 'Dogfight' : sceneNames.get(e.scene);
    const row = kinds.get(e) === 'review' ? reviews.get(e.subject)[2] :
      scene ?? { boarding: 'Boarding', playground: 'Luke’s Playground' }[kinds.get(e)];
    if (!row || latest.has(row) || !e.video) continue;
    const build = e.after || e;
    const engine = e.engine === 'Unity WebGL' ? 'WebGL' : 'Windows';
    const file = engine === 'WebGL' && e.preview ? e.preview : e.video;
    const label = [engine, build.codeWord, build.commit.slice(0, 7), e.fps === 60 ? '60 fps' : ''].filter(Boolean);
    latest.set(row, `[${label.join(' · ')}](${rawUrl(slug, e.folder, file)})`);
  }
  const scenes = [...sceneNames.values(), 'Relay Run', 'Luke’s Playground', 'Luke’s Arena', 'Launch Lab', 'Orbit Lab'];
  if (latest.has('Boarding')) scenes.splice(scenes.indexOf('Dogfight') + 1, 0, 'Boarding');
  if (latest.has('The Hum')) scenes.splice(1, 0, 'The Hum');
  if (latest.has('The afternoon')) scenes.splice(scenes.indexOf('Town Drive') + 1, 0, 'The afternoon');
  const rows = ordered.map(e => {
    const kind = kinds.get(e);
    if (kind === 'review') {
      const [title, description] = reviews.get(e.subject);
      return [
        '## ' + title + ' · ' + e.codeWord + ' · Unity Windows · ' + e.madeAt.slice(0, 10), '',
        '**[' + description + '](' + rawUrl(slug, e.folder, e.video) + ')**', '',
        (e.frames / e.fps).toFixed(1) + ' seconds · ' + e.fps + ' fps · ' + (e.audio ? 'game audio' : 'silent') +
          ' · [' + e.commit.slice(0, 12) + '](https://github.com/' + slug + '/commit/' + e.commit + ')', '',
      ].join('\n');
    }
    if (kind === 'photos') {
      const label = [e.codeWord, e.engine, e.commit.slice(0,12)].join(' · ');
      const street = e.scene === 'street-review';
      return [
        (street ? '## Town Drive street props · ' : '## Town Drive and Dogfight · ') + label, '',
        'Same player and camera for both versions. ' +
          (street ? 'These candidates are on in normal play.' : 'Candidates remain off in normal play.'), '',
        (street ? '| Prop' : '| Vehicle') + ' | Original | Candidate |', '| --- | --- | --- |',
        ...e.comparisons.map(({slot,original,candidate}) =>
          '| '+slot+' | !['+label+' · original]('+e.folder+'/'+original+') | !['+label+' · candidate]('+e.folder+'/'+candidate+') |'),
        '', 'Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · ' +
          '[Game assets and credits](https://github.com/'+slug+'/tree/'+e.commit+'/unity/SpaceDragon/Assets/SpaceDragon)', '',
      ].join('\n');
    }
    if (kind === 'boarding') {
      const report = e.report ?? '2026-12-27-boarding';
      if (!/^\d{4}-\d\d-\d\d-[a-z0-9-]+$/.test(report)) fail('Invalid boarding report in ' + e.folder);
      const pair = e.comparison;
      if (pair && (pair.video !== 'side-by-side.mp4' || !/^[a-f0-9]{64}$/.test(pair.sha256)))
        fail('Invalid boarding comparison in ' + e.folder);
      return [
        '## Boarding · ' + e.codeWord + ' · Unity Windows · ' + e.madeAt.slice(0, 10), '',
        '**[Watch the dismantle and mid-flight recall](' + rawUrl(slug, e.folder, e.video) + ')**', '',
        ...(pair ? ['[' + (pair.subject === 'suit' ? 'Compare the capsule and suit' : 'Compare both returns side by side') + '](' + rawUrl(slug, e.folder, pair.video) + ')', ''] : []),
        (e.frames / 60).toFixed(1) + ' seconds · 60 fps · [' + e.commit.slice(0, 12) +
          '](https://github.com/' + slug + '/commit/' + e.commit + ') · [Timing and credits](../' + report + '/README.md)', '',
      ].join('\n');
    }
    // Older Town previews have no timestamp or scene. Keep them in the archive
    // without letting an excerpt replace a full trip in the latest-video list.
    if (kind === 'teaser') {
      return [
        '## Town Drive highlights · ' + e.codeWord + ' · Unity Windows', '',
        '[Home, the garden centre and back in 30 seconds](' + rawUrl(slug, e.folder, e.video) + ')', '',
        '10 excerpts · 30 fps · [' + e.commit.slice(0, 12) + '](https://github.com/' + slug + '/commit/' + e.commit +
          ') · Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)', '',
      ].join('\n');
    }
    if (kind === 'playground') {
      const pair = e.comparison;
      if (pair && (pair.video !== 'side-by-side.mp4' || !/^[a-f0-9]{64}$/.test(pair.sha256)))
        fail('Invalid Playground comparison in ' + e.folder);
      return [
        '## Luke’s Playground · ' + e.codeWord + ' · Unity Windows · ' + e.madeAt.slice(0, 10), '',
        '**[Watch the kerb crossing and two swings](' + rawUrl(slug, e.folder, e.video) + ')**', '',
        ...(pair ? ['[Compare the original and new arm swing](' + rawUrl(slug, e.folder, pair.video) + ')', ''] : []),
        '1 minute · 30 fps · ' + (e.audio ? 'game audio' : 'silent') + ' · [' + e.commit.slice(0, 12) +
          '](https://github.com/' + slug + '/commit/' + e.commit + ')', '',
      ].join('\n');
    }
    if (kind === 'offline') {
      const source = `https://github.com/${slug}/blob/${e.commit}/unity/SpaceDragon`;
      const assets = source + '/Assets/SpaceDragon';
      const map = 'Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)';
      const dragon = '[Free Dragon Character 3D by Oscar Creativo](https://sketchfab.com/3d-models/free-dragon-character-3d-by-oscar-creativo-443971c0f42a49e5bedc0bfe2b544407) · modified for Space Dragon · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)';
      const commit = `[${e.commit.slice(0, 12)}](https://github.com/${slug}/commit/${e.commit})`;
      return [
        `## ${chapter(e) ? 'The Hum to Day 2' : afternoon(e) ? 'The afternoon' : sceneNames.get(e.scene)} · ${e.codeWord} · Unity Windows · ${e.madeAt.slice(0, 10)}`, '',
        `**[Watch at 60 fps with recorded game sound](${rawUrl(slug, e.folder, e.video)})**`, '',
        ...(e.pair ? [
          `[Compare ${e.pair.subject} side by side at 30 fps](${rawUrl(slug, e.folder, e.pair.video)}) · ` +
          `[Original setting at 60 fps](${rawUrl(slug, e.folder, e.pair.control)})`, '',
        ] : []),
        `${Math.floor(e.frames / 3600)}m ${Math.floor(e.frames / 60) % 60}s · ${e.width} × ${e.height} · ${e.frames.toLocaleString('en-US')} frames · Unity ${e.unityVersion} · ${commit}`, '',
        ...(chapter(e) ? [
          'Selected moments from the title, all five suits, the map, seven rings, bedtime and the next morning.', '',
          dragon, '',
          `${map} · [Chapter credits and licenses](${source}/StoryData/NOTICE.md)`, '',
        ] : []),
        ...(e.scene === 'town-drive' ? [
          afternoon(e) ? 'Two errands, two fictional school pickups and three buckles. The first leg is driven in full, with a cut in the recording. Later legs use the player shortcut.' :
            'The cabin view shows the NEBULA steering spring. Three stretches of open road are omitted.', '',
          `${map} · [Microsoft Rocketbox](${assets}/TownDrive/Imported/Sources~/pedestrians/LICENSE-Microsoft-Rocketbox.txt) · [Poly Haven](${assets}/TownDrive/Art/v002/LICENSE.txt)`, '',
        ] : []),
        ...(e.scene === 'dogfight' ? [
          dragon, '',
          `[Earth imagery](${assets}/Dogfight/Imported/PlanetSatellite-v001/planet-satellite-v001-NOTICE.txt) · NASA Earth Observatory, NASA Goddard Space Flight Center, Reto Stockli and GEBCO`, '',
          `[Edited flight recordings and licenses](${assets}/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md) · Work With Sounds / Torsten Nilsson, Flixberry Entertainment, Tsorthan Grove and 0new4y`, '',
        ] : []),
        ...(e.sheet ? [`![${e.codeWord} · Unity Windows · ${e.commit.slice(0, 12)} · gameplay](${e.folder}/${e.sheet})`, ''] : []),
      ].join('\n');
    }
    if (kind === 'web') {
      const label = `${e.codeWord} · Unity WebGL`;
      const hum = e.route === 'The Hum';
      const views = hum ? Object.values(humViews) : ['Home', 'Arrival camera', 'Close camera', 'Pod scan', 'Map linked'];
      const video = e.video ? `[Pod to map · silent video](${rawUrl(slug, e.folder, e.video)}) · ` : '';
      return [
        `## First Contact · ${hum ? 'The Hum · ' : ''}${label} · ${e.madeAt.slice(0, 10)}`, '',
        ...(!e.video ? ['**Screenshots only**', ''] : []),
        ...(e.preview ? [`**[Watch the short clip](${rawUrl(slug, e.folder, e.preview)})** · Same frames at 12 fps. The original below shows the speed of software rendering.`, ''] : []),
        `${video}Unity ${e.unityVersion} · [${e.commit.slice(0, 12)}](https://github.com/${slug}/commit/${e.commit})`, '',
        `![${label} · ${views.at(-1)}](${e.folder}/${e.screenshots.at(-1)})`, '',
        e.screenshots.map((file, i) => `[${views[i]}](${e.folder}/${file})`).join(' · '), '',
        ...(e.comparisons?.length ? [
          '### Furniture in the same build', '', '| Original | Candidate |', '| --- | --- |',
          ...e.comparisons.map(({ slot, original, candidate }) =>
            `| ![${label} · ${slot} · original](${e.folder}/${original}) | ![${label} · ${slot} · candidate](${e.folder}/${candidate}) |`),
          '',
        ] : []),
      ].join('\n');
    }
    const word = c => c.codeWord || c.commit.slice(0, 7);
    const title = `## Dogfight · ${word(e.before)} to ${word(e.after)} · Unity Windows · ${(e.madeAt || '').slice(0, 10)}`;
    const source = c => c.commit.slice(0, 7) + (c.identity === 'player' ? '' : c.identity === 'manual' ? ' (manual revision)' : ' (historical label)');
    const line = `[Full video${e.sound ? ' with sound' : ''}](${rawUrl(slug, e.folder, e.video)}) · Left ${source(e.before)} · Right ${source(e.after)}`;
    return [title, '', ...(e.preview ? [`![${word(e.before)} on the left, ${word(e.after)} on the right](${e.folder}/${e.preview})`, ''] : []), line, ''].join('\n');
  });
  return ['# Space Dragon gameplay clips and screenshots', '',
    'Unity recordings only. Three.js Dogfight and the Babylon.js labs are separate browser references.', '',
    '| Scene | Latest Unity video here |', '| --- | --- |',
    ...scenes.map(scene => `| ${scene} | ${latest.get(scene) || 'No Unity video here'} |`), '',
    ...(latest.has('The Hum') ? [
      'First Contact follows the bedroom route to the pod and map. The Hum opens in the living room and continues through the rings, bedtime and Day 2.', '',
    ] : []),
    'These are scripted captures. Match the scene, engine and revision before comparing builds. Playback speed does not measure frame time.', '',
    'All captures below are ordered by recording time (UTC). A newer screenshot does not replace an older video.', '',
    ...(rows.length ? rows : ['No clips yet.', ''])].join('\n');
}

function resultsWorktree(results) {
  const target = resolve(results);
  if (!existsSync(join(target, '.git'))) fail('Give the lenovo/results worktree, for example ..\\sd-results.');
  let branch = 'a detached commit';
  try { branch = execFileSync('git', ['symbolic-ref', '--short', 'HEAD'], { cwd: target, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim(); } catch { }
  if (branch !== RESULTS_BRANCH) fail(target + ' is on ' + branch + ', not ' + RESULTS_BRANCH + '.');
  const slug = repoSlug(execFileSync('git', ['remote', 'get-url', 'origin'], { cwd: target, encoding: 'utf8' }).trim());
  return { target, slug };
}

function refreshIndex(target, slug) {
  const root = join(target, CLIPS_DIR);
  const entries = [];
  for (const folder of readdirSync(root)) {
    for (const record of ['side-by-side.json', 'first-contact.json', 'offline.json', 'slot-review.json', 'street-review.json', 'playground.json', 'boarding.json', 'town-teaser.json', 'review.json']) {
      const file = join(root, folder, record);
      if (existsSync(file)) entries.push({ ...load(file), folder });
    }
  }
  writeFileSync(join(root, 'README.md'), clipIndex(entries, slug));
}

export function checkPlaygroundRun(run, pictureHash) {
  const has = term => run.events.some(line => line.includes(term));
  if (!run.complete || !run.fixedStep || !run.recording || run.pictureFps !== FPS || run.pictures < 60 * FPS ||
      !has('[Phase0Luke] PG-03 smoothing=on') || !has('[Phase0Luke] failures=0 ') || has('FAIL') ||
      !has('PASS north across raised step') || !has('PASS south across raised step') ||
      !has('PASS south oak to far palm and land') || !has('PASS tether grip gap') ||
      !has('[P0] SEGMENT dock') || !has('[P0] DONE')) fail('Incomplete Playground motion review.');
  // A hidden Unity window can log a complete route but return a blank framebuffer.
  // Sample movement through the kerb, launch and both swings before encoding.
  if (new Set([210, 300, 390, 450, 510].map(frame => pictureHash(frame))).size < 3)
    fail('Frozen Playground frames. Record with the player window visible.');
}

function publishPlayground(results, playerDir, capture) {
  const { target, slug } = resultsWorktree(results);
  const build = readStamp(playerDir);
  const receipt = load(join(playerDir, 'build-receipt.json'));
  if (!/^[a-f0-9]{40}$/.test(build?.commit) || !/^[A-Z]{3,12}$/.test(build?.codeWord) ||
      receipt.target !== 'StandaloneWindows64' || receipt.result !== 'Succeeded' ||
      !receipt.scene.endsWith('/LukePlayground.unity')) fail('Expected the stamped Windows Playground build.');
  verifyLoggedBuild(build, readFileSync(join(capture, 'player.log'), 'utf8'));
  const run = load(join(capture, 'run.json'));
  checkPlaygroundRun(run, frame => sha(join(capture, String(frame).padStart(6, '0') + '.jpg')));
  const mix = resolve(capture, 'mix.f32le');
  const audio = existsSync(mix) && statSync(mix).size > 0;
  if (audio && (!(run.channels > 0 && run.rate > 0) || statSync(mix).size < 60 * run.rate * run.channels * 4))
    fail('Incomplete Playground soundtrack.');
  const madeAt = statSync(join(capture, 'run.json')).mtime.toISOString();
  const name = madeAt.slice(0, 10) + '-playground-' + build.commit.slice(0, 12);
  const dir = join(target, CLIPS_DIR, name);
  const video = 'playground.mp4';
  const out = resolve(capture, video);
  if (existsSync(dir)) fail('Already published: ' + dir);
  execFileSync(ffmpeg(), encodeArgs({ start: 0, seconds: 60, audio: audio && mix,
    rate: run.rate, channels: run.channels, out }), { cwd: capture, windowsHide: true });
  const { streams } = JSON.parse(execFileSync(ffprobe(), ['-v', 'error', '-count_frames', '-show_streams', '-of', 'json', out]));
  const v = streams.find(s => s.codec_type === 'video');
  if (v?.codec_name !== 'h264' || v.avg_frame_rate !== '30/1' || +v.nb_read_frames !== 1800 ||
      audio !== streams.some(s => s.codec_name === 'aac' && Math.abs(+s.duration - 60) < .05))
    fail('Check the encoded Playground minute.');
  const entry = { ...build, madeAt, engine: 'Unity Windows', scene: 'playground', video, audio,
    frames: 1800, fps: FPS, sha256: sha(out), guid: run.guid, unityVersion: receipt.unityVersion };
  mkdirSync(dir);
  copyFileSync(out, join(dir, video));
  if (sha(join(dir, video)) !== entry.sha256) fail('Playground movie copy changed.');
  save(join(dir, 'playground.json'), entry);
  refreshIndex(target, slug);
  console.log(rawUrl(slug, name, video));
}

export function comparisonWindow(old, current) {
  const { entry: a, take } = old, b = current.entry;
  const hands = take.comparison === 'hands';
  const route = hands ? 'the-hum' : 'town-drive';
  const scene = hands ? 'first-contact' : 'town-drive';
  if ((!hands && take.comparison !== 'street') || current.take.comparison ||
      take.route !== route || current.take.route !== route ||
      !/^[a-f0-9]{64}$/.test(take.playerSha256) || take.playerSha256 !== current.take.playerSha256 ||
      a.commit !== b.commit || a.codeWord !== b.codeWord || a.width !== b.width || a.height !== b.height ||
      [old, current].some(x => x.entry.scene !== scene || x.entry.commit !== x.take.build.commit ||
        x.entry.codeWord !== x.take.build.codeWord || x.entry.markers[0].name !== (hands ? 'title' : 'hall')))
    fail('Expected old and current takes of the same route and player.');
  const marker = hands ? 'opening-room' : 'street';
  const seconds = hands ? 16 : 30;
  const starts = [a, b].map(e => {
    const frame = e.markers.find(m => m.name === marker)?.frame;
    if (!Number.isInteger(frame) || frame < 0 || frame + seconds * 60 > e.frames ||
        (hands && !(e.markers.find(m => m.name === 'tower-built')?.frame >= frame + seconds * 60)))
      fail('Missing or shortened ' + marker + ' sequence.');
    return frame;
  });
  return { subject: hands ? 'the countdown' : 'the street props', marker, starts, seconds };
}

function pairLocal(results, control, capture) {
  const { target, slug } = resultsWorktree(results);
  const read = folder => {
    const take = load(join(folder, 'local-take.json'));
    return { take, ...offlineCapture(resolve(folder), take.build.commit) };
  };
  const old = read(control), current = read(capture);
  const window = comparisonWindow(old, current);
  const dir = join(target, CLIPS_DIR, current.name);
  const record = join(dir, 'offline.json');
  const published = load(record);
  if (published.video !== current.entry.video || published.pair) fail('Publish the current take once first.');
  verifyMovieHash(join(dir, published.video), current.entry);
  const key = old.take.comparison;
  const pair = { ...window, video: key + '-comparison.mp4', control: key + '-original.mp4' };
  const temp = mkdtempSync(join(resolve(control), 'pair-'));
  const out = join(temp, pair.video);
  const beforeLabel = join(temp, 'before.txt'), afterLabel = join(temp, 'after.txt');
  const stamp = published.codeWord + ' · ' + published.commit.slice(0, 7);
  writeFileSync(beforeLabel, 'Original · ' + stamp);
  writeFileSync(afterLabel, (key === 'hands' ? 'Calmer hands' : 'New street props') + ' · ' + stamp);
  const args = sideBySideArgs({ before: old.file, after: current.file, beforeLabel, afterLabel,
    font: defaultFont(), seconds: window.seconds, out });
  const offsets = window.starts.map(f => (f / 60).toFixed(8));
  execFileSync(ffmpeg(), args.flatMap(arg => arg === '-i' ? ['-ss', offsets.shift(), arg] : [arg]), { windowsHide: true });
  const streams = JSON.parse(execFileSync(ffprobe(), ['-v', 'error', '-count_frames', '-show_streams', '-of', 'json', out])).streams;
  if (!streams.some(s => s.codec_name === 'h264' && +s.nb_read_frames === window.seconds * FPS) ||
      !streams.some(s => s.codec_name === 'aac' && Math.abs(+s.duration - window.seconds) < .05))
    fail('The side by side did not keep a full picture and sound interval.');
  for (const [source, file, hash] of [[out, pair.video, sha(out)], [old.file, pair.control, old.entry.sha256[old.entry.video]]]) {
    const dest = join(dir, file);
    if (!existsSync(dest)) copyFileSync(source, dest);
    if (sha(dest) !== hash) fail('Check the comparison file ' + file);
    published.sha256[file] = hash;
  }
  published.pair = pair;
  save(record, published);
  refreshIndex(target, slug);
  console.log(rawUrl(slug, current.name, pair.video));
}

export function publishOffline(results, capture, expectedCommit, selection) {
  const local = join(capture, 'local-take.json');
  if (existsSync(local) && load(local).comparison) fail('Use pair-local for the original setting.');
  const { target, slug } = resultsWorktree(results);
  const { name, entry, file } = offlineCapture(resolve(capture), expectedCommit);
  const dir = join(target, CLIPS_DIR, name);
  if (existsSync(dir)) fail('Already published: ' + dir);
  mkdirSync(dirname(dir), { recursive: true });
  mkdirSync(dir);
  try {
    const out = join(dir, entry.video);
    copyFileSync(file, out);
    verifyMovieHash(out, entry);
    if (selection !== undefined) {
      // Always decode the reviewed frames from the verified movie itself.
      const frames = selection.split(',').map(Number);
      if (frames.length !== 24 || frames.some((n, i) =>
        !Number.isInteger(n) || n < 0 || n >= entry.frames || (i && n <= frames[i - 1])))
        fail('Select 24 increasing frame numbers from the verified film.');
      const select = frames.map(n => `eq(n,${n})`).join('+');
      entry.sheet = entry.video.replace(/\.mp4$/, '-contact-sheet.jpg');
      entry.sheetFrames = frames;
      const jpg = join(dir, entry.sheet);
      execFileSync(ffmpeg(), ['-nostdin', '-n', '-v', 'error', '-i', out, '-vf',
        `select='${select}',scale=320:180,tile=4x6`, '-frames:v', '1', '-q:v', '2', jpg], { windowsHide: true });
      entry.sha256[entry.sheet] = sha(jpg);
    }
    save(join(dir, 'offline.json'), entry);
    refreshIndex(target, slug);
  } catch (error) {
    rmSync(dir, { recursive: true, force: true });
    throw error;
  }
  const url = rawUrl(slug, name, entry.video);
  console.log('Prepared', dir, 'and the clips README on', RESULTS_BRANCH);
  console.log('Phone page:', clipsPage(slug));
  console.log('This clip:', url);
  return { dir, name, page: clipsPage(slug), url };
}

export function publishWeb(results, capture, expectedCommit) {
  const { target, slug } = resultsWorktree(results);
  const { name, entry, files } = webCapture(resolve(capture), expectedCommit);
  const dir = join(target, CLIPS_DIR, name);
  if (existsSync(dir)) fail('Already published: ' + dir);
  mkdirSync(dirname(dir), { recursive: true });
  mkdirSync(dir);
  for (const [file, bytes] of files) writeFileSync(join(dir, file), bytes);
  save(join(dir, 'first-contact.json'), entry);
  refreshIndex(target, slug);
  console.log('Prepared', dir, 'and the clips README on', RESULTS_BRANCH);
  console.log('Phone page:', clipsPage(slug));
  return { dir, name, page: clipsPage(slug), url: rawUrl(slug, name, entry.video ?? entry.screenshots.at(-1)) };
}

export function publish(results, record = null) {
  const { target, slug } = resultsWorktree(results);
  let source = record;
  if (!source) {
    const newest = listClips().find(c => existsSync(join(c.folder, 'side-by-side.json')));
    if (!newest) fail('No side by side yet. Run compare first.');
    source = { ...load(join(newest.folder, 'side-by-side.json')), folder: newest.folder };
  }
  if (captureKind(source) !== 'comparison') fail('Expected a Windows Dogfight comparison.');
  const name = `${(source.madeAt || new Date().toISOString()).slice(0, 10)}-${comparisonName(source.before, source.after)}`;
  const dir = join(target, CLIPS_DIR, name);
  if (existsSync(join(dir, 'side-by-side.mp4'))) fail('Already published: ' + dir);
  mkdirSync(dir, { recursive: true });
  copyFileSync(join(source.folder, source.video), join(dir, 'side-by-side.mp4'));
  const hasPreview = source.preview && existsSync(join(source.folder, source.preview));
  if (hasPreview) copyFileSync(join(source.folder, source.preview), join(dir, 'preview.webp'));
  const entry = { scene: 'dogfight', engine: 'Unity Windows', before: source.before, after: source.after, madeAt: source.madeAt, video: 'side-by-side.mp4', videoSha256: source.videoSha256, sound: source.sound,
    preview: hasPreview ? 'preview.webp' : null };
  save(join(dir, 'side-by-side.json'), entry);
  refreshIndex(target, slug);
  console.log('Published into', dir);
  console.log('Commit and push', CLIPS_DIR + '/' + name, 'and', CLIPS_DIR + '/README.md', 'on', RESULTS_BRANCH + '.');
  console.log('Phone page:', clipsPage(slug));
  console.log('This clip:', rawUrl(slug, name, 'side-by-side.mp4'));
  return { dir, name, page: clipsPage(slug), url: rawUrl(slug, name, 'side-by-side.mp4') };
}

const folderClip = folder => ({ ...load(join(resolve(folder), 'clip.json')), folder: resolve(folder) });

async function main([command, ...rest]) {
  if (command === 'pair-local') {
    if (rest.length !== 3) fail('Use pair-local <lenovo/results worktree> <old take> <published take source>.');
    return pairLocal(...rest);
  }
  if (command === 'publish-playground') {
    if (rest.length !== 3) fail('Use publish-playground <lenovo/results worktree> <player directory> <capture folder>.');
    return publishPlayground(...rest);
  }
  if (command === 'index') {
    if (rest.length !== 1) fail('Use index <lenovo/results worktree>.');
    const { target, slug } = resultsWorktree(rest[0]);
    return refreshIndex(target, slug);
  }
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
  if (command === 'publish') {
    if (!rest[0]) fail('Give the lenovo/results worktree folder.');
    return publish(rest[0]);
  }
  if (command === 'publish-web') {
    if (rest.length !== 2) fail('Use publish-web <lenovo/results worktree> <capture folder>.');
    return publishWeb(rest[0], rest[1], process.env.SPACE_DRAGON_WEB_COMMIT);
  }
  if (command === 'verify-offline') {
    if (rest.length < 1 || rest.length > 2) fail('Use verify-offline <capture folder> [full commit].');
    const { entry } = offlineCapture(resolve(rest[0]), rest[1]);
    console.log('Verified', entry.video, entry.frames, 'frames at 60 fps with recorded game sound.');
    return;
  }
  if (command === 'publish-offline') {
    if (rest.length < 2 || rest.length > 4) fail('Use publish-offline <lenovo/results worktree> <capture folder> [full commit] [24 comma-separated frame numbers].');
    return publishOffline(...rest);
  }
  fail('Use film, compare, both, list, publish, publish-web, verify-offline or publish-offline.');
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main(process.argv.slice(2)).catch(error => { console.error(error.message); process.exit(1); });
}
