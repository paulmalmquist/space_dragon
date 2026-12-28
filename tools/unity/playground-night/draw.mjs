#!/usr/bin/env node
// Draws moments of the filmed Playground minute from what Sketch.cs wrote down, and measures how dark they are.
//   SKETCH=/tmp/night dotnet test tools/unity/playground-night --filter Sketch
//   node tools/unity/playground-night/draw.mjs /tmp/night/pictures 2,5.4,10,14,18,24,30,42,50 /tmp/night/now /tmp/night/night
// Times are seconds into the film. The light follows Unity's own formulas (page.mjs), but this is a sketch, not the player.
// WIDE=1920 draws larger pictures.
import { spawnSync } from 'node:child_process';
import { once } from 'node:events';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from '@playwright/test';

const here = dirname(fileURLToPath(import.meta.url)), root = resolve(here, '../../..');
const assets = join(root, 'unity/SpaceDragon/Assets/SpaceDragon');
const [out, times, ...scenes] = process.argv.slice(2);
if (!out || !times || !scenes.length) { console.error('draw.mjs OUT TIMES SCENE [SCENE ...]'); process.exit(2); }
const wide = Number(process.env.WIDE ?? 960);

const folders = {
  three: join(root, 'node_modules/three/build'), addons: join(root, 'node_modules/three/examples/jsm'),
  surface: join(assets, 'Imported/Surfaces'), imported: join(assets, 'Imported'), hero: join(assets, 'Playground/Imported/Characters'), page: here,
};
const kinds = { js: 'text/javascript', mjs: 'text/javascript', png: 'image/png', json: 'application/json', gltf: 'model/gltf+json' };
const shell = `<!doctype html><meta charset="utf-8"><script type="importmap">{"imports":{"three":"/three/three.module.js","three/addons/":"/addons/"}}</script><script type="module" src="/page/page.mjs"></script>`;
const server = createServer(async (ask, answer) => {
  const [, first, ...rest] = new URL(ask.url, 'http://x').pathname.split('/');
  if (!first) { answer.setHeader('content-type', 'text/html'); answer.end(shell); return; }
  const folder = first === 'scene' ? resolve(scenes[Number(rest.shift())]) : folders[first];
  try {
    if (!folder || rest.includes('..')) throw new Error('no such place');
    let body = await readFile(join(folder, ...rest));
    // Git LFS may have left a note in place of the pod's model. Fetch the real one if this machine can.
    if (body.subarray(0, 40).toString().startsWith('version https://git-lfs')) body = spawnSync('git', ['lfs', 'smudge'], { cwd: root, input: body, maxBuffer: 1 << 28, timeout: 30000 }).stdout ?? body;
    answer.setHeader('content-type', kinds[rest.at(-1).split('.').pop()] ?? 'application/octet-stream'); answer.end(body);
  } catch { answer.statusCode = 404; answer.end(); }
});
server.listen(0, '127.0.0.1'); await once(server, 'listening');
const browser = await chromium.launch({
  ...(process.env.SPACE_DRAGON_CHROMIUM_PATH ? { executablePath: process.env.SPACE_DRAGON_CHROMIUM_PATH } : {}),
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'],
});
try {
  await mkdir(out, { recursive: true });
  console.log('share of the picture nearly black (lightness under 5), burned out (over 97), and its middle lightness');
  for (const [index, scene] of scenes.entries()) {
    const name = basename(scene), tab = await browser.newPage();
    tab.on('pageerror', error => { console.error(String(error)); process.exitCode = 1; });
    tab.on('console', line => { if (line.type() === 'error' && !line.text().includes('404')) { console.error(line.text().slice(0, 1500)); process.exitCode = 1; } });
    await tab.goto(`http://127.0.0.1:${server.address().port}/`);
    await tab.waitForFunction('window.open_', null, { timeout: 60000 });
    await tab.evaluate(([at, size]) => window.open_(at, size), [`/scene/${index}`, wide]);
    const all = [];
    for (const time of times.split(',').map(Number)) {
      const { url, black, burnt, middle } = await tab.evaluate(at => window.draw(at), time);
      const label = time.toFixed(1).padStart(4, '0'); all.push([black, burnt, middle]);
      await writeFile(join(out, `${label}-${name}.png`), Buffer.from(url.split(',')[1], 'base64'));
      console.log(`${name.padEnd(8)} ${label} s  ${black.toFixed(1).padStart(5)}%  ${burnt.toFixed(1).padStart(4)}%  ${middle.toFixed(1).padStart(5)}`);
    }
    const mean = all[0].map((_, i) => all.reduce((sum, one) => sum + one[i], 0) / all.length);
    console.log(`${name.padEnd(8)} mean    ${mean[0].toFixed(1).padStart(5)}%  ${mean[1].toFixed(1).padStart(4)}%  ${mean[2].toFixed(1).padStart(5)}`);
    await tab.close();
  }
} finally { await browser.close(); server.close(); }
