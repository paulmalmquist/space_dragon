import { test, expect } from '@playwright/test';
import type { Page } from '@playwright/test';
import type { createFirstContact } from '../src/game/scene';

type Snapshot = ReturnType<ReturnType<typeof createFirstContact>['snapshot']>;
const snapshot = (page: Page) => page.evaluate(() =>
  (window as unknown as { __SPACE_DRAGON__: { snapshot(): Snapshot } }).__SPACE_DRAGON__.snapshot());
const saves = (page: Page) => page.evaluate(() => Object.fromEntries(Object.entries(localStorage).filter(([key]) => key !== 'space-dragon.visual-quality.v1')));

test('quality, fixed cameras and measurements preserve story rewards and resume safely', async ({ page }) => {
  test.setTimeout(process.env.CI ? 210_000 : 120_000);
  // Keep all four profiles and the real frame sampler. A smaller test window
  // reduces software rasterization work without changing desktop measurements.
  if (process.env.CI) await page.setViewportSize({ width: 960, height: 660 });
  const errors: string[] = [];
  const external: string[] = [];
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', event => {
    if (event.type() === 'error' && /shader|compil|program link/i.test(event.text())) errors.push(event.text());
  });
  page.on('request', request => { if (/^https?:/.test(request.url()) && new URL(request.url()).hostname !== '127.0.0.1') external.push(request.url()); });
  await page.goto('./');
  await page.locator('#begin-quiet').click();
  await expect(page.locator('#game')).toHaveAttribute('data-asset-loaded', 'true', { timeout: 30000 });
  await expect(page.locator('#game')).toHaveAttribute('data-planting', 'ready', { timeout: 30000 });
  await page.locator('#action').click();
  await page.locator('#action').click();
  const saved = await saves(page);
  await page.locator('#visual-review summary').click();
  await page.locator('#reduce-motion').check();
  for (const quality of ['low', 'balanced', 'high', 'cinematic']) {
    await page.locator('#visual-quality').selectOption(quality);
    await page.locator('#visual-shot').selectOption('arrival');
    await expect.poll(async () => (await snapshot(page)).visual.ready, { timeout: 30000 }).toBe(true);
    expect((await snapshot(page)).visual).toMatchObject({ quality, shot: 'arrival' });
    expect(await saves(page)).toEqual(saved);
    expect((await snapshot(page)).performance.renderWidth).toBeGreaterThan(0);
  }
  await page.locator('#visual-quality').selectOption('low');
  await page.locator('#performance-visible').check();
  await expect(page.locator('#performance-overlay')).toBeVisible();
  // Changing quality restarts the sampler. Allow 60 complete warmup intervals
  // before the six measured ones, even on a shared software renderer.
  await expect.poll(async () => (await snapshot(page)).performance.sampleCount, {
    timeout: process.env.CI ? 90_000 : 30_000,
  }).toBeGreaterThan(5);
  const measured = (await snapshot(page)).performance;
  expect(measured.p95FrameMs).toBeGreaterThanOrEqual(measured.medianFrameMs);
  expect(measured.drawCalls).toBeGreaterThan(0);
  await page.locator('#pause').click();
  const paused = await snapshot(page);
  await page.waitForTimeout(250);
  expect((await snapshot(page)).frames).toBe(paused.frames);
  await page.locator('#resume').click();
  await page.locator('#performance-reset').click();
  expect((await snapshot(page)).performance.sampleCount).toBeLessThan(5);
  await page.locator('#action').click();
  expect((await snapshot(page)).visual.shot).toBeNull();
  await expect(page.locator('body')).toHaveAttribute('data-phase', 'suits');
  await page.reload();
  await expect(page.locator('#visual-quality')).toHaveValue('low');
  await page.locator('#begin-quiet').click();
  await expect(page.locator('body')).toHaveAttribute('data-phase', 'suits');
  expect(errors).toEqual([]);
  expect(external).toEqual([]);
});

test('visual review returns to walking and invalid preferences fail safely', async ({ page }) => {
  test.setTimeout(90000);
  await page.addInitScript(() => localStorage.setItem('space-dragon.visual-quality.v1', 'unknown-quality'));
  await page.goto('./');
  await expect(page.locator('#visual-quality')).toHaveValue('balanced');
  await page.locator('#begin-quiet').click();
  await page.locator('#visual-review summary').click();
  await page.locator('#visual-shot').selectOption('reveal');
  const before = await saves(page);
  await page.locator('#mode-explore').click();
  expect((await snapshot(page)).visual.shot).toBeNull();
  await expect(page.locator('#visual-shot')).toBeDisabled();
  const initial = (await snapshot(page)).navigation.state.player;
  await page.locator('#game').focus();
  await page.keyboard.down('w');
  try {
    // The hero accelerates from rest and software rendering advances capped simulation
    // frames slower than wall time, so wait for the distance instead of a fixed delay.
    await expect.poll(async () => {
      const after = (await snapshot(page)).navigation.state.player;
      return Math.hypot(after.x - initial.x, after.z - initial.z);
    }, { timeout: 15_000 }).toBeGreaterThan(0.15);
  } finally { await page.keyboard.up('w'); }
  await page.locator('#visual-quality').selectOption('high');
  expect((await snapshot(page)).navigation.enabled).toBe(true);
  // Walking owns its independent save; visual controls cannot create campaign rewards.
  const afterSaves = await saves(page);
  for (const [key, value] of Object.entries(before)) expect(afterSaves[key]).toBe(value);
});

test('a missing tree still leaves a furnished, playable route to the pod', async ({ page }) => {
  await page.route('**/drive/vegetation/hedge-distant.glb', route => route.abort());
  await page.addInitScript(() => localStorage.setItem('space-dragon.visual-quality.v1', 'low'));
  await page.goto('./');
  await page.locator('#begin-quiet').click();
  await expect(page.locator('#game')).toHaveAttribute('data-planting', 'fallback', { timeout: 30000 });
  await page.locator('#action').click();
  await page.locator('#action').click();
  await expect(page.locator('body')).toHaveAttribute('data-phase', 'backyard');
  await expect.poll(async () => (await snapshot(page)).visual.ready, { timeout: 30000 }).toBe(true);
  expect((await snapshot(page)).pod.loaded).toBe(true);
});
