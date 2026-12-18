// Build a portable Relay Run from the same entry, markup, and runtime assets as the hosted lab.
import { createHash, randomUUID } from 'node:crypto';
import { readFile, writeFile, mkdir, rename, rm } from 'node:fs/promises';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { build } from 'vite';

const root = fileURLToPath(new URL('../', import.meta.url));
const { values } = parseArgs({ options: { output: { type: 'string', short: 'o' } } });
const destination = values.output ? resolve(values.output) : resolve(root, 'artifacts/relay/Space-Dragon-Relay-Run.html');
const templatePath = resolve(root, 'relay/index.html');
if (destination === templatePath) throw new Error('Choose an output file separate from relay/index.html.');

const assetPaths = {
  'flight-glb': 'assets/dogfight/models/dragon-flight-v003.glb',
  'daylight-env': 'assets/drive/sky/daylight-512.env',
};
const read = path => readFile(resolve(root, path), 'utf8');
const [template, manifest, provenance, babylonNotice] = await Promise.all([
  readFile(templatePath, 'utf8'),
  read('public/assets/manifest.json').then(JSON.parse),
  read('public/assets/drive/materials/PROVENANCE.json').then(JSON.parse),
  read('node_modules/@babylonjs/core/NOTICE.md'),
]);
const records = manifest.assets.flatMap(asset => asset.files ?? []);
const embedded = await Promise.all(Object.entries(assetPaths).map(async ([id, path]) => {
  const bytes = await readFile(resolve(root, 'public', path));
  if (bytes.subarray(0, 42).toString().startsWith('version https://git-lfs.github.com/spec/')) {
    throw new Error('Missing Git LFS content. Run git lfs pull --include="public/' + path + '" and rebuild.');
  }
  const record = records.find(item => item.path === path);
  if (!record || bytes.length !== record.bytes || createHash('sha256').update(bytes).digest('hex') !== record.sha256) {
    throw new Error('Asset bytes disagree with public/assets/manifest.json: ' + path);
  }
  return '<script type="application/octet-stream" id="' + id + '">' + bytes.toString('base64') + '</script>';
}));

const licenseName = 'relay-licenses.md';
const buildResult = await build({
  configFile: false,
  root,
  base: './',
  publicDir: false,
  logLevel: 'warn',
  build: {
    write: false,
    target: 'es2022',
    modulePreload: false,
    cssCodeSplit: false,
    license: { fileName: licenseName },
    lib: { entry: resolve(root, 'src/game/relay/main.ts'), name: 'SpaceDragonRelay', formats: ['iife'] },
    rolldownOptions: { output: { codeSplitting: false } },
  },
});
const outputs = [buildResult].flat().flatMap(result => result.output);
const assets = outputs.filter(output => output.type === 'asset');
const chunks = outputs.filter(output => output.type === 'chunk');
const stylesheet = assets.filter(asset => asset.fileName.endsWith('.css'));
const licenses = assets.find(asset => asset.fileName === licenseName);
if (chunks.length !== 1 || chunks[0].imports.length || chunks[0].dynamicImports.some(name => name !== chunks[0].fileName) ||
    stylesheet.length !== 1 || !licenses || assets.length !== 2) {
  throw new Error('The standalone build requires one script, one stylesheet, and the dependency license file. Found: ' +
    outputs.map(output => output.fileName).join(', '));
}

const skyFile = provenance.files.find(asset => asset.path === assetPaths['daylight-env']);
const skySource = provenance.assets.find(asset => asset.id === skyFile?.asset);
if (!skySource) throw new Error('The daylight environment is missing its source credit.');
const creditText = [
  'Flight model: Space Dragon spacecraft, flight-v003. Source asset: Space Dragon Spacecraft-v004-flight.blend.',
  [provenance.credit, skySource.id, Object.keys(skySource.authors).join(' and '), provenance.license, skySource.url, provenance.licenseUrl].join(' · '),
  babylonNotice, Buffer.from(licenses.source).toString('utf8'),
].join('\n\n');
const textAsHtml = text => text.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;');
const creditSheet = '<aside id="relay-credits" aria-label="Credits"><a href="#panel">Close credits</a><h2>Credits</h2><pre>' +
  textAsHtml(creditText) + '</pre></aside>';
const creditsCss = '#relay-credits{display:none;position:fixed;inset:5%;z-index:100;overflow:auto;touch-action:pan-y;' +
  'background:#102030;color:#f5f3ed;padding:24px;border:1px solid #617986}#relay-credits:target{display:block}' +
  '#relay-credits a{color:#ffcb60}#relay-credits pre{white-space:pre-wrap;font:14px/1.4 system-ui,sans-serif}';

const moduleTag = /<script\b[^>]*\bsrc=["']\/src\/game\/relay\/main\.ts["'][^>]*>\s*<\/script>/gi;
if ((template.match(moduleTag) ?? []).length !== 1) throw new Error('Expected a single Relay Run script entry in relay/index.html.');
// A replacement callback preserves any literal dollar signs in the generated shader and JS source.
const inlineJS = chunks[0].code.replace(/<\/script/gi, '<\\/script');
const css = Buffer.from(stylesheet[0].source).toString('utf8').replace(/<\/style/gi, '<\\/style');
const html = template.replace('</head>', () => '<style>' + css + creditsCss + '</style>\n</head>')
  .replace(/<a\b[^>]*\bid="home"[^>]*>Home<\/a>/, '<a id="home" href="#panel" hidden>Home</a><a href="#relay-credits">Credits</a>')
  .replace(moduleTag, () => [creditSheet, ...embedded, '<script>' + inlineJS + '</script>'].join('\n'));

await mkdir(dirname(destination), {recursive: true});
const temporary = destination + '.' + randomUUID() + '.tmp';
try {
  await writeFile(temporary, html, { flag: 'wx' });
  await rename(temporary, destination);
} finally {
  await rm(temporary, {force: true});
}
console.log(destination + ' (' + (Buffer.byteLength(html) / (1024 ** 2)).toFixed(2) + ' MiB)');
