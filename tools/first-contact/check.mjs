/**
 * node tools/first-contact/check.mjs [--full]
 * Run after build.mjs. Use Playwright Chromium by default (npx playwright
 * install chromium), or set FC_CHROME to an existing Chromium executable.
 * The short check goes to the signal. --full walks both legs, scans and
 * resumes a saved checkpoint and walks into and out of the kitchen from a
 * practice save, using only the real UI and keyboard for gameplay.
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
const unexpectedRequests = [], errors = [], workers = [], phases = [], tour = [], rooms = [];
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

  // The isolated browser profile starts beside the TV. Seed once, so the
  // story reload also tests that opening the tour preserved practice data.
  if (full) await page.addInitScript(() => {
    const key = 'space-dragon.exploration.v1';
    if (!localStorage.getItem(key)) localStorage.setItem(key, JSON.stringify({
      version: 2, player: { x: -6.4, z: 1.42, yaw: -Math.PI/2 }, collected: [],
    }));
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
  // Visit the actual production tour before play, then enter it again with
  // a checkpoint on disk. Its camera must not write to either save slot.
  const reviewHome = async (all) => {
    const store = () => page.evaluate(() => JSON.stringify(Object.entries(localStorage).sort()));
    const before = await store();
    const views = ['lounge','dining','kitchen','hall','garage','workshop','porch','front','street','workstation','threshold','lanai','pool','lakeside','lawn'];
    await page.locator('#tour-open').click();
    const modal = page.locator('#house-tour[open]');
    await modal.waitFor();
    const checkView = async expected => {
      await page.waitForFunction(value => document.querySelector('#house-tour[open]')?.dataset.shot === value, expected);
      assert.equal(await modal.locator('button[aria-current=true]').count(), 1);
      assert.equal(await modal.locator('#tour-jump').inputValue(),expected);
      if (all) tour.push(expected);
    };
    await checkView('lounge');
    if (all) {
      for (const name of views.slice(1)) {
        await page.keyboard.press('ArrowRight');
        await checkView(name);
      }
      await page.locator('#tour-next').click();
      await checkView('lounge');
      await page.keyboard.press('Escape');
    } else {
      await page.locator('#tour-jump').selectOption('garage');
      await checkView('garage');
      await page.locator('#tour-jump').selectOption('lounge');
      await page.locator('#tour-prev').click();
      await checkView('lawn');
      await page.locator('#tour-close').click();
    }
    await page.waitForFunction(() => !document.body.classList.contains('touring'));
    assert.equal(await store(),before);
    assert.equal(await page.locator('#begin-screen').isVisible(),true);
  };
  await photo('title');
  if (full) await reviewHome(true);
  await page.locator('#begin-sound').click();
  await phase('living-room');
  await page.waitForTimeout(800);
  await photo('desk');
  if (full) await page.evaluate(() => {
    const canvas = document.querySelector('#game');
    window.seenShots = [];
    const observer = new MutationObserver(() => {
      window.seenShots.push(canvas.dataset.launch || 'walk');
      if (!canvas.dataset.launch) observer.disconnect();
    });
    observer.observe(canvas,{ attributes:true, attributeFilter:['data-launch'] });
  });
  await advance();
  await phase('signal');
  let launch = [];
  if (full) {
    await page.waitForFunction(() => window.seenShots.includes('walk'), undefined, {polling:100});
    launch = await page.evaluate(() => window.seenShots);
    assert.deepEqual(launch, ['launch','distress','descent','impact','walk']);
    console.log('Launch sequence', launch);
  } else await page.waitForTimeout(650);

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
    await reviewHome(false);
    await page.locator('#begin-quiet').click();
    await phase('map');
    await page.locator('#mode-explore').click();
    const room = async (name, key) => {
      if (key) await page.keyboard.down(key);
      try {
        await page.waitForFunction(value => document.querySelector('#location')?.textContent === 'HOME · ' + value,
          name, { polling: 100 });
        rooms.push(name);
        console.log('Walk around', name);
      } finally { if (key) await page.keyboard.up(key); }
    };
    await room('LIVING ROOM');
    await room('KITCHEN','w');
    await page.locator('#navigation-hud.compact-room').waitFor();
    await photo('practice-kitchen');
    await room('LIVING ROOM','s');
    await page.locator('#navigation-hud:not(.compact-room)').waitFor();
  }
  assert.deepEqual(errors, []);
  assert.deepEqual(unexpectedRequests, []);
  assert.equal(hash(), artifact, 'The offline file changed during the test.');
  const result = { artifact, browser: browser.version(), offline: true, full, workers, errors, unexpectedRequests, phases, tour, rooms, launch, loaded };
  writeFileSync(join(out, 'checked.json'), JSON.stringify(result, null, 2));
  console.log('Offline check passed', result);
} finally {
  await browser.close();
}
