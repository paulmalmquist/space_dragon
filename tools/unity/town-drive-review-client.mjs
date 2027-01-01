// Shared local-player observation helpers. No simulation state/pose setters.
import assert from 'node:assert/strict';
import { chromium } from '@playwright/test';
import { readFile, readdir, mkdir, writeFile } from 'node:fs/promises';
import { createReadStream } from 'node:fs';
import { createHash } from 'node:crypto';
import path from 'node:path';
export const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
export function argumentsOf(argv) {
  const result = {};
  for (let i = 0; i < argv.length; i++) {
    assert(argv[i].startsWith('--'), `Expected a named option, got ${argv[i]}`);
    const key = argv[i].slice(2);
    result[key] = argv[i + 1] && !argv[i + 1].startsWith('--') ? argv[++i] : true;
  }
  return result;
}
export async function artifactInventory(directory) {
  const result = [];
  async function visit(current) {
    for (const entry of await readdir(current, { withFileTypes: true })) {
      const file = path.join(current, entry.name);
      if (entry.isDirectory()) { await visit(file); continue; }
      if (!entry.isFile()) continue;
      const hash = createHash('sha256'); let bytes = 0;
      for await (const chunk of createReadStream(file)) { bytes += chunk.length; hash.update(chunk); }
      result.push({ path: path.relative(directory, file).replaceAll('\\', '/'), bytes, sha256: hash.digest('hex') });
    }
  }
  await visit(directory); return result;
}
export function playerState(state) {
  return Object.fromEntries(['x', 'z', 'yaw', 'speed', 'routeS', 'elapsed', 'checkpointId', 'visited', 'completed', 'assist'].map(key => [key, state[key]]));
}
export function defaultCamera(state) {
  return { position: state.cameraPosition, rotation: state.playerCameraEuler, fieldOfView: state.playerCameraFieldOfView, mode: state.cameraMode };
}
export async function openReviewClient({ output, buildRoot, url, webgl2 = false, stage, scope, requireReviewCamera = true }) {
  const target = new URL(url);
  assert(['localhost', '127.0.0.1', '[::1]'].includes(target.hostname), 'Use only the local review player.');
  const runId = new Date().toISOString().replace(/[:.]/g, '-');
  const runOutput = path.join(output, 'runs', runId);
  await mkdir(runOutput, { recursive: true });
  const report = { runId, stage, startedAt: new Date().toISOString(), result: 'RUNNING', url: target.href,
    viewport: [1280, 720], forceWebGL2: webgl2, scope, screenshots: [], pageErrors: [], consoleErrors: [], failedRequests: [], externalRequests: [] };
  report.build = JSON.parse(await readFile(path.join(buildRoot, 'town-drive-build-receipt.json'), 'utf8'));
  assert.equal(report.build.result, 'Succeeded');
  assert.equal(report.build.semanticReviewHooks, true, 'Use an explicit Development review build.');
  report.artifacts = await artifactInventory(buildRoot);
  let browser, context, page;
  async function save() {
    const json = JSON.stringify(report, null, 2) + '\n';
    await writeFile(path.join(runOutput, 'report.json'), json); await writeFile(path.join(output, 'report.json'), json);
  }
  async function send(method, arg, object = 'TownDriveRuntime') {
    return page.evaluate(({ method, arg, object }) => {
      const api = window.__SPACE_DRAGON_TOWN_DRIVE__;
      if (!api?.instance) throw Error('Unity instance is unavailable.');
      if (arg === undefined) api.instance.SendMessage(object, method);
      else api.instance.SendMessage(object, method, String(arg));
    }, { method, arg, object });
  }
  async function snapshot() {
    assert.equal(report.pageErrors.length, 0, 'No browser page exception.');
    const state = await page.evaluate(() => {
      const error = document.querySelector('#error');
      if (error && !error.hidden) throw Error(document.querySelector('#error-message')?.textContent || 'Unity failed to load.');
      const api = window.__SPACE_DRAGON_TOWN_DRIVE__;
      if (!api?.instance) return null;
      api.send('RequestSnapshot');
      if (api.lastSnapshotError) throw Error(api.lastSnapshotError);
      return api.latestSnapshot ? api.snapshot() : null;
    });
    if (state?.error) throw Error(state.error);
    return state;
  }
  async function waitState(predicate, label, timeout = 90000) {
    const end = Date.now() + timeout; let state;
    while (Date.now() < end) { state = await snapshot(); if (state && predicate(state)) return state; await delay(60); }
    throw Error(`${label} timed out. Last state: ${JSON.stringify(state)}`);
  }
  async function tap(key) { await page.keyboard.down(key); await delay(75); await page.keyboard.up(key); }
  async function capture(name, extra = {}) {
    const beforeCapture = await snapshot(), file = path.join(runOutput, `${name}.png`);
    await page.screenshot({ path: file });
    const state = await snapshot();
    const shot = { name, path: file, beforeCapture, state, ...extra };
    report.screenshots.push(shot); await save(); return shot;
  }
  async function close(error) {
    if (error) { report.result = 'FAIL'; report.error = String(error.stack || error); }
    report.finishedAt = new Date().toISOString();
    if (report.pageErrors.length || report.consoleErrors.length || report.failedRequests.length || report.externalRequests.length) report.result = 'FAIL';
    if(report.result==='FAIL')process.exitCode=1;
    await save(); await browser?.close();
    console.log(`${report.result}: ${path.join(runOutput, 'report.json')}`);
  }
  try {
    browser = await chromium.launch({ channel: 'chrome', headless: true, args: webgl2 ? ['--disable-features=WebGPUService'] : [] });
    report.browser = browser.version();
    context = await browser.newContext({ viewport: { width: 1280, height: 720 }, deviceScaleFactor: 1 });
    page = await context.newPage();
    page.on('pageerror', error => report.pageErrors.push(String(error)));
    page.on('console', message => { if (message.type() === 'error') report.consoleErrors.push(message.text()); });
    page.on('requestfailed', request => report.failedRequests.push({ url: request.url(), failure: request.failure() }));
    page.on('request', request => { const u = new URL(request.url()); if (['http:', 'https:'].includes(u.protocol) && u.origin !== target.origin) report.externalRequests.push(u.href); });
    await page.goto(target.href, { waitUntil: 'domcontentloaded', timeout: 90000 });
    await waitState(s => s.ready && (!requireReviewCamera||s.reviewCameraSupported), 'Development review player', 180000);
    await page.locator('#unity-canvas').click({ position: { x: 640, y: 360 } });
    if ((await snapshot()).paused) { await tap('Escape'); await waitState(s => !s.paused, 'startup focus resume'); }
    report.initial = await snapshot();
    if (webgl2) assert.equal(report.initial.graphicsDeviceType, 'OpenGLES3');
    await save();
    return { report, runOutput, page, context, save, send, snapshot, waitState, tap, capture, close };
  } catch (error) { await close(error); throw error; }
}
