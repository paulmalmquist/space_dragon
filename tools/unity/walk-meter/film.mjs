// Draws two films written by Peek's Film test, one above the other, on a checkered floor where a sliding foot shows.
// Real bodies, textures and movement; the light, the floor and the camera are this script's own. It is not a Unity picture.
//   FILM=/tmp/old.bin OLD=all FROM=54 TO=67 dotnet test tools/unity/walk-meter -c Release -- "NUnit.Where=method == 'Film'"
//   FILM=/tmp/new.bin         FROM=54 TO=67 dotnet test tools/unity/walk-meter -c Release -- "NUnit.Where=method == 'Film'"
//   node tools/unity/walk-meter/film.mjs /tmp/old.bin /tmp/new.bin out.mp4 [--who 1,3] [--turn 60] [--near 3.5] [--up 1.1] [--slow 2] [--from 57 --to 61] [--still 58.2,59.4]
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { readFile, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from '@playwright/test';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../../..');
const options = {}, files = [];
for (let i = 2; i < process.argv.length; i++) {
  if (process.argv[i].startsWith('--')) options[process.argv[i].slice(2)] = process.argv[++i]; else files.push(process.argv[i]);
}
const [before, after, out] = files;
if (!out) throw new Error('Name the old film, the new film and the file to write.');

const page = `<!doctype html><meta charset="utf-8"><style>body{margin:0;background:#000}</style><canvas id="sheet"></canvas>
<script type="importmap">{"imports":{"three":"/three/three.module.js"}}</script>
<script type="module">
import * as THREE from 'three';
const looks = [['paul', 'paul'], ['maria', 'maria'], ['luke', 'luke'], ['luna', 'girl'], ['lyla', 'girl']];
const options = ${JSON.stringify(options)};
const wide = 1280, high = 640;
const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setSize(wide, high, false); renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping; renderer.toneMappingExposure = 1.15;
const load = name => new Promise((yes, no) => new THREE.TextureLoader().load('/story/' + name, yes, undefined, no));
async function read(url) {
  const bytes = await (await fetch(url)).arrayBuffer(), size = new DataView(bytes).getInt32(0, true);
  const head = JSON.parse(new TextDecoder().decode(new Uint8Array(bytes, 4, size)));
  return { head, data: new Float32Array(bytes, 4 + size + (4 - size % 4) % 4) };
}
// Unity's space is left-handed. Turning z round here makes it right-handed.
const spin = (m, i, q, k) => {
  const [x, y, z, w] = [q[k], q[k + 1], q[k + 2], q[k + 3]];
  m[i] = 1 - 2 * (y * y + z * z); m[i + 1] = 2 * (x * y - w * z); m[i + 2] = 2 * (x * z + w * y);
  m[i + 3] = 2 * (x * y + w * z); m[i + 4] = 1 - 2 * (x * x + z * z); m[i + 5] = 2 * (y * z - w * x);
  m[i + 6] = 2 * (x * z - w * y); m[i + 7] = 2 * (y * z + w * x); m[i + 8] = 1 - 2 * (x * x + y * y);
};
class Film {
  constructor({ head, data }, skins) {
    this.head = head; this.data = data; this.scene = new THREE.Scene(); this.scene.background = new THREE.Color(0x9fb2c4);
    this.scene.add(new THREE.HemisphereLight(0xdfeaff, 0x5b5348, 1.5));
    const sun = this.sun = new THREE.DirectionalLight(0xfff1dc, 3.2); sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.bias = -.0004; sun.shadow.normalBias = .01;
    Object.assign(sun.shadow.camera, { left: -4, right: 4, top: 4, bottom: -4, near: 1, far: 30 }); this.scene.add(sun, sun.target);
    const { at, low, step, wide } = head.ground, land = new THREE.BufferGeometry(), place = new Float32Array(wide * wide * 3), uv = new Float32Array(wide * wide * 2), faces = [];
    for (let i = 0; i < wide * wide; i++) {
      const x = low + i % wide * step, z = low + Math.floor(i / wide) * step;
      place.set([x, data[at / 4 + i], -z], i * 3); uv.set([x * 2, z * 2], i * 2);
      if (i % wide < wide - 1 && i < wide * (wide - 1)) faces.push(i, i + 1, i + wide, i + 1, i + wide + 1, i + wide);
    }
    land.setAttribute('position', new THREE.BufferAttribute(place, 3)); land.setAttribute('uv', new THREE.BufferAttribute(uv, 2)); land.setIndex(faces); land.computeVertexNormals();
    const tile = document.createElement('canvas'); tile.width = tile.height = 128; const paint = tile.getContext('2d');
    paint.fillStyle = '#8d9088'; paint.fillRect(0, 0, 128, 128); paint.fillStyle = '#75786f'; paint.fillRect(0, 0, 64, 64); paint.fillRect(64, 64, 64, 64);
    const checks = new THREE.CanvasTexture(tile); checks.wrapS = checks.wrapT = THREE.RepeatWrapping; checks.colorSpace = THREE.SRGBColorSpace; checks.anisotropy = 8;
    const floor = new THREE.Mesh(land, new THREE.MeshStandardMaterial({ map: checks, roughness: 1 })); floor.receiveShadow = true; this.scene.add(floor);
    this.people = head.people.map((one, who) => {
      let k = one.at / 4; const take = n => data.subarray(k, k += n), n = one.points;
      const place = take(n * 3), normal = take(n * 3), uv = take(n * 2), weight = take(n * 8), rest = take(one.bones * 7), order = take(one.parts[0] + one.parts[1]);
      // Every point and normal, seen from the rest pose of each bone that moves it.
      const m = new Float64Array(one.bones * 9); for (let b = 0; b < one.bones; b++) spin(m, b * 9, rest, b * 7 + 3);
      const near = new Float32Array(n * 24);
      for (let i = 0; i < n; i++) for (let j = 0; j < 4; j++) {
        const b = weight[i * 8 + j], r = b * 9, at = i * 24 + j * 6, x = place[i * 3] - rest[b * 7], y = place[i * 3 + 1] - rest[b * 7 + 1], z = place[i * 3 + 2] - rest[b * 7 + 2], nx = normal[i * 3], ny = normal[i * 3 + 1], nz = normal[i * 3 + 2];
        near[at] = m[r] * x + m[r + 3] * y + m[r + 6] * z; near[at + 1] = m[r + 1] * x + m[r + 4] * y + m[r + 7] * z; near[at + 2] = m[r + 2] * x + m[r + 5] * y + m[r + 8] * z;
        near[at + 3] = m[r] * nx + m[r + 3] * ny + m[r + 6] * nz; near[at + 4] = m[r + 1] * nx + m[r + 4] * ny + m[r + 7] * nz; near[at + 5] = m[r + 2] * nx + m[r + 5] * ny + m[r + 8] * nz;
      }
      const shape = new THREE.BufferGeometry(), faces = new Uint32Array(order.length);
      for (let i = 0; i < order.length; i += 3) { faces[i] = order[i]; faces[i + 1] = order[i + 2]; faces[i + 2] = order[i + 1]; }
      shape.setAttribute('position', new THREE.BufferAttribute(new Float32Array(n * 3), 3)); shape.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(n * 3), 3));
      shape.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(uv), 2)); shape.setIndex(new THREE.BufferAttribute(faces, 1)); shape.addGroup(0, one.parts[0], 0); shape.addGroup(one.parts[0], one.parts[1], 1);
      const mesh = new THREE.Mesh(shape, skins[who]); mesh.castShadow = mesh.receiveShadow = true; mesh.frustumCulled = false; this.scene.add(mesh);
      return { n, weight, near, mesh, bones: one.bones, m: new Float64Array(one.bones * 9) };
    });
    this.each = 8 + this.people.reduce((sum, one) => sum + 1 + one.bones * 7, 0);
  }
  row(frame) { const k = this.head.film.at / 4 + frame * this.each; return this.data.subarray(k, k + this.each); }
  /** Where somebody's hips are, in Unity's space. */
  hips(frame, who) { const row = this.row(frame); let k = 8; for (let i = 0; i < who; i++) k += 1 + this.people[i].bones * 7; return [row[k + 1], row[k + 2], row[k + 3], row[k]]; }
  pose(frame) {
    const row = this.row(frame); let k = 8;
    for (const one of this.people) {
      one.mesh.visible = row[k++] > 0; const bones = row.subarray(k, k += one.bones * 7), { m, weight, near, n } = one; if (!one.mesh.visible) continue;
      for (let b = 0; b < one.bones; b++) spin(m, b * 9, bones, b * 7 + 3);
      const place = one.mesh.geometry.attributes.position, normal = one.mesh.geometry.attributes.normal;
      for (let i = 0; i < n; i++) {
        let x = 0, y = 0, z = 0, nx = 0, ny = 0, nz = 0;
        for (let j = 0; j < 4; j++) {
          const w = weight[i * 8 + 4 + j]; if (w === 0) continue;
          const b = weight[i * 8 + j], r = b * 9, a = i * 24 + j * 6, p = near[a], q = near[a + 1], s = near[a + 2], t = near[a + 3], u = near[a + 4], v = near[a + 5];
          x += w * (bones[b * 7] + m[r] * p + m[r + 1] * q + m[r + 2] * s); y += w * (bones[b * 7 + 1] + m[r + 3] * p + m[r + 4] * q + m[r + 5] * s); z += w * (bones[b * 7 + 2] + m[r + 6] * p + m[r + 7] * q + m[r + 8] * s);
          nx += w * (m[r] * t + m[r + 1] * u + m[r + 2] * v); ny += w * (m[r + 3] * t + m[r + 4] * u + m[r + 5] * v); nz += w * (m[r + 6] * t + m[r + 7] * u + m[r + 8] * v);
        }
        place.array[i * 3] = x; place.array[i * 3 + 1] = y; place.array[i * 3 + 2] = -z; normal.array[i * 3] = nx; normal.array[i * 3 + 1] = ny; normal.array[i * 3 + 2] = -nz;
      }
      place.needsUpdate = normal.needsUpdate = true;
    }
  }
}
const skins = await Promise.all(looks.map(([body, head]) => Promise.all([body + '_body', head + '_head'].map(async name => {
  const [map, bumps] = await Promise.all([load(name + '.jpg'), load(name + '_n.jpg')]); map.colorSpace = THREE.SRGBColorSpace; map.anisotropy = 8;
  return new THREE.MeshStandardMaterial({ map, normalMap: bumps, roughness: .82, side: THREE.DoubleSide });
}))));
const films = [new Film(await read('/before.bin'), skins), new Film(await read('/after.bin'), skins)];
const who = (options.who ?? '0,1,2,3,4').split(',').map(Number), turn = (options.turn ?? 60) * Math.PI / 180, near = +(options.near ?? 4), up = +(options.up ?? 1.2);
const { frames, seconds } = films[1].head.film, sheet = document.getElementById('sheet'), pen = sheet.getContext('2d'); sheet.width = wide; sheet.height = high * 2;
const middle = frame => { let x = 0, z = 0, all = 0; for (let f = Math.max(0, frame - 15); f <= Math.min(frames - 1, frame + 15); f++) for (const i of who) { const at = films[1].hips(f, i); if (at[3] > 0) { x += at[0]; z += at[2]; all++; } } return [x / all, z / all]; };
const lens = new THREE.PerspectiveCamera(32, wide / high, .1, 80);
window.film = { frames, seconds, start: films[1].row(0)[0], clock: frame => films[1].row(frame)[0] };
window.draw = frame => {
  const [x, z] = middle(frame), ground = films[1].hips(frame, who[0])[1] * 0;
  lens.position.set(x + Math.sin(turn) * near, ground + up, -(z + Math.cos(turn) * near)); lens.lookAt(x, ground + (+(options.look ?? .75)), -z);
  films.forEach((film, i) => {
    film.pose(frame); film.sun.position.set(x + 5, 9, -z + 4); film.sun.target.position.set(x, 0, -z); renderer.render(film.scene, lens);
    pen.drawImage(renderer.domElement, 0, i * high);
    pen.font = '600 30px sans-serif'; pen.fillStyle = 'rgba(12,16,22,.72)'; pen.fillRect(20, i * high + 20, i ? 104 : 126, 48); pen.fillStyle = '#fff'; pen.fillText(i ? 'After' : 'Before', 34, i * high + 54);
  });
  pen.font = '22px sans-serif'; pen.fillStyle = 'rgba(12,16,22,.6)'; const said = 'Drawn by the walk meter, not Unity · ' + films[1].row(frame)[0].toFixed(2) + ' s'; const long = pen.measureText(said).width; pen.fillRect(wide - long - 36, high * 2 - 50, long + 24, 36); pen.fillStyle = '#fff'; pen.fillText(said, wide - long - 24, high * 2 - 25);
  return sheet.toDataURL('image/jpeg', .93);
};
window.ready = true;
</script>`;

const types = { js: 'text/javascript', jpg: 'image/jpeg', png: 'image/png' };
const server = createServer(async (request, response) => {
  try {
    const path = new URL(request.url, 'http://here').pathname, name = path.split('/').pop();
    const file = path === '/before.bin' ? before : path === '/after.bin' ? after
      : path.startsWith('/three/') ? join(root, 'node_modules/three/build', name) : path.startsWith('/story/') ? join(root, 'unity/SpaceDragon/StoryData', name) : null;
    response.setHeader('content-type', file ? types[name.split('.').pop()] ?? 'application/octet-stream' : 'text/html');
    response.end(file ? await readFile(file) : page);
  } catch { response.statusCode = 404; response.end(); }
});
server.listen(0, '127.0.0.1'); await once(server, 'listening');
const browser = await chromium.launch({ executablePath: process.env.SPACE_DRAGON_CHROMIUM_PATH || undefined, args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
try {
  const tab = await browser.newPage(); tab.on('pageerror', error => { console.error(String(error)); process.exitCode = 1; });
  tab.on('console', message => { if (message.type() === 'error') console.error(message.text()); });
  await tab.goto(`http://127.0.0.1:${server.address().port}/`); await tab.waitForFunction('window.ready', null, { timeout: 60000 });
  const { frames, seconds, start } = await tab.evaluate('window.film'), frame = at => Math.max(0, Math.min(frames - 1, Math.round((at - start) / seconds)));
  const picture = async i => Buffer.from((await tab.evaluate(`window.draw(${i})`)).split(',')[1], 'base64');
  if (options.still) {
    for (const at of options.still.split(',').map(Number)) await writeFile(out.replace(/\.\w+$/, `-${at.toFixed(2)}.jpg`), await picture(frame(at)));
  } else {
    const rate = 1 / seconds / (+(options.slow ?? 1));
    const encoder = spawn('ffmpeg', ['-v', 'error', '-y', '-f', 'image2pipe', '-c:v', 'mjpeg', '-framerate', String(rate), '-i', '-', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '21', '-preset', 'medium', '-movflags', '+faststart', out], { stdio: ['pipe', 'inherit', 'inherit'] });
    const last = options.to ? frame(+options.to) : frames - 1;
    for (let i = options.from ? frame(+options.from) : 0; i <= last; i++) if (!encoder.stdin.write(await picture(i))) await once(encoder.stdin, 'drain');
    encoder.stdin.end(); const [code] = await once(encoder, 'close'); if (code) throw new Error('ffmpeg failed');
  }
} finally { await browser.close(); server.close(); }
