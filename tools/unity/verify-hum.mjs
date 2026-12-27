// Run the actual WebGL title, all eleven beats and the Day 2 reload in a
// fresh browser context. No save editing or synthetic Unity messages.
import { expect } from '@playwright/test';

import { waitForPlayerSave } from './wait-for-player-save.mjs';

export async function verifyHum({ page, canvas, report, snapshot, stage, screenshot }) {
  report.route = 'The Hum';
  const first = { story:true, scene:'FrontDoor', panel:'Title', day:1, next:'Opening', pieces:0, notes:0 };
  const tomorrow = { story:true, day:2, next:'Blocks', pieces:1, notes:1 };
  expect(report.initial).toMatchObject(first);
  expect(report.initial.performance.platform).toBe('WebGLPlayer');
  // The menu accepts keys even when the build notes cover the entire title.
  if (process.env.SPACE_DRAGON_REQUIRE_HUM === '1' || 'stampOnly' in report.initial)
    expect(report.initial.stampOnly, 'Scripted play needs the corner stamp alone').toBe(true);
  const read = async () => {
    const state = await snapshot();
    expect(report.errors).toEqual([]);
    expect(report.externalRequests).toEqual([]);
    expect(state.saveFailed, 'The host reported a save failure').toBe(false);
    if ('stampOnly' in report.initial) expect(state.stampOnly).toBe(true);
    return state;
  };
  const wait = async (expected, timeout=180000) => {
    let current;
    await expect.poll(async () => current = await read(), {timeout, intervals:[250, 500]}).toMatchObject(expected);
    return current;
  };
  const play = async () => {
    await canvas.focus();
    await page.keyboard.press('Space');
  };
  report.commits = [];
  const restart = async state => {
    // Wait for another completed frame after the checkpoint. Unity flushes
    // the browser filesystem asynchronously. Only a fresh player proves it.
    await expect.poll(async () => (await read()).frame, {timeout:60000}).toBeGreaterThan(state.frame);
    report.commits.push(await waitForPlayerSave(page, true));
    await page.reload();
    await page.waitForFunction(() => window.__SPACE_DRAGON_UNITY__?.latestSnapshot?.ready, null, {timeout:300000});
  };
  if (report.software) {
    // This is a route check. The software renderer has to draw at least
    // fifteen frames for every second of play, even on a slow machine.
    await page.setViewportSize({width:672,height:620});
    await expect.poll(() => canvas.evaluate(element => element.width), {timeout:60000}).toBe(640);
  }
  await stage('Playing The Hum from the story title');
  if (!('stampOnly' in report.initial)) {
    // Archived DAYBREAK players predate the query flag and 12 s notice probe.
    await page.waitForTimeout(13000);
  }
  await expect.poll(async () => (await read()).frame, {timeout:60000}).toBeGreaterThan(report.initial.frame);
  expect(await read()).toMatchObject(first);
  await screenshot('title.png');
  await play();
  const beats = ['chapter','countdown','walk-out','lift','shield','climb','puddle','unfold','flight','home','goodnight'];
  for (const [beat, name] of beats.entries()) {
    const expected = {story:true, scene:'FirstContact', panel:'Playing', controlsReady:true, beat, day:1, notes:0};
    const current = await wait(expected, report.software ? 1500000 : 300000);
    report.samples.push({beat, name, measurement:current});
    await stage('The Hum · '+name);
    if (beat === 1) {
      await page.keyboard.press('Escape');
      const paused = await wait({panel:'Paused', paused:true, beat});
      await expect.poll(async () => (await read()).frame, {timeout:60000}).toBeGreaterThan(paused.frame);
      expect((await read()).beatSeconds).toBe(paused.beatSeconds);
      await play();
      await wait(expected);
      await expect.poll(async () => (await read()).beatSeconds, {timeout:60000}).toBeGreaterThan(2);
      await screenshot('living-room.png');
    }
    if (beat === 7) {
      report.pod = await wait({beat, podOpened:true, mapOnline:false}, 300000);
      await screenshot('pod.png');
      report.map = await wait({beat, podOpened:true, mapOnline:true, day:1, notes:0}, report.software ? 1500000 : 300000);
      await screenshot('map.png');
    }
    if (beat >= 8) expect(current).toMatchObject({podOpened:true, mapOnline:true});
    if (beat === 10) {
      await expect.poll(async () => (await read()).beatSeconds, {timeout:180000}).toBeGreaterThan(5);
      await screenshot(name+'.png');
    }
    if (beat === 8) {
      await stage('Restarting from the first flight before any reward');
      await page.keyboard.press('Escape');
      const flight = await wait({...first, scene:'FirstContact', panel:'Paused', paused:true, beat,
        podOpened:true, mapOnline:true});
      await restart(flight);
      await wait({...first, controlsReady:true, dayCard:false});
      await play();
      // A restart at the prologue must fail immediately, even if a quick
      // player could reach flight again within the timeout.
      await expect.poll(async () => {
        const state = await read();
        if (state.scene !== 'FirstContact' || state.panel !== 'Playing' || !state.controlsReady || !(state.beat >= 0))
          return false;
        report.resumedFlight = state;
        return true;
      }, {timeout:300000, intervals:[250, 500]}).toBe(true);
      expect(report.resumedFlight).toMatchObject({...expected, podOpened:true, mapOnline:true, pieces:0, paused:false});
      // Five seconds shows the family hovering in the yard. Wait for the
      // resumed flight to be over the town before taking its still.
      await expect.poll(async () => (await read()).beatSeconds, {timeout:600000}).toBeGreaterThan(32);
      report.aloft = await read();
      expect(report.aloft).toMatchObject(expected);
      await screenshot('flight.png');
    }
  }
  const title = {...tomorrow, scene:'FrontDoor', panel:'Title', dayCard:true, controlsReady:true};
  report.completed = await wait(title, report.software ? 1500000 : 300000);
  await stage('Checking Day 2 after a cold reload');
  await restart(report.completed);
  report.restored = await wait(title);
  await play();
  await wait({...tomorrow, panel:'Morning', dayCard:true});
  await screenshot('day-two.png');
  await play();
  const atMap = {...tomorrow, panel:'Playing', scene:'FirstContact', controlsReady:true,
    dayCard:false, podOpened:true, mapOnline:true, atMap:true};
  report.blocks = await wait(atMap);
  await screenshot('blocks-map.png');
  await stage('Reopening Day 2 without repeating the sunrise');
  await restart(report.blocks);
  await wait({...title, dayCard:false});
  await play();
  report.reopened = await wait(atMap);
  await read();
  report.result = 'PASS';
  await stage('The Hum complete · Day 2 opened the saved map');
}
