import { chromium, expect } from '@playwright/test';
import { mkdir, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { sha256, webStamp } from '../clip/web-capture.mjs';

const url = process.env.SPACE_DRAGON_UNITY_URL || 'http://127.0.0.1:5194/space-dragon-unity/';
if (!['localhost','127.0.0.1'].includes(new URL(url).hostname)) throw new Error('Use the local candidate server.');
const output = path.resolve(process.argv[2] || 'artifacts/unity/browser');
await mkdir(output, { recursive:true });
const software = process.env.SPACE_DRAGON_WEB_SOFTWARE === '1';
const fallback = software || process.env.SPACE_DRAGON_FORCE_WEBGL === '1';
const bundled = software || process.env.SPACE_DRAGON_WEB_CHROMIUM === '1';
const recordClip = process.env.SPACE_DRAGON_WEB_CLIP === '1';
const args = fallback ? ['--disable-features=WebGPUService,WebGPU'] : [];
if (software) args.push('--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader');
const browser = await chromium.launch({ channel:bundled ? undefined : 'chrome', headless:true, args });
const report = { browser:browser.version(), forceWebGL:fallback, software, samples:[], screenshots:[], errors:[], externalRequests:[],
  madeAt:new Date().toISOString(), sha256:{},
  scope:'Browser media and functional checks only. Judge lighting, materials and frame time in the Windows player.' };
const saveReport=()=>writeFile(path.join(output,'report.json'),JSON.stringify(report,null,2));
const stage=async name=>{
  if(!software)return;
  report.stage=name;
  console.log('First Contact · '+name);
  await saveReport();
};
try {
  await stage('Starting Chromium');
  const page = await browser.newPage({ viewport:{width:1366,height:900},deviceScaleFactor:1 });
  if(software)page.setDefaultTimeout(120000);
  const canvas=page.locator('#unity-canvas');
  // Unity advances simulation by at most 50 ms per rendered frame. Allow a
  // software renderer time to finish the camera turn and accept fresh input.
  const poll=read=>expect.poll(read,{timeout:software ? 120000 : 5000});
  const screenshot=async file=>{
    const bytes=await canvas.screenshot({path:path.join(output,file)});
    report.sha256[file]=sha256(bytes);
    report.screenshots.push(file);
    await stage('Captured '+file);
  };
  const cdp=await page.context().newCDPSession(page);
  await cdp.send('Network.enable');
  await cdp.send('Network.setCacheDisabled',{cacheDisabled:true});
  const transfers=[];const pendingTransfers=[];
  page.on('requestfinished',request=>{
    if(!request.url().startsWith(new URL(url).origin+'/'))return;
    pendingTransfers.push((async()=>{
      const sizes=await request.sizes();
      const response=await request.response();
      transfers.push({path:new URL(request.url()).pathname,contentEncoding:await response?.headerValue('content-encoding') || 'identity',encodedBodyBytes:sizes.responseBodySize,transferBytes:sizes.responseBodySize+sizes.responseHeadersSize});
    })());
  });
  page.on('pageerror',error=>report.errors.push(error.message));
  page.on('console',message=>{if(message.type()==='error')report.errors.push(message.text());});
  page.on('request',request=>{if(/^https?:/.test(request.url()) && new URL(request.url()).origin!==new URL(url).origin)report.externalRequests.push(request.url());});
  const snapshot=()=>page.evaluate(()=>window.__SPACE_DRAGON_UNITY__.snapshot());
  const send=(method,value)=>page.evaluate(({method,value})=>window.__SPACE_DRAGON_UNITY__.send(method,value),{method,value});
  const settle=async milliseconds=>{
    const start=(await snapshot()).frame;
    await page.waitForTimeout(milliseconds);
    if(software && Number.isInteger(start))
      await poll(async()=>(await snapshot()).frame).toBeGreaterThanOrEqual(start+15);
  };
  // The web template polls twice a second. Refresh while a key is down so
  // the player stops inside the interaction radius even on a fast machine.
  const holdUntil=async(key,expected)=>{
    await page.keyboard.down(key);
    try {
      await expect.poll(async()=>{
        await send('RequestSnapshot');
        return snapshot();
      },{timeout:software ? 120000 : 8000,intervals:[100]}).toMatchObject(expected);
    } finally { await page.keyboard.up(key); }
  };
  await stage('Loading the player');
  await page.goto(url);
  await page.waitForFunction(()=>window.__SPACE_DRAGON_UNITY__?.latestSnapshot?.ready && window.__SPACE_DRAGON_UNITY__.latestSnapshot.controlsReady, null, { timeout:180000 });
  report.initial=await snapshot();
  await stage('Controls ready');
  if (software) {
    report.webglRenderer=await canvas.evaluate(element=>{
      const gl=element.getContext('webgl2');
      const debug=gl?.getExtension('WEBGL_debug_renderer_info');
      return debug ? gl.getParameter(debug.UNMASKED_RENDERER_WEBGL) : '';
    });
    expect(report.webglRenderer || report.initial.performance.renderer).toMatch(/swiftshader/i);
  }
  // Bind the capture to the actual served player, even if the checkout has moved.
  if(recordClip && fallback){
    const response=await page.request.get(new URL('build-code-word.json',page.url()).href,{maxRedirects:0});
    expect(response.status(),'Missing player build-code-word.json').toBe(200);
    report.build=webStamp(await response.json(),process.env.SPACE_DRAGON_WEB_COMMIT);
  }
  report.webgpuAdapterAvailable=await page.evaluate(async()=>Boolean(navigator.gpu && await navigator.gpu.requestAdapter()));
  await Promise.all(pendingTransfers);
  report.network={scope:'Initial browser load through controls readiness, including the HTML document. Fresh context with HTTP cache disabled; actual HTTP encoding recorded per response. OS and driver caches are not cleared.',
    encodedBodyBytes:transfers.reduce((sum,entry)=>sum+entry.encodedBodyBytes,0),transferBytes:transfers.reduce((sum,entry)=>sum+entry.transferBytes,0),resources:[...transfers]};
  if(fallback) { expect(report.webgpuAdapterAvailable).toBe(false);expect(report.initial.performance.graphicsApi).toBe('OpenGLES3'); }
  for(const shot of ['home','arrival','reveal']){
    await stage('Measuring '+shot);
    await send('SetPausedFromString','false');
    await send('SetBenchmarkMode',shot);
    await page.waitForTimeout(1200);
    await send('ResetMeasurement');
    await page.waitForTimeout(10000);
    if(software) await poll(async()=>(await snapshot()).performance.frames.sampleCount).toBeGreaterThan(30);
    const measured=await snapshot();
    expect(measured.paused).toBe(false);
    expect(measured.ready).toBe(true);
    expect(measured.reflectionReady).toBe(true);
    expect(measured.performance.frames.sampleCount).toBeGreaterThan(30);
    expect(measured.podRewardCount).toBe(0);
    report.samples.push({shot,measurement:measured});
    await screenshot(`${shot}.png`);
  }
  // Use the actual player's controls as a capability check when replaying
  // earlier builds. A failed v1 load reports v0, never a second "after" photo.
  if(recordClip && await page.locator('#shot option[value="home.sofa.v1"]').count()){
    report.comparisons=[];
    for (const slot of ['sofa','tv','desk','shelves']){
      const pair={slot};
      for(const version of ['v0','v1']){
        const shot='home.'+slot+'.'+version;
        await stage('Selecting '+shot);
        await send('SetBenchmarkMode',shot);
        await poll(async()=>(await snapshot()).benchmarkShot).toBe(shot);
        await settle(500);
        const state=await snapshot();
        expect(state.podRewardCount).toBe(0);
        const view={eye:state.cameraPosition,angles:state.cameraEuler};
        if(version==='v0') pair.view=view;
        else expect(view).toEqual(pair.view);
        pair[version]=shot+'.png';
        await screenshot(pair[version]);
      }
      expect(report.sha256[pair.v0],slot+' must change in the installed view').not.toBe(report.sha256[pair.v1]);
      await send('SetBenchmarkMode','home.'+slot+'.v0');
      await poll(async()=>(await snapshot()).benchmarkShot).toBe('home.'+slot+'.v0');
      report.comparisons.push(pair);
    }
  }
  await send('SetBenchmarkMode','play');
  await canvas.focus();
  await poll(async()=>{const state=await snapshot();return state.controlsReady && !state.benchmarkMode;}).toBe(true);
  // Capture only gameplay pixels. No desktop, browser chrome or audio input.
  const clip=recordClip ? await canvas.evaluateHandle(element=>{
    const stream=element.captureStream(30);
    const recorder=new MediaRecorder(stream,{mimeType:'video/webm'});
    const chunks=[];
    recorder.ondataavailable=event=>chunks.push(event.data);
    recorder.start();
    return ()=>new Promise((resolve,reject)=>{
      recorder.onerror=event=>reject(event.error);
      recorder.onstop=()=>{
        const reader=new FileReader();
        reader.onerror=()=>reject(reader.error);
        reader.onload=()=>resolve(reader.result.split(',')[1]);
        reader.readAsDataURL(new Blob(chunks,{type:recorder.mimeType}));
      };
      recorder.stop();
    }).finally(()=>stream.getTracks().forEach(track=>track.stop()));
  }) : null;
  await stage('Walking to the pod');
  const initialPosition=(await snapshot()).playerPosition;
  await holdUntil('w',{nearPod:true});
  const moved=await snapshot();
  expect(Math.hypot(moved.playerPosition.x-initialPosition.x,moved.playerPosition.z-initialPosition.z)).toBeGreaterThan(0.5);
  await page.keyboard.press('Space');
  await poll(snapshot).toMatchObject({podRewardCount:1,controlsReady:true});
  await settle(1000);
  await screenshot('pod-open-play.png');
  expect(await snapshot()).toMatchObject({scanPanel:0,scanStored:false,mapOnline:false});
  await holdUntil('ArrowRight',{scanPanel:1,scanStored:false});
  await page.keyboard.press('Space');
  // Wait for the automatic turn toward home before asking the player to move.
  await poll(snapshot).toMatchObject({scanStored:true,controlsReady:true,mapOnline:false});
  report.scanned=await snapshot();
  expect(report.scanned.nearDesk).toBe(false);
  for(let i=0;i<3;i++)await page.keyboard.press('Space');
  await stage('Returning to the desk');
  await holdUntil('w',{nearDesk:true});
  expect(await snapshot()).toMatchObject({podRewardCount:1,scanStored:true,mapOnline:false});
  await page.keyboard.press('Space');
  await poll(snapshot).toMatchObject({podRewardCount:1,mapOnline:true});
  // Capture the desk after the camera has settled. Progress was asserted above.
  await settle(650);
  report.linked=await snapshot();
  await screenshot('home-map-linked.png');
  if(clip){
    const file='pod-to-map.webm';
    const video=Buffer.from(await clip.evaluate(stop=>stop()),'base64');
    await clip.dispose();
    if(!video.length)throw new Error('Empty First Contact canvas recording.');
    await writeFile(path.join(output,file),video);
    report.clip={file,bytes:video.length,audio:false};
    report.sha256[file]=sha256(video);
  }
  await page.keyboard.press('Escape');
  await poll(async()=>(await snapshot()).paused).toBe(true);
  const pausedPosition=(await snapshot()).playerPosition;
  await page.keyboard.down('w');await page.waitForTimeout(500);await page.keyboard.up('w');
  expect((await snapshot()).playerPosition).toEqual(pausedPosition);
  await page.keyboard.press('Escape');
  await poll(snapshot).toMatchObject({paused:false,controlsReady:true});
  await send('ReplayReveal');
  await poll(async()=>(await snapshot()).controlsReady).toBe(false);
  await send('SkipReveal');
  await poll(async()=>(await snapshot()).controlsReady).toBe(true);
  expect(await snapshot()).toMatchObject({podRewardCount:1,scanStored:true,mapOnline:true});
  await stage('Checking the saved map on reload');
  await page.reload();
  await page.waitForFunction(()=>window.__SPACE_DRAGON_UNITY__?.latestSnapshot?.ready && window.__SPACE_DRAGON_UNITY__.latestSnapshot.controlsReady, null, { timeout:180000 });
  report.restored=await snapshot();
  expect(report.restored.podRewardCount).toBe(1);
  expect(report.restored.podOpened).toBe(true);
  expect(report.restored.scanStored).toBe(true);
  expect(report.restored.mapOnline).toBe(true);
  expect(report.errors).toEqual([]);expect(report.externalRequests).toEqual([]);
  report.result='PASS';
  await stage('Map restored');
} catch(error){
  report.result='FAIL';report.failure=String(error);
  await saveReport();
  const page=browser.contexts()[0]?.pages()[0];
  if(page){
    report.lastSnapshot=await page.evaluate(()=>window.__SPACE_DRAGON_UNITY__?.snapshot()).catch(()=>null);
    await page.screenshot({path:path.join(output,'failure.png'),fullPage:true}).catch(()=>{});
  }
  throw error;
}
finally {await saveReport();await browser.close();}
