import { HERO_EVENT, type HeroState } from '../traversal/hero';
import { shuttleX } from './street';

const EIGHTH = 60 / 96 / 2;
// Provisional SOS contour from the score plan: sol–mi–la–sol–fa–re–ti.
const SIGNAL = [79, 76, 81, 79, 77, 74, 71];
const SIGNAL_STEPS = [0, 2, 3, 5, 8, 10, 12];
const CHORDS = [[48, 55, 64], [45, 52, 60], [41, 53, 57], [43, 50, 62]];
const pitch = (midi: number) => 440 * 2 ** ((midi - 69) / 12);
const unit = (value: number) => Math.max(0, Math.min(1, value));

type FlightSound = { x: number; y: number; z: number; vx: number; vy: number; speed: number; hits: number };

type Timbre = OscillatorType | PeriodicWave;

function makeEnsemble(ctx: AudioContext) {
  const master = ctx.createGain();
  master.gain.setValueAtTime(0, ctx.currentTime);
  master.gain.linearRampToValueAtTime(0.62, ctx.currentTime + 0.08);
  const compressor = ctx.createDynamicsCompressor();
  compressor.threshold.value = -13;
  compressor.ratio.value = 3;
  master.connect(compressor).connect(ctx.destination);

  // Two quiet reflections give the signal a location while steps and contact stay dry.
  const room = ctx.createGain();
  room.gain.value = 0.24;
  const echoes = [-0.5, 0.55].map((pan, index) => {
    const delay = ctx.createDelay(1);
    delay.delayTime.value = EIGHTH * (index + 1) * 0.75;
    const stereo = ctx.createStereoPanner();
    stereo.pan.value = pan;
    const damping = ctx.createBiquadFilter();
    damping.frequency.value = index ? 1200 : 2400;
    room.connect(delay).connect(damping).connect(stereo).connect(master);
    return [delay, damping, stereo];
  });
  const harmonic = (partials: number[]) => ctx.createPeriodicWave(new Float32Array(partials.length), new Float32Array(partials));
  const strings = harmonic([0, 1, 0.35, 0.17, 0.14, 0.06, 0.04, 0.02]);
  const bell = harmonic([0, 1, 0.24, 0, 0.12, 0, 0, 0.09]);
  const noise = ctx.createBuffer(1, Math.ceil(ctx.sampleRate * 2), ctx.sampleRate);
  const samples = noise.getChannelData(0);
  let seed = 0x736f73;
  for (let i = 0; i < samples.length; i++) {
    seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
    samples[i] = seed / 2147483648 - 1;
  }

  const voices = new Map<AudioScheduledSourceNode, () => void>();
  let noiseOffset = 0;
  function envelope(source: AudioScheduledSourceNode, out: AudioNode, time: number, duration: number, attack: number, level: number, pan: number, wet: boolean) {
    const gain = ctx.createGain();
    const floor = 0.00001;
    gain.gain.setValueAtTime(floor, time);
    gain.gain.linearRampToValueAtTime(level, time + attack);
    gain.gain.exponentialRampToValueAtTime(floor, time + duration);
    const stereo = ctx.createStereoPanner();
    stereo.pan.value = pan;
    out.connect(gain).connect(stereo).connect(master);
    if (wet) stereo.connect(room);
    const release = () => {
      source.onended = null;
      voices.delete(source);
      source.disconnect();
      if (out !== source) out.disconnect();
      gain.disconnect();
      stereo.disconnect();
    };
    voices.set(source, release);
    source.onended = release;
    source.stop(time + duration + 0.015);
  }
  function tone(time: number, fromHz: number, toHz: number, duration: number, attack: number, level: number, timbre: Timbre, pan = 0, wet = false) {
    if (voices.size >= 40) return;
    const osc = ctx.createOscillator();
    if (typeof timbre === 'string') osc.type = timbre as OscillatorType;
    else osc.setPeriodicWave(timbre);
    osc.frequency.setValueAtTime(fromHz, time);
    if (fromHz !== toHz) osc.frequency.exponentialRampToValueAtTime(toHz, time + duration);
    osc.start(time);
    envelope(osc, osc, time, duration, attack, level, pan, wet);
  }
  function note(time: number, midi: number, duration: number, attack: number, level: number, timbre: Timbre, pan = 0, wet = false) {
    tone(time, pitch(midi), pitch(midi), duration, attack, level, timbre, pan, wet);
  }
  function noiseHit(time: number, fromHz: number, toHz: number, duration: number, level: number, pan = 0) {
    if (voices.size >= 40) return;
    const source = ctx.createBufferSource();
    source.buffer = noise;
    const filter = ctx.createBiquadFilter();
    filter.type = 'bandpass';
    filter.Q.value = 0.85;
    filter.frequency.setValueAtTime(fromHz, time);
    filter.frequency.exponentialRampToValueAtTime(toHz, time + duration);
    source.connect(filter);
    noiseOffset = (noiseOffset + 0.217) % 1.2;
    source.start(time, noiseOffset);
    envelope(source, filter, time, duration, Math.min(0.018, duration / 4), level, pan, false);
  }

  function bed(source: AudioBufferSourceNode | OscillatorNode, type: BiquadFilterType, frequency: number, pan: number) {
    const filter = ctx.createBiquadFilter();
    filter.type = type;
    filter.frequency.value = frequency;
    filter.Q.value = 0.58;
    const level = ctx.createGain();
    level.gain.value = 0;
    const stereo = ctx.createStereoPanner();
    stereo.pan.value = pan;
    source.connect(filter).connect(level).connect(stereo).connect(master);
    source.start();
    return { source, filter, level, stereo };
  }
  function loopingNoise(rate: number) {
    const source = ctx.createBufferSource();
    source.buffer = noise;
    source.loop = true;
    source.playbackRate.value = rate;
    return source;
  }
  const air = bed(loopingNoise(0.76), 'bandpass', 900, -0.27);
  const street = bed(loopingNoise(0.34), 'lowpass', 340, 0.24);
  const motor = ctx.createOscillator();
  motor.setPeriodicWave(strings);
  const rail = bed(motor, 'lowpass', 550, 0);
  const wheels = bed(loopingNoise(1.18), 'bandpass', 1250, 0);
  const turbine = ctx.createOscillator();
  turbine.setPeriodicWave(strings);
  const engine = bed(turbine, 'lowpass', 620, 0);
  let nextTick = ctx.currentTime + 0.04;
  let tick = 0;
  let signatureTick = -32;
  let stride = 0;
  let foot = -1;
  let nextMix = 0;

  function schedule(time: number, speed: number, collected: number, won: boolean) {
    const step = tick % 8;
    const bar = Math.floor(tick / 8);
    const chord = CHORDS[bar % CHORDS.length];
    const energy = unit(speed / 17);
    if (step === 0) {
      note(time, chord[0], EIGHTH * 7.8, 0.29, 0.105, strings, -0.21, true);
      note(time, chord[1] + 12, EIGHTH * 8.3, 0.42, 0.051, strings, 0.33, true);
      if (collected > 0) note(time, chord[2], EIGHTH * 6.6, 0.35, 0.052, 'triangle', 0.07, true);
    }
    if (energy > 0.19 && step % 2 === 0) {
      note(time, chord[(step / 2) % 3] + 12, 0.33, 0.008, 0.027 + energy * 0.047, bell, step % 4 ? -0.28 : 0.28);
    }
    if (energy > 0.43 && step % 4 === 0) tone(time, 98, 45, 0.17, 0.007, 0.11 * energy, 'sine');
    if (won) {
      const part = SIGNAL_STEPS.indexOf(tick - signatureTick);
      if (part >= 0) note(time, SIGNAL[part], 0.93, 0.022, 0.14, bell, 0.08, true);
      if (tick - signatureTick === 14) {
        // A fifth acknowledges this relay; the campaign's final home cadence is reserved.
        [55, 62, 67, 74].forEach((n, i) => note(time, n, 2.4, 0.12 + 0.04 * i, 0.08, strings, (i - 1.5) * 0.23, true));
      }
    } else {
      const part = SIGNAL_STEPS.indexOf(tick % 32);
      const available = Math.min(SIGNAL.length, 1 + collected * 2);
      if (part >= 0 && part < available) note(time, SIGNAL[part], 0.79, 0.025, 0.11, bell, 0.12, true);
    }
    tick++;
  }

  let previousHits = 0;
  function update(hero: HeroState, events: number, dt: number, count: number, won: boolean, pickup: boolean, finish: boolean, elapsed: number, flight?: FlightSound) {
    const now = ctx.currentTime;
    const speed = flight ? Math.hypot(flight.vx, flight.speed) : Math.hypot(hero.vx, hero.vz);
    if (flight) events = 0;
    if (flight && flight.hits > previousHits) {
      note(now, SIGNAL[flight.hits-1]+12, .33, .012, .10, bell, .16, true);
      note(now + .06, SIGNAL[flight.hits-1]+19, .24, .012, .04, bell, -.16, true);
    }
    previousHits = flight?.hits ?? 0;
    if (nextTick < now) nextTick = now + 0.015;
    if (finish) signatureTick = tick;
    while (nextTick < now + 0.12) {
      schedule(nextTick, speed, count, won);
      nextTick += EIGHTH;
    }
    if (pickup) {
      const midi = SIGNAL[Math.min(SIGNAL.length - 1, count * 2 - 1)];
      note(now, midi, 0.58, 0.008, 0.15, bell, -0.18, true);
      note(now + 0.085, midi + 12, 0.58, 0.014, 0.09, 'sine', 0.19, true);
    }
    const roofing = hero.y > 2;
    function footfall(weight: number) {
      foot = -foot;
      const pan = foot * 0.14;
      tone(now, roofing ? 163 : 109, roofing ? 81 : 47, 0.11, 0.004, weight, 'sine', pan);
      noiseHit(now, roofing ? 2350 : 1400, roofing ? 720 : 430, 0.10, weight * 0.85, pan);
      if (roofing) tone(now + 0.022, 297, 271, 0.15, 0.004, weight * 0.15, 'triangle', pan);
    }
    if (events & HERO_EVENT.land) { footfall(0.115 + 0.095 * unit(hero.impact / 22)); stride = 0; }
    if (!flight && hero.mode === 'ground' && speed > 0.8) {
      stride += dt * Math.min(4.1, speed / (1.1 + 0.135 * speed));
      if (stride >= 1) { stride %= 1; footfall(0.07 + 0.055 * unit(speed / 13)); }
    } else stride = 0;
    if (events & (HERO_EVENT.hop | HERO_EVENT.bounce)) {
      tone(now, 71, 192, 0.35, 0.025, 0.17, strings);
      noiseHit(now, 350, 2900, 0.44, 0.175);
    } else if (events & HERO_EVENT.jump) {
      noiseHit(now, 560, 1550, 0.13, 0.08);
    }
    if (events & HERO_EVENT.attach) {
      tone(now, 450, 1320, 0.16, 0.008, 0.085, bell, 0.32);
      noiseHit(now, 1100, 5200, 0.15, 0.13, 0.22);
    }
    if (events & HERO_EVENT.release) noiseHit(now, 2900, 600, 0.32, 0.13, -0.28);
    if (events & HERO_EVENT.mantle) noiseHit(now, 1600, 550, 0.13, 0.10);
    if (now >= nextMix) {
      nextMix = now + 0.045;
      const listener = flight ?? hero;
      const yaw = flight ? Math.PI : hero.yaw;
      const wind = unit((Math.hypot(speed, listener.vy) - 3) / (flight ? 13 : 21));
      const boost = flight ? unit((flight.speed - 5) / 8) : 0;
      engine.level.gain.setTargetAtTime(flight ? 0.07 + 0.06 * boost : 0, now, 0.14);
      engine.filter.frequency.setTargetAtTime(290 + 1250 * boost, now, 0.17);
      turbine.frequency.setTargetAtTime(60 + 54 * boost, now, 0.18);
      air.level.gain.setTargetAtTime(0.036 + 0.19 * wind, now, 0.13);
      air.filter.frequency.setTargetAtTime(970 + 1900 * wind, now, 0.12);
      street.level.gain.setTargetAtTime(0.09 / (1 + Math.max(0, listener.y) * 0.055), now, 0.23);
      const train = shuttleX(elapsed);
      const dx = train - listener.x, dz = 19 - listener.z;
      const distance = Math.hypot(dx, 13.4 - listener.y, dz);
      const near = 1 / (1 + (distance / 16) ** 2);
      const pan = Math.max(-0.94, Math.min(0.94, (dx * Math.cos(yaw) - dz * Math.sin(yaw)) / Math.max(7, distance)));
      rail.stereo.pan.setTargetAtTime(pan, now, 0.09);
      wheels.stereo.pan.setTargetAtTime(pan, now, 0.09);
      rail.level.gain.setTargetAtTime(0.115 * near, now, 0.18);
      wheels.level.gain.setTargetAtTime(0.17 * near, now, 0.18);
      rail.filter.frequency.setTargetAtTime(240 + near * 1200, now, 0.18);
      motor.frequency.setTargetAtTime(91 - 9 * (shuttleX(elapsed + 0.1) - train) * dx / Math.max(1, distance), now, 0.19);
    }
  }

  function dispose() {
    master.disconnect();
    for (const [source, release] of voices) {
      source.stop();
      release();
    }
    for (const layer of [air, street, rail, wheels, engine]) {
      layer.source.stop();
      layer.source.disconnect();
      layer.filter.disconnect();
      layer.level.disconnect();
      layer.stereo.disconnect();
    }
    room.disconnect();
    for (const nodes of echoes) for (const node of nodes) node.disconnect();
    compressor.disconnect();
  }
  return { update, dispose };
}

