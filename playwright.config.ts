import { defineConfig } from '@playwright/test';

const testPort = Number(process.env.SPACE_DRAGON_TEST_PORT ?? 5175);
// Opt-in local device verification; CI keeps deterministic software rendering.
const nativeChrome = process.env.SPACE_DRAGON_NATIVE_CHROME === '1' && !process.env.CI;
// Opt-in for hosts that preinstall a Chromium build other than this Playwright's pinned revision.
const chromiumPath = process.env.SPACE_DRAGON_CHROMIUM_PATH;

export default defineConfig({
  testDir: './tests',
  testMatch: ['first-contact.spec.ts', 'visual-foundation.spec.ts', 'navigation.spec.ts', 'traversal.spec.ts', 'arena.spec.ts', 'gamepad.spec.ts', 'dogfight.spec.ts', 'word-lock.spec.ts', 'cockpit.spec.ts', 'drive.spec.ts', 'drive-traffic.spec.ts', 'mechanical.spec.ts', 'asteroid-crash.spec.ts'],
  fullyParallel: false,
  workers: 1,
  timeout: process.env.CI ? 180_000 : 45_000,
  // GitHub's machines draw the 3D pictures in software, and one frame can take seconds.
  // The usual 5-second wait failed good code there. A real failure still fails, later.
  expect: { timeout: process.env.CI ? 20_000 : 5_000 },
  reporter: 'list',
  outputDir: 'artifacts/test-results',
  use: {
    baseURL: `http://127.0.0.1:${testPort}/space-dragon/`,
    browserName: 'chromium',
    ...(nativeChrome ? { channel: 'chrome' } : {}),
    viewport: { width: 1440, height: 1000 },
    // Preserve CSS input coordinates; software-rendered CI uses fewer pixels.
    // Native device measurements keep full resolution.
    deviceScaleFactor: process.env.CI ? 0.5 : 1,
    hasTouch: true,
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
    // Deterministic software rendering in automation; not a hardware benchmark.
    launchOptions: nativeChrome ? {} : { args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'], ...(chromiumPath ? { executablePath: chromiumPath } : {}) },
  },
  webServer: {
    command: `npm run dev -- --port ${testPort}`,
    url: `http://127.0.0.1:${testPort}/space-dragon/`,
    env: { SPACE_DRAGON_TESTING: '1' },
    reuseExistingServer: false,
  },
});
