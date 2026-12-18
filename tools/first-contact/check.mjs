/**
 * node tools/first-contact/check.mjs [--full]
 * Run after build.mjs. Use Playwright Chromium by default (npx playwright
 * install chromium), or set FC_CHROME to an existing Chromium executable.
 * The short check goes to the signal. --full walks both legs, scans and
 * resumes a saved checkpoint, using only the real UI and keyboard.
 */
import { chromium } from '@playwright/test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const out = join(import.meta.dirname, '../../artifacts/first-contact-offline');
const file = join(out, 'First-Contact.html');
const url = pathToFileURL(file).href;
const hash = () => createHash('sha256').update(readFileSync(file)).digest('hex');
const artifact = hash();
const receipt = JSON.parse(readFileSync(join(out, 'receipt.json'), 'utf8'));
assert.equal(artifact, receipt.sha256, 'Rebuild First-Contact.html and its receipt together.');

const full = process.argv.includes('--full');
const unexpectedRequests = [], errors = [], workers = [], phases = [];
const browser = await chromium.launch({
  executablePath: process.env.FC_CHROME || undefined,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--disable-background-networking'],
});
try {
  const context = await browser.newContext({
    viewport: { width: 900, height: 590 }, deviceScaleFactor: .5,
    offline: true, serviceWorkers: 'block',
  });
  const page = await context.newPage();
  // Software WebGL on a shared runner can take much longer than real time.
  page.setDefaultTimeout(120_000);
  page.on('pageerror', error => errors.push(error.message.slice(0, 500)));
  page.on('console', message => {
    const text = message.text().slice(0, 420);
    if (message.type() === 'warning') console.warn(text);
    if (message.type() === 'error' || text.includes('Companion unavailable')) errors.push(text);
  });
  page.on('request', request => {
    const target = request.url();
    if (target !== url && !/^(blob|data):/.test(target)) unexpectedRequests.push(target.slice(0, 160));
  });
  page.on('worker', worker => workers.push(worker.url().split(':')[0]));
  await page.addInitScript(() => {
    try { localStorage.setItem('space-dragon.visual-quality.v1', 'low'); } catch { /* optional preference */ }
  });

  const photo = name => page.screenshot({ path: join(out, name + '.jpg'), quality: 85 });
  const phase = async expected => {
    await page.waitForFunction(value => document.body.dataset.phase === value, expected, { polling: 150 });
    phases.push(expected);
    console.log('Reached', expected);
  };
  const walkTo = async goal => {
    await page.keyboard.down('w');
    try { await phase(goal); } finally { await page.keyboard.up('w'); }
  };
  const advance = () => page.keyboard.press('Space');

  await page.goto(url, { waitUntil: 'domcontentloaded' });
  await page.waitForFunction(() => {
    const game = document.querySelector('#game')?.dataset;
    return (game?.visualReady === 'true' && game.heroModel === 'person')
      || game?.assetLoaded === 'false' || game?.heroModel === 'proxy'
      || !!document.querySelector('#fc-start:not([hidden]), #render-error:not([hidden])');
  }, undefined, { polling: 150 });
  const loaded = await page.evaluate(() => ({
    ready: document.querySelector('#game')?.dataset,
    testHook: '__SPACE_DRAGON__' in window,
    online: navigator.onLine,
    labLinks: Array.from(document.links, link => link.getAttribute('href')).filter(Boolean),
  }));
  assert.equal(loaded.online, false);
  assert.equal(loaded.testHook, false);
  assert.deepEqual(loaded.labLinks, []);
  assert.equal(loaded.ready?.heroModel, 'person');
  assert.equal(loaded.ready.assetLoaded, 'true');
  assert.equal(loaded.ready.planting, 'ready', 'Load the bundled vegetation models without falling back.');
  assert.equal(loaded.ready.visualReady, 'true');
  await photo('title');
  await page.locator('#begin-sound').click();
  await phase('living-room');
  await page.waitForTimeout(800);
  await photo('desk');
  await advance();
  await phase('signal');
  await page.waitForTimeout(650);

  if (full) {
    await walkTo('backyard');
    await advance();
    await phase('suits');
    for (let i = 0; i < 5; i++) {
      await page.waitForTimeout(170);
      await advance();
    }
    await phase('scan');
    await page.waitForTimeout(550);
    await photo('scan');
    if (!(await page.locator('button[data-target="1"][aria-pressed="true"]').count())) {
      await page.keyboard.press('ArrowRight');
    }
    await advance();
    await phase('archive');
    await page.waitForTimeout(700);
    await walkTo('map');
    await photo('map');
    await page.reload();
    await page.locator('#begin-quiet').click();
    await phase('map');
  }
  assert.deepEqual(errors, []);
  assert.deepEqual(unexpectedRequests, []);
  assert.equal(hash(), artifact, 'The offline file changed during the test.');
  const result = { artifact, browser: browser.version(), offline: true, full, workers, errors, unexpectedRequests, phases, loaded };
  writeFileSync(join(out, 'checked.json'), JSON.stringify(result, null, 2));
  console.log('Offline check passed', result);
} finally {
  await browser.close();
}
