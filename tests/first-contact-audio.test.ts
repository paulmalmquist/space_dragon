import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createFirstContactAudio } from '../src/game/first-contact-audio.ts';
import { CONTACT_HZ, lengths, renderContactSound } from '../src/game/first-contact-score.ts';
import type { Sound } from '../src/game/first-contact-score.ts';

test('the opening score is deterministic, bounded and leaves Morrow alone after static', () => {
  let peakSum = 0, footPeak = 0;
  for (const name of Object.keys(lengths) as Sound[]) {
    const samples = renderContactSound(name);
    assert.equal(samples.length, Math.round(CONTACT_HZ * lengths[name]));
    assert.deepEqual(samples, renderContactSound(name));
    const peak = samples.reduce((max, x) => Math.max(max, Math.abs(x)), 0);
    assert.ok(peak > .01 && peak < .8, name);
    if (name === 'floor' || name === 'grass') footPeak = Math.max(footPeak, peak);
    else peakSum += peak;
    if (name === 'room' || name === 'yard') {
      assert.ok(Math.abs(samples[0] - samples.at(-1)!) < .04, 'loop seam stays in the noise floor');
    } else {
      assert.equal(Math.abs(samples[0]) + Math.abs(samples.at(-1)!), 0);
    }
  }
  // Even summing absolute peaks from every cue at once must leave headroom.
  assert.ok((peakSum + footPeak) * .48 < .93);
  const tail = renderContactSound('signal').slice(1.5 * CONTACT_HZ, 2.5 * CONTACT_HZ);
  let cycles = 0;
  for (let i = 1; i < tail.length; i++) if (tail[i - 1] < 0 && tail[i] >= 0) cycles++;
  assert.ok(Math.abs(cycles - 129.6) < 1);
});

class Gain {
  gain = { value: 1, setTargetAtTime: (value: number) => { this.gain.value = value; } };
  connect() {}
  disconnect() {}
}

class Source {
  loop = false;
  playing = false;
  playbackRate = { value: 1 };
  onended: (() => void) | null = null;
  connect() {}
  disconnect() {}
  start() { this.playing = true; }
  stop() { this.playing = false; this.onended?.(); }
}

class AudioDevice {
  state: AudioContextState = 'running';
  currentTime = 0;
  gains: Gain[] = [];
  sources: Source[] = [];
  createGain() { const node = new Gain(); this.gains.push(node); return node; }
  createBuffer() { return { copyToChannel() {} }; }
  createBufferSource() { const node = new Source(); this.sources.push(node); return node; }
  async resume() { this.state = 'running'; }
  async suspend() { this.state = 'suspended'; }
  async close() { this.state = 'closed'; }
  get active() { return this.sources.filter(source => source.playing); }
}

test('sound is opt-in, crosses the doorway, ducks for speech and rate-limits the approach', () => {
  const hardware = new AudioDevice();
  let starts = 0, speaking = false;
  const audio = createFirstContactAudio(() => { starts++; return hardware as unknown as AudioContext; }, () => speaking);
  audio.update(true, false);
  audio.cue('signal');
  assert.equal(starts, 0);
  audio.setEnabled(true);
  assert.equal(starts, 1);
  const [master, room, yard] = hardware.gains;
  const level = master.gain.value;
  assert.ok(room.gain.value > yard.gain.value);
  speaking = true;
  audio.update(false, true);
  assert.ok(room.gain.value < yard.gain.value);
  assert.ok(master.gain.value < level / 2);
  hardware.active.find(source => !source.loop)!.stop();
  speaking = false;
  audio.update(false, false);
  audio.update(false, true);
  assert.equal(master.gain.value, level);
  assert.equal(audio.snapshot().counts.near, 1);
  hardware.currentTime = 5;
  audio.update(false, true);
  assert.equal(audio.snapshot().counts.near, 1, 'standing nearby does not loop the cue');
  audio.update(false, false);
  audio.update(false, true);
  assert.equal(audio.snapshot().counts.near, 2);
  audio.dispose();
});

