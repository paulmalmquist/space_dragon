import { labelReference } from '../../reference-label.ts';
import './style.css';
import { createArenaInput } from '../arena/input';
import { TRAVERSAL_STEP as STEP } from '../traversal/tuning';
import type { TraversalWorld } from '../traversal/world';
import { createRelayAudio } from './audio';
import { createView } from './view';
import { STREET_PROPS } from './street';
import { RELAY_WORLD, SIGNALS } from './route';
import { checkpoint, resumeRun, ALL_SIGNALS, GATES, startRun, stepRun, fly, movement, signalCount } from './run';

labelReference('Relay Run');

const world: TraversalWorld = {
  ...RELAY_WORLD, solids: [...RELAY_WORLD.solids, ...STREET_PROPS.map(({ x, z, radius: r }, index) => ({
    id: 'post-' + index, kind: 'trunk' as const, minX: x-r, maxX: x+r, minZ: z-r, maxZ: z+r, minY: 0, maxY: r > .2 ? 5 : .8,
  }))],
};
const el = <T extends HTMLElement = HTMLElement>(selector: string) => document.querySelector<T>(selector)!;
const canvas = el<HTMLCanvasElement>('#world');
const body = document.body;
const assist = el<HTMLInputElement>('#assist'), comfort = el<HTMLInputElement>('#comfort');
const message = el('#message'), clock = el('#clock'), speed = el('#speed'), keys = el('#keys');
const knob = el('#joystick i');
const time = (ticks: number) => {
  const s = Math.round(ticks * STEP * 10) / 10;
  return Math.floor(s / 60) + '∶' + (s % 60).toFixed(1).padStart(4, '0');
};

