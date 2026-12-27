// Launch the distributed file from disk with networking disabled. Drive the actual UI,
// including multi-input handoff, without a development server or test-only game hooks.
import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { mkdir } from 'node:fs/promises';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const output = resolve('artifacts/relay');
await mkdir(output, { recursive: true });
const file = resolve(process.argv[2] ?? output + '/Space-Dragon-Relay-Run.html');
const browser = await chromium.launch({
  executablePath: process.env.SPACE_DRAGON_CHROMIUM_PATH,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
});
const page = await browser.newPage({ viewport: { width: 390, height: 844 }, hasTouch: true, offline: true });
const failures = [];
page.on('pageerror', error => failures.push(error.message));
page.on('request', request => { if (/^https?:/.test(request.url())) failures.push(request.url()); });
page.on('console', message => { if (message.type() === 'error') failures.push(message.text().slice(0, 300)); });
const phase = value => page.waitForSelector('body[data-phase=' + value + ']', { timeout: 150_000 });
const shot = name => page.screenshot({ path: output + '/' + name + '.jpg', quality: 90, timeout: 60_000 });
const pad = (axis, cross = false, trigger = false) => page.evaluate(([axis, cross, trigger]) => {
  const input = {
    mapping: 'standard', connected: true, axes: [0,axis,0,0],
    buttons: Array.from({ length: 17 }, (_, i) => ({ value: Number((i === 0 && cross) || (i === 7 && trigger)) })),
  };
  Object.defineProperty(navigator, 'getGamepads', { configurable: true, value: () => [input] });
}, [axis, cross, trigger]);

try {
  await page.goto(pathToFileURL(file).href, { timeout: 90_000 });
  await phase('intro');
  await shot('phone');
  await page.tap('#go');
  await phase('run');
  const stick = await page.locator('#joystick').boundingBox();
  const cdp = await page.context().newCDPSession(page);
  await cdp.send('Input.dispatchTouchEvent', {
    type: 'touchStart', touchPoints: [{ x: stick.x + stick.width/2, y: stick.y + 9 }],
  });
  await page.waitForFunction(() => Number(document.getElementById('speed').textContent) > 4, undefined, { timeout: 60_000 });
  await shot('touch');
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await page.tap('#pause');
  await phase('paused');
  await page.setViewportSize({ width: 800, height: 500 });
  await pad(0, true);
  await phase('run');
  await pad(-1, false, true);
  await page.waitForSelector('body[data-signals="1"]', { timeout: 60_000 });
  await pad(-1, true, true);
  await page.waitForSelector('body[data-swings="1"]', { timeout: 30_000 });
  await pad(-1, false, true);
  await phase('summit');
  await pad(0, true);
  await phase('flight');
  await pad(0, false, true);
  await shot('dragon');
  await phase('finish');
  await shot('home');
  assert.equal(await page.getAttribute('body', 'data-rings'), '2');
  await page.tap('#again');
  await phase('flight');
  await page.keyboard.press('Escape');
  await phase('paused');
  await page.tap('#again');
  await phase('run');
  await page.waitForSelector('body[data-signals="0"]');
  assert.deepEqual(failures, []);
  console.log('Verified offline launch, touch, controller, return, reflight and restart.');
} catch (error) {
  console.error(failures);
  await shot('failure').catch(() => {});
  throw error;
} finally {
  await browser.close();
}
