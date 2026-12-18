import { CONTACT_HZ, renderContactSound } from './first-contact-score.ts';
import type { ContactCue, Sound } from './first-contact-score.ts';
export type { ContactCue } from './first-contact-score.ts';

type Voice = { source: AudioBufferSourceNode; gain: GainNode };
type Bank = [Sound, Float32Array<ArrayBuffer>][];
// The opening uses the Rocketbox run clip at 2.275 m/s, two contacts per loop.
const STEP_METRES = 2.275 * .7333 / 2;

function defaultContext() {
  const Audio = window.AudioContext ?? (window as Window & { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
  return new Audio();
}

function narratorSpeaking() {
  try { return window.speechSynthesis?.speaking ?? false; } catch { return false; }
}

/** Presentation only. The opt-in call must come directly from a user gesture. */
export function createFirstContactAudio(makeContext = defaultContext, speaking = narratorSpeaking) {
  const clips = new Map<Sound, AudioBuffer>();
  const voices = new Map<Sound, Voice>();
  const counts = { signal: 0, impact: 0, near: 0, open: 0, scan: 0, floor: 0, grass: 0 };
  let ctx: AudioContext | undefined, master: GainNode | undefined;
  let worker: Worker | undefined;
  let enabled = false, paused = false, disposed = false, inside = true, close = false;
  let ducked = false, nextApproach = 0, stride = 0, stopped = 0, left = false;
  const volume = () => ducked ? .15 : .48;
  const ambience = (name: Sound) => name === 'room' ? (inside ? .86 : .05) : (inside ? .11 : .95);

  function silence() {
    stride = 0;
    worker?.terminate();
    worker = undefined;
    for (const { source, gain } of voices.values()) {
      source.onended = null;
      source.stop();
      source.disconnect();
      gain.disconnect();
    }
    voices.clear();
  }

  function cache(name: Sound, samples: Float32Array<ArrayBuffer>) {
    if (!ctx || clips.has(name)) return;
    const clip = ctx.createBuffer(1, samples.length, CONTACT_HZ);
    clip.copyToChannel(samples, 0);
    clips.set(name, clip);
  }

  function play(name: Sound, loop: boolean) {
    if (!ctx || !master || ctx.state !== 'running' || voices.has(name)) return;
    // A player can interact before the worker returns. Synthesize just that
    // cue when needed, never queue it for replay at a later point in the scene.
    if (!clips.has(name)) cache(name, renderContactSound(name));
    const source = ctx.createBufferSource(), gain = ctx.createGain();
    source.buffer = clips.get(name)!;
    source.loop = loop;
    if (name === 'floor' || name === 'grass') source.playbackRate.value = left ? .96 : 1.04;
    source.connect(gain);
    gain.connect(master);
    if (loop) {
      gain.gain.value = 0;
      gain.gain.setTargetAtTime(ambience(name), ctx.currentTime, .17);
    }
    source.onended = () => {
      source.disconnect();
      gain.disconnect();
      if (voices.get(name)?.source === source) voices.delete(name);
    };
    source.start();
    voices.set(name, { source, gain });
    if (name !== 'room' && name !== 'yard') counts[name]++;
  }

  function startBeds(useWorker = true) {
    if (disposed || !enabled || paused || !ctx || ctx.state !== 'running' || worker) return;
    if (useWorker && !clips.has('room') && typeof Worker !== 'undefined') {
      try {
        const request = new Worker(new URL('./first-contact-bank.worker.ts', import.meta.url), { type: 'module' });
        worker = request;
        const finish = (bank: Bank) => {
          if (request !== worker) return;
          worker.terminate();
          worker = undefined;
          try {
            for (const [name, samples] of bank) cache(name, samples);
            startBeds(false);
          } catch { silence(); }
        };
        request.onmessage = (event: MessageEvent<Bank>) => finish(event.data);
        request.onerror = event => { event.preventDefault(); finish([]); };
        return;
      } catch { /* Fall back to inline synthesis if worker creation is blocked. */ }
    }
    try {
      play('room', true);
      play('yard', true);
    } catch { silence(); }
  }

  function sync() {
    if (disposed) return;
    if (!enabled || paused) {
      silence();
      if (ctx?.state === 'running') void ctx.suspend().catch(() => {});
      return;
    }
    try {
      if (!ctx) {
        ctx = makeContext();
        master = ctx.createGain();
        master.gain.value = volume();
        master.connect(ctx.destination);
        ctx.onstatechange = () => {
          if (ctx?.state === 'running') {
            if (!enabled || paused) sync();
            else startBeds();
          } else silence();
        };
      }
      // Resume can race a pending suspend on rapid mute/unmute.
      void ctx.resume().then(() => startBeds()).catch(() => {});
      if (ctx.state === 'running') startBeds();
    } catch {
      // Unsupported or policy-blocked output must never block the game.
      silence();
    }
  }

  function cue(name: ContactCue) {
    if (!enabled || paused || disposed) return;
    try { play(name, false); } catch { /* audio hardware is optional */ }
  }

  return {
    cue,
    /** Only for the opening walk. Practice already has footsteps in HeroAudio. */
    step(dt: number, distance: number, paved: boolean) {
      // A fast display can render between fixed steps. Only a real stop
      // resets the stride, otherwise high refresh rates would suppress it.
      stopped = distance === 0 ? stopped + dt : 0;
      if (!enabled || paused || ctx?.state !== 'running' || stopped >= .08 || !(dt >= 0 && distance >= 0 && distance < .8)) {
        stride = 0;
        return;
      }
      stride += distance;
      if (stride < STEP_METRES) return;
      stride -= STEP_METRES;
      if (voices.has('floor') || voices.has('grass')) return;
      left = !left;
      try { play(paved ? 'floor' : 'grass', false); } catch { /* optional hardware */ }
    },
    setEnabled(value: boolean) { if (!disposed) { enabled = value; sync(); } },
    setPaused(value: boolean) { if (!disposed && value !== paused) { paused = value; sync(); } },
    update(indoors: boolean, nearPod: boolean) {
      const entering = nearPod && !close;
      close = nearPod;
      const crossing = indoors !== inside;
      inside = indoors;
      if (!ctx || !master || !enabled || paused || ctx.state !== 'running') return;
      const now = ctx.currentTime;
      if (crossing) {
        voices.get('room')?.gain.gain.setTargetAtTime(ambience('room'), now, .17);
        voices.get('yard')?.gain.gain.setTargetAtTime(ambience('yard'), now, .17);
      }
      const speech = speaking();
      if (speech !== ducked) {
        ducked = speech;
        master.gain.setTargetAtTime(volume(), now, ducked ? .018 : .23);
      }
      if (entering && now >= nextApproach) {
        cue('near');
        nextApproach = now + 4;
      }
    },
    snapshot: () => ({
      enabled, paused, inside, ducked, context: ctx?.state ?? 'none', voices: voices.size, counts: { ...counts },
    }),
    dispose() {
      if (disposed) return;
      disposed = true;
      enabled = false;
      silence();
      clips.clear();
      if (ctx) {
        ctx.onstatechange = null;
        master?.disconnect();
        void ctx.close().catch(() => {});
        ctx = undefined;
        master = undefined;
      }
    },
  };
}
