// Phase 0 supplemental Dogfight review. Run after serve-dogfight.mjs, separately
// from the existing combat-upgrades and 11-case upgrades:off regression suites.
// node tools/unity/review-dogfight.mjs <local-output-directory> reference|compare|sample|capture
import { chromium } from '@playwright/test';
import { assertFeel, combatFlags } from '../phase0/feel.mjs';
import { summarize } from '../phase0/measure.mjs';
import assert from 'node:assert/strict';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const repo = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const mode = process.argv[3];
assert(['reference', 'compare', 'sample', 'capture'].includes(mode), 'Choose compare, sample or capture');
const out = path.resolve(process.argv[2]);
await mkdir(out, { recursive: true });
const legacyUrl = process.env.SPACE_DRAGON_DOGFIGHT_V002_URL;
const legacyProbe = process.env.SPACE_DRAGON_DOGFIGHT_V002_PROBE;
const playerUrl = process.env.SPACE_DRAGON_DOGFIGHT_URL || 'http://127.0.0.1:5207/space-dragon-dogfight/';
const webgl = process.env.SPACE_DRAGON_DOGFIGHT_WEBGL2 === '1';
const size = process.env.SPACE_DRAGON_DOGFIGHT_1080 === '1' ? {width:1920,height:1080} : {width:1280,height:720};
const rate = size.width === 1920 ? 60 : 30;
const stem = mode + '-' + (webgl ? 'webgl2' : 'webgpu');
const file = name => path.join(out, name);
const delay = ms => new Promise(resolve => setTimeout(resolve, ms));
const run = (exe, args) => execFileSync(exe, args, { cwd: repo, windowsHide: true, encoding: 'utf8' }).trim();
const report = { mode, started: new Date().toISOString(), git: run('git', ['rev-parse', 'HEAD']),
  size, browserErrors: [], players: [], encounters: [], trace: [], result: 'FAIL' };
let browser, page;
async function send(method, arg) {
  return page.evaluate(([method, arg]) => window.__SPACE_DRAGON_DOGFIGHT__.send(method, arg), [method, arg]);
}
async function snapshot() {
  return page.evaluate(() => {
    const api = window.__SPACE_DRAGON_DOGFIGHT__;
    if (!api?.instance) return null;
    api.send('RequestSnapshot');
    if (api.lastSnapshotError) throw new Error(api.lastSnapshotError);
    return api.latestSnapshot ? api.snapshot() : null;
  });
}
async function until(predicate, label, timeoutMs = 18000) {
  const limit = Date.now() + timeoutMs;
  let s;
  do {
    s = await snapshot();
    if (s && predicate(s)) return s;
    await delay(40);
  } while (Date.now() < limit);
  throw new Error(label + ' timed out: ' + JSON.stringify(s));
}
function assertCombat(s) {
  assert.equal(s.combatFlags, combatFlags.map(name => name + '=True').join(';'));
}
async function load(address, legacy = false) {
  const url = new URL(address);
  assert(url.protocol === 'http:' && ['localhost','127.0.0.1','[::1]'].includes(url.hostname), 'Local Unity player required');
  const response = await fetch(new URL('build-receipt.json', url), { redirect:'error' });
  assert(response.ok, 'Cannot read served player receipt');
  const body = Buffer.from(await response.arrayBuffer());
  const receipt = JSON.parse(body);
  const receiptSha256 = createHash('sha256').update(body).digest('hex');
  assert.equal(receipt.presentationVersion, legacy ? 'combat-upgrades-v002' : 'combat-feel-v001');
  if (!legacy) assert.deepEqual(receipt, JSON.parse(await readFile(path.join(repo,'unity/SpaceDragon/Builds/DogfightWeb/build-receipt.json'),'utf8')));
  assert.equal(receipt.result, 'Succeeded');
  assert.equal(receipt.dragonVersion,'oscar-v001');
  assert.equal(receipt.textureMode,'bc7');
  assert.equal(receipt.developmentBuild,true);
  await page.goto(url.href, { waitUntil:'domcontentloaded', timeout:180000 });
  const initial = await until(s => s.scene === 'Unity Dogfight' && s.frameSamples > 5, 'Unity initialization', 240000);
  assert.equal(initial.graphics, webgl ? 'OpenGLES3' : 'WebGPU', 'Wrong graphics API');
  assertCombat(initial);
  if (!legacy) assertFeel(initial, true);
  assert.equal(initial.width, size.width);
  assert.equal(initial.height, size.height);
  report.players.push({ receipt, receiptSha256, initial, matchesPublishedV002Receipt: legacy ?
    receiptSha256 === '3bb458220683de6fcf9036c8d7fb1d53a3b9a6d5ee4e493f228d6cb048a34abd' : undefined });
  await page.locator('#unity-canvas').focus();
  await page.mouse.move(size.width / 2, size.height / 2);
  await page.keyboard.press('x', {delay:75});
  console.log(receipt.presentationVersion, initial.graphics, initial.device, initial.browser.readyMs + ' ms');
}

