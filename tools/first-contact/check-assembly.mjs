/**
 * Run after node tools/first-contact/build.mjs. Set FC_CHROME to a local
 * Chromium binary if needed. Starts from an empty offline browser profile.
 * The only injected preference is low graphics for software WebGL.
 */
import { chromium } from '@playwright/test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const folder = join(import.meta.dirname, '../../artifacts/first-contact-offline');
const file = join(folder, 'First-Contact.html');
const url = pathToFileURL(file).href;
const hash = () => createHash('sha256').update(readFileSync(file)).digest('hex');
const artifact = hash();
assert.equal(artifact, JSON.parse(readFileSync(join(folder, 'receipt.json'), 'utf8')).sha256,
  'Rebuild First-Contact.html and its receipt together.');
const out = join(folder, 'assembly-check', artifact.slice(0, 16));
mkdirSync(out, { recursive: true });

const browser = await chromium.launch({
  executablePath: process.env.FC_CHROME || undefined,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--disable-background-networking'],
});
const errors = [], unexpectedRequests = [], phases = [], stages = [], reloads = [], shots = [];
const desktop = { width: 960, height: 640 };
const evidence = {
  artifact, browser: browser.version(), offline: true, viewport: desktop, deviceScaleFactor: .5,
  input: ['keyboard', 'pointer', 'DOM button activation'], phases, stages, reloads, shots, errors, unexpectedRequests,
};
try {
  const context = await browser.newContext({
    offline: true, serviceWorkers: 'block', viewport: desktop, deviceScaleFactor: .5,
  });
  const page = await context.newPage();
  console.log('Opening offline assembly check', artifact);
  page.setDefaultTimeout(180_000);
  page.on('pageerror', error => errors.push(error.message.slice(0, 500)));
  page.on('console', msg => {
    const text = msg.text().slice(0, 420);
    if (msg.type() === 'error' || text.includes('Companion unavailable')) errors.push(text);
  });
  page.on('request', req => {
    const target = req.url();
    if (target !== url && !/^(blob|data):/.test(target)) unexpectedRequests.push(target.slice(0, 160));
  });
  await page.addInitScript(() => localStorage.setItem('space-dragon.visual-quality.v1', 'low'));
  const photo = async name => {
    await page.screenshot({ path: join(out, name + '.jpg'), quality: 90 });
    shots.push(name);
  };
  // Use pointer input on the board to cover direct taps and restored focus.
  // Repeated HUD actions use enabled, visible controls without waiting for
  // Playwright's layout-stability frames on the software rasterizer.
  const click = id => {
    const target = page.locator('#' + id);
    if (!['action','help','home-up','home-down','home-close'].includes(id)) return target.click();
    return target.evaluate(button => {
      if (button.disabled || !button.checkVisibility({ visibilityProperty: true }) || button.closest('[inert]'))
        throw Error('Unavailable control ' + button.id);
      button.click();
    });
  };
  const space = () => page.keyboard.press('Space');
  const checkpoint = () => page.evaluate(() => JSON.parse(localStorage.getItem('space-dragon.checkpoint.v2')));
  const mission = async () => (await checkpoint())?.mission;
  const readiness = async () => {
    await page.locator('#game[data-visual-ready=true][data-asset-loaded=true][data-hero-model=person]').waitFor({ state: 'attached' });
    await page.locator('#begin-screen').waitFor();
    console.log('Ready at title');
    assert.equal(await page.evaluate(() => navigator.onLine || '__SPACE_DRAGON__' in window), false);
  };
  const phase = async expected => {
    await page.locator(`body[data-phase="${expected}"]`).waitFor();
    phases.push(expected);
    console.log('Reached', expected);
  };
  const stage = async expected => {
    await page.locator(`body[data-mission="${expected}"]`).waitFor();
    assert.equal((await mission()).stage, expected);
    assert.equal(await page.locator('#render-error').isVisible(), false);
    stages.push(expected);
    console.log('Mission', expected);
  };
  const advance = async expected => {
    await click('action');
    await stage(expected);
  };
  const resume = async expected => {
    const before = await checkpoint();
    console.log('Reloading', expected);
    await page.reload({ waitUntil: 'domcontentloaded' });
    await readiness();
    await click('begin-quiet');
    await stage(expected);
    assert.deepEqual(await checkpoint(), before, 'Reload must preserve progress and assistance');
    reloads.push(expected);
  };
  const checkLayout = async () => {
    const box = await page.locator('#block-puzzle').boundingBox();
    const { width } = page.viewportSize();
    assert.ok(box && box.x >= 0 && box.x + box.width <= width, 'Fit the board inside the viewport');
    for (const id of ['.story-panel', '.action-bar']) {
      const hud = await page.locator(id).boundingBox();
      if (hud) assert.ok(box.y + box.height <= hud.y, 'Keep the board above ' + id);
    }
    assert.equal(await page.locator('#slot-symbol').isVisible(), true);
  };

  try {
    await page.goto(url, { waitUntil: 'domcontentloaded' });
    await readiness();
    assert.equal(await checkpoint(), null, 'Start without seeded story progress');
    await click('begin-house');
    await page.locator('#home-walk[data-level="0"]:not([hidden])').waitFor({ state: 'attached' });
    assert.equal(await page.locator('#home-walk').isVisible(), true, 'House controls must be visible even before starting the story');
    await photo('downstairs');
    await click('home-up');
    await page.locator('#home-walk[data-level="1"]').waitFor();
    await photo('upstairs');
    await click('home-down');
    await page.locator('#home-walk[data-level="0"]').waitFor();
    await click('home-close');
    await page.locator('#begin-screen').waitFor();
    assert.equal(await checkpoint(), null, 'House visits must not start a mission');
    console.log('House floors and title return passed');

    // The full regression check covers both walks. Here we take the exposed
    // keyboard shortcuts after watching the real launch on the monitor.
    await click('begin-quiet');
    await phase('living-room');
    await space();
    await phase('signal');
    await page.locator('#game[data-launch="launch"]').waitFor({ state: 'attached' });
    await page.locator('#game[data-launch="impact"]').waitFor({ state: 'attached' });
    await page.waitForFunction(() => !document.querySelector('#game').dataset.launch);
    await space();
    await phase('backyard');
    await space();
    await phase('suits');
    for (let count = 0; count < 5; count++) {
      await page.locator(`body[data-suits-count="${count}"]`).waitFor();
      await space();
    }
    await phase('scan');
    if (!await page.locator('[data-target="1"][aria-pressed=true]').count()) await page.keyboard.press('ArrowRight');
    await space();
    await phase('archive');
    await space();
    await phase('map');
    await advance('arrive');
    await photo('classroom');
    await advance('sort');
    await checkLayout();
    await photo('sort');

    const empty = await checkpoint();
    await click('block-square');
    await click('slot-circle');
    assert.equal(await page.evaluate(() => document.activeElement?.id), 'action');
    assert.deepEqual(await checkpoint(), empty, 'A mismatch must never produce an observation or save');
    await click('block-circle');
    await click('slot-circle');
    assert.deepEqual((await mission()).placed, ['circle']);
    assert.equal((await mission()).observations[0].independent, true);
    await click('help');
    assert.equal((await mission()).shapeHints.square, 1);
    await click('block-cancel');
    await stage('arrive');
    await advance('sort');
    await resume('sort');
    assert.equal(await page.locator('#slot-circle').isDisabled(), true);
    assert.equal((await mission()).shapeHints.square, 1);
    await page.setViewportSize({ width: 390, height: 844 });
    await checkLayout();
    await photo('portrait');
    await page.setViewportSize(desktop);

    for (const level of [2, 3, 4]) {
      await click('help');
      assert.equal((await mission()).shapeHints.square, level);
    }
    await click('action');
    const joint = (await mission()).observations[1];
    assert.equal(joint.stimulus, 'square');
    assert.equal(joint.independent, false);
    console.log('Recovered board, replayed hints and matched together');
    assert.deepEqual(joint.assistance, ['trace', 'dim', 'wiggle', 'joint']);
    for (const block of ['star', 'triangle']) {
      await click('block-' + block);
      await click('slot-' + block);
    }
    await stage('cubby');
    assert.deepEqual((await mission()).observations.map(row => row.independent), [true, false, true, true]);
    await page.locator('#block-puzzle').waitFor({ state: 'hidden' });
    for (const next of ['ramp', 'scan', 'slip', 'catch', 'piece', 'carry']) {
      await advance(next);
      if (['ramp', 'scan', 'carry'].includes(next)) await photo(next);
    }
    await resume('carry');
    assert.equal((await mission()).component, 'carried');
    assert.equal((await mission()).installCount, 0);
    await advance('install');
    await page.locator('#home-walk').waitFor();
    await click('home-action');
    await page.locator('#home-walk').waitFor({ state: 'hidden' });
    await stage('install');
    await photo('porch');
    await advance('complete');
    const reward = await mission();
    assert.equal(reward.component, 'installed');
    assert.equal(reward.componentId, 'component_assembly');
    assert.equal(reward.installCount, 1);
    assert.equal(reward.sosNotesRestored, 1);
    assert.equal(reward.builderBugsUnlocked, true);
    assert.equal(new Set(reward.unlocks).size, 4);
    await photo('complete');
    await click('action');
    await page.locator('#home-walk').waitFor();
    await click('home-close');
    await page.locator('#home-walk').waitFor({ state: 'hidden' });
    await stage('complete');
    await resume('complete');
    assert.deepEqual(await mission(), reward, 'House replay and reload cannot duplicate the reward');
    assert.deepEqual(errors, []);
    assert.deepEqual(unexpectedRequests, []);
    assert.equal(hash(), artifact, 'The offline file changed during this run');
    writeFileSync(join(out, 'checked.json'), JSON.stringify(evidence, null, 2));
    console.log('Offline mission check passed', out);
  } catch (error) {
    console.error('Stopped at', await page.locator('body').evaluate(body => ({ ...body.dataset })).catch(() => null), errors);
    await photo('failure').catch(() => {});
    throw error;
  }
} finally {
  await browser.close();
}
