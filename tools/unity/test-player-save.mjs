// Browser-only fixture, in a private context without an actual Unity player.
import assert from 'node:assert/strict';
import { chromium } from '@playwright/test';
import { persistedSave, waitForPlayerSave } from './wait-for-player-save.mjs';

const browser = await chromium.launch({executablePath:process.env.CHROMIUM_PATH || undefined});
try {
  const page = await browser.newPage();
  await page.route('**/*', route => route.fulfill({contentType:'text/html', body:'<title>Save fixture</title>'}));
  await page.goto('http://127.0.0.1/');
  const key = 'space-dragon.unity.first-contact.v1';
  const probe = () => page.evaluate(persistedSave, {chapter:true, key});
  await page.evaluate(key => {
    const file = (...values) => ({contents:Uint8Array.from(values)});
    const story = {'a.save':file(1), 'b.save':file(2), 'c.save':file(3),
      scenes:{contents:{initial:{contents:{[key]:file(4), 'uncommitted.tmp':file(8)}}}}};
    const drive = {contents:new TextEncoder().encode('space-dragon.unity.drive.v1')};
    const mount = {contents:{story:{contents:story}, drive}, mount:{mountpoint:'/idbfs', idbPersistState:0}};
    window.__SPACE_DRAGON_TOWN_DRIVE__ = window.__SPACE_DRAGON_UNITY__ =
      {instance:{Module:{__unityIdbfsMount:mount}}};
    window.fixture = {mount, story, drive, checkpoint:story.scenes.contents.initial.contents[key]};
  }, key);
  assert.equal(await probe(), false);
  assert.deepEqual(await page.evaluate(() => indexedDB.databases()), []);
  await page.evaluate(async key => {
    const {drive} = window.fixture;
    const request = indexedDB.open('/idbfs', 1);
    request.onupgradeneeded = () => request.result.createObjectStore('FILE_DATA');
    const db = await new Promise(resolve => {request.onsuccess = () => resolve(request.result);});
    const tx = db.transaction('FILE_DATA','readwrite');
    const files = tx.objectStore('FILE_DATA');
    ['a','b','c'].forEach((slot,i) => files.put({contents:Uint8Array.of(i + 1)}, '/idbfs/story/' + slot + '.save'));
    files.put({contents:Uint8Array.of(4)}, '/idbfs/story/scenes/initial/' + key);
    files.put(drive,'/idbfs/drive');
    await new Promise(resolve => {tx.oncomplete = resolve;});
    db.close();
    const begin = IDBDatabase.prototype.transaction;
    IDBDatabase.prototype.transaction = function (...args) {
      if (args[1] !== 'readonly') throw new Error('Unexpected write');
      return begin.apply(this, args);
    };
  }, key);
  await page.evaluate(() => { window.fixture.mount.mount.idbPersistState = 1; });
  assert.equal(await probe(), false);
  await page.evaluate(() => {
    window.fixture.mount.mount.idbPersistState = 0;
    window.fixture.checkpoint.contents[0] = 42;
  });
  assert.equal(await probe(), false);
  await page.evaluate(() => {
    window.fixture.checkpoint.contents[0] = 4;
    window.fixture.story['c.save'].contents[0] = 42;
  });
  assert.equal(await probe(), false);
  await page.evaluate(() => { delete window.fixture.story['c.save']; });
  assert.equal(await probe(), false);
  await page.evaluate(() => { window.fixture.story['c.save'] = {contents:Uint8Array.of(3)}; });
  const {waitMs, ...chapter} = await waitForPlayerSave(page, true);
  assert.deepEqual(chapter, {campaignCopies:3, sceneCheckpoint:true, persistState:0});
  const drive = await waitForPlayerSave(page, false);
  assert.equal(drive.files.length, 1);
  assert.equal(drive.files[0].path, '/idbfs/drive');
  assert.match(drive.files[0].sha256, /^[a-f0-9]{64}$/);
  console.log('PASS · read-only IndexedDB checks for The Hum and Town Drive');
} finally {
  await browser.close();
}