// Both players receive the same pilot commands and the same isolated target. Judge
// state at events, since wall-time waits do not guarantee matching simulation ticks.
async function encounter(label) {
  const legacy = label === 'v002', on = label === 'on';
  const data = { label };
  report.encounters.push(data);
  const photograph = name => page.locator('#unity-canvas').screenshot({ path:file(stem + '-' + label + '-' + name + '.png') });
  await page.evaluate(label => {
    const api = window.__SPACE_DRAGON_DOGFIGHT__;
    api.send('SetReducedMotion', 'false');
    api.send('QaFixture', 'upgrades:on');
    if (label !== 'v002') api.send('QaFixture', 'feel:' + label);
    api.send('QaFixture', 'role:Fighter');
  }, label);
  const start = data.start = await until(s => s.elapsed > .6 && s.fixture && s.enemies.length === 1 && s.hull === 100, 'fighter');
  assertCombat(start);
  if (!legacy) assertFeel(start, on);
  const target = start.enemies[0];
  assert.equal(target.role,'Fighter');
  assert(Math.abs(target.distance - 140) < .2);
  assert(Math.abs(start.cameraTrailingDistance - 8) <= .2);
  await page.mouse.move(target.screenX * size.width, target.screenY * size.height);
  await photograph('framing');
  await page.mouse.down();
  try {
    const hit = data.hit = await until(s => s.ordinaryHits >= 2, 'twin laser hit');
    assert.equal(hit.laserBeamsFired, hit.shotsFired * 2);
    assert.equal(target.health - hit.enemies[0].health, hit.ordinaryHits * 4);
    await photograph('contact');
    data.kill = await until(s => s.kills === 1, 'defeat by wing lasers');
  } finally { await page.mouse.up(); }
  await photograph('disable');
  const kill = data.kill;
  assert.equal(kill.ordinaryHits, Math.ceil(target.health / 4));
  assert.equal(kill.pickups + kill.debris.length, 1);
  await send('QaFixture', 'perfect:bolt');
  const impact = data.impact = await until(s => s.damageHits >= 1, 'hostile bolt');
  if (!legacy) {
    assert.equal(impact.combatFlags, start.combatFlags);
    assertFeel(impact, on);
    assert.equal(impact.killSequencesStarted, on ? 1 : 0);
    assert.equal(impact.hitConfirms > 0, on);
    assert.equal(impact.cameraImpacts > 0, on);
    if (!on) for (const s of [data.hit,kill,impact]) {
      assert.equal(s.cameraShakeMetres,0);
      assert.equal(s.cameraLensOffset,0);
      assert.equal(s.cameraTrauma,0);
      assert.equal(s.hitConfirm,'None');
    }
  }
  await send('QaFixture','comeback');
  data.comeback = await until(s => s.comebackActive, 'comeback HUD');
  if (!legacy) assert.equal(data.comeback.hudMode, 'Comeback');
  await photograph('hud');
  data.rules = { flags:start.combatFlags, role:target.role, hp:target.maxHealth, hull:impact.hull,
    weapons:impact.weapons, propulsion:impact.propulsion, kills:kill.kills, hits:kill.ordinaryHits,
    rewards:kill.pickups + kill.debris.length, capacity:start.breathCapacity, missiles:start.missileCharges,
    comeback:data.comeback.comebackActive };
  return data;
}
function compare(reference, actual) {
  assert.deepEqual(actual.rules, reference.rules, 'combat/award mismatch');
  for (const field of ['fov','cameraTrailingDistance','aimX','aimY']) {
    assert(Math.abs(reference.start[field] - actual.start[field]) < .02, 'framing mismatch: ' + field);
  }
  for (const field of ['screenX','screenY']) {
    assert(Math.abs(reference.start.enemies[0][field] - actual.start.enemies[0][field]) < .002, 'target mismatch: ' + field);
  }
}

