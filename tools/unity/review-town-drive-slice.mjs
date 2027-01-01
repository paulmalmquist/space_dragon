// Three-column observed comparisons: filmed crop, frozen v004, current step.
import assert from 'node:assert/strict';
import { readFile, writeFile, mkdir, copyFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { argumentsOf } from './town-drive-review-client.mjs';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const options=argumentsOf(process.argv.slice(2));
assert(options.before&&options.after&&options.stage,'Provide --before <report>, --after <report>, --stage <label>.');
const beforePath=path.resolve(root,options.before),afterPath=path.resolve(root,options.after);
const before=JSON.parse(await readFile(beforePath,'utf8')),after=JSON.parse(await readFile(afterPath,'utf8'));
assert.equal(before.result,'CAPTURED');assert.equal(after.result,'CAPTURED');
assert.deepEqual(before.viewport,[1280,720]);assert.deepEqual(after.viewport,before.viewport);
assert.equal(before.targetConfig.targets.length,4);assert.equal(after.targetConfig.targets.length,4);
assert.equal(before.initial.graphicsDeviceType,after.initial.graphicsDeviceType,'Compare the same graphics backend.');
assert.equal(before.initial.graphicsDeviceName,after.initial.graphicsDeviceName,'Compare the same reported device.');
const output=path.resolve(root,options.output||`artifacts/unity/town-drive-slice-v005-${options.stage}-review.html`);
const folder=output.replace(/\.html$/i,'');assert.notEqual(folder,output,'Use an .html gallery output path.');await mkdir(folder,{recursive:true});
const escape=value=>String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const local=name=>`${path.basename(folder)}/${name}`;
let sections='';
for(const target of after.targetConfig.targets){
  const original=before.targetConfig.targets.find(item=>item.id===target.id);assert(original,`Missing baseline target ${target.id}`);
  assert.deepEqual(target.pose,original.pose,'Each column uses exactly the same registered virtual camera.');
  assert.equal(target.videoSeconds,original.videoSeconds,'Reference frame must stay fixed across steps.');
  const a=before.screenshots.find(item=>item.name===target.id),b=after.screenshots.find(item=>item.name===target.id);assert(a&&b,'Missing actual player capture.');
  const reference=path.resolve(root,target.referenceImage);const extension=path.extname(reference).toLowerCase();assert(['.jpg','.jpeg','.png','.webp'].includes(extension));
  const referenceName=`${target.id}-video${extension}`;
  await copyFile(reference,path.join(folder,referenceName));await copyFile(a.path,path.join(folder,`${target.id}-v004.png`));await copyFile(b.path,path.join(folder,`${target.id}-new.png`));
  const camera=target.pose;
  sections+=`<section><h2>${escape(target.label||target.id)}</h2><p>${escape(target.notes||'')} Video ${escape(target.videoSeconds)} s · route S ${escape(camera.routeS)} m · camera ${escape(camera.height)} m high · vertical FOV ${escape(camera.verticalFov)}°. ${escape(target.confidence||'Registration is an estimate from visible road/house alignment.')}</p><div class="columns"><figure><img src="${local(referenceName)}" alt="Filmed reference crop"><figcaption>Video · IMG_5754.MOV ${escape(target.videoSeconds)} s</figcaption></figure><figure><img src="${local(`${target.id}-v004.png`)}" alt="Frozen v004 rendered from matching camera"><figcaption>v004 · unchanged world, review camera added</figcaption></figure><figure><img src="${local(`${target.id}-new.png`)}" alt="Current step rendered from matching camera"><figcaption>New · ${escape(options.stage)}</figcaption></figure></div></section>`;
}
const dataHash=report=>report.artifacts.find(item=>item.path.endsWith('.data'))?.sha256;
const summary=options.summary?await readFile(path.resolve(root,options.summary),'utf8'):'';
const html=`<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>Town Drive slice · ${escape(options.stage)}</title><style>body{margin:0;background:#151b1c;color:#ecf0ed;font:15px/1.55 system-ui}main{max-width:2200px;margin:auto;padding:28px}h1{font-size:34px;line-height:1.15}h2{margin:38px 0 10px}p{max-width:1180px;color:#bcc8c6}.columns{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:12px}figure{margin:0;background:#26302f}img{width:100%;display:block;aspect-ratio:16/9;object-fit:contain}figcaption{padding:10px 14px}a{color:#a9d6b0}code{overflow-wrap:anywhere}pre{white-space:pre-wrap;font:inherit;color:#d8e3de;max-width:1180px}@media(max-width:950px){.columns{grid-template-columns:1fr}main{padding:16px}}</style><main><h1>Town Drive · filmed neighborhood slice<br>${escape(options.stage)}</h1><p>Only route S0–175 is being rebuilt. The columns show an outdoor crop of the source video and actual Unity player captures from the same separate review camera. Player default chase/cabin cameras are unchanged. Filmed camera registration remains an estimate; a matching virtual pose does not prove surveyed geography.</p><p><a href="http://127.0.0.1:5208/space-dragon-town-drive/">Open local player</a> · C switches chase/cabin · Q/E looks sideways.</p>${summary?`<pre>${escape(summary)}</pre>`:''}<p>Human approval and the kids’ recognition test: NOT TESTED. Technical checks do not establish a visual match. Any Unity Development Build watermark is engine instrumentation, not the in-game HUD.</p>${sections}<h2>Capture evidence</h2><p>${escape(after.initial.graphicsDeviceType)} · ${escape(after.initial.graphicsDeviceName)} · 1280×720. Each scene was paused before moving only the review camera; ambient population timing can differ between independent launches. These comparison screenshots are not performance samples.</p><p>Before report: <code>${escape(beforePath)}</code><br>After report: <code>${escape(afterPath)}</code></p><p>Before player data: <code>${escape(dataHash(before))}</code><br>New player data: <code>${escape(dataHash(after))}</code></p></main></html>`;
await writeFile(output,html);console.log(output);
