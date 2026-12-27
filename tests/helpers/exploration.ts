import { expect } from '@playwright/test';
import type { Page } from '@playwright/test';

/** The first rendered frame can precede model loading and shader compilation.
 * Wait for three scene-ready frames before polling the simulation or sending
 * movement. Keep the regular short assertions for interactions after startup. */
export async function startExploration(page: Page, keyboardStart = false) {
  // Use the same movement profile as the long pickup route on hosted runners.
  // The visual suite exercises all four rendering settings independently.
  if (process.env.CI) {
    await page.setViewportSize({ width: 960, height: 660 });
    await page.addInitScript(() => localStorage.setItem('space-dragon.visual-quality.v1', 'low'));
  }
  await page.goto('./');
  if (keyboardStart) await page.keyboard.press('Enter');
  else await page.locator('#begin-explore').click();
  const starting = { timeout: process.env.CI ? 60_000 : 30_000 };
  const game = page.locator('#game');
  await expect(page.locator('body')).toHaveAttribute('data-mode', 'exploration', starting);
  await expect(game).toHaveAttribute('data-rendered', 'true', starting);
  await expect(game).toHaveAttribute('data-visual-ready', 'true', starting);
  await game.focus();
}
