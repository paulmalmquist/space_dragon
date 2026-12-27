/**
 * node tools/town-drive-offline/build.mjs
 * Requires npm ci and hydrated Git LFS files. Builds from the production
 * Town Drive entry without rewriting the working tree or copying public/.
 */
import assert from 'node:assert/strict';
import { mkdirSync, readFileSync as read, realpathSync, renameSync, writeFileSync as write } from 'node:fs';
import { basename, join, sep } from 'node:path';
import { gzipSync } from 'node:zlib';
import { build, normalizePath } from 'vite';
import { checkout, fingerprint, sha256 } from '../review/stamp.mjs';

const root = realpathSync(join(import.meta.dirname, '../..'));
const out = join(root, 'artifacts/town-drive-offline');
const file = join(out, 'Town-Drive.html');
const entry = join(root, 'src/game/drive');
const publicAssets = join(root, 'public/assets');
const graph = () => fingerprint(root, [
  'package.json', 'package-lock.json', 'tsconfig.json', 'src/game/drive', 'src/game/gamepad.ts',
  'src/style.css', 'src/reference-label.ts', 'public/assets/drive', 'public/assets/pod/decoder/LICENSE-Babylon.md',
  'tools/town-drive-offline/build.mjs', 'tools/review/stamp.mjs',
]);
const sourceSha256 = graph();
const git = checkout(root);
mkdirSync(out, { recursive: true });
process.env.NODE_ENV = 'production';

const manifest = {};
function asset(relative) {
  const path = join(publicAssets, relative);
  assert.ok(path.startsWith(publicAssets + sep));
  assert.equal(realpathSync(path), path, 'Refuse asset symlinks');
  const bytes = read(path);
  assert.ok(bytes.length && !bytes.subarray(0, 40).toString().includes('git-lfs'), relative + ' needs git lfs pull');
  manifest[relative] = { bytes: bytes.length, sha256: sha256(bytes) };
  return bytes;
}

const surfaces = JSON.parse(asset('drive/materials/PROVENANCE.json'));
const plants = JSON.parse(asset('drive/vegetation/PROVENANCE.json'));
const people = JSON.parse(asset('drive/pedestrians/PROVENANCE.json'));
const published = new Map([
  ...surfaces.files, ...plants.files,
  ...people.exports.map(record => ({ ...record, path: 'assets/drive/pedestrians/' + record.file })),
].map(record => [record.path, record]));
const extensions = ['EXT_texture_webp', 'KHR_materials_ior', 'KHR_materials_specular', 'KHR_texture_transform'];
const assets = {};
function pack(path, type) {
  // Paths come exclusively from the hardcoded list below. Provenance files
  // verify promoted bytes, never nominate input files or network locations.
  const source = asset('drive/' + path);
  const { bytes, sha256: hash } = published.get('assets/drive/' + path) ?? {};
  assert.deepEqual(manifest['drive/' + path], { bytes, sha256: hash }, 'Unexpected promoted asset ' + path);
  if (type === 'model/gltf-binary') {
    assert.equal(source.toString('ascii', 0, 4), 'glTF');
    assert.equal(source.readUInt32LE(8), source.length);
    const gltf = JSON.parse(source.subarray(20, 20 + source.readUInt32LE(12)));
    for (const item of [...gltf.buffers, ...(gltf.images ?? [])]) assert.equal(item.uri, undefined, path + ' has an external dependency');
    for (const ext of gltf.extensionsUsed ?? []) assert.ok(extensions.includes(ext), 'Unsupported glTF extension ' + ext);
  }
  assets[path] = [type, source.toString('base64')];
}
for (const kind of ['asphalt', 'plaster', 'concrete', 'grass', 'wood', 'fabric', 'bark']) {
  for (const map of ['albedo', 'normal', 'roughness']) pack('materials/' + kind + '-' + map + '.webp', 'image/webp');
}
pack('sky/daylight-512.env', 'application/octet-stream');
for (const kind of ['palm', 'canopy', 'hedge']) {
  for (const suffix of ['', '-distant']) pack('vegetation/' + kind + suffix + '.glb', 'model/gltf-binary');
}
for (const kind of ['adult-female', 'adult-male']) pack('pedestrians/' + kind + '.glb', 'model/gltf-binary');

