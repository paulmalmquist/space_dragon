/**
 * FC_CHROME=/tmp/chromium node tools/town-drive-offline/check-departure.mjs
 * Exercise the packaged walk with keyboard events and inspect the player HUD.
 * Only the presentation clock is controlled. No server, save or game API.
 */
import assert from 'node:assert/strict';
import { readFileSync as read, writeFileSync as write } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
import { chromium } from '@playwright/test';
import { sha256 } from '../review/stamp.mjs';

const out = join(import.meta.dirname, '../../artifacts/town-drive-offline');
const file = join(out, 'Town-Drive.html');
const url = pathToFileURL(file).href;
const receipt = JSON.parse(read(join(out, 'receipt.json')));
function checkBytes() {
  const data = read(file);
  assert.equal(data.length, receipt.bytes);
  assert.equal(sha256(data), receipt.sha256, 'HTML and build receipt must match');
}
checkBytes();
const errors = [], outside = [], milestones = [];
const browser = await chromium.launch({
  executablePath: process.env.FC_CHROME || undefined,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--disable-background-networking', '--disable-dev-shm-usage'],
});
try {
  const context = await browser.newContext({
    offline: true, serviceWorkers: 'block', acceptDownloads: false,
    viewport: { width: 840, height: 526 }, deviceScaleFactor: .65,
  });
  context.setDefaultTimeout(340000);
  const page = await context.newPage();
  context.on('request', req => {
    if (req.url() !== url && !/^(blob|data):/.test(req.url())) outside.push(req.url().slice(0, 180));
  });
  context.on('requestfailed', req => errors.push(req.url().slice(0, 130) + ' ' + req.failure()?.errorText));
  page.on('pageerror', e => errors.push(e.message.slice(0, 300)));
  page.on('console', m => {
    if (m.type() === 'error' || /Content Security Policy|failed to load/i.test(m.text())) errors.push(m.text().slice(0, 300));
  });
  page.on('crash', () => errors.push('Renderer crashed'));
  page.on('download', () => errors.push('Unexpected download'));

  await page.addInitScript(() => {
    const raf = window.requestAnimationFrame.bind(window);
    const pending = new Set();
    let now;
    window.requestAnimationFrame = callback => {
      if (document.querySelector('#drive-canvas')?.dataset.rendered !== 'true') return raf(callback);
      if (now === undefined) {
        now = performance.now();
        performance.now = () => now;
      }
      pending.add(callback);
      return -pending.size;
    };
    window.stepFrames = count => {
      for (let i = 0; i < count; i++) {
        if (!pending.size) throw Error('Lost the animation loop');
        const frame = [...pending];
        pending.clear();
        now += 100;
        for (const callback of frame) callback(now);
      }
    };
  });
  await page.goto(url, { waitUntil: 'domcontentloaded' });
  await page.waitForFunction(() => document.querySelector('#drive-canvas[data-ready=true][data-rendered=true]') &&
    document.querySelector('#begin')?.disabled === false || document.querySelector('#drive-error:not([hidden])') !== null,
  null, { polling: 100 });
  assert.equal(await page.evaluate(() => document.querySelector('#drive-error:not([hidden])')?.textContent), undefined);
  assert.equal(await page.evaluate(() => navigator.onLine), false);
  assert.equal(await page.evaluate(() => '__TOWN_DRIVE__' in window), false);
  const click = id => page.evaluate(id => {
    const button = document.getElementById(id);
    if (!button || button.disabled || !button.getClientRects().length) throw Error(id + ' unavailable');
    button.click();
  }, id);
  // Bound queued WebGL work on software renderers. Allow the browser to
  // service input and compositor messages between synchronous batches.
  const advance = async count => {
    while (count > 0) {
      const batch = Math.min(6, count);
      await page.evaluate(n => window.stepFrames(n), batch);
      count -= batch;
    }
  };
  const inspect = async name => {
    const state = await page.evaluate(() => {
      const el = id => document.getElementById(id);
      const text = id => el(id).textContent.trim();
      return {
        paused: !el('paused').hidden, onFoot: document.querySelector('.drive-shell').classList.contains('on-foot'),
        prompt: el('walk-strip').hidden ? null : text('walk-text'),
        dashboard: el('first-person').getAttribute('aria-pressed') === 'true',
        mph: Number(text('speed')), feedback: el('feedback').hidden ? null : text('feedback'),
        maneuver: text('turn-distance'), street: text('turn-label'),
      };
    });
    milestones.push({ name, ...state });
    console.log(name, JSON.stringify(state));
    assert.deepEqual(errors, []);
    assert.deepEqual(outside, []);
    return state;
  };

  const keys = page.keyboard;
  const gardenPrompt=()=>page.evaluate(()=>document.getElementById('garden-hint').textContent);
  await click('garden-start');
  assert.match(await gardenPrompt(),/flowers/);
  await keys.down('w');
  await advance(85);
  assert.match(await gardenPrompt(),/covered entrance/);
  await advance(88);
  await keys.up('w');
  assert.match(await gardenPrompt(),/Pick up/);
  await keys.press('Space');
  assert.equal(await gardenPrompt(),'Dragon piece recovered');
  await advance(10);
  await keys.press('Escape');
  assert.match(await page.locator('#garden-start').textContent(),/Piece recovered/);
  console.log('Collected at garden center and returned to menu');
  await click('from-home');
  const hall = await inspect('hall');
  assert.equal(hall.prompt, 'Walk to the front door');
  await keys.down('w');
  await advance(34);
  assert.equal((await inspect('threshold')).prompt, 'Open the front door');
  await keys.press('Space');
  await advance(138);
  assert.equal((await inspect('van')).prompt, 'Get in the van');
  await keys.up('w');
  await keys.press('Escape');
  const paused = await inspect('paused on foot');
  assert.ok(paused.paused && paused.onFoot);
  await click('resume');
  const resumed = await inspect('resumed');
  assert.ok(!resumed.paused && resumed.prompt === 'Get in the van');
  await keys.down('w');
  await keys.press('Space');
  await advance(36);
  const seated = await inspect('seated with W held');
  assert.ok(seated.dashboard && !seated.onFoot && !seated.paused);
  assert.equal(seated.mph, 0);
  assert.match(seated.feedback, /Pull out/);
  assert.equal(seated.maneuver, 'Left at the curb');

  await keys.up('w');
  await keys.down('w');
  await advance(64);
  const stop = await inspect('stop sign');
  assert.equal(stop.mph, 0);
  assert.equal(stop.feedback, 'Check both ways · Press W again');
  assert.equal(stop.street, 'Green Island Boulevard');
  assert.equal(stop.maneuver, 'Right now');
  await keys.up('w');
  await keys.down('w');
  await advance(54);
  const bend = await inspect('after first right');
  assert.ok(bend.dashboard && bend.mph > 0 && !bend.paused);
  assert.equal(bend.street, 'Winston Trails South');
  assert.match(bend.maneuver, /^Left in \d+ ft$/);
  await keys.up('w');
  await keys.press('Escape');
  assert.ok((await inspect('paused driving')).paused);
  await click('restart-walk');
  await advance(1);
  const restart = await inspect('back in hall');
  assert.ok(!restart.paused && restart.onFoot && !restart.dashboard);
  assert.equal(restart.mph, 0);
  assert.equal(restart.prompt, hall.prompt);
  // Reopen this exact file. Do not seed saves or depend on a test-only API.
  await page.reload({ waitUntil:'domcontentloaded', timeout:340000 });
  await page.waitForFunction(() => document.querySelector('#drive-canvas[data-ready=true][data-rendered=true]') &&
    document.getElementById('garden-start')?.disabled===false, null, {polling:100});
  assert.equal(await page.evaluate(() => navigator.onLine), false);
  assert.match(await page.locator('#garden-start').textContent(),/Piece recovered/);
  await click('begin');
  await keys.down('w');
  await advance(9);
  await keys.up('w');
  const quick=await inspect('find restored and quick drive started');
  assert.ok(!quick.onFoot&&!quick.paused&&quick.mph>0);
  assert.equal(context.pages().length, 1);
  checkBytes();
  const result = {
    checkedUtc: new Date().toISOString(), browser: browser.version(), sha256: receipt.sha256,
    gardenPickup:true, restoredAfterReload:true, offline: true, externalRequests: outside.length, errors: errors.length, milestones,
  };
  write(join(out, 'departure-checked.json'), JSON.stringify(result, null, 2) + '\n');
  console.log('Verified departure', receipt.sha256);
} catch (e) {
  console.error({ errors, outside });
  throw e;
} finally {
  await browser.close();
}
