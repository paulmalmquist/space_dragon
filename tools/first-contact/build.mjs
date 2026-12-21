/**
 * node tools/first-contact/build.mjs
 * Build just the desktop opening as a single offline HTML file. Requires
 * npm ci and a checkout with hydrated Git LFS files. No Vite server, source
 * rewrites on disk, automatic public-directory copying or remote downloads.
 */
import { build, normalizePath } from 'vite';
import { basename, join, sep } from 'node:path';
import { readFileSync as read, writeFileSync as write, renameSync, realpathSync, mkdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { strict as assert } from 'node:assert';
import { gzipSync } from 'node:zlib';
import { startBuild } from '../review/stamp.mjs';

const root = realpathSync(join(import.meta.dirname, '../..'));
const finishReview = startBuild(root, 'offline');
const sourcePrefix = normalizePath(root) + '/src/';
const portable = join(root, 'artifacts', 'first-contact-offline');
mkdirSync(portable, { recursive: true });
const promoted = join(root, 'public/assets');
const output = join(portable, 'First-Contact.html');
process.env.NODE_ENV = 'production';
const manifest = {};

function asset(path) {
  const source = join(promoted, path);
  assert.ok(source.startsWith(promoted + sep), path);
  assert.equal(realpathSync(source), source, 'Reject asset symlinks');
  const data = read(source);
  assert.ok(!data.subarray(0, 35).toString().includes('git-lfs'), path + ' is only a pointer. Fetch LFS first.');
  manifest[path] = { bytes: data.length, sha256: createHash('sha256').update(data).digest('hex') };
  return data;
}

// Explicit allowlist. Only the two already-promoted stand-ins, pod, decoder,
// environment, vegetation and seven surface sets appear in this edition.
const assets = {};
function pack(path, type) { assets[path] = [type, asset(path).toString('base64')]; }
const heroDir = 'playground/hero/';
const rig = JSON.parse(asset(heroDir + 'playground-kid.gltf'));
assert.equal(rig.buffers.length, 1);
assert.equal(rig.buffers[0].uri, 'playground-kid.bin');
rig.buffers[0].uri = 'data:application/octet-stream;base64,' + asset(heroDir + rig.buffers[0].uri).toString('base64');
for (const image of rig.images) {
  assert.match(image.uri, /^playground-kid-(body|head)-(normal|color|roughness)\.png$/);
  image.uri = 'data:image/png;base64,' + asset(heroDir + image.uri).toString('base64');
}
pack('drive/pedestrians/adult-male.glb', 'model/gltf-binary');
const vegetation = JSON.parse(asset('drive/vegetation/PROVENANCE.json'));
for (const name of ['palm','canopy-distant','hedge-distant','canopy','hedge']) pack('drive/vegetation/'+name+'.glb', 'model/gltf-binary');
pack('pod/rescue-pod-v002.glb', 'model/gltf-binary');
for (const decoder of ['babylon.ktx2Decoder.js','msc_basis_transcoder.js','msc_basis_transcoder.wasm','uastc_astc.wasm','uastc_bc7.wasm','uastc_r8_unorm.wasm','uastc_rg8_unorm.wasm','uastc_rgba8_srgb_v2.wasm','uastc_rgba8_unorm_v2.wasm','zstddec.wasm']) {
  pack('pod/decoder/' + decoder, decoder.endsWith('.wasm') ? 'application/wasm' : 'text/javascript');
}
pack('drive/sky/daylight-512.env', 'application/octet-stream');
for (const material of ['wood','concrete','grass','asphalt','plaster','fabric','bark'])
  for (const channel of ['albedo','normal','roughness']) pack('drive/materials/'+material+'-'+channel+'.webp', 'image/webp');

const localFiles = [heroDir+'LICENSE-Microsoft-Rocketbox.txt', 'pod/decoder/NOTICE.md', 'pod/decoder/LICENSE-Babylon.md', 'pod/decoder/LICENSE-Transcoders.md','pod/decoder/LICENSE-Zstandard.txt'];
const childLicense = asset(localFiles[0]);
assert.ok(childLicense.equals(asset('drive/pedestrians/LICENSE-Microsoft-Rocketbox.txt')));
const surfaces = JSON.parse(asset('drive/materials/PROVENANCE.json')).assets;
const escape = text => text.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
const notices = [
  'Space Dragon · First Contact\nLocal desktop playtest. Game progress is saved by this browser when local storage is available.\n\nMicrosoft Rocketbox · male child 01 and adapted locomotion clips.\nMicrosoft Rocketbox / Rocketbox Studios · Male Adult 11 and Male walk neutral 01, converted by CodeLove 3D Models.\nhttps://github.com/microsoft/Microsoft-Rocketbox\n'+childLicense,
  'Powered by Poly Haven · CC0 1.0 · textures and environment\n'+surfaces.map(s=>s.id+' · '+Object.keys(s.authors).join(', ')+'\n'+s.url).join('\n'),
  'Planting · CC0 1.0\n'+vegetation.sources.map(s=>s.name+' · '+s.author+'\n'+s.page).join('\n'),
  'Babylon.js 9.33.0 · Apache License 2.0 · The Babylon.js team. Engine, glTF loader and KTX2 decoder bundled for offline use.\n'+asset(localFiles[1]),
  ...localFiles.slice(2).map(file=>asset(file).toString()),
].join('\n\n');

// Static glTF loader imports and a bundled worker keep opaque file origins
// independent of module URLs and websites. The transform deliberately fails
// when an expected call site changes instead of silently shipping broken URLs.
const loaderImports = [
  "import '@babylonjs/loaders/glTF/2.0/glTFLoader.js';",
  "import '@babylonjs/loaders/glTF/2.0/Extensions/KHR_texture_basisu.js';",
  "import '@babylonjs/loaders/glTF/2.0/Extensions/EXT_texture_webp.js';",
  "import '@babylonjs/loaders/glTF/2.0/Extensions/KHR_texture_transform.js';",
  "import '@babylonjs/loaders/glTF/2.0/Extensions/KHR_materials_ior.js';",
  "import '@babylonjs/loaders/glTF/2.0/Extensions/KHR_materials_specular.js';",
  "import '@babylonjs/loaders/glTF/2.0/Extensions/KHR_materials_emissive_strength.js';",
].join('\n');
const transformed = new Set();
const bundle = await build({
  root, publicDir: false, configFile: false, envFile: false, base: './',
  cacheDir: join(portable, '.vite-cache'), mode: 'production', logLevel: 'error',
  build: {
    write: false, target: 'es2022', minify: 'oxc', cssCodeSplit: false, modulePreload: false, reportCompressedSize: false,
    rolldownOptions: { input: join(root, 'src/main.ts'), output: { format: 'es', codeSplitting: false } },
  },
  plugins: [{
    name: 'standalone-contact', enforce: 'pre',
    transform(input, id) {
      const path = normalizePath(id);
      if (!path.startsWith(sourcePrefix)) return;
      const file = 'src/' + path.slice(sourcePrefix.length);
      let code = input;
      if (file === 'src/main.ts') {
        code = code.replace(/^\s*<a class="quiet (?:drive|dogfight|arena|relay)-link".*?<\/a>/gm,'').replace('class="wordmark" href="./"','class="wordmark" href=""');
        assert.doesNotMatch(code, /href="[^"]*?(drive|dogfight|arena|relay)\//);
      } else if (file === 'src/game/first-contact-audio.ts') {
        code = "import BankWorker from './first-contact-bank.worker.ts?worker&inline';\n"+code.replace(/new Worker\(new URL\('\.\/first-contact-bank\.worker\.ts', import\.meta\.url\), \{ type: 'module' \}\)/,"new BankWorker()");
        assert.ok(code.includes('new BankWorker()'));
      } else if (file === 'src/game/narrator.ts') {
        // Never send spoken prompts to an online voice service in the offline edition.
        code = code.replace(/utterance\.voice = english\.find\(voice => voice\.localService\).*;/,"utterance.voice = english.find(voice => voice.localService) ?? null; if (!utterance.voice) { onStatus('No offline English voice · captions available'); return; }");
        assert.ok(code.includes('No offline English voice'));
      } else if (file === 'src/game/visual/first-contact-visuals.ts') {
        code = code.replace(/const assetRoot = .*?;/,"const assetRoot = 'drive/';")
          .replace(/new CubeTexture\((`[^`]+`), scene, \{/,"new CubeTexture(__fcURL($1), scene, { forcedExtension: '.env',")
          .replace(/new Texture\((`[^`]+`), scene,/,"new Texture(__fcURL($1), scene,");
        assert.equal(code.match(/__fcURL/g)?.length,2);
      } else if (file === 'src/game/pod-asset.ts' || file === 'src/game/hero/person-avatar.ts' || file === 'src/game/contact-companion.ts' || file === 'src/game/world/home-vegetation.ts') {
        code = code.replace(/import \{ registerBuiltInLoaders \} from '@babylonjs\/loaders\/dynamic(?:\.js)?';/,loaderImports).replace('registerBuiltInLoaders();','');
        if (file.endsWith('/pod-asset.ts')){
          code = code.replace(/const rootUrl = .*?;/,"const rootUrl = 'pod/';")
            .replace(/(`\$\{decoder\}.*?`)/g,'__fcURL($1)')
            .replace(/LoadAssetContainerAsync\((`\$\{rootUrl\}.*?`), scene\)/,"LoadAssetContainerAsync(__fcURL($1), scene, { pluginExtension: '.glb' })");
          assert.equal(code.match(/__fcURL/g)?.length,11);
        } else if (file.endsWith('/home-vegetation.ts')) {
          code = code.replace(/source = new URL\([^)]*?\)\.href/, 'source = __fcURL(`drive/vegetation/${name}.glb`)');
          assert.ok(code.includes('__fcURL('));
        } else {
          const location = file.endsWith('/contact-companion.ts') ? 'drive/pedestrians/adult-male.glb' : 'hero.gltf';
          code = code.replace(/source = new URL\([^)]*?\)\.href/,`source = __fcURL('${location}')`);
          assert.ok(code.includes('__fcURL('));
        }
      } else return;
      transformed.add(file);
      return { code, map: null };
    }
  }],
});
assert.equal(transformed.size, 8, 'Expected to adapt all eight offline modules');
const chunks = bundle.output.filter(c => c.type === 'chunk');
const cssAssets = bundle.output.filter(c => c.type === 'asset' && c.fileName.endsWith('.css'));
assert.equal(chunks.length, 1);
assert.equal(cssAssets.length, 1);
assert.equal(bundle.output.length, 2);
const js = chunks[0].code, css = cssAssets[0].source;
assert.doesNotMatch(js, /__SPACE_DRAGON__|__ideas|assets\/reference|assets\/source|window\.__TOWN_DRIVE__|notebook-open|[\w-]+-link" href="\.\/(arena|dogfight|drive|relay)/);
assert.doesNotMatch(css, /url\(\s*['"]?https?:/);
assert.deepEqual(chunks[0].imports, []);
assert.deepEqual(chunks[0].dynamicImports.filter(i => i !== chunks[0].fileName), []);
assert.ok(!/import\s*\(/.test(js), 'Found a dynamic module reference in the offline game');
const packed = gzipSync(js, { level: 9 }).toString('base64');
const allJSON = JSON.stringify({ assets, rig, packed }).replaceAll('<','\\u003c');
// The inline module is the only bootstrap. The embedded bundle is compressed
// with gzip, and asset bytes become local browser URLs on first use.
const launch = `
const dataNode = document.getElementById('fc-local');
const local = JSON.parse(dataNode.textContent);
dataNode.remove();
const assetUrls = new Map();
const bytes = value => {
  if(Uint8Array.fromBase64)return Uint8Array.fromBase64(value);
  const text=atob(value), output=new Uint8Array(text.length);
  for(let i=0;i<text.length;i++)output[i]=text.charCodeAt(i);
  return output;
};
const asset = key => {
  if (!assetUrls.has(key)) {
    if(key==='hero.gltf') {
      assetUrls.set(key, URL.createObjectURL(new Blob([JSON.stringify(local.rig)],{type:'model/gltf+json'})));
      delete local.rig;
    } else {
      if(!local.assets[key])throw Error('Missing embedded asset: '+key);
      const [type,b64] = local.assets[key];
      // File URL origins are opaque. A worker cannot dereference its creator's blob URLs.
      assetUrls.set(key, key.startsWith('pod/decoder/') ? 'data:'+type+';base64,'+b64 : URL.createObjectURL(new Blob([bytes(b64)],{type})));
      delete local.assets[key];
    }
  }
  return assetUrls.get(key);
};
try {
  const js=await new Response(new Blob([bytes(local.packed)]).stream().pipeThrough(new DecompressionStream('gzip'))).text();
  delete local.packed;
  const url=URL.createObjectURL(new Blob(['const __fcURL=globalThis.__fcURL;\\n',js],{type:'text/javascript'}));
  globalThis.__fcURL=asset;
  try { await import(url); } finally { delete globalThis.__fcURL; URL.revokeObjectURL(url); }
} catch(e) {
  console.error('First Contact could not start.',e);
  document.getElementById('fc-start').hidden=false;
}
`;
const html='<!doctype html>\n<html lang="en"><head><meta charset="UTF-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="theme-color" content="#080f1c"><title>Space Dragon · First Contact</title><meta http-equiv="Content-Security-Policy" content="default-src \'none\'; script-src \'unsafe-inline\' \'unsafe-eval\' blob: data:; img-src data: blob:; style-src \'unsafe-inline\'; connect-src blob: data:; worker-src blob: data:; media-src blob: data:; base-uri \'none\'; object-src \'none\'"><link rel="icon" href="data:,"><style>'+css+
'\n#fc-credit{margin:0 var(--edge,4vw) 40px;padding:8px 0;color:#92abc4;font:12px/1.6 system-ui,sans-serif}#fc-credit pre{white-space:pre-wrap;overflow-wrap:anywhere;font:inherit}#fc-credit summary{cursor:pointer;width:max-content}#fc-start{padding:3rem;color:#e6edf5;font:1rem/1.7 system-ui}</style></head><body><div id="app"></div><section id="fc-start" hidden><h1>Space Dragon</h1><p>Open this file in a current desktop version of Chrome or Edge with graphics acceleration enabled.</p></section><details id="fc-credit"><summary>Credits and licenses</summary><pre>'+escape(notices)+'</pre></details><script id="fc-local" type="application/json">'+allJSON+'</script><script type="module">'+launch+'</script></body></html>';
const hash = createHash('sha256').update(html).digest('hex');
const receipt = {
  review: finishReview(),
  file: basename(output), bytes: Buffer.byteLength(html), sha256: hash,
  gameCodeHash: createHash('sha256').update(js).digest('hex'),
  transformed: [...transformed].sort(), assets: manifest,
};
write(output + '.part', html);
renameSync(output + '.part', output);
write(join(portable, 'receipt.json'), JSON.stringify(receipt, null, 2));
console.log(output, receipt.bytes + ' bytes', 'SHA-256 ' + receipt.sha256);