const osm = JSON.parse(read(join(entry, 'neighborhood-source.json')));
const engineVersion = JSON.parse(read(join(root, 'node_modules/@babylonjs/core/package.json'))).version;
const credits = [
  'Space Dragon · Town Drive\nOffline desktop edition. Checkpoints stay in this browser when local storage is available.',
  'Map data © ' + osm.source + ' · Open Database License 1.0 (' + osm.license + ')\n' +
    osm.attributionUrl + '\nhttps://opendatacommons.org/licenses/odbl/1-0/\n' +
    'Local roads, intersections and neighborhood context adapted for play. The outer loop is compressed.',
  surfaces.credit + ' · ' + surfaces.license + '\n' + surfaces.licenseUrl + '\n' +
    surfaces.assets.map(item => item.id + ' · ' + Object.keys(item.authors).join(', ') + '\n' + item.url).join('\n'),
  'Vegetation\n' + plants.sources.map(item => item.name + ' · ' + item.author + ' · ' + item.license + '\n' + item.page).join('\n'),
  'People and walking animation · ' + people.license + '\n' + people.upstream + '\n' +
    people.sources.map(item => item.name + ' · ' + item.author + ' · converted by ' + item.convertedBy).join('\n') + '\n' +
    asset('drive/pedestrians/LICENSE-Microsoft-Rocketbox.txt'),
  'Babylon.js ' + engineVersion + ' · Engine and glTF loader\n' + read(join(root, 'node_modules/@babylonjs/core/NOTICE.md')),
  asset('pod/decoder/LICENSE-Babylon.md').toString(),
].join('\n\n');
const escape = s => s.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');