// Observe only Web Audio connections routed to the isolated game page's output.
// No desktop stream, microphone, webcam, fake audio source, or host audio mix.
function installAudioTap() {
  const connect = AudioNode.prototype.connect;
  const destinations = new Map();
  AudioNode.prototype.connect = function(destination, ...args) {
    const result = connect.call(this, destination, ...args);
    if (destination === this.context.destination && this.context.createMediaStreamDestination) {
      if (!destinations.has(this.context)) destinations.set(this.context, this.context.createMediaStreamDestination());
      connect.call(this, destinations.get(this.context), args[0] ?? 0, 0);
    }
    return result;
  };
  window.phaseZeroAudio = destinations;
}
async function startRecording() {
  report.recording = await page.evaluate(async rate => {
    const stream = document.querySelector('#unity-canvas').captureStream(rate);
    const [tap] = window.phaseZeroAudio.values();
    if (tap) {
      await tap.context.resume();
      stream.addTrack(tap.stream.getAudioTracks()[0]);
    }
    const mimeType = ['video/webm;codecs=vp8,opus','video/webm'].find(type => MediaRecorder.isTypeSupported(type));
    const recorder = new MediaRecorder(stream, {mimeType, videoBitsPerSecond:rate === 60 ? 18000000 : 8500000});
    const chunks = [];
    recorder.ondataavailable = event => { if (event.data.size > 0) chunks.push(event.data); };
    window.phaseZeroStop = () => {
      recorder.onstop = () => {
        const a = document.createElement('a');
        a.download = 'dogfight.webm';
        a.href = URL.createObjectURL(new Blob(chunks, {type:'video/webm'}));
        a.click();
      };
      recorder.stop();
    };
    recorder.start(1000);
    return { mime:recorder.mimeType, requestedFps:rate, audioTracks:stream.getAudioTracks().length };
  }, rate);
}
async function finishRecording() {
  const download = page.waitForEvent('download', {timeout:60000});
  await page.evaluate(() => window.phaseZeroStop());
  const raw = file(stem + '.webm');
  await (await download).saveAs(raw);
  const movie = file('06-Dogfight.mp4');
  run('ffmpeg', ['-y','-hide_banner','-loglevel','error','-i',raw,'-map','0:v:0','-map','0:a:0?',
    '-vf','fps=' + rate + ',format=yuv420p','-c:v','libx264','-preset','veryfast','-crf','18',
    '-c:a','aac','-b:a','160k','-movflags','+faststart',movie]);
  report.recording.probe = JSON.parse(run('ffprobe', ['-v','error','-show_format','-show_streams','-of','json',movie]));
  assert(Number(report.recording.probe.format.duration) > 55, 'Recording ended early');
  run('ffmpeg', ['-v','error','-xerror','-i',movie,'-f','null','-']);
  run('ffmpeg', ['-y','-loglevel','error','-i',movie,'-vf','fps=1/5,scale=320:180,tile=4x4','-frames:v','1',file(stem + '-sheet.jpg')]);
}
// Free encounter, no condition fixtures. Track naturally spawned enemies. Use
// actual browser keys for spelling, rolling, boost and weapons. The only QA
// messages in the timing pass bracket the collection of Update intervals.
async function fly() {
  const capture = mode === 'capture';
  const held = new Set();
  async function hold(key, active) {
    if (active === held.has(key)) return;
    if (active) {await page.keyboard.down(key); held.add(key);}
    else {await page.keyboard.up(key); held.delete(key);}
  }
  const press = key => page.keyboard.press(key,{delay:65});
  async function restart() {
    for (const key of held) await hold(key,false);
    await page.mouse.up();
    await send('RestartEncounter');
    await delay(300);
    if (!(await snapshot()).mouseAim) await press('m');
    await page.mouse.move(size.width / 2, size.height / 2);
    await page.mouse.down();
  }
  await send('SetSoundEnabled','true');
  await restart();
  await delay(850);
  const before = report.start = await snapshot();
  assert(before.sound && !before.fixture && !before.dead && !before.paused);
  assertCombat(before); assertFeel(before,true);
  if (capture) await startRecording();
  else {
    assert.equal(typeof before.phaseZeroDurationMs,'number','Rebuild with native frame instrumentation');
    await send('QaFixture','timing:begin');
  }
  const started = Date.now();
  let rollAt = 2000, brakeAt = 0, lastLog = -5000, restarts = 0;
  while (true) {
    const s = await snapshot();
    const wallMs = Date.now() - started;
    const t = capture ? wallMs : s.phaseZeroDurationMs;
    assert(!s.fixture && !s.paused, 'Expected unpaused natural combat');
    assert(wallMs < 160000, 'Insufficient active combat time');
    const {elapsed, kills, wave, shotsFired, ordinaryHits, hull, damageHits, rolls, breathsResolved,
      missilesLaunched, wingmanRuns, dead, comebackActive, boosting, hitConfirms, cameraImpacts} = s;
    report.trace.push({t,wallMs,restarts,elapsed,kills,wave,shotsFired,ordinaryHits,hull,damageHits,rolls,
      breathsResolved,missilesLaunched,wingmanRuns,dead,comebackActive,boosting,hitConfirms,cameraImpacts});
    if (t > lastLog + 5000) {
      console.log(mode, Math.round(t/1000) + 's', {wave, kills, rolls, breathsResolved, restarts});
      lastLog = t;
    }
    if (t >= 63000) break;
    if (s.dead || s.won) {await restart(); restarts++; continue;}
    if (s.comebackActive) {await press('F1'); await delay(180); continue;}
    const targets = s.enemies.filter(e => !e.dead && e.screenZ > 0 && e.screenX > .04 && e.screenX < .96 &&
      e.screenY > .065 && e.screenY < .935);
    const score = e => Math.abs(e.screenX - .5) + Math.abs(e.screenY - .5) + e.distance / 2000;
    targets.sort((a,b) => score(a) - score(b));
    const target = targets[0];
    if (target) {
      await page.mouse.move(target.screenX * size.width, target.screenY * size.height);
    } else {
      await page.mouse.move(size.width * .5, size.height * .5);
    }
    const turn = target ? target.screenX - .5 : (Math.floor(t / 12500) % 2 === 0 ? 1 : -1);
    await hold('ArrowRight', turn > .23);
    await hold('ArrowLeft', turn < -.23);
    await hold('ArrowUp', !!target && target.screenY < .24);
    await hold('ArrowDown', !!target && target.screenY > .76);
    await hold('Shift', t % 8900 > 7300);
    if (s.warning === 'IncomingMissile') brakeAt = t + 450;
    await hold('b', t < brakeAt);
    if ((t > rollAt || t < brakeAt) && s.evasion > 55 && !s.rollAngle) {
      await press(Math.floor(t/6000) % 2 ? 'q' : 'e');
      rollAt = t + 5900;
    } else if (s.breathPhase === 'Charging' && s.word?.[s.letterIndex]) {
      await press(s.word[s.letterIndex].toLowerCase());
    } else if (s.breathPhase === 'Ready' && s.breathLockedCount > 0) {
      await press('Space');
    } else if (s.lockState === 'Locked' && s.missileCharges && target) {
      await press('Enter');
    } else if (s.wingmanCooldown <= 0 && !s.wingmanRunning && elapsed > 4) await press('t');
    await delay(135);
  }
  if (capture) await finishRecording();
  else {
    await send('QaFixture','timing:end');
    const {phaseZeroFramesMs, ...end} = await snapshot();
    const stats = summarize(phaseZeroFramesMs);
    assert(Math.abs(stats.seconds * 1000 - end.phaseZeroDurationMs) < 10 && stats.seconds >= 60);
    report.end = end;
    report.stats = { ...stats, restarts, quality:end.phaseZeroQuality, backend:end.graphics, width:end.width, height:end.height,
      readyMs:before.browser.readyMs, source:'Unity Update wall clock during unrecorded active play, excluding menus, loss, victory and restart boundaries' };
    await writeFile(file(stem + '-frames.json'), JSON.stringify(phaseZeroFramesMs));
    console.log(report.stats);
  }
  assert(report.trace.some(s => s.shotsFired > 5) && report.trace.some(s => s.rolls > 0), 'Pilot input not observed');
}