async function launch() {
  const view = await createView(canvas, world);
  const audio = createRelayAudio();
  const input = createArenaInput(window, { pause: togglePause, recenter: center, help: togglePause });
  let run = startRun(world), intro = true, paused = false, muted = false;
  let elapsed = 0, pending = 0, residual = 0, lastFrame = performance.now();
  let launchTicks = 0;
  let feedback = '', feedbackUntil = 0, gateMask = 0, previousHUD = '', previousKeys = '';
  let touchX = 0, touchY = 0, powerHeld = false, jumping = false;
  const saveKey = 'space-dragon.relay.checkpoint.v1';
  function readSave() {
    try { return resumeRun(world, localStorage.getItem(saveKey)); } catch { return; }
  }
  let saved = readSave();
  function saveProgress(clear = false) {
    try {
      if (clear) localStorage.removeItem(saveKey);
      else localStorage.setItem(saveKey, checkpoint(run));
    } catch { /* The whole route still works without persistent storage. */ }
  }
  const live = () => !paused && !intro && (run.phase === 'run' || run.phase === 'flight');
  const flight = () => run.phase === 'flight' || run.phase === 'finish';
  const pad = () => input.controller;
  const touch = matchMedia('(pointer:coarse), (max-width:700px)');
  const binding = (keyboard: string, gamepad: string, touchscreen: string) => pad() ? gamepad : touch.matches ? touchscreen : keyboard;
  function center() { view.follow.recenter({ yaw: 0 }); }
  function stop() {
    input.release();
    touchX = touchY = pending = residual = 0;
    knob.style.transform = '';
    powerHeld = jumping = false;
    for (const button of document.querySelectorAll('#touch button')) button.classList.remove('active');
  }
  function show(title: string, chapter: string, description: string, button: string) {
    el('#title').textContent = title;
    el('#eyebrow').textContent = chapter;
    el('#brief').textContent = description;
    el('#action').textContent = button;
  }
  function syncMenu() {
    stop();
    body.classList.toggle('play', live());
    body.dataset.phase = intro ? 'intro' : paused ? 'paused' : run.phase;
    el('#panel').hidden = live();
    el('#progress').hidden = el('#hud').hidden = el('#pause').hidden = !live();
    el('#brand').hidden = live();
    el('#again').hidden = !paused && !(intro && saved) && run.phase !== 'finish';
    el('#again').textContent = run.phase === 'finish' ? 'Fly again' : 'Restart';
    el('#jump').hidden = flight();
    el('#power').textContent = flight() ? 'Boost' : 'Power';
    if (intro && saved) {
      show('Relay Run', 'Luke  /  Saved run', saved.phase === 'summit' ? 'The signal is restored. Your dragon is waiting at the rooftop relay.' : signalCount(saved.mask) + ' of 3 notes recovered. Pick up the trail at your last checkpoint.', 'Continue');
    } else if (intro) {
      show('Relay Run', 'Luke  /  Transit district', 'Find the three notes of the SOS. Climb to the rooftop relay and fly the dragon home.', 'Start run');
    } else if (paused) {
      show('Paused', flight() ? 'Return flight' : 'Transit district', flight()
        ? 'Steer through the gold rings. The dragon flies forward on its own.'
        : 'Follow the gold marker. Hold power to sprint. Jump while sprinting to swing under a bridge. Keep moving into the relay wall to climb.', 'Resume');
    } else if (run.phase === 'summit') {
      show('Signal sent', 'Rooftop relay  /  3 notes', 'The dragon heard you! ' + binding('Use A and D to steer, W to rise and S to dive.', 'Use the left stick to steer, rise and dive.', 'Use the stick to steer, rise and dive.') + ' Fly through the rings on your way home.', 'Fly the dragon');
    } else if (run.phase === 'finish') {
      const record = 'space-dragon.relay.best.v1';
      let best = run.ticks;
      try {
        const saved = Number(localStorage.getItem(record));
        if (saved > 0 && Number.isFinite(saved)) best = Math.min(best, saved);
        localStorage.setItem(record, String(best));
      } catch { /* Storage can be disabled for local files. */ }
      show('Home safe', 'SOS restored  /  ' + time(run.ticks), 'You swung under ' + ((run.swings & 1) + ((run.swings >> 1) & 1)) + ' of 2 bridges and cleared ' + run.flight.hits + ' of 5 rings. Best time ' + time(best) + '.', 'Play again');
    } else canvas.focus({ preventScroll: true });
    feedbackUntil = 0;
    lastFrame = performance.now();
  }
  function start() {
    if (live()) return;
    audio.unlock();
    if (paused) { paused = false; audio.pause(false); }
    else if (intro && saved) {
      run = saved; saved = undefined; intro = false; center();
    }
    else if (run.phase === 'summit') { launchTicks = run.ticks; run.phase = 'flight'; }
    else {
      intro = false;
      saveProgress(true);
      run = startRun(world);
      gateMask = 0;
      center();
    }
    syncMenu();
  }
  function togglePause() {
    if (paused) { start(); return; }
    if (live()) { paused = true; audio.pause(true); syncMenu(); }
  }
  function mute() {
    muted = !muted;
    audio.setMuted(muted);
    if (!muted) audio.unlock();
    body.classList.toggle('muted', muted);
    el('#sound').setAttribute('aria-label', muted ? 'Turn sound on' : 'Mute sound');
    if (live()) canvas.focus();
  }
  comfort.checked = matchMedia('(prefers-reduced-motion: reduce)').matches;
  el('#home').hidden = location.protocol === 'file:' || !!document.getElementById('flight-glb');
  el('#go').onclick = start;
  el('#again').onclick = () => {
    if (run.phase === 'finish') {
      const roof = readSave();
      if (roof?.phase === 'summit') run = roof;
      else {
        run.ticks = launchTicks;
        run.phase = 'summit';
        run.flight = startRun(world).flight;
      }
      gateMask = 0;
      start();
      return;
    }
    saved = undefined;
    paused = false; audio.pause(false); intro = true; run = startRun(world); start();
  };
  el('#pause').onclick = togglePause;
  el('#sound').onclick = mute;
  window.addEventListener('keydown', event => {
    if (!event.repeat && !event.metaKey && !event.ctrlKey && !event.altKey && event.key.toLowerCase() === 'm') mute();
    if (!event.repeat && (event.key === 'Enter' || event.key === ' ')) audio.unlock();
  });
  window.addEventListener('blur', () => { if (live()) togglePause(); });
  document.addEventListener('visibilitychange', () => {
    if (document.hidden && live()) togglePause();
    audio.pause(document.hidden || paused);
  });
  window.addEventListener('pagehide', event => {
    if (!event.persisted) { input.dispose(); audio.dispose(); view.dispose(); }
  });

  // Each touch has its own capture. Releasing the jump button never releases the stick.
  function drag(node: HTMLElement, move: (e: PointerEvent, x: number, y: number) => void, end: () => void) {
    let id = -1, x = 0, y = 0;
    node.onpointerdown = e => {
      if (!live() || id !== -1) return;
      e.preventDefault();
      node.setPointerCapture(id = e.pointerId);
      x = e.clientX; y = e.clientY;
      move(e, 0, 0);
    };
    node.onpointermove = e => {
      if (e.pointerId !== id) return;
      move(e, e.clientX - x, e.clientY - y);
      x = e.clientX; y = e.clientY;
    };
    node.onlostpointercapture = e => { if (e.pointerId === id) { id = -1; end(); } };
  }
  drag(canvas, (_, dx, dy) => {
    if (live() && !flight()) view.follow.rotate(dx * .005, dy * .004);
  }, () => {});
  drag(el('#joystick'), e => {
    const box = el('#joystick').getBoundingClientRect();
    const x = e.clientX - box.left - box.width/2, y = e.clientY - box.top - box.height/2;
    const divisor = Math.max(32, Math.hypot(x,y));
    touchX = x/divisor; touchY = -y/divisor;
    knob.style.transform = 'translate(' + touchX*32 + 'px,' + -touchY*32 + 'px)';
  }, () => { touchX = touchY = 0; knob.style.transform = ''; });
  drag(el('#power'), () => { powerHeld = true; el('#power').classList.add('active'); },
    () => { powerHeld = false; el('#power').classList.remove('active'); });
  drag(el('#jump'), () => { if (!jumping) pending++; jumping = true; el('#jump').classList.add('active'); },
    () => { jumping = false; el('#jump').classList.remove('active'); });

  function tips() {
    if (elapsed < feedbackUntil) return feedback;
    const h = run.hero;
    if (flight()) return '';
    if (run.mask === ALL_SIGNALS) return h.y >= 5.9 ? 'Reach the rooftop beacon' : 'Move into the glowing arrows to climb';
    if (h.mode === 'swing') return 'Release ' + binding('Shift', 'the trigger', 'Power') + ' to launch';
    if (h.z < 6) return binding('Hold W to follow the signal', 'Push forward to follow the signal', 'Push the stick up to follow the signal');
    if (h.z < 18 || (h.z > 29 && h.z < 50)) return binding('Hold Shift and tap Space to swing', 'Hold a trigger and tap × / A to swing', 'Hold Power and tap Jump to swing');
    return '';
  }
  function hud() {
    const count = signalCount(run.mask);
    const signature = [run.phase,run.mask,run.swings,run.flight.passed,gateMask].join('/');
    if (signature !== previousHUD) {
      previousHUD = signature;
      body.dataset.signals = String(count);
      body.dataset.swings = String(run.swings);
      body.dataset.rings = String(run.flight.hits);
      el('#objective').textContent = flight() ? 'Flight rings' : count === 3 ? 'Rooftop relay' : 'SOS notes';
      el('#counter').textContent = flight() ? run.flight.hits + ' / 5' : count + ' / 3';
      el('#bars').innerHTML = (flight() ? GATES : SIGNALS).map((_, i) => {
        const hit = (flight() ? gateMask : run.mask) & (1 << i);
        return '<i class="' + (hit ? 'hit' : flight() && i < run.flight.passed ? 'miss' : '') + '"></i>';
      }).join('');
    }
    const controls = [pad(), flight(), live()].join('/');
    if (controls !== previousKeys) {
      previousKeys = controls;
      const labels = (flight() || run.phase === 'summit') ? [[pad() ? 'Left stick' : 'WASD', 'Steer'], [pad() ? 'Trigger' : 'Shift', 'Boost']]
        : [[pad() ? 'Left stick' : 'WASD', 'Move'], [pad() ? '× / A' : 'Space', 'Jump'], [pad() ? 'Trigger' : 'Shift', 'Sprint / swing'], [pad() ? 'Right stick' : 'Drag', 'Look']];
      labels.push(live() ? [pad() ? 'Options' : 'Esc', 'Pause'] : [pad() ? '× / A' : 'Enter', 'Continue']);
      keys.innerHTML = labels.map(([key, label]) => '<span><kbd>' + key + '</kbd>' + label + '</span>').join('');
    }
    if (!live()) return;
    const tip = tips();
    if (message.textContent !== tip) message.textContent = tip;
    speed.textContent = String(Math.round((flight() ? run.flight.speed : Math.hypot(run.hero.vx, run.hero.vz)) * 3.6));
    clock.textContent = time(run.ticks);
  }
  function frame() {
    const now = performance.now();
    const dt = Math.max(0, Math.min(.2, (now - lastFrame) / 1000));
    lastFrame = now;
    const controls = input.sample(!document.hidden);
    const presses = input.takePresses();
    if (!live() && !document.hidden && (presses.action || presses.jump)) { start(); return; }
    if (paused || document.hidden) { hud(); return; }
    elapsed += dt;
    let events = 0;
    if (live()) {
      const hits = run.flight.hits, passed = run.flight.passed, mask = run.mask;
      if (!flight()) {
        view.follow.rotate(controls.lookX*dt*2.55, controls.lookY*dt*1.5);
        pending += presses.jump;
      }
      const forward = touchY || controls.forward, right = touchX || controls.right;
      const power = powerHeld || controls.power;
      residual += dt;
      while (residual >= STEP && live()) {
        residual -= STEP;
        if (flight()) fly(run, right, forward, power);
        else {
          const jump = pending ? !run.hero.jumpHeld : jumping || controls.jump;
          if (jump && pending) pending--;
          stepRun(run, world, { ...movement(run, view.follow.yaw, forward, right, assist.checked), jump, power });
          events |= run.hero.events;
        }
      }
      if (run.mask !== mask || run.phase === 'summit') saveProgress();
      if (run.mask !== mask || passed !== run.flight.passed) {
        if (hits < run.flight.hits) gateMask |= 1 << passed;
        feedback = run.mask !== mask ? 'Note ' + signalCount(run.mask) + ' recovered' : hits < run.flight.hits ? 'Ring cleared!' : '';
        feedbackUntil = elapsed + .95;
      }
      if (!live()) syncMenu();
    }
    audio.update(run.hero, events, dt, signalCount(run.mask), run.phase === 'finish', elapsed, flight() ? run.flight : undefined);
    hud();
    view.render(run, intro, elapsed, events, dt, comfort.checked);
  }
  syncMenu();
  frame();
  el('#loading').hidden = true;
  el('header').hidden = false;
  view.engine.runRenderLoop(frame);
}
launch().catch(error => {
  console.error(error);
  el('#loading').textContent = 'The plaza could not load. Open the complete game in a WebGL-enabled browser and reload.';
});
