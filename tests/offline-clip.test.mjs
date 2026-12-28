// Generated signals and disposable worktree fixtures only. No player or remote required.
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import assert from 'node:assert/strict';
import test from 'node:test';
import { publish, publishOffline, clipIndex } from '../tools/clip/clip.mjs';
import { offlineEntry, checkTimeline, verifyMovie } from '../tools/clip/offline-capture.mjs';

const routes = {
  'first-contact': 'bedroom downstairs opening-room tower-built pod-arrived yard suit-paul suit-maria suit-luke suit-luna pod-open suit-lyla scan-tail scan-wing scan-legs map-revealed map-complete',
  'town-drive': 'hall front-door boarding spring-steering street stop-sign leg-one leg-two store nursery pickup walk-back reboarding returned',
  'dogfight': 'flight first-roll first-shot first-hit recorded-loops recorded-roll recorded-brake wave-two loss final-wave victory restart',
};
const commit = 'abcdef12'.repeat(5);
const fixture = (scene = 'first-contact') => ({
  result: 'PASS', engine: 'Unity Windows', platform: 'WindowsPlayer', unityVersion: '6000.6.7f1', scene,
  build: { codeWord: 'EMBER', commit }, madeAt: '2026-12-29T12:34:56.789Z', fps: 60, width: 640, height: 360, frames: 7200,
  markers: routes[scene].split(' ').map((name, frame) => ({ name, frame })),
  audio: { source: 'Unity AudioRenderer', sampleRate: 48000, channels: 2, samples: 7200 * 800 },
  sha256: { 'movie.mp4': '0'.repeat(64) },
});

test('afternoon movies require both errands, both pickups and exactly three clicks', () => {
  const markerNames = 'afternoon hall front-door boarding street stop-sign spring-steering groceries soil girls click-1 click-2 boy click-3 home';
  const take = fixture('town-drive');
  take.markers = markerNames.split(' ').map((name, frame) => ({ name, frame }));
  assert.match(offlineEntry(take).video, /-town-afternoon-60fps/);
  assert.notEqual(offlineEntry(take).video, offlineEntry(fixture('town-drive')).video);
  for (const cut of take.markers)
    assert.throws(() => offlineEntry({ ...take, markers: take.markers.filter(m => m !== cut) }));
  assert.throws(() => offlineEntry({ ...take, markers: [...take.markers, { name: 'click-3', frame: 23 }] }));
});

test('offline receipt pins player identity, film length and stereo sample clock', () => {
  const report = fixture();
  assert.equal(offlineEntry(report, commit).video, 'EMBER-Unity-Windows-abcdef12abcd-first-contact-60fps.mp4');
  assert.throws(() => offlineEntry(report, 'c'.repeat(40)), /revision differs/);
  for (const bad of [{ result: 'FAIL' }, { engine: 'Unity WebGL' }, { platform: 'WebGLPlayer' },
    { scene: 'other' }, { build: { codeWord: '../folder', commit } }, { madeAt: 'today' }, { fps: 30 },
    { frames: 7199 }, { frames: 10801 }, { width: 320, height: 180 }, { height: 361 },
    { audio: { ...report.audio, source: 'microphone' } }, { audio: { ...report.audio, samples: report.audio.samples - 1 } },
    { sha256: {} }]) assert.throws(() => offlineEntry({ ...report, ...bad }));
  report.audio.source = 'Unity StoryVoice';
  assert.equal(offlineEntry(report).audio.source, 'Unity StoryVoice');
  assert.throws(() => offlineEntry({ ...fixture('town-drive'), audio: report.audio }), /game mix/);
  report.audio.source = 'Unity GameVoices';
  for (const scene of ['town-drive', 'dogfight']) {
    const take = fixture(scene);
    assert.equal(offlineEntry(take).audio.source, 'Unity AudioRenderer');
    take.audio.source = 'Unity GameVoices';
    assert.deepEqual(offlineEntry(take).audio, take.audio);
    for (const bad of [{ source: 'Unity StoryVoice' }, { source: 'microphone' }, { sampleRate: 44100 },
      { channels: 1 }, { samples: take.audio.samples - 1 }])
      assert.throws(() => offlineEntry({ ...take, audio: { ...take.audio, ...bad } }), /game mix/);
  }
  assert.throws(() => offlineEntry(report), /game mix/);
});

test('the three routes require their real beats in order, including bedroom and back home', () => {
  for (const scene of Object.keys(routes)) {
    const report = fixture(scene);
    assert.deepEqual(offlineEntry(report).markers, report.markers);
    for (const marker of report.markers.filter(m => m.name !== 'loss'))
      assert.throws(() => offlineEntry({ ...report, markers: report.markers.filter(m => m !== marker) }));
    const last = report.markers.at(-1);
    last.frame = report.frames + 1;
    assert.throws(() => offlineEntry(report), /markers/);
    last.frame = 0;
    assert.throws(() => offlineEntry(report), /order/);
  }
  const report = fixture('dogfight');
  report.markers[3].frame = report.markers[2].frame;
  assert.doesNotThrow(() => offlineEntry(report));
  [report.markers[2], report.markers[3]] = [report.markers[3], report.markers[2]];
  assert.throws(() => offlineEntry(report), /first-hit/);
});