try {
  browser = await chromium.launch({channel:'chrome', headless:true, args:webgl ? ['--disable-features=WebGPUService'] : []});
  report.chrome = browser.version();
  const context = await browser.newContext({viewport:size,deviceScaleFactor:1,acceptDownloads:true,serviceWorkers:'block'});
  page = await context.newPage();
  page.on('pageerror', error => report.browserErrors.push(error.message));
  page.on('console', message => {
    if (message.type() === 'error') report.browserErrors.push(message.text());
  });
  if (mode === 'capture') await page.addInitScript(installAudioTap);
  let legacy;
  if (mode === 'compare' && legacyProbe) {
    const saved = JSON.parse(await readFile(legacyProbe,'utf8'));
    assert.equal(saved.mode,'reference');
    assert.equal(saved.result,'PASS');
    assert.equal(saved.players[0].matchesPublishedV002Receipt,true);
    assert.equal(saved.players[0].initial.graphics,webgl ? 'OpenGLES3' : 'WebGPU');
    assert.deepEqual(saved.size,size);
    legacy = saved.encounters[0];
    report.reference = { started:saved.started, player:saved.players[0], encounter:legacy };
  } else if (mode === 'reference' || (mode === 'compare' && legacyUrl)) {
    await load(legacyUrl,true);
    legacy = await encounter('v002');
  }
  if (mode !== 'reference') await load(playerUrl);
  if (mode === 'compare') {
    report.scope = legacy ? 'Separate v002 binary, v001 with feel:off, then restored feel:on' :
      'v002 configuration via feel:off on the same binary. Separate November binary NOT TESTED';
    const off = await encounter('off');
    const on = await encounter('on');
    compare(off,on);
    if (legacy) compare(legacy,off);
    await send('QaFixture','feel:on');
    const restored = await snapshot();
    assertFeel(restored,true); assertCombat(restored);
  } else if (mode !== 'reference') await fly();
  assert.deepEqual(report.browserErrors, [], 'Browser errors');
  report.result = 'PASS';
} catch (error) {
  report.error = String(error.stack || error);
  process.exitCode = 1;
  console.error(error);
} finally {
  report.finished = new Date().toISOString();
  await writeFile(file(stem + '.json'), JSON.stringify(report,null,2));
  if (browser) await browser.close();
  console.log(report.result,file(stem + '.json'));
}
