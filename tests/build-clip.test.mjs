// Before-and-after build clip: the pure parts everywhere, the ffmpeg parts where ffmpeg is installed.
import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, existsSync, readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { readStamp, trimWindow, codeWordFor, labelLines, filterPath, sideBySideArgs, encodeArgs, listClips, previousClip, compare } from '../tools/clip/clip.mjs';

const events = [
  '0.00000 [P0] READY',
  '0.00000 [P0] SEGMENT clip',
  '0.00000 [P0] CLIP path=1a2b3c4d frames=900 fps=30 step=0.03333',
  '12.40000 [P0] CLIP restart frame=372 {}',
  '30.03333 [P0] SEGMENT transition',
  '30.03333 [P0] CLIP final restarts=1 {}',
  '30.06667 [P0] DONE',
];

test('trims to the clip flight and reads its path and restarts', () => {
  const w = trimWindow(events);
  assert.equal(w.start, 0);
  assert.equal(w.seconds, 30);
  assert.equal(w.path, '1a2b3c4d');
  assert.equal(w.restarts, 1);
});

test('refuses a run that never flew the clip', () => {
  assert.throws(() => trimWindow(['0.0 [P0] READY', '1.0 [P0] DONE']), /never flew the clip/);
});

test('code word comes from the environment, a build note, or nothing', () => {
  const root = mkdtempSync(join(tmpdir(), 'codeword-'));
  assert.equal(codeWordFor('abcdef1234', { env: {}, root }), null);
  assert.equal(codeWordFor('abcdef1234', { env: { SPACE_DRAGON_CODE_WORD: 'comet ' }, root }), 'COMET');
  mkdirSync(join(root, 'docs/builds'), { recursive: true });
  writeFileSync(join(root, 'docs/builds/code-words.json'), JSON.stringify({ codeWords: { abcdef1: 'Nova' } }));
  assert.equal(codeWordFor('abcdef1234', { env: {}, root }), 'NOVA');
  assert.equal(codeWordFor('9999999999', { env: {}, root }), null);
});

test('labels say before or after, the code word and the commit', () => {
  const clip = { commit: 'abcdef1234567', codeWord: 'COMET', filmedAt: '2026-12-26T22:00:00Z' };
  assert.equal(labelLines('BEFORE', clip), 'BEFORE  COMET\nabcdef1  2026-12-26');
  assert.equal(labelLines('AFTER', { commit: '1234567890' }), 'AFTER  NO CODE WORD\n1234567');
});

test('Windows paths survive the ffmpeg filter syntax', () => {
  assert.equal(filterPath('C:\\Windows\\Fonts\\arial.ttf'), 'C\\:/Windows/Fonts/arial.ttf');
});

test('side by side keeps both halves, the labels and the new build sound', () => {
  const args = sideBySideArgs({ before: 'a.mp4', after: 'b.mp4', beforeLabel: 'l.txt', afterLabel: 'r.txt', out: 'o.mp4', font: null });
  const graph = args[args.indexOf('-filter_complex') + 1];
  assert.match(graph, /hstack=inputs=2:shortest=1/);
  assert.match(graph, /textfile=l\.txt/);
  assert.match(graph, /textfile=r\.txt/);
  assert.deepEqual(args.slice(args.indexOf('-map'), args.indexOf('-map') + 4), ['-map', '[v]', '-map', '1:a:0']);
  assert.equal(args[args.indexOf('-t') + 1], '30');
  assert.ok(args.includes('-n'), 'never overwrites');
});

test('encode trims the frames and keeps the game mix when there is one', () => {
  const args = encodeArgs({ start: 1, seconds: 30, audio: 'mix.f32le', rate: 48000, channels: 2, out: 'o.mp4' });
  assert.equal(args[args.indexOf('-ss') + 1], '1.00000');
  assert.ok(args.includes('mix.f32le'));
  assert.ok(!encodeArgs({ start: 0, seconds: 30, audio: null, out: 'o.mp4' }).includes('-c:a'));
});

test('compares with the newest clip of another commit on the same path', () => {
  const clips = [
    { commit: 'c3', path: 'p', filmedAt: '3', folder: '/c3' },
    { commit: 'c2', path: 'q', filmedAt: '2', folder: '/c2' },
    { commit: 'c1', path: 'p', filmedAt: '1', folder: '/c1' },
  ];
  assert.equal(previousClip(clips, clips[0]).commit, 'c1');
  assert.equal(previousClip(clips.slice(0, 1), clips[0]), null);
});

const hasFfmpeg = (() => { try { execFileSync('ffmpeg', ['-version'], { stdio: 'ignore' }); return true; } catch { return false; } })();

test('ffmpeg makes a labeled side by side from two clips', { skip: !hasFfmpeg && 'ffmpeg not installed' }, () => {
  const root = mkdtempSync(join(tmpdir(), 'clips-'));
  const make = (name, commit, filmedAt, color) => {
    const folder = join(root, name);
    mkdirSync(folder);
    execFileSync('ffmpeg', ['-v', 'error', '-f', 'lavfi', '-i', `color=c=${color}:s=1280x720:r=30:d=3`, '-f', 'lavfi', '-i', 'sine=f=440:d=3',
      '-shortest', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-c:a', 'aac', join(folder, 'dogfight.mp4')]);
    writeFileSync(join(folder, 'clip.json'), JSON.stringify({ commit, codeWord: name.toUpperCase(), filmedAt, path: 'p', seconds: 3 }));
    return folder;
  };
  make('comet', 'aaaaaaa111', '2026-12-26T01:00:00Z', 'navy');
  make('nova', 'bbbbbbb222', '2026-12-27T01:00:00Z', 'darkgreen');
  const clips = listClips(root);
  assert.equal(clips[0].codeWord, 'NOVA');
  const result = compare(previousClip(clips, clips[0]), clips[0]);
  assert.ok(existsSync(result.out));
  assert.match(result.out, /side-by-side-comet-to-nova\.mp4$/);
  const probe = JSON.parse(execFileSync('ffprobe', ['-v', 'error', '-show_streams', '-of', 'json', result.out], { encoding: 'utf8' }));
  const video = probe.streams.find(s => s.codec_type === 'video');
  assert.equal(video.width, 1920);
  assert.equal(video.height, 540);
  assert.ok(probe.streams.some(s => s.codec_type === 'audio'));
  assert.match(readFileSync(join(clips[0].folder, 'label-before.txt'), 'utf8'), /BEFORE {2}COMET/);
});

test('an older player without the clip path can still give a first "before"', () => {
  const w = trimWindow(['0.75000 [P0] READY', '0.75000 [P0] SEGMENT combat', '9.0 [P0] SEGMENT transition', '9.0 [P0] DOGFIGHT restart {}', '9.1 [P0] SEGMENT combat',
    '64.80000 [P0] SEGMENT transition', '64.8 [P0] DONE'], 'dogfight');
  assert.equal(w.start, 0.75);
  assert.equal(w.seconds, 30);
  assert.equal(w.path, 'reactive-pilot');
  assert.equal(w.restarts, 1);
});

test('reads the code word the build stamp writes beside each player', () => {
  const folder = mkdtempSync(join(tmpdir(), 'stamp-'));
  assert.equal(readStamp(folder), null);
  writeFileSync(join(folder, 'build-code-word.json'), '\uFEFF{\n  "codeWord": "COMET",\n  "commit": "62d6ad4"\n}\n');
  assert.deepEqual(readStamp(folder), { codeWord: 'COMET', commit: '62d6ad4' });
  writeFileSync(join(folder, 'build-code-word.json'), 'not json');
  assert.equal(readStamp(folder), null);
});