test('The Hum requires a whole title-to-morning loop while preserving the ORBIT diagnostic', () => {
  const report = fixture();
  const names = ['title', ...routes['first-contact'].split(' ').slice(2), 'takeoff',
    'ring-1', 'ring-2', 'ring-3', 'ring-4', 'ring-5', 'ring-6', 'ring-7', 'landed',
    'town-selected', 'goodnight', 'next-chapter', 'day-2'];
  report.markers = names.map((name, frame) => ({ name, frame }));
  const entry = offlineEntry(report, commit);
  assert.match(entry.video, /-the-hum-60fps/);
  assert.throws(() => offlineEntry({ ...report, audio: { ...report.audio, source: 'Unity GameVoices' } }), /game mix/);
  for (const marker of report.markers)
    assert.throws(() => offlineEntry({ ...report, markers: report.markers.filter(m => m !== marker) }));
  report.markers.at(-1).frame = report.frames;
  assert.throws(() => offlineEntry(report), /markers/);
  const index = clipIndex([entry, offlineEntry(fixture('dogfight')), offlineEntry(fixture('town-drive'))], 'example/game');
  assert.match(index, /The Hum to Day 2 · EMBER · Unity Windows/);
  assert.match(index, /The Hum \| \[Windows · EMBER/);
  const both = clipIndex([entry, { ...offlineEntry(fixture()), codeWord:'ORBIT' }], 'example/game').split('## ')[0];
  assert.match(both, /First Contact \| \[Windows · ORBIT .*first-contact-60fps\.mp4/);
  assert.match(both, /The Hum \| \[Windows · EMBER .*the-hum-60fps\.mp4/);
  assert.equal(index.match(/Oscar Creativo/g).length, 2);
  assert.equal(index.match(/OpenStreetMap contributors/g).length, 2);
  assert.ok(index.includes('/blob/' + commit + '/unity/SpaceDragon/StoryData/NOTICE.md'));
  assert.match(index, /NASA Earth Observatory/);
  assert.match(index, /LICENSE-Microsoft-Rocketbox.txt/);
  assert.ok(index.includes('/blob/' + commit + '/unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/AudioOpen/AUDIO_CREDITS.md'));
  assert.match(index, /NEBULA steering/);
});

test('packet timestamps catch uneven frame spacing and audio gaps despite unchanged average rates', () => {
  const video = { index: 0, codec_type: 'video', codec_name: 'h264', pix_fmt: 'yuv420p', width: 640, height: 360,
    time_base: '1/600', avg_frame_rate: '60/1', start_pts: 0, duration_ts: 30, nb_frames: '3' };
  const audio = { index: 1, codec_type: 'audio', codec_name: 'aac', channels: 2, sample_rate: '48000',
    time_base: '1/48000', start_pts: 0, duration_ts: 2400 };
  const packets = [
    ...[0, 20, 10].map(pts => ({ stream_index: 0, pts, duration: 10 })),
    ...[0, 1024, 2048].map(pts => ({ stream_index: 1, pts, duration: Math.min(1024, 2400 - pts) })),
  ];
  const probe = { streams: [video, audio], packets };
  const entry = { frames: 3, width: 640, height: 360, audio: { samples: 2400 } };
  assert.doesNotThrow(() => checkTimeline(probe, entry));
  assert.throws(() => checkTimeline({ ...probe, streams: [video, audio, audio] }, entry), /stereo/);
  assert.throws(() => checkTimeline({ ...probe, packets: packets.slice(1) }, entry), /frame count/);
  packets[2].pts++;
  assert.throws(() => checkTimeline(probe, entry), /uninterrupted/);
  packets[2].pts--;
  packets[4].pts++;
  assert.throws(() => checkTimeline(probe, entry), /drift/);
});

function scratch(t) {
  const dir = mkdtempSync(join(tmpdir(), 'offline-clip-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  return dir;
}

const media = [process.env.FFMPEG_PATH || 'ffmpeg', process.env.FFPROBE_PATH || 'ffprobe'];
const skip = !media.every(binary => {
  try { execFileSync(binary, ['-version'], { stdio: 'ignore' }); return true; } catch { return false; }
});
function generate(path, seconds, { frozen = false, silent = false } = {}) {
  const picture = 'color=c=navy:s=640x360:r=60:d=' + seconds +
    ",drawbox=x=30:y=20:w=120:h=60:c=white:t=fill" + (frozen ? '' : ":enable='lt(mod(t,2),1)'");
  const sound = (silent ? 'anullsrc=r=48000:cl=stereo:d=' : 'sine=f=440:r=48000:d=') + seconds;
  execFileSync(media[0], ['-nostdin', '-v', 'error', '-f', 'lavfi', '-i', picture, '-f', 'lavfi', '-i', sound,
    '-c:v', 'libx264', '-threads', '2', '-preset', 'ultrafast', '-bf', '2', '-pix_fmt', 'yuv420p', '-c:a', 'aac',
    '-ac', '2', '-ar', '48000', '-movie_timescale', '48000', '-movflags', '+faststart', path]);
}

test('decode rejects a frozen picture or a silent AAC track', { skip }, t => {
  const root = scratch(t);
  const entry = { frames: 240, width: 640, height: 360, audio: { samples: 192000 } };
  for (const flag of ['silent', 'frozen']) {
    const file = join(root, flag + '.mp4');
    generate(file, 4, { [flag]: true });
    assert.throws(() => verifyMovie(file, entry), new RegExp(flag));
  }
});

test('a full two-minute fixture is indexed alongside older WebGL and Windows captures', { skip }, t => {
  const root = scratch(t);
  const results = join(root, 'fixture');
  const clips = join(results, 'docs/reports/clips');
  const old = join(clips, 'previous');
  const report = fixture();
  const movie = join(root, 'movie.mp4');
  const save = () => writeFileSync(join(root, 'report.json'), JSON.stringify(report));
  generate(movie, 120);
  report.private = report.audio.private = report.markers[0].private = 'local only';
  save();
  assert.throws(() => publishOffline(results, root), /worktree/);
  // Local Git metadata for the existing worktree guard. No checkout or remote operation.
  for (const name of ['refs', 'objects']) mkdirSync(join(results, '.git', name), { recursive: true });
  writeFileSync(join(results, '.git/HEAD'), 'ref: refs/heads/lenovo/results\n');
  writeFileSync(join(results, '.git/config'), '[remote "origin"]\n url = https://github.com/example/game.git\n');
  assert.throws(() => publishOffline(results, root), /hash/);
  assert.ok(!existsSync(clips));
  report.sha256['movie.mp4'] = createHash('sha256').update(readFileSync(movie)).digest('hex');
  save();
  mkdirSync(old, { recursive: true });
  writeFileSync(join(old, 'first-contact.json'), JSON.stringify({
    engine: 'Unity WebGL', codeWord: 'ORBIT', madeAt: '2026-12-27T01:00:00.000Z', video: 'movie.webm',
    commit, unityVersion: '6000.6.7f1', screenshots: ['map.png'],
  }));
  const side = { before: { codeWord: 'MOON', commit }, after: { codeWord: 'STAR', commit },
    madeAt: '2026-12-28T01:00:00.000Z', video: 'side-by-side.mp4' };
  writeFileSync(join(old, 'side-by-side.json'), JSON.stringify(side));
  const selected = Array.from({ length: 24 }, (_, i) => i * 300);
  const { dir, url } = publishOffline(results, root, commit, selected.join(','));
  const receipt = JSON.parse(readFileSync(join(dir, 'offline.json')));
  assert.deepEqual(readdirSync(dir).sort(), [receipt.sheet, receipt.video, 'offline.json']);
  assert.deepEqual(receipt.sheetFrames, selected);
  assert.equal(receipt.sha256[receipt.sheet], createHash('sha256').update(readFileSync(join(dir, receipt.sheet))).digest('hex'));
  assert.ok(url.endsWith('/' + receipt.video));
  assert.deepEqual(receipt.markers, fixture().markers);
  assert.ok(!JSON.stringify(receipt).includes('local only'));
  assert.equal(receipt.sha256[receipt.video], report.sha256['movie.mp4']);
  const read = () => readFileSync(join(clips, 'README.md'), 'utf8');
  assert.match(read(), /First Contact · EMBER · Unity Windows/);
  assert.ok(read().includes('| First Contact | [Windows · EMBER · abcdef1 · 60 fps](' + url + ') |'));
  assert.ok(read().includes('| Town Drive | No Unity video here |'));
  assert.ok(read().includes('| Dogfight | [Windows · STAR · abcdef1]('));
  assert.match(read(), /60 fps with recorded game sound/);
  assert.match(read(), /abcdef12abcd/);
  assert.ok(read().includes(url));
  assert.ok(read().indexOf('EMBER') < read().indexOf('MOON to STAR'));
  assert.ok(read().includes('ORBIT · Unity WebGL'));
  publish(results, { ...side, folder: root, video: 'movie.mp4', madeAt: '2026-12-30T01:00:00.000Z' });
  assert.ok(read().includes(url));
});