test('repeated interactions stay bounded and pause, mute and disposal discard stale one-shots', async () => {
  const hardware = new AudioDevice();
  const audio = createFirstContactAudio(() => hardware as unknown as AudioContext);
  audio.setEnabled(true);
  audio.update(false, true);
  for (let i = 0; i < 25; i++) {
    audio.cue('signal'); audio.cue('impact'); audio.cue('open'); audio.cue('scan');
  }
  assert.deepEqual(audio.snapshot().counts, { near: 1, signal: 1, impact: 1, open: 1, scan: 1, floor: 0, grass: 0 });
  assert.equal(hardware.active.length, 7);
  audio.setPaused(true);
  audio.cue('open');
  assert.equal(hardware.active.length, 0);
  audio.setPaused(false);
  assert.equal(hardware.active.length, 2);
  assert.ok(hardware.active.every(voice => voice.loop));
  audio.setEnabled(false);
  assert.equal(hardware.active.length, 0);
  audio.setEnabled(true);
  audio.dispose();
  audio.dispose();
  audio.setEnabled(true);
  await Promise.resolve();
  assert.equal(hardware.state, 'closed');
  assert.equal(hardware.active.length, 0);
  assert.equal(audio.snapshot().voices, 0);
});

test('blocked device and rejected browser resume never queue or break game events', async () => {
  const device = new AudioDevice();
  device.state = 'suspended';
  device.resume = async () => { throw Error('gesture required'); };
  const audio = createFirstContactAudio(() => device as unknown as AudioContext);
  const unavailable = createFirstContactAudio(() => { throw Error('no device'); });
  for (const mix of [audio, unavailable]) {
    mix.setEnabled(true);
    mix.cue('signal');
    mix.update(false, true);
    await Promise.resolve();
    assert.equal(mix.snapshot().voices, 0);
    mix.dispose();
  }
});

test('a material-specific step tracks travel, alternating feet, ignoring idle and teleports', () => {
  const device = new AudioDevice();
  const audio = createFirstContactAudio(() => device as unknown as AudioContext);
  audio.setEnabled(true);
  audio.step(.1, .5, true);
  audio.step(.1, 0, true);
  audio.step(.1, 9, true);
  audio.step(.1, .4, true);
  assert.equal(audio.snapshot().counts.floor, 0);
  audio.step(.1, .45, true);
  assert.equal(audio.snapshot().counts.floor, 1);
  const foot = device.active.at(-1)!;
  assert.equal(foot.playbackRate.value, .96);
  foot.stop();
  for (let i = 0; i < 9; i++) {
    audio.step(.04, .1, false);
    audio.step(.004, 0, false);
  }
  assert.equal(audio.snapshot().counts.grass, 1);
  assert.equal(device.active.at(-1)!.playbackRate.value, 1.04);
  audio.dispose();
});

test('a late audio worker cannot restart a paused or muted scene, and blocked workers fall back', () => {
  const previous = Object.getOwnPropertyDescriptor(globalThis, 'Worker');
  const requests: WorkerDouble[] = [];
  class WorkerDouble {
    terminated = false;
    onmessage?: (message: { data: [] }) => void;
    onerror?: (event: { preventDefault(): void }) => void;
    constructor() { requests.push(this); }
    terminate() { this.terminated = true; }
  }
  Object.defineProperty(globalThis, 'Worker', { configurable: true, value: WorkerDouble });
  const device = new AudioDevice();
  const audio = createFirstContactAudio(() => device as unknown as AudioContext);
  try {
    audio.setEnabled(true);
    audio.cue('signal');
    assert.equal(requests.length, 1);
    assert.equal(audio.snapshot().counts.signal, 1, 'an early action is heard immediately');
    audio.setPaused(true);
    assert.equal(requests[0].terminated, true);
    requests[0].onmessage!({ data: [] });
    assert.equal(audio.snapshot().voices, 0);
    audio.setPaused(false);
    assert.equal(requests.length, 2);
    requests[1].onerror!({ preventDefault() {} });
    assert.equal(audio.snapshot().voices, 2);
    assert.equal(audio.snapshot().counts.signal, 1, 'no replay of the early action');
    audio.setEnabled(false);
    requests[1].onmessage!({ data: [] });
    assert.equal(audio.snapshot().voices, 0);
  } finally {
    audio.dispose();
    if (previous) Object.defineProperty(globalThis, 'Worker', previous);
    else Reflect.deleteProperty(globalThis, 'Worker');
  }
});