// The local blob URLs carry no filename extensions. Select the loader and
// texture format explicitly, and bundle only the four glTF extensions in use.
const loaders = [
  "import '@babylonjs/loaders/glTF/2.0/glTFLoader.js';",
  ...extensions.map(ext => "import '@babylonjs/loaders/glTF/2.0/Extensions/" + ext + ".js';"),
].join('\n');
const transformed = new Set();
const plugin = {
  name: 'local-drive',
  enforce: 'pre',
  transform(source, id) {
    if (!normalizePath(id).startsWith(normalizePath(entry) + '/')) return;
    const name = basename(id);
    let code = source;
    if (name === 'main.ts') {
      // Navigation into separate web games cannot work from one HTML file.
      code = code.replace(/<a class="drive-brand" [^>]*>(.*?)<\/a>/, '<span class="drive-brand">$1</span>')
        .replace(/<a class="drive-button" [^>]*>Return to First Contact<\/a>/, '<a class="drive-button" href="#drive-credits">Credits and licenses</a>')
        .replaceAll(/href="https:\/\/www\.openstreetmap\.org\/copyright"[^>]*/g, 'href="#drive-credits"')
        .replace(/  const debug = \{[\s\S]+?Object\.assign\(window, \{ __TOWN_DRIVE__: debug \}\);/, '');
      assert.doesNotMatch(code, /__TOWN_DRIVE__|href="(?!#drive-credits)|target="_blank"/);
      assert.ok(code.includes('Credits and licenses') && code.includes('world.engine.runRenderLoop('));
    } else if (name === 'vegetation.ts' || name === 'pedestrian-visuals.ts') {
      const folder = name === 'vegetation.ts' ? 'vegetation/' : 'pedestrians/';
      code = code.replace("import { registerBuiltInLoaders } from '@babylonjs/loaders/dynamic';", loaders)
        .replace('registerBuiltInLoaders();', '')
        .replace(/const base = new URL\(.*\)\.href;/, "const base = '" + folder + "';")
        .replace(/LoadAssetContainerAsync\((`[^`]+`), scene\)/, "LoadAssetContainerAsync(__driveURL($1), scene, { pluginExtension: '.glb' })");
      assert.ok(code.includes(loaders));
      assert.doesNotMatch(code, /registerBuiltInLoaders|new URL\(/);
    } else if (['materials.ts', 'car.ts', 'house.ts'].includes(name)) {
      code = code.replace(/const assetRoot = .*?;/, '')
        .replaceAll('${assetRoot}', '').replaceAll('${import.meta.env.BASE_URL}assets/drive/', '')
        .replace(/new Texture\((`[^`]+\.webp`),/, 'new Texture(__driveURL($1),')
        .replace(/new CubeTexture\((`[^`]+\.env`), scene, \{/, "new CubeTexture(__driveURL($1), scene, { forcedExtension: '.env',");
    } else return;
    assert.equal(code.match(/__driveURL\(/g)?.length ?? 0, name === 'main.ts' ? 0 : name === 'materials.ts' ? 2 : 1, name);
    assert.doesNotMatch(code, /import\.meta\.env\.BASE_URL|assets\/drive\//);
    transformed.add(name);
    return { code, map: null };
  },
};
const bundle = await build({
  root, publicDir: false, configFile: false, envFile: false, base: './',
  cacheDir: join(out, '.vite-cache'), mode: 'production', logLevel: 'error',
  build: {
    write: false, target: 'es2022', minify: 'oxc', cssCodeSplit: false, modulePreload: false, reportCompressedSize: false,
    rolldownOptions: { input: join(entry, 'main.ts'), output: { format: 'es', codeSplitting: false } },
  },
  plugins: [plugin],
});
assert.equal(transformed.size, 6);
assert.equal(bundle.output.length, 2);
const chunk = bundle.output.find(item => item.type === 'chunk');
const css = bundle.output.find(item => item.type === 'asset' && item.fileName.endsWith('.css')).source;
assert.deepEqual(chunk.imports, []);
assert.deepEqual(chunk.dynamicImports.filter(i => i !== chunk.fileName), []);
const js = chunk.code;
assert.ok(!/__TOWN_DRIVE__|__SPACE_DRAGON__|assets\/(reference|source|drive)\/|import\s*\(|\.(?:mov|mp4|webm)\b/i.test(js), 'Unexpected external reference or development hook');
assert.doesNotMatch(css, /@import|url\(\s*['"]?(?!data:)|<\/style/i);

const packed = gzipSync(js, { level: 9 }).toString('base64');
const payload = JSON.stringify({ assets, packed });
const launch = `
const credits = document.getElementById('drive-credits');
credits.addEventListener('keydown', e => e.stopPropagation());
document.addEventListener('click', e => {
  if(!e.target.closest('a[href="#drive-credits"]'))return;
  e.preventDefault();
  if (document.getElementById('welcome').hidden && document.getElementById('paused').hidden) {
    document.getElementById('pause').click();
  }
  credits.showModal();
  credits.querySelector('pre').scrollTop = 0;
});
function bytes(s){
  if(Uint8Array.fromBase64)return Uint8Array.fromBase64(s);
  const binary = atob(s), out = new Uint8Array(binary.length);
  for(let i=0;i<out.length;i++)out[i]=binary.charCodeAt(i);
  return out;
}
const node = document.getElementById('drive-local');
const local = JSON.parse(node.textContent);
node.remove();
const urls = new Map();
function asset(key){
  if(!urls.has(key)){
    if(!Object.hasOwn(local.assets,key))throw Error('Unknown embedded asset ' + key);
    const [type,data]=local.assets[key];
    urls.set(key,URL.createObjectURL(new Blob([bytes(data)],{type})));
    delete local.assets[key];
  }
  return urls.get(key);
}
try {
  const stream=new Blob([bytes(local.packed)]).stream().pipeThrough(new DecompressionStream('gzip'));
  delete local.packed;
  const js=await new Response(stream).text();
  const url=URL.createObjectURL(new Blob(['const __driveURL=globalThis.__driveURL;\\n',js],{type:'text/javascript'}));
  globalThis.__driveURL=asset;
  try {await import(url);} finally {delete globalThis.__driveURL;URL.revokeObjectURL(url);}
} catch(error) {
  console.error('Town Drive could not start.',error);
  document.getElementById('drive-start').hidden=false;
}`;
const html = `<!doctype html>
<html lang="en"><head><meta charset="UTF-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="theme-color" content="#162e32"><title>Space Dragon · Town Drive</title>
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'unsafe-inline' blob:; img-src data: blob:; style-src 'unsafe-inline'; connect-src blob: data:; worker-src blob:; base-uri 'none'; object-src 'none'; form-action 'none'">
<link rel="icon" href="data:,"><style>${css}
#drive-credits {background:#153434;border:1px solid #65877a;border-radius:20px;color:#f6f5e9;width:min(42rem,90vw);padding:1.5rem}
#drive-credits::backdrop {background:#071b20c9}
#drive-credits h2 {font:600 1.2rem system-ui;margin:0 0 1rem}
#drive-credits pre {margin:0;color:#deeadc;max-height:60vh;overflow:auto;white-space:pre-wrap;overflow-wrap:anywhere;font:14px/1.55 system-ui}
#drive-credits button {margin-top:1rem}
#drive-start {padding:3rem;font:1rem/1.7 system-ui}
</style></head><body><div id="app"></div>
<section id="drive-start" hidden>Open Town Drive in a current version of Chrome or Edge with graphics acceleration enabled.</section>
<dialog id="drive-credits" aria-labelledby="credit-title"><h2 id="credit-title">Credits and licenses</h2>
<pre tabindex="0">${escape(credits)}</pre><form method="dialog"><button autofocus class="drive-button">Close</button></form></dialog>
<script id="drive-local" type="application/json">${payload}</script>
<script type="module">${launch}</script></body></html>`;
const stable = graph() === sourceSha256;
if (!stable) console.warn('Town Drive inputs changed while building. Rebuild before review.');
const receipt = {
  review: { version: 1, kind: 'town-drive-offline', ...git, createdUtc: new Date().toISOString(), sourceSha256, stable },
  file: basename(file), bytes: Buffer.byteLength(html), sha256: sha256(html), gameCodeHash: sha256(js),
  transformed: [...transformed].sort(), assets: manifest,
};
for (const [path, data] of [[file, html], [join(out, 'receipt.json'), JSON.stringify(receipt, null, 2)]]) {
  write(path + '.part', data);
  renameSync(path + '.part', path);
}
console.log(file, receipt.bytes + ' bytes', 'SHA-256 ' + receipt.sha256);
