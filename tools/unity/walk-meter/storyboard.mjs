// Draws the moments written by Peek's Board test: the chapter's own camera, places, people, paint and lights.
// It is a sketch for judging a shot before Unity runs: no lens blur, bloom or sky, and the shadows' edges are plain.
//   BOARD=/tmp/new.bin AT=58.9,63.7 dotnet test tools/unity/walk-meter -c Release -- "NUnit.Where=method == 'Board'"
//   node tools/unity/walk-meter/storyboard.mjs /tmp/new.bin out [--size 960] [--label After]        one picture each
//   node tools/unity/walk-meter/storyboard.mjs /tmp/old.bin /tmp/new.bin out.jpg [--columns 2]      before beside after
import { once } from 'node:events';
import { readFile, writeFile, mkdir } from 'node:fs/promises';
import { createServer } from 'node:http';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { chromium } from '@playwright/test';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../../..'), options = {}, files = [];
for (let i = 2; i < process.argv.length; i++) if (process.argv[i].startsWith('--')) options[process.argv[i].slice(2)] = process.argv[++i]; else files.push(process.argv[i]);
const out = files.pop(); // the last name is where to write
if (!out || !files.length) throw new Error('Name one or two board files and what to write.');

const ACTORS = +/Actors = (\d+)/.exec(await readFile(join(root, 'unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/StoryLook.cs'), 'utf8'))[1];
const page = `<!doctype html><meta charset="utf-8"><style>body{margin:0;background:#000}</style>
<script type="importmap">{"imports":{"three":"/three/three.module.js"}}</script>
<script type="module">
import * as THREE from 'three';
const wide = ${+(options.size ?? 960)}, high = Math.round(wide * 9 / 16), LAMPS = 12, MOON = ${+(options.moon ?? 1)};
const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setSize(wide, high, false); renderer.outputColorSpace = THREE.LinearSRGBColorSpace; renderer.toneMapping = THREE.NoToneMapping; renderer.autoClear = false;
const pictures = new Map(), loader = new THREE.TextureLoader();
const white = new THREE.DataTexture(new Uint8Array([255, 255, 255, 255]), 1, 1); white.needsUpdate = true;
async function picture(name, color) {
  if (!name || name === 'live') return null;
  if (!pictures.has(name)) pictures.set(name, new Promise(yes => loader.load('/story/' + name, map => { map.wrapS = map.wrapT = THREE.RepeatWrapping; map.anisotropy = 8; map.colorSpace = color ? THREE.SRGBColorSpace : THREE.NoColorSpace; yes(map); }, undefined, () => yes(null))));
  return pictures.get(name);
}
// Unity's space is left-handed. Everything hangs under one root turned inside out, so its numbers can stay as they are.
const common = \`
uniform vec3 eye, fogColor, skyAmbient, sideAmbient, floorAmbient, keyWay, keyColor, lampAt[\${LAMPS}], lampColor[\${LAMPS}];
uniform float lampRange[\${LAMPS}], keyShadow, fogNear, fogFar, exposure, contrast, saturation, smoothness, metal, ambientOn;
uniform vec3 baseColor, glowColor; uniform vec2 baseScale; uniform sampler2D baseMap, glowMap, shadowMap, bumpMap; uniform bool bumpOn, shaded, raw, mirrored; uniform samplerCube mirror; uniform vec3 mirrorAt; uniform float mirrorSize, mirrorPower; uniform mat4 shadowMatrix; uniform sampler2D shade; uniform vec3 shadeMiddle, shadeRight, shadeUp; uniform vec2 shadeSize;
varying vec3 place, normal_; varying vec2 uv_;
vec3 grade(vec3 c) {
  c *= exp2(exposure);
  // ACES, the usual short fit.
  mat3 a = mat3(.59719,.07600,.02840,.35458,.90834,.13383,.04823,.01566,.83777), b = mat3(1.60475,-.10208,-.00327,-.53108,1.10813,-.07276,-.07367,-.00605,1.07602);
  c = c / .6; c = max((c - .18) * (1. + contrast / 100.) + .18, 0.); float l = dot(c, vec3(.2126,.7152,.0722)); c = max(mix(vec3(l), c, 1. + saturation / 100.), 0.);
  c = a * c * .6; c = (c * (c + .0245786) - .000090537) / (c * (.983729 * c + .4329510) + .238081); c = clamp(b * c, 0., 1.);
  return mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1. / 2.4)) - .055, step(.0031308, c));
}\`;
const vertex = common + \`
void main() { vec4 w = modelMatrix * vec4(position, 1.); place = w.xyz; normal_ = normalize(mat3(modelMatrix) * normal); uv_ = uv; gl_Position = projectionMatrix * viewMatrix * w; }\`;
const fragment = common + \`
float unpack(vec4 v) { return dot(v, vec4(1., 1. / 255., 1. / 65025., 1. / 16581375.)); }
float lit(vec3 p) {
  vec4 s = shadowMatrix * vec4(p, 1.); s.xyz = s.xyz * .5 + .5; if (any(lessThan(s.xyz, vec3(0.))) || any(greaterThan(s.xyz, vec3(1.)))) return 1.;
  float all = 0.; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) all += step(s.z - .0009, unpack(texture2D(shadowMap, s.xy + vec2(x, y) / 4096.)));
  return all / 9.;
}
float past(vec3 p) { return shaded ? texture2D(shade, vec2(dot(p - shadeMiddle, shadeRight), dot(p - shadeMiddle, shadeUp)) / shadeSize + .5).r : 1.; }
vec3 shine(vec3 n, vec3 v, vec3 l, vec3 albedo, vec3 spec, float rough) {
  float nl = max(dot(n, l), 0.); vec3 h = normalize(l + v); float nh = max(dot(n, h), 0.), lh = max(dot(l, h), 0.), r2 = rough * rough, d = nh * nh * (r2 - 1.) + 1.00001;
  return (albedo + spec * (r2 / (d * d * max(.1, lh * lh) * (rough * 4. + 2.)))) * nl;
}
void main() {
  vec4 map = texture2D(baseMap, uv_ * baseScale); vec3 base = map.rgb * baseColor, n = normalize(normal_) * (gl_FrontFacing ? 1. : -1.), v = normalize(eye - place);
  if (bumpOn) {
    vec3 px = dFdx(place), py = dFdy(place); vec2 tx = dFdx(uv_), ty = dFdy(uv_); float turn = sign(tx.x * ty.y - ty.x * tx.y);
    vec3 t = normalize(px * ty.y - py * tx.y) * turn, b = normalize(py * tx.x - px * ty.x) * turn, m = texture2D(bumpMap, uv_ * baseScale).xyz * 2. - 1.;
    if (abs(tx.x * ty.y - ty.x * tx.y) > 1e-12) n = normalize(t * m.x + b * m.y + n * max(m.z, .1));
  }
  float rough = max((1. - smoothness) * (1. - smoothness), .0078); vec3 albedo = base * .96 * (1. - metal), spec = mix(vec3(.04), base, metal);
  vec3 c = texture2D(glowMap, uv_ * baseScale).rgb * glowColor;
  c += ambientOn * albedo * (n.y > 0. ? mix(sideAmbient, skyAmbient, n.y) : mix(sideAmbient, floorAmbient, -n.y));
  if (dot(keyColor, vec3(1.)) > 0.) c += shine(n, v, -keyWay, albedo, spec, rough) * keyColor * past(place) * mix(1., lit(place + n * .012), keyShadow);
  for (int i = 0; i < \${LAMPS}; i++) {
    vec3 to = lampAt[i] - place; float d2 = max(dot(to, to), 1e-4), f = d2 / max(lampRange[i] * lampRange[i], 1e-4), fade = max(1. - f * f, 0.);
    c += shine(n, v, to / sqrt(d2), albedo, spec, rough) * lampColor[i] * fade * fade / d2;
  }
  // What shiny things mirror, blurrier the rougher they are, and stronger the flatter they are seen.
  if (mirrored && all(lessThan(abs(place - mirrorAt), vec3(mirrorSize * .5)))) {
    float r = 1. - smoothness, edge = pow(1. - max(dot(n, v), 0.), 4.); vec3 way = reflect(-v, n);
    c += textureLod(mirror, vec3(way.xy, way.z), r * (1.7 - .7 * r) * 6.).rgb * mirrorPower * mix(spec, vec3(clamp(smoothness + 1. - .96 * (1. - metal), 0., 1.)), edge) / (rough * rough + 1.);
  }
  if (raw) { gl_FragColor = vec4(min(c, vec3(60.)), 1.); return; }
  float far = length(eye - place); c = mix(c, fogColor, clamp((far - fogNear) / max(fogFar - fogNear, 1.), 0., 1.));
  gl_FragColor = vec4(grade(c), 1.);
}\`;
const toLinear = c => c.map(x => x <= .04045 ? x / 12.92 : ((x + .055) / 1.055) ** 2.4), times = (c, k) => c.map(x => x * k);
async function open(url) {
  const bytes = await (await fetch(url)).arrayBuffer(), size = new DataView(bytes).getInt32(0, true), start = 4 + size + (4 - size % 4) % 4;
  const head = JSON.parse(new TextDecoder().decode(new Uint8Array(bytes, 4, size))), made = [];
  const shape = id => made[id] ??= (() => {
    const one = head.meshes[id], g = new THREE.BufferGeometry(), pack = new THREE.InterleavedBuffer(new Float32Array(bytes, start + one.at, one.points * 8), 8);
    g.setAttribute('position', new THREE.InterleavedBufferAttribute(pack, 3, 0)); g.setAttribute('normal', new THREE.InterleavedBufferAttribute(pack, 3, 3)); g.setAttribute('uv', new THREE.InterleavedBufferAttribute(pack, 2, 6));
    const all = new Uint32Array(one.parts.reduce((n, p) => n + p.count, 0)); let k = 0;
    one.parts.forEach((p, i) => { all.set(new Uint32Array(bytes, start + p.at, p.count), k); g.addGroup(k, p.count, i); k += p.count; });
    g.setIndex(new THREE.BufferAttribute(all, 1)); return g;
  })();
  return { head, shape, bytes, start };
}
const depth = new THREE.ShaderMaterial({ side: THREE.DoubleSide, vertexShader: 'varying float d; void main() { gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); d = gl_Position.z * .5 + .5; }', fragmentShader: 'varying float d; void main() { vec4 v = fract(d * vec4(1., 255., 65025., 16581375.)); v -= v.yzww * vec4(1. / 255., 1. / 255., 1. / 255., 0.); gl_FragColor = v; }' });
const cube = new THREE.WebGLCubeRenderTarget(256, { type: THREE.HalfFloatType, generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter, magFilter: THREE.LinearFilter }), taker = new THREE.CubeCamera(.1, 900, cube), nothing = new THREE.WebGLCubeRenderTarget(1);
const shadows = new THREE.WebGLRenderTarget(4096, 4096, { minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter });
const boards = await Promise.all(${JSON.stringify(files.map((_, i) => `/board-${i}.bin`))}.map(open));
window.count = boards.map(b => b.head.stills.length); window.clocks = boards.map(b => b.head.stills.map(s => [s.clock, s.scene]));
window.draw = async (which, index, label) => {
  const { head, shape, bytes, start } = boards[which], still = head.stills[index], scene = new THREE.Scene(), world = new THREE.Group(); world.scale.z = -1; scene.add(world);
  const flip = ([x, y, z]) => new THREE.Vector3(x, y, -z), q = new THREE.Quaternion(...still.turn), ahead = new THREE.Vector3(0, 0, 1).applyQuaternion(q), over = new THREE.Vector3(0, 1, 0).applyQuaternion(q);
  const eye = flip(still.eye), lens = new THREE.PerspectiveCamera(still.fov, 16 / 9, .05, Math.max(still.far, 60)); lens.position.copy(eye); lens.up.copy(flip(over.toArray())); lens.lookAt(eye.clone().add(flip(ahead.toArray()))); lens.updateMatrixWorld();
  const way = flip(still.key.way).normalize(), reach = still.key.reach, middle = eye.clone().addScaledVector(flip(ahead.toArray()), reach * .5);
  const sun = new THREE.OrthographicCamera(-reach * .62, reach * .62, reach * .62, -reach * .62, .1, 80); sun.position.copy(middle).addScaledVector(way, -40); sun.up.set(Math.abs(way.y) > .95 ? 1 : 0, Math.abs(way.y) > .95 ? 0 : 1, 0); 
  const shadowMatrix = new THREE.Matrix4(), casts = [], straight = way.clone(), across = new THREE.Vector3().crossVectors(straight, sun.up).normalize(), upward = new THREE.Vector3().crossVectors(across, straight);
  // The real moon is a disc half a degree wide. --moon 24 looks from that many points on it and averages them.
  const aimSun = k => {
    const r = MOON > 1 ? .00465 * Math.sqrt((k + .5) / MOON) : 0, a = k * 2.39996; way.copy(straight).addScaledVector(across, r * Math.cos(a)).addScaledVector(upward, r * Math.sin(a)).normalize();
    sun.position.copy(middle).addScaledVector(way, -40); sun.lookAt(middle); sun.updateMatrixWorld(); shadowMatrix.multiplyMatrices(sun.projectionMatrix, sun.matrixWorldInverse);
  };
  aimSun(0);
  const soft = still.key.shade, shade = soft ? new THREE.DataTexture(new Uint8Array(bytes, start + soft.at, soft.wide * soft.high), soft.wide, soft.high, THREE.RedFormat) : white;
  if (soft) { shade.minFilter = shade.magFilter = THREE.LinearFilter; shade.needsUpdate = true; }
  const glass = still.mirror, raw = { value: false }, mirrored = { value: false }, mirror = { value: nothing.texture };
  const lamps = still.lamps.slice(0, LAMPS), fog = still.fog ? [still.fogNear, still.fogFar] : [1e6, 2e6];
  for (const thing of still.things) {
    const looks = await Promise.all(thing.looks.map(async look => {
      const base = await picture(look.picture, true), glow = await picture(look.glowPicture, true), bumps = await picture(look.bumps, false), sees = mask => (mask & (1 << thing.layer)) !== 0;
      return new THREE.ShaderMaterial({ vertexShader: vertex, fragmentShader: fragment, side: look.thin ? THREE.DoubleSide : THREE.FrontSide, uniforms: {
        raw, mirrored, mirror, mirrorAt: { value: flip(glass?.at ?? [0, 0, 0]) }, mirrorSize: { value: glass?.size ?? 0 }, mirrorPower: { value: glass?.power ?? 0 },
        eye: { value: eye }, fogColor: { value: toLinear(still.fogColor) }, fogNear: { value: fog[0] }, fogFar: { value: fog[1] }, exposure: { value: still.exposure }, contrast: { value: still.contrast }, saturation: { value: still.saturation },
        skyAmbient: { value: toLinear(still.sky) }, sideAmbient: { value: toLinear(still.side) }, floorAmbient: { value: toLinear(still.floor) }, ambientOn: { value: thing.painted ? 0 : 1 },
        keyWay: { value: way }, keyColor: { value: sees(still.key.mask) ? times(toLinear(still.key.color), still.key.power) : [0, 0, 0] }, keyShadow: { value: still.key.shadow }, shaded: { value: !!soft }, shade: { value: shade }, shadeMiddle: { value: flip(soft?.middle ?? [0, 0, 0]) }, shadeRight: { value: flip(soft?.right ?? [1, 0, 0]) }, shadeUp: { value: flip(soft?.up ?? [0, 1, 0]) }, shadeSize: { value: soft?.size ?? [1, 1] }, shadowMap: { value: shadows.texture }, shadowMatrix: { value: shadowMatrix },
        lampAt: { value: Array.from({ length: LAMPS }, (_, i) => lamps[i] ? flip(lamps[i].at) : new THREE.Vector3(0, 1e4, 0)) }, lampRange: { value: Array.from({ length: LAMPS }, (_, i) => lamps[i]?.range ?? 1) },
        lampColor: { value: Array.from({ length: LAMPS }, (_, i) => new THREE.Vector3(...(lamps[i] && sees(lamps[i].mask) ? times(toLinear(lamps[i].color), lamps[i].power) : [0, 0, 0]))) },
        baseColor: { value: toLinear(look.color) }, baseScale: { value: look.scale }, baseMap: { value: base ?? white }, glowMap: { value: glow ?? white }, glowColor: { value: toLinear(look.glow) }, bumpMap: { value: bumps ?? white }, bumpOn: { value: !!bumps }, smoothness: { value: look.shine ? .35 : look.smooth }, metal: { value: look.metal } } });
    }));
    const mesh = new THREE.Mesh(shape(thing.mesh), looks); mesh.frustumCulled = false; mesh.userData.place = thing.layer !== ${ACTORS}; mesh.position.fromArray(thing.at); mesh.quaternion.fromArray(thing.turn); mesh.scale.fromArray(thing.size); world.add(mesh); if (thing.shadow) casts.push(mesh);
  }
  scene.updateMatrixWorld(true);
  const all = world.children.slice(), paint = all.map(m => m.material), sum = MOON > 1 ? new Float32Array(wide * high * 3) : null, seen = sum && new Uint8Array(wide * high * 4), curve = Float32Array.from({ length: 256 }, (_, i) => toLinear([i / 255])[0]);
  for (let k = 0; k < MOON; k++) {
  aimSun(k); for (const m of all) m.visible = casts.includes(m); for (const m of casts) m.material = depth;
  renderer.setRenderTarget(shadows); renderer.setClearColor(0xffffff, 1); renderer.clear(); renderer.render(scene, sun);
  all.forEach((m, i) => { m.visible = true; m.material = paint[i]; }); renderer.setRenderTarget(null);
  if (glass && k === 0) { // the family and their things are not in it, as in the game
    for (const m of all) m.visible = m.userData.place; taker.position.copy(flip(glass.at)); raw.value = true; mirrored.value = false; mirror.value = nothing.texture; renderer.setClearColor(0x04060c, 1); renderer.autoClear = true; taker.update(renderer, scene); renderer.autoClear = false;
    raw.value = false; mirrored.value = true; mirror.value = cube.texture; for (const m of all) m.visible = true; renderer.setRenderTarget(null);
  }
  const back = still.fog ? toLinear(still.fogColor) : [.004, .006, .012]; const sky = back.map(x => Math.round(255 * Math.min(1, (x * 2 ** still.exposure) ** (1 / 2.2)))); renderer.setClearColor(new THREE.Color(sky[0] / 255, sky[1] / 255, sky[2] / 255), 1); renderer.clear(); renderer.render(scene, lens);
  // Light in the air, and the soft shade under feet.
  for (const live of still.live) {
    const g = new THREE.BufferGeometry(), pack = new THREE.InterleavedBuffer(new Float32Array(bytes, start + live.at, live.points * live.wide), live.wide), dark = live.name === 'Story.shade';
    if (!dark && live.name !== 'Story.light') continue;
    g.setAttribute('position', new THREE.InterleavedBufferAttribute(pack, 3, 0)); g.setAttribute(dark ? 'disc' : 'along', new THREE.InterleavedBufferAttribute(pack, 3, 3));
    if (!dark) { g.setAttribute('ink', new THREE.InterleavedBufferAttribute(pack, 4, 6)); g.setAttribute('edge', new THREE.InterleavedBufferAttribute(pack, 2, 10)); }
    g.setIndex(new THREE.BufferAttribute(new Uint32Array(bytes, start + live.faces, live.count).slice(), 1));
    const look = dark ? new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.CustomBlending, blendSrc: THREE.ZeroFactor, blendDst: THREE.OneMinusSrcAlphaFactor, vertexShader: 'attribute vec3 disc; varying vec3 d; void main() { d = disc; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); }', fragmentShader: 'varying vec3 d; void main() { vec2 s = d.xy * d.xy; float f = clamp(1. - dot(s, s), 0., 1.); gl_FragColor = vec4(0., 0., 0., pow(d.z * f * f, .8)); }' })
      : new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcColorFactor, uniforms: { gain: { value: 2 ** still.exposure } }, vertexShader: 'attribute vec3 along; attribute vec4 ink; attribute vec2 edge; varying vec4 c; varying float e; void main() { vec4 v = modelViewMatrix * vec4(position, 1.); vec2 d = (mat3(modelViewMatrix) * along).xy; v.xy += vec2(-d.y, d.x) * inversesqrt(max(dot(d, d), .0001)) * edge.x * edge.y; gl_Position = projectionMatrix * v; c = ink; e = edge.x; }', fragmentShader: 'varying vec4 c; varying float e; uniform float gain; void main() { vec3 x = max(c.rgb, 0.) * gain * (1. - smoothstep(.14, 1., abs(e))); gl_FragColor = vec4(pow(x / (1. + x), vec3(1. / 2.2)), 1.); }' });
    const air = new THREE.Scene(), turned = new THREE.Group(); turned.scale.z = -1; const mesh = new THREE.Mesh(g, look); mesh.frustumCulled = false; turned.add(mesh); air.add(turned);
    renderer.render(air, lens); g.dispose(); look.dispose();
  }
  if (sum) { const gl = renderer.getContext(); gl.readPixels(0, 0, wide, high, gl.RGBA, gl.UNSIGNED_BYTE, seen); for (let i = 0, j = 0; i < seen.length; i += 4) { sum[j++] += curve[seen[i]]; sum[j++] += curve[seen[i + 1]]; sum[j++] += curve[seen[i + 2]]; } }
  }
  const sheet = document.createElement('canvas'); sheet.width = wide; sheet.height = high; const pen = sheet.getContext('2d'); pen.drawImage(renderer.domElement, 0, 0);
  if (sum) { const all = pen.createImageData(wide, high); for (let y = 0; y < high; y++) for (let x = 0; x < wide; x++) for (let c = 0; c < 4; c++) all.data[(y * wide + x) * 4 + c] = c === 3 ? 255 : Math.round(255 * (v => v <= .0031308 ? v * 12.92 : 1.055 * v ** (1 / 2.4) - .055)(sum[((high - 1 - y) * wide + x) * 3 + c] / MOON)); pen.putImageData(all, 0, 0); }
  if (still.bars > .001) { pen.fillStyle = '#000'; pen.fillRect(0, 0, wide, still.bars * high); pen.fillRect(0, high - still.bars * high, wide, still.bars * high); }
  const k = wide / 960, said = (label ? label + ' · ' : '') + still.scene + ' ' + still.clock.toFixed(1) + ' s · sketch, not Unity'; pen.font = 600 + ' ' + 17 * k + 'px sans-serif'; const long = pen.measureText(said).width;
  pen.fillStyle = 'rgba(8,11,16,.72)'; pen.fillRect(10 * k, high - 38 * k, long + 20 * k, 28 * k); pen.fillStyle = '#fff'; pen.fillText(said, 20 * k, high - 18 * k);
  for (const list of paint) for (const m of [].concat(list)) m.dispose(); if (soft) shade.dispose();
  return sheet.toDataURL('image/jpeg', .9);
};
window.ready = true;
</script>`;

