import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { copyFileSync, existsSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { highlights, inspect, mediaFiles, readMedia, reviewed, town } from '../tools/phase0/media.mjs';

const revision = '1'.repeat(40);
const encoder = process.env.FFMPEG_PATH || 'ffmpeg';
const probe = process.env.FFPROBE_PATH || 'ffprobe';
const available = [encoder, probe].every(bin => spawnSync(bin, ['-version']).status === 0) &&
  spawnSync(encoder, ['-encoders']).stdout.toString().includes('libx264');
const needsEncoder = { skip: available ? false : 'Requires FFmpeg with libx264 and ffprobe' };

function workspace(t) {
  const root = mkdtempSync(join(tmpdir(), 'phase0-media-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  mkdirSync(join(root, 'Videos'));
  return root;
}

test('absent movies do not qualify for the review or highlights', t => {
  const root = workspace(t);
  assert.equal(mediaFiles.length, 9);
  assert.ok(readMedia(root).every(r => r.status === 'missing'));
  assert.throws(() => reviewed(root, 1, revision, 'test'), /Inspect/);
  assert.throws(() => highlights(root, { approved: true, revision, cuts: [{ scene: 1 }] }), /Missing review/);
  assert.throws(() => highlights(root, { approved: false, cuts: [] }), /approved/);
});

test('Town Drive cannot join clips from unrelated builds', t => {
  const root = workspace(t);
  for (const name of ['town-drive-build-receipt', 'movie', 'journey'])
    writeFileSync(join(root, name + '.json'), JSON.stringify({ buildGuid: name }));
  assert.throws(() => town(root, root), /receipts/);
  assert.equal(existsSync(join(root, mediaFiles[2])), false);
});

// Artificial test patterns live in ephemeral test directories only.
function pattern(file, filter, audio = false) {
  const args = ['-v', 'error', '-f', 'lavfi', '-i', filter + '=s=160x90:r=12:d=4'];
  if (audio) args.push('-f', 'lavfi', '-i', 'sine=frequency=330:duration=4', '-c:a', 'aac');
  const result = spawnSync(encoder, [...args, '-c:v', 'libx264', '-pix_fmt', 'yuv420p', file]);
  assert.equal(result.status, 0, result.stderr.toString());
}

test('local QA distinguishes motion, static and broken files and invalidates stale signoffs', needsEncoder, t => {
  const root = workspace(t);
  pattern(join(root, mediaFiles[1]), 'testsrc2', true);
  pattern(join(root, mediaFiles[2]), 'color');
  writeFileSync(join(root, mediaFiles[3]), 'broken');
  const rows = inspect(root);
  assert.equal(rows[1].status, 'unchecked', rows[1].reason);
  assert.equal(rows[1].fps, 12);
  assert.equal(rows[1].audio, true);
  assert.ok(existsSync(join(root, rows[1].thumbnail)));
  assert.match(rows[2].reason, /movement/);
  assert.equal(rows[3].status, 'invalid');
  assert.throws(() => reviewed(root, 2, revision, 'test'), /Inspect/);
  reviewed(root, 1, revision, 'fixture');
  assert.equal(readMedia(root)[1].status, 'ready');
  const cut = { scene: 1, start: 0, end: 3, sha256: rows[1].sha256 };
  const edit = { revision, approved: true, cuts: [cut] };
  assert.throws(() => highlights(root, edit), /120/);
  assert.throws(() => highlights(root, { ...edit, revision: '2'.repeat(40) }), /mismatched/);
  assert.throws(() => highlights(root, { ...edit, cuts: [{ ...cut, end: 40 }] }), /range/);
  writeFileSync(join(root, mediaFiles[1]), 'replaced');
  assert.equal(readMedia(root)[1].status, 'unchecked');
  assert.throws(() => highlights(root, edit), /Missing review/);
});

test('Town Drive joins four independent AAC tracks without carrying encoder delay', needsEncoder, t => {
  const root = workspace(t), movies = join(root, 'movies');
  mkdirSync(movies);
  const buildGuid = '11111111-2222-3333-4444-555555555555';
  function save(name, row) {
    writeFileSync(join(root, name + '.json'), JSON.stringify({ buildGuid, unityVersion: '6000.6.7f1', ...row }));
  }
  save('town-drive-build-receipt', { scene: 'Assets/SpaceDragon/TownDrive/Generated/TownDrive.unity',
    target: 'StandaloneWindows64', result: 'Succeeded', developmentBuild: true });
  save('journey', { success: true });
  save('movie', { fps: 30, street: 45, turnIn: 90, walkBack: 135, frames: 180, samples: 264600 });
  const first = join(movies, '01-From-home.mp4');
  const result = spawnSync(encoder, ['-v', 'error', '-f', 'lavfi', '-i', 'testsrc=s=1280x720:r=30:d=1.5',
    '-f', 'lavfi', '-i', 'sine=frequency=440:duration=1.5', '-c:a', 'aac', '-metadata',
    'comment=Unity 6000.6.7f1 Windows player ' + buildGuid + '. Automated input, fixed capture clock.',
    '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-preset', 'ultrafast', first]);
  assert.equal(result.status, 0, result.stderr.toString());
  for (const name of ['02-Neighborhood.mp4', '03-Home-Depot.mp4', '04-Return.mp4'])
    copyFileSync(first, join(movies, name));
  const row = town(root, root);
  assert.equal(row.frames, 180);
  assert.equal(row.audio, true);
  assert.equal(row.status, 'unchecked');
  assert.throws(() => town(root, root), /Archive/);
});
