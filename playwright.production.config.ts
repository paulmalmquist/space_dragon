import { defineConfig } from '@playwright/test';

const previewPort = Number(process.env.SPACE_DRAGON_PREVIEW_PORT ?? 4177);
const nativeChrome = process.env.SPACE_DRAGON_NATIVE_CHROME === '1' && !process.env.CI;
// Opt-in for hosts that preinstall a Chromium build other than this Playwright's pinned revision.
const chromiumPath = process.env.SPACE_DRAGON_CHROMIUM_PATH;

/** Exercises the static artifact, where development tools must not exist. */
export default defineConfig({
  testDir: './tests',
  testMatch: ['production.spec.ts', 'navigation.production.spec.ts', 'dogfight.production.spec.ts', 'drive.production.spec.ts', 'arena.production.spec.ts', 'relay.production.spec.ts'],
  fullyParallel: false,
  workers: 1,
  timeout: process.env.CI ? 180_000 : 45_000,
  // GitHub's machines draw the 3D pictures in software, and one frame can take seconds.
  // The usual 5-second wait failed good code there. A real failure still fails, later.
  expect: { timeout: process.env.CI ? 20_000 : 5_000 },
  reporter: 'list',
  outputDir: 'artifacts/production-test-results',
  use: {
    baseURL: `http://127.0.0.1:${previewPort}/space-dragon/`,
    browserName: 'chromium',
    ...(nativeChrome ? { channel: 'chrome' } : {}),
    viewport: { width: 1440, height: 1000 },
    // Matches the CI rendering policy without changing CSS controls/layout.
    deviceScaleFactor: process.env.CI ? 0.5 : 1,
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
    launchOptions: nativeChrome ? {} : { args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'], ...(chromiumPath ? { executablePath: chromiumPath } : {}) },
  },
  webServer: {
    command: `npm run preview -- --port ${previewPort}`,
    url: `http://127.0.0.1:${previewPort}/space-dragon/`,
    reuseExistingServer: false,
  },
});