/** User-gesture gated. Progress remains authoritative even when audio is unavailable. */
export function createRelayAudio() {
  let ctx: AudioContext | undefined;
  let ensemble: ReturnType<typeof makeEnsemble> | undefined;
  let unlocked = false, muted = false, paused = false, disposed = false;
  let lastCount = 0, lastWon = false;
  let elapsed = 0;
  function activate() {
    if (!unlocked || muted || paused || disposed) return;
    const Constructor = window.AudioContext ?? (window as Window & { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
    if (!Constructor) return;
    try {
      ctx ??= new Constructor();
      ensemble ??= makeEnsemble(ctx);
      void ctx.resume().catch(() => {});
    } catch { /* Gameplay remains available if the browser cannot initialize audio. */ }
  }
  function silence() {
    ensemble?.dispose();
    ensemble = undefined;
    if (ctx) void ctx.suspend().catch(() => {});
  }
  return {
    unlock() {
      unlocked = true;
      if (!ensemble || ctx?.state !== 'running') activate();
    },
    setMuted(value: boolean) {
      if (muted === value) return;
      muted = value;
      if (muted) silence(); else activate();
    },
    pause(value: boolean) {
      if (paused === value) return;
      paused = value;
      if (paused) silence(); else activate();
    },
    update(hero: HeroState, events: number, dt: number, collected: number, won: boolean, sceneSeconds?: number, flight?: FlightSound) {
      if (disposed || paused) return;
      const delta = Number.isFinite(dt) ? Math.max(0, Math.min(0.25, dt)) : 0;
      const reset = collected < lastCount || (lastWon && !won);
      if (reset && ensemble && ctx) { ensemble.dispose(); ensemble = makeEnsemble(ctx); }
      if (reset) elapsed = 0;
      elapsed = typeof sceneSeconds === 'number' && Number.isFinite(sceneSeconds) ? sceneSeconds : elapsed + delta;
      if (ctx?.state === 'running') ensemble?.update(hero, events, delta, collected, won, collected > lastCount, won && !lastWon, elapsed, flight);
      lastCount = collected;
      lastWon = won;
    },
    dispose() {
      if (disposed) return;
      disposed = true;
      ensemble?.dispose();
      ensemble = undefined;
      if (ctx) void ctx.close().catch(() => {});
      ctx = undefined;
    },
  };
}
