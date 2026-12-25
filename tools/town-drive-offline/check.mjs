/**
 * After build.mjs, run node tools/town-drive-offline/check.mjs.
 * FC_CHROME optionally selects an installed Chromium. No development
 * server, internal game API, fixtures or seeded save state are used.
 * --full adds a real reload and saved assist check. --inspect only verifies
 * package bytes, license text and offline boot markup without a browser.
 */
import assert from 'node:assert/strict';
import { chromium } from '@playwright/test';
import { readFileSync as read, writeFileSync as write } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { gunzipSync } from 'node:zlib';
import { sha256 } from '../review/stamp.mjs';

const out = join(import.meta.dirname, '../../artifacts/town-drive-offline');
const file = join(out, 'Town-Drive.html');
const url = pathToFileURL(file).href;
const receipt = JSON.parse(read(join(out, 'receipt.json')));
function inspect() {
  const data = read(file);
  assert.equal(receipt.bytes, data.length);
  assert.equal(receipt.sha256, sha256(data), 'Build Town-Drive.html together with its receipt');
  const html = data.toString();
  assert.ok(html.includes("default-src 'none'") && html.includes('connect-src blob: data:'));
  assert.ok(!/<(?:iframe|video|audio)\b|<script[^>]+\bsrc=|<link[^>]+stylesheet/i.test(html));
  const credits = html.match(/<pre tabindex="0">([\s\S]*?)<\/pre>/)?.[1] ?? '';
  for (const path of ['drive/pedestrians/LICENSE-Microsoft-Rocketbox.txt', 'pod/decoder/LICENSE-Babylon.md']) {
    const license = read(join(import.meta.dirname, '../../public/assets', path), 'utf8');
    const encoded = license.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
    assert.ok(credits.includes(encoded), 'Missing full license ' + path);
  }
  for (const label of ['© OpenStreetMap contributors', 'ODbL-1.0', 'Powered by Poly Haven', 'CC0-1.0',
    'Microsoft / Rocketbox Studios', 'Babylon.js']) assert.ok(credits.includes(label), label);
  const start = '<script id="drive-local" type="application/json">';
  const from = html.indexOf(start);
  assert.ok(from > 0);
  const { assets, packed } = JSON.parse(html.slice(from + start.length, html.indexOf('</script>', from)));
  const files = Object.entries(assets);
  assert.equal(files.length, 30);
  for (const [key, [type, base64]] of files) {
    assert.ok(['model/gltf-binary', 'image/webp', 'application/octet-stream'].includes(type));
    const content = Buffer.from(base64, 'base64');
    assert.deepEqual({ bytes: content.length, sha256: sha256(content) }, receipt.assets['drive/' + key], key);
  }
  const js = gunzipSync(Buffer.from(packed, 'base64'));
  assert.equal(sha256(js), receipt.gameCodeHash);
  assert.ok(!/__TOWN_DRIVE__|import\s*\(|href="https?:|assets\/(reference|source|drive)\//.test(js.toString()));
  assert.ok(js.includes('href="#drive-credits"') && js.includes('__driveURL'));
  return files.length;
}
const embedded = inspect();
if (process.argv.includes('--inspect')) {
  console.log(JSON.stringify({ file: receipt.file, sha256: receipt.sha256, embedded, browser: 'not run' }));
  process.exit(0);
}
const full = process.argv.includes('--full');
const errors = [], outside = [], screens = [];
const browser = await chromium.launch({
  executablePath: process.env.FC_CHROME || undefined,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--disable-background-networking'],
});
try {
  const context = await browser.newContext({
    offline: true, serviceWorkers: 'block', viewport: { width: 960, height: 640 },
  });
  context.setDefaultTimeout(180000);
  const page = await context.newPage();
  context.on('request', request => {
    const target = request.url();
    if (target !== url && !/^(blob|data):/.test(target)) outside.push(target.slice(0, 180));
  });
  context.on('requestfailed', request => errors.push(request.url().slice(0, 130) + ' ' + request.failure()?.errorText));
  page.on('pageerror', e => errors.push(e.message.slice(0, 300)));
  page.on('console', message => {
    if (message.type() === 'error' || /Content Security Policy|failed to load/i.test(message.text())) errors.push(message.text().slice(0, 300));
  });
  page.on('crash', () => errors.push('Renderer crashed'));
  const desktop = await context.newCDPSession(page);
  // Extra CDP sessions can override Chromium's context-level network state.
  await desktop.send('Network.enable');
  await desktop.send('Network.emulateNetworkConditions', {offline:true, latency:0, downloadThroughput:0, uploadThroughput:0});
  const photo = async name => {
    // Capture the composited player view including navigation. A synchronous
    // readback from a busy software WebGL context can stall its event loop.
    console.log('Capturing', name);
    await page.evaluate(() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(() => done()))));
    const {data} = await desktop.send('Page.captureScreenshot', { format: 'jpeg', quality: 93, fromSurface: true });
    const pixels = Buffer.from(data, 'base64');
    assert.ok(pixels.length > 16000, 'Unexpectedly empty road frame');
    write(join(out, name + '.jpg'), pixels);
    console.log('Captured', name);
    screens.push(name + '.jpg');
  };
  async function ready() {
    await page.waitForSelector('#drive-canvas[data-ready="true"][data-rendered="true"],#drive-error:not([hidden]),#drive-start:not([hidden])');
    const result = await page.evaluate(() => ({
      online: navigator.onLine, debug: '__TOWN_DRIVE__' in window,
      loaded: document.querySelector('#drive-canvas')?.dataset.ready === 'true',
      message: document.querySelector('#drive-error')?.textContent,
      links: Array.from(document.links, a => a.getAttribute('href')),
      media: document.querySelectorAll('video,audio,iframe,script[src],link[rel="stylesheet"]').length,
    }));
    assert.equal(result.loaded, true, result.message || errors.join('\n'));
    assert.equal(result.online, false);
    assert.equal(result.debug, false);
    assert.equal(result.media, 0);
    assert.ok(result.links.length >= 2 && result.links.every(href => href === '#drive-credits'));
    assert.deepEqual(outside, []);
    assert.deepEqual(errors, []);
  }
  await page.goto(url, { waitUntil: 'domcontentloaded' });
  await ready();
  console.log('Offline file loaded with a fresh profile');
  const help = page.locator('#welcome details');
  if (await help.count()) await help.locator('summary').click();
  await page.locator('#welcome a[href="#drive-credits"]').click();
  await page.locator('#drive-credits[open]').waitFor();
  assert.match(await page.locator('#drive-credits pre').textContent(), /© OpenStreetMap contributors/);
  await page.locator('#drive-credits button').click();
  if (await help.count()) await help.locator('summary').click();
  const assist = page.locator('#assist');
  const assisted = !(await assist.isChecked());
  await assist.setChecked(assisted);
  await page.locator('#begin').click();
  await page.locator('#welcome').waitFor({ state: 'hidden' });
  await page.keyboard.press('m');
  await page.locator('#map.expanded').waitFor();
  await page.locator('#map-car[transform]').waitFor({ state: 'attached' });
  const marker = () => page.locator('#map-car').getAttribute('transform');
  const before = await marker();
  await page.keyboard.down('w');
  try {
    await page.waitForFunction(() => Number(document.getElementById('speed').textContent) >= 4);
  } finally {
    await page.keyboard.up('w');
  }
  const mph = Number(await page.locator('#speed').textContent());
  assert.notEqual(await marker(), before, 'Map car did not move after acceleration');
  console.log('Drove with W at', mph, 'mph');
  await page.keyboard.press('m');
  await photo('chase');
  await page.keyboard.press('v');
  await page.locator('#first-person[aria-pressed=true]').waitFor();
  await photo('cabin');

  await page.keyboard.press('Escape');
  await page.locator('#paused').waitFor();
  await page.locator('#reset').click();
  await page.waitForFunction(() => Number(document.getElementById('speed').textContent) === 0);
  if (await page.locator('#paused').isVisible()) await page.locator('#resume').click();
  await page.locator('#paused').waitFor({ state: 'hidden' });
  await page.keyboard.press('v');
  await page.locator('#first-person[aria-pressed=false]').waitFor();
  const save = await page.evaluate(() => JSON.parse(localStorage.getItem('space-dragon.drive.v1')));
  assert.equal(save.assist, assisted);
  assert.equal(save.checkpointId, 'home');
  if (full) {
    await page.reload({ waitUntil: 'domcontentloaded' });
    await ready();
    assert.equal(await assist.isChecked(), assisted);
    await page.locator('#cabin-start').check();
    await page.locator('#begin').click();
    await page.locator('#first-person[aria-pressed=true]').waitFor();
    await photo('resumed');
  }
  assert.equal(context.pages().length, 1);
  assert.deepEqual(outside, []);
  assert.deepEqual(errors, []);
  assert.equal(sha256(read(file)), receipt.sha256, 'HTML file changed during verification. Check again.');
  const result = {
    checkedUtc: new Date().toISOString(), browser: browser.version(), full, sha256: receipt.sha256, embedded,
    offline: true, externalRequests: outside.length, errors: errors.length, mph,
    cameras: ['chase', 'cabin'], map: true, reset: true, save: true, restored: full, screens,
  };
  write(join(out, 'checked.json'), JSON.stringify(result, null, 2));
  console.log(JSON.stringify(result));
} catch (e) {
  console.error({ errors, outside });
  throw e;
} finally {
  await browser.close();
}
