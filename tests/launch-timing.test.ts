import { test } from 'node:test';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import assert from 'node:assert/strict';
import { BREAKUP, CUT_TO_YARD, TOUCHDOWN, HANDOFF, launchShot } from '../src/game/launch-timing.ts';

test('the monitor drops to the signal before the camera cuts to the backyard', () => {
  const stages = [0, BREAKUP, CUT_TO_YARD, TOUCHDOWN, HANDOFF].map(t => launchShot(t).shot);
  assert.deepEqual(stages, ['launch','distress','descent','impact','walk']);
  assert.ok(HANDOFF < 2.5);
});

test('the pod lands once at the walk target with one pulse and no ground penetration', () => {
  for (const fps of [20,30,60,120]) {
    let before = launchShot(CUT_TO_YARD);
    let pulses = 0;
    for (let frame = 1; frame <= 2*fps; frame++) {
      const now = launchShot(CUT_TO_YARD + frame/fps);
      assert.ok(now.y >= .01);
      if (now.age < 0) {
        assert.ok(now.x < before.x && now.y < before.y && now.z > before.z);
        assert.ok(now.glow > before.glow);
      } else {
        assert.equal(now.x, 3.5);
        assert.equal(Math.abs(now.z), 0);
        if (before.age < 0) pulses++;
        else assert.ok(now.glow < before.glow);
      }
      before = now;
    }
    assert.equal(pulses, 1);
    assert.equal(launchShot(TOUCHDOWN).y, .01);
    assert.equal(launchShot(TOUCHDOWN).glow, 1);
    assert.ok(Math.abs(launchShot(HANDOFF).y-.01) < .0001);
  }
});

test('Unity keeps the same home camera marks and launch cues as the browser', () => {
  const script = fileURLToPath(new URL('../tools/unity/sync-contact-views.mjs', import.meta.url));
  const verified = execFileSync(process.execPath, [script, '--verify'], { encoding: 'utf8' });
  assert.match(verified, /camera marks 15, launch timings 4, verified/);
});
