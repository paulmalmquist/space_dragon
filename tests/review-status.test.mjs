import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, utimesSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { test } from 'node:test';
import { reportPage } from '../tools/review/page.mjs';
import { fingerprint, html, pages, portable, productionReceipt, startBuild } from '../tools/review/stamp.mjs';
import { inventory } from '../tools/review/status.mjs';

function sample(t) {
  const root = mkdtempSync(join(tmpdir(), 'dragon-audit-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  function write(name, value) {
    const file = join(root, name);
    mkdirSync(dirname(file), { recursive: true });
    writeFileSync(file, typeof value === 'string' ? value : JSON.stringify(value));
  }
  for (const path of [
    'src/main.ts', 'public/assets/pod.bin', 'package.json', 'package-lock.json', 'tsconfig.json',
    'tools/review/stamp.mjs', 'tools/first-contact/build.mjs', 'tools/review/production.mjs',
    'tools/dev-idea-inbox.ts', 'vite.config.ts', ...pages,
  ]) write(path, path);
  for (const path of pages) write('dist/' + path, path);
  write('dist/assets/main.js', 'test');
  const page = '<!doctype html><title>First Contact</title>';
  const digest = createHash('sha256').update(page).digest('hex');
  write(portable + '/' + html, page);
  write(productionReceipt, { sha256: fingerprint(root, ['dist']), review: startBuild(root, 'production')() });
  write(portable + '/receipt.json', {
    file: html, sha256: digest, bytes: Buffer.byteLength(page), review: startBuild(root, 'offline')(),
  });
  const pass = {
    artifact: digest, offline: true, full: true, errors: [], unexpectedRequests: [],
    phases: ['living-room', 'signal', 'backyard', 'suits', 'scan', 'archive', 'map', 'map'],
  };
  write(portable + '/checked.json', pass);
  return { root, write, pass, status: () => inventory(root).browser.map(item => item.status) };
}

test('review status compares content, ignores private files and leaves the workspace alone', t => {
  const { root, write, status } = sample(t);
  write('assets/reference/local/camera.mov', 'PRIVATE_REFERENCE');
  write('artifacts/profile/save.json', 'PRIVATE_PROFILE');
  write('.env', 'PRIVATE_KEY');
  const before = readdirSync(root, { recursive: true });
  const report = inventory(root);
  assert.deepEqual(readdirSync(root, { recursive: true }), before);
  assert.equal(readFileSync(join(root, 'artifacts/profile/save.json'), 'utf8'), 'PRIVATE_PROFILE');
  assert.equal(JSON.stringify(report).includes('PRIVATE_'), false);
  assert.equal(report.browserReady, true);
  assert.equal(report.unity.every(p => p.status === 'missing'), true);
  report.checkout.branch = 'user/<script>';
  const page = reportPage(report);
  assert.match(page, /Story<\/th>.*Windows only/);
  assert.match(page, /Three\.js/);
  assert.match(page, /user\/&lt;script&gt;/);
  assert.doesNotMatch(page, /<script>|PRIVATE_/);
  assert.equal(page.match(/<a href=/g).length, 6);
  assert.ok(page.includes('href="' + report.browser[0].launch + 'relay/">Relay Run</a>'));
  assert.deepEqual(report.unity.filter(p => p.name.startsWith('Relay Run ')).map(p => p.artifact), [
    'unity/SpaceDragon/Builds/RelayRun/Windows/RelayRun.exe',
    'unity/SpaceDragon/Builds/RelayRun/Web/index.html',
  ]);
  assert.match(page, /href="first-contact-offline\/First-Contact.html"/);
  assert.deepEqual(status(), ['current', 'current']);
  write('tools/first-contact/build.mjs', 'changed');
  assert.deepEqual(status(), ['current', 'stale']);
  write('src/main.ts', 'changed');
  utimesSync(join(root, 'src/main.ts'), 1, 1);
  assert.deepEqual(status(), ['stale', 'stale']);
  assert.doesNotMatch(reportPage(inventory(root)), /<a href=/);
});

test('review distinguishes lost output, modified files and invalid or legacy receipts', t => {
  const { root, write, status } = sample(t);
  write('dist/assets/main.js', 'tampered');
  write(portable + '/' + html, 'tampered');
  assert.deepEqual(status(), ['mismatch', 'mismatch']);
  rmSync(join(root, 'dist/relay/index.html'));
  assert.deepEqual(status(), ['missing', 'mismatch']);
  write('dist/relay/index.html', 'relay/index.html');
  rmSync(join(root, 'dist/arena/index.html'));
  write(portable + '/receipt.json', '{bad');
  assert.deepEqual(status(), ['missing', 'unknown']);
  write('dist/arena/index.html', 'arena/index.html');
  write(productionReceipt, { sha256: fingerprint(root, ['dist']) });
  assert.deepEqual(status(), ['unknown', 'unknown']);
});

test('only a complete offline run on the same file qualifies for review', t => {
  const { root, write, pass, status } = sample(t);
  for (const changed of [
    { full: false }, { offline: false }, { errors: ['WebGL'] }, { unexpectedRequests: ['/asset'] },
    { artifact: 'other' }, { phases: pass.phases.slice(0, -1) }, { phases: ['map', 'map'] },
  ]) {
    write(portable + '/checked.json', { ...pass, ...changed });
    assert.deepEqual(status(), ['current', 'unchecked']);
    assert.equal(inventory(root).browserReady, false);
  }
});

test('native receipts cannot prove revision parity by timestamps alone', t => {
  const { root, write } = sample(t);
  const prefix = 'unity/SpaceDragon/';
  const exe = 'Builds/Windows/SpaceDragon.exe';
  const receipt = prefix + 'Builds/Windows/build-receipt.json';
  const native = () => inventory(root).unity.find(entry => entry.artifact === prefix + exe);
  write(prefix + 'ProjectSettings/ProjectVersion.txt', 'm_EditorVersion: 6000.6.7f1');
  write(prefix + 'Assets/Runtime.cs', 'test');
  write(prefix + 'Packages/manifest.json', '{}');
  write(prefix + exe, 'placeholder');
  const record = { output: exe, result: 'Succeeded', target: 'StandaloneWindows64', unityVersion: '6000.6.7f1' };
  write(receipt, { ...record, target: 'WebGL' });
  assert.equal(native().status, 'mismatch');
  write(receipt, record);
  assert.equal(native().status, 'unknown');
  assert.equal(native().label, 'Unstamped');
  write(prefix + 'Builds/Windows/build-code-word.json', { codeWord: 'VECTOR', commit: 'a'.repeat(40) });
  assert.equal(native().label, 'VECTOR · aaaaaaaa');
  utimesSync(join(root, receipt), 1, 1);
  assert.equal(native().status, 'stale');
});