const types = { js: 'text/javascript', jpg: 'image/jpeg', png: 'image/png' };
const server = createServer(async (request, response) => {
  try {
    const path = new URL(request.url, 'http://here').pathname, name = path.split('/').pop(), board = /^\/board-(\d+)\.bin$/.exec(path);
    const file = board ? files[+board[1]] : path.startsWith('/three/') ? join(root, 'node_modules/three/build', name) : path.startsWith('/story/') ? join(root, 'unity/SpaceDragon/StoryData', name) : null;
    response.setHeader('content-type', file ? types[name.split('.').pop()] ?? 'application/octet-stream' : 'text/html');
    response.end(file ? await readFile(file) : page);
  } catch { response.statusCode = 404; response.end(); }
});
server.listen(0, '127.0.0.1'); await once(server, 'listening');
const browser = await chromium.launch({ executablePath: process.env.SPACE_DRAGON_CHROMIUM_PATH || undefined, args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
try {
  const tab = await browser.newPage(); tab.on('pageerror', error => { console.error(String(error)); process.exitCode = 1; });
  tab.on('console', message => { if (message.type() === 'error') console.error(message.text().slice(0, 1500)); });
  await tab.goto(`http://127.0.0.1:${server.address().port}/`); await tab.waitForFunction('window.ready', null, { timeout: 120000 });
  if ((await tab.evaluate('window.count')).some(n => !n)) throw new Error('A board holds no stills. Are its AT times inside the scenes FIRST starts from?');
  const clocks = await tab.evaluate('window.clocks'), shoot = async (which, i, label) => (await tab.evaluate(([a, b, c]) => window.draw(a, b, c), [which, i, label]));
  if (files.length === 1) {
    await mkdir(out, { recursive: true });
    for (let i = 0; i < clocks[0].length; i++) await writeFile(join(out, `${String(i).padStart(2, '0')}-${clocks[0][i][1]}-${clocks[0][i][0].toFixed(2)}.jpg`), Buffer.from((await shoot(0, i, options.label ?? '')).split(',')[1], 'base64'));
  } else {
    const rows = Math.min(...clocks.map(c => c.length)), columns = +(options.columns ?? 2), cells = [];
    for (let i = 0; i < rows; i++) cells.push(await shoot(0, i, 'Before'), await shoot(1, i, 'After'));
    const sheet = await tab.evaluate(async ([cells, columns]) => {
      const all = await Promise.all(cells.map(url => new Promise(yes => { const one = new Image(); one.onload = () => yes(one); one.src = url; }))), w = all[0].width, h = all[0].height, sheet = document.createElement('canvas');
      sheet.width = w * columns + 6 * (columns - 1); sheet.height = Math.ceil(all.length / columns) * (h + 6) - 6; const pen = sheet.getContext('2d'); pen.fillStyle = '#fff'; pen.fillRect(0, 0, sheet.width, sheet.height);
      all.forEach((one, i) => pen.drawImage(one, i % columns * (w + 6), Math.floor(i / columns) * (h + 6))); return sheet.toDataURL('image/jpeg', .88);
    }, [cells, columns]);
    await writeFile(out, Buffer.from(sheet.split(',')[1], 'base64'));
  }
} finally { await browser.close(); server.close(); }
