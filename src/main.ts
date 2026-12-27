import { labelReference } from './reference-label.ts';
import './style.css';
import { createHomeWalk } from './ui/home-walk';
import { createAssemblyUI } from './ui/assembly-ui';
import { connectHouseTour } from './ui/house-tour';
import { suitArt } from './game/contact-illustrations';
import { contactMap } from './game/contact-map';
import { isWalkLeg } from './game/contact-walk';
import { createFirstContact } from './game/scene';
import { createInitialState, nextAction, transition, SUIT_ORDER } from './game/state';
import type { StoryAction } from './game/state';
import { loadCheckpoint, saveCheckpoint } from './game/checkpoint';
import { storyContent, hintPrompt, SUIT_CARDS } from './game/first-contact-content';
import { createNarrator } from './game/narrator';
import { copyExplorationState, createExplorationState, practiceLocation, sparkCount, SPARK_IDS } from './game/navigation';
import type { InteractionTarget } from './game/navigation';
import type { NavigationStatus } from './game/scene';
import { loadExploration, saveExploration } from './game/exploration-save';
import { connectVisualControls } from './ui/visual-controls';
import { createControllerInput } from './game/gamepad';
import type { ControllerConnection } from './game/gamepad';

labelReference('First Contact');

document.querySelector<HTMLDivElement>('#app')!.innerHTML = `
  <header class="masthead">
    <a class="wordmark" href="./" aria-label="Space Dragon home"><svg class="crest" viewBox="0 0 48 48" fill="none" aria-hidden="true"><path d="M38 13L22 4 4 14l7 17 10 8-8-12-2-10 11-6 8 3-5 3 7 1 8 8 4-5-8-5z" fill="currentColor"/><path d="M17 24l7-7-2 5 9 4 9 3-17 15 4-9-9-6 9 2z" fill="currentColor"/></svg> SPACE DRAGON</a>
    <a class="quiet relay-link" href="${import.meta.env.BASE_URL}relay/">Relay Run ↗</a>
    <a class="quiet drive-link" href="${import.meta.env.BASE_URL}drive/">Town Drive Lab ↗</a>
    <a class="quiet dogfight-link" href="${import.meta.env.BASE_URL}dogfight/">Dogfight Lab ↗</a>
    <a class="quiet arena-link" href="${import.meta.env.BASE_URL}arena/">Luke's Arena ↗</a>

    <button type="button" class="quiet" id="tour-open">House tour</button>
    <nav id="play-modes" class="play-modes" aria-label="Choose an adventure" hidden><button class="quiet" id="mode-explore">Walk around</button><button class="quiet" id="mode-story">First Contact</button></nav>
    <button class="quiet" id="sound" aria-label="Turn narrator sound on">♫ <span id="sound-state">Sound off</span></button>
    ${import.meta.env.DEV ? '<button class="quiet" id="notebook-open">Idea notebook ↗</button>' : ''}
  </header>
  <main>
    <section class="play-area" id="play-area" aria-label="First Contact adventure">
      <canvas id="game" aria-label="3D view of the family home and rescue pod" tabindex="0"></canvas>
      <div id="nav-speed" class="nav-speed" aria-hidden="true"></div>
      <div class="scene-label"><span class="live-dot"></span> <span id="location"></span></div>
      <button class="quiet scene-pause" id="pause" aria-label="Pause adventure">Ⅱ Pause</button>
      <div id="navigation-hud" class="navigation-hud" hidden>
        <p class="eyebrow">HOME BLOCK · SUIT PRACTICE</p><h2>Run. Jump. Swing.</h2>
        <p class="nav-brief">Find the twelve practice sparks around the block. Nothing here can go wrong.</p>
        <p id="nav-sparks" class="nav-count" data-count="0"><span aria-hidden="true">◆</span> Practice sparks: 0 / 12</p>
        <p id="nav-inventory" class="nav-count" data-count="0"><span aria-hidden="true">▣</span> Practice module: 0 / 1</p>
        <p id="nav-message" role="status" aria-live="polite">WASD or arrows to move. Space jumps. Hold Shift to sprint, or to swing while in the air.</p>
      </div>
      <div id="nav-target" class="nav-target" hidden>Move close to something to interact.</div>
      <div id="world-cue" class="world-cue" aria-hidden="true"><span>◇</span></div>
      <div class="story-panel"><p class="eyebrow" id="chapter"></p><h2 id="story-title"></h2><p id="story-copy"></p>
        <p id="spoken-caption" class="spoken-caption" aria-live="polite"></p>
        <div id="help-ladder" class="help-ladder" aria-label="Help level"><i></i><i></i><i></i><span id="help-message"></span></div>
      </div>
      <div id="suit-card" class="suit-card" aria-label="Suit introduction" hidden></div>
      <div id="scan-targets" class="scan-targets" aria-label="Point Lyla's scanner" hidden>
        <button data-target="0" aria-label="Quiet panel" aria-pressed="true"><span>▰</span></button>
        <button data-target="1" aria-label="Shimmering diamond" aria-pressed="false"><span>◇</span></button>
        <button data-target="2" aria-label="Antenna" aria-pressed="false"><span>⌁</span></button>
      </div>
      <div id="archive-card" class="archive-card" hidden><span class="archive-symbol" aria-hidden="true">◇</span><p>FIRST DISCOVERY</p><h3>The symbol</h3><p id="scan-outcome"></p></div>
      <div id="town-map" class="town-map" role="img" aria-label="A fictional town map with a preschool, shops, and a rocket facility. The preschool is the closest signal." hidden>
        ${contactMap}
      </div>
      <div id="crew-strip" class="crew-strip" aria-label="Family suit collection"></div>
      <div id="walk-hint" hidden><button id="walk-forward" class="walk-forward" aria-label="Hold to walk forward"><span aria-hidden="true">↑</span> <b>Hold to walk</b></button><span class="walk-keys">W / ↑ &nbsp; · &nbsp; Left stick</span></div>
      <div id="block-puzzle" hidden></div>
      <button type="button" class="quiet" id="sister-switch" aria-label="Swap the lead sister" hidden></button>
      <div class="action-bar">
        <button class="round-tool" id="repeat" aria-label="Repeat spoken prompt (H)">♫<small>H · Repeat</small></button>
        <button class="primary" id="action"><span id="action-icon" aria-hidden="true">▶</span><span id="action-text"></span><kbd>SPACE / ENTER</kbd></button>
        <button class="round-tool" id="help" aria-label="More help (F1)">?<small>F1 · Help</small></button>
      </div>
      <div id="begin-screen" class="screen-overlay"><div class="welcome">
        <p class="eyebrow"><i></i> CHAPTER 01 &nbsp; / &nbsp; EARTH</p>
        <h1>First<br>Contact</h1>
        <p class="tagline">One family. A signal from another universe.</p>
        <button class="primary" id="begin-sound"><svg width="14" height="16" viewBox="0 0 14 16" aria-hidden="true"><path fill="currentColor" d="M1 0l13 8-13 8z"/></svg><span id="begin-label">Start with sound</span><kbd aria-hidden="true">Space</kbd></button>
        <button class="quiet" id="begin-quiet">Play quietly</button>
        <button class="quiet" id="begin-explore">Walk around <small>Practice · Enter</small></button>
        <button class="quiet" id="begin-house">Explore home <small>Two floors</small></button>
      </div></div>
      <div id="pause-screen" class="screen-overlay" hidden><div class="welcome"><span class="welcome-symbol">Ⅱ</span><h2>We’ll wait for you.</h2><p>Everything stays right here.</p><button class="primary" id="resume">▶ Continue together</button><div id="block-support" hidden><button class="quiet" id="block-assist">Help with one block</button><button class="quiet" id="block-skip">Skip one block</button></div></div></div>
      <p id="render-error" class="render-error" role="alert" hidden></p>
    </section>
    <div class="below-scene"><div><p id="save-status" role="status"></p><p id="narrator-status" role="status"></p><p id="controller-status" role="status"></p></div>
      <div class="settings"><label>Graphics <select id="visual-quality" aria-label="Graphics quality"><option value="low">Low</option><option value="balanced" selected>Balanced</option><option value="high">High</option><option value="cinematic">Cinematic</option></select></label><label><input id="reduce-motion" type="checkbox"> Less motion</label><button id="restart" class="quiet">Start again</button></div></div>
    <footer><span>First Contact · House study and stand-in character</span><span id="controls-legend">ARROWS · POINT &nbsp; SPACE / ENTER · ACTION &nbsp; H · LISTEN &nbsp; F1 · HELP &nbsp; ESC · PAUSE</span></footer>
  </main>
  ${import.meta.env.DEV ? `<dialog id="notebook" aria-labelledby="notebook-title"><form id="idea-form">
    <div class="dialog-top"><p class="eyebrow">YOUR IDEAS, IN ANY ORDER</p><button type="button" id="notebook-close" class="quiet">Close</button></div>
    <h2 id="notebook-title">What are you imagining?</h2><p>Story, a look, a sound, a change of mind. A sentence is enough.</p>
    <label for="thought">Your thought</label><textarea id="thought" name="thought" rows="7" maxlength="12000" required placeholder="Maybe the pod should sound like…"></textarea>
    <button class="primary" type="submit">Save idea</button><p id="idea-status" role="status" aria-live="polite"></p>
    <p class="notebook-note">Saved in this repo’s idea inbox. Ask your agent to process the inbox when you want the project updated.</p></form></dialog>` : ''}`;

const $ = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;
const loaded = loadCheckpoint();
let state = loaded.state;
if (state.phase !== 'living-room') $('begin-label').textContent = 'Continue with sound';
let canSave = loaded.canSave;
let started = false;
let paused = false;
let selectedTarget = 0;
const explorationLoaded = loadExploration();
let explorationState = explorationLoaded.state;
let explorationCanSave = explorationLoaded.canSave;
let navigationMode = false;
let nearbyTarget: InteractionTarget | null = null;
const heldMovementKeys = new Set<string>();
let touchWalking = false;
let jumpHeld = false;
let powerHeld = false;
let controllerJump = false;
let controllerPower = false;
let controllerPressUsed = false;
let navigationStatus: NavigationStatus | undefined;
let announcedSparks = -1;
let controllerMovement = { forward: 0, right: 0 };
let controllerPointed = 0;
const welcomeActions = ['begin-sound', 'begin-quiet', 'begin-explore', 'begin-house'];
let menuChoice = 2; // Retain the one-press shortcut to practice until a direction is picked.
function pointWelcome(direction: number) {
  if (direction && !controllerPointed) {
    menuChoice = (menuChoice + direction + welcomeActions.length) % welcomeActions.length;
    $(welcomeActions[menuChoice]).focus({ preventScroll: true });
  }
  controllerPointed = direction;
}
let controller: ReturnType<typeof createControllerInput> | undefined;
let controllerConnection: ControllerConnection | undefined;
let lastExplorationSave = 0;
let savedExplorationJson = JSON.stringify(explorationState);
let displayedTarget: string | null | undefined;
let hintTimer: ReturnType<typeof setTimeout> | undefined;
let currentPrompt = '';
let view: ReturnType<typeof createFirstContact> | undefined;
const narrator = createNarrator(message => { $('narrator-status').textContent = message; });
try { view = createFirstContact($<HTMLCanvasElement>('game')); }
catch (error) { console.error('The 3D view failed to start:', error); $('render-error').hidden = false; $('render-error').textContent = 'The 3D view could not start. Try Chrome with WebGL enabled. The story controls still work.'; }
const disposeVisualControls = connectVisualControls(view);
connectHouseTour(view);
view?.setExplorationState(explorationState);
view?.onStoryArrival(leg => {
  if (state.phase === leg && started && !navigationMode && !paused) apply(nextAction(state));
});
view?.onNavigationUpdate((next, target, status) => {
  const stopped = Boolean(navigationStatus?.moving) && !status.moving;
  explorationState = copyExplorationState(next);
  nearbyTarget = target;
  navigationStatus = status;
  if (!navigationMode || !started) return;
  const sparks = sparkCount(explorationState);
  if (announcedSparks >= 0 && sparks > announcedSparks) {
    // A reward is made durable at once, never when a sound or effect finishes.
    persistExploration();
    say(sparks === SPARK_IDS.length
      ? 'All twelve practice sparks found! You know every move this suit has. They are practice items, not story parts.'
      : `Practice spark ${sparks} of ${SPARK_IDS.length}.`);
  }
  announcedSparks = sparks;
  renderNavigationHud();
  if (!paused && (stopped || performance.now() - lastExplorationSave > 1500)) persistExploration();
});
const motion = $<HTMLInputElement>('reduce-motion');
motion.checked = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
function setMotion() { document.body.classList.toggle('less-motion', motion.checked); view?.setReducedMotion(motion.checked); }
motion.addEventListener('change', setMotion);
setMotion();
const home = createHomeWalk(view, () => motion.checked);
const assembly = createAssemblyUI(view, home, mission => {
  state = { ...state, mission };
  if (canSave) $('save-status').textContent = saveCheckpoint(state);
  render(true, true);
}, say, () => motion.checked, () => setPaused(false));
$('begin-house').hidden = !view;
$('begin-house').onclick = () => home.open(false, () => $('begin-house').focus({preventScroll:true}));
$('town-map').onclick = () => { if (state.phase === 'map' && !state.mission) action(); };

function say(prompt: string) { currentPrompt = prompt; $('spoken-caption').textContent = prompt; if (navigationMode) $('nav-message').textContent = prompt; narrator.say(prompt); }
function soundButton() {
  view?.setSoundEnabled(narrator.isEnabled());
  assembly.sound(narrator.isEnabled());
  $('sound-state').textContent = narrator.isEnabled() ? 'Sound on' : 'Sound off';
  $('sound').setAttribute('aria-label', `Turn narrator sound ${narrator.isEnabled() ? 'off' : 'on'}`);
}
function scheduleHint() {
  clearTimeout(hintTimer);
  if (!started || paused || navigationMode || !['signal', 'scan'].includes(state.phase) || state.hintLevel === 3 || document.querySelector('dialog[open]')) return;
  const check = () => {
    if (narrator.isSpeaking() || (isWalkLeg(state.phase) && view?.getNavigationSnapshot().moving)) { hintTimer = setTimeout(check, 1000); return; }
    apply({ type: 'help', from: state.phase });
  };
  hintTimer = setTimeout(check, 12_000);
}
function render(announce = true, fromAction = false) {
  renderControllerStatus();
  if (navigationMode) { renderNavigationHud(); return; }
  document.body.dataset.mode = 'story';
  $<HTMLButtonElement>('action').disabled = false;
  $('navigation-hud').hidden = true;
  $('walk-hint').hidden = !isWalkLeg(state.phase);
  $('nav-target').hidden = true;
  $('mode-story').setAttribute('aria-pressed', 'true');
  $('mode-explore').setAttribute('aria-pressed', 'false');
  $('restart').textContent = 'Start again';
  $('controls-legend').textContent = 'WASD · WALK   ARROWS · POINT   SPACE / ENTER · ACTION   H · LISTEN   F1 · HELP   ESC · PAUSE';
  const text = storyContent(state);
  document.body.dataset.phase = state.phase;
  document.body.dataset.suitsCount = String(state.suits.length);
  document.body.dataset.paused = String(paused);
  $('chapter').textContent = text.chapter;
  $('location').textContent = text.location;
  $('story-title').textContent = text.title;
  $('story-copy').textContent = text.caption;
  $('action-text').textContent = text.action;
  $('action-icon').textContent = state.hintLevel === 3 ? '✋' : text.icon;
  $('help').hidden = !['signal', 'scan'].includes(state.phase);
  $('help-ladder').hidden = !state.hintLevel;
  $('help-message').textContent = ['', 'Look for the glow', 'A little nudge', 'Let’s do it together'][state.hintLevel];
  document.querySelectorAll<HTMLElement>('#help-ladder i').forEach((dot, index) => dot.classList.toggle('lit', index < state.hintLevel));
  $('world-cue').hidden = !['signal', 'scan'].includes(state.phase);
  $('world-cue').dataset.help = String(state.hintLevel);
  const suitCard = $('suit-card');
  suitCard.hidden = state.phase !== 'suits';
  if (state.phase === 'suits') {
    const id = SUIT_ORDER[state.suits.length];
    const card = SUIT_CARDS[id];
    suitCard.style.setProperty('--suit-color', card.color);
    suitCard.innerHTML = `<p class="eyebrow">${state.suits.length + 1} / FIVE TOGETHER</p>${suitArt(id)}<h3>${card.name}</h3><p>${card.role}</p>`;
  }
  $('scan-targets').hidden = state.phase !== 'scan';
  $('archive-card').hidden = state.phase !== 'archive';
  $('town-map').hidden = state.phase !== 'map';
  $('scan-outcome').textContent = state.scanAssisted ? 'Saved together · everyone helped' : 'Saved in the family archive';
  $('crew-strip').innerHTML = SUIT_ORDER.map(id => `<span class="crew-member ${state.suits.includes(id) ? 'received' : ''}" data-suit="${id}" style="--crew-color:${SUIT_CARDS[id].color}"><b>${SUIT_CARDS[id].icon}</b>${SUIT_CARDS[id].name}<span class="sr-only">${state.suits.includes(id) ? ' suit acquired' : ' suit not yet introduced'}</span></span>`).join('');
  if (state.hintLevel === 3 && state.phase === 'scan') selectedTarget = 1;
  document.querySelectorAll<HTMLButtonElement>('[data-target]').forEach(button => button.setAttribute('aria-pressed', String(Number(button.dataset.target) === selectedTarget)));
  view?.setStoryState(state, selectedTarget, fromAction);
  const mission = started && state.phase === 'map' && state.mission;
  if (!mission) assembly.clear();
  const prompt = mission ? assembly.show(mission,!fromAction) : hintPrompt(state);
  if (home.active()) return;
  if (announce && started && !paused) say(prompt);
  else { currentPrompt = prompt; $('spoken-caption').textContent = prompt; }
  scheduleHint();
}
function apply(intent: StoryAction) {
  const previous = state;
  state = transition(state, intent);
  if (state === previous) return;
  if (previous.phase !== state.phase) {
    selectedTarget = 0;
    if (isWalkLeg(previous.phase)) clearMovement();
  }
  if (canSave) $('save-status').textContent = saveCheckpoint(state);
  render(true, true);
}
function action() {
  if (!started || paused || document.querySelector('dialog[open]')) return;
  if (navigationMode) {
    if (!nearbyTarget) { say('Walk closer to the computer, pod, or practice module. Then press Enter.'); return; }
    const result = view?.interactNavigation();
    if (result) { explorationState = copyExplorationState(result.state); say(result.notice); persistExploration(); }
    return;
  }
  if (state.phase === 'map') { assembly.act(); return; }
  if (state.phase === 'scan' && selectedTarget !== 1 && state.hintLevel < 3) {
    say('That panel is resting. Look for the shimmering diamond. Use the arrows to point, then press Space or Enter. We can help with F1.'); scheduleHint(); return;
  }
  apply(nextAction(state));
}
function setPaused(value: boolean) {
  if (home.active()) { home.release(); return; }
  if (!started) return;
  assembly.pause(value, narrator.isEnabled());
  clearMovement();
  paused = value; $('pause-screen').hidden = !paused; document.body.dataset.paused = String(paused);
  clearTimeout(hintTimer); view?.setPaused(paused); narrator.stop();
  if (!paused) { (navigationMode ? $('game') : $('action')).focus({ preventScroll: true }); say(currentPrompt); scheduleHint(); }
}
function begin(withSound: boolean) {
  clearMovement();
  if (navigationMode) persistExploration();
  navigationMode = false;
  document.body.classList.add('playing');
  paused = false;
  assembly.pause(false, withSound);
  $('pause-screen').hidden = true;
  view?.setNavigationEnabled(false);
  view?.setPaused(false);
  started = true; $('begin-screen').hidden = true; narrator.setEnabled(withSound); soundButton();
  $('play-modes').hidden = false;
  $('save-status').textContent = loaded.notice || 'First Contact progress saves on this device.';
  $('action').focus({ preventScroll: true }); render();
}
function persistExploration() {
  if (!explorationCanSave) return;
  const serialized = JSON.stringify(explorationState);
  if (serialized === savedExplorationJson) return;
  lastExplorationSave = performance.now();
  const notice = saveExploration(explorationState);
  $('save-status').textContent = notice;
  if (notice.startsWith('Practice position and module saved')) savedExplorationJson = serialized;
}
function syncMovement() {
  const bounded = (value: number) => Math.max(-1, Math.min(1, value));
  view?.setNavigationInput({
    forward: bounded(Number(touchWalking || heldMovementKeys.has('w') || heldMovementKeys.has('arrowup')) - Number(heldMovementKeys.has('s') || heldMovementKeys.has('arrowdown')) + controllerMovement.forward),
    right: bounded(Number(heldMovementKeys.has('d') || heldMovementKeys.has('arrowright')) - Number(heldMovementKeys.has('a') || heldMovementKeys.has('arrowleft')) + controllerMovement.right),
    jump: jumpHeld || controllerJump, power: powerHeld || controllerPower,
  });
}
function clearMovement() {
  touchWalking = false; heldMovementKeys.clear(); controllerMovement = { forward: 0, right: 0 }; controllerPointed = 0;
  jumpHeld = powerHeld = controllerJump = controllerPower = false; controllerPressUsed = true;
  controller?.reset(); syncMovement(); if (navigationMode && started) persistExploration();
}
function renderControllerStatus() {
  if (!controllerConnection) return;
  if (controllerConnection.status !== 'connected') { $('controller-status').textContent = controllerConnection.message; return; }
  const primary = controllerConnection.kind === 'playstation' ? '✕' : controllerConnection.kind === 'xbox' ? 'A' : 'Primary button';
  $('controller-status').textContent = !started ? `Controller connected · ${primary} start walking · D-pad selects story or practice`
    : navigationMode ? `Controller connected · Left stick / D-pad move · Right stick look · ${primary} jump or use · R2 sprint / swing`
    : isWalkLeg(state.phase) ? `Controller connected · Left stick walk · Right stick look · ${primary} go together`
      : `Controller connected · ${primary} continue · Left stick / D-pad pan or point scanner · Right stick look · L2/R2 zoom`;
}
function renderNavigationHud() {
  renderControllerStatus();
  document.body.dataset.mode = 'exploration';
  document.body.dataset.paused = String(paused);
  $('navigation-hud').hidden = false;
  $('nav-target').hidden = false;
  $('mode-story').setAttribute('aria-pressed', 'false');
  $('mode-explore').setAttribute('aria-pressed', 'true');
  const place = navigationStatus ?? explorationState.player;
  const location = practiceLocation(place);
  const roomHint = location === 'HOME · FRONT HALL' ? 'Front door to the street · Side door to the garage'
    : location === 'HOME · GARAGE' ? 'Take the driveway outside or return through the hall'
    : location === 'HOME · KITCHEN' || location === 'HOME · DINING ROOM' ? 'The doorway beside the cabinets leads back to the TV'
    : '';
  $('location').textContent = location;
  $('navigation-hud').classList.toggle('compact-room', Boolean(roomHint));
  $('restart').textContent = 'Reset walk';
  $('help').hidden = false;
  $('action-icon').textContent = nearbyTarget ? '✋' : '➜';
  $('action-text').textContent = nearbyTarget?.prompt ?? 'Move closer to interact';
  $<HTMLButtonElement>('action').disabled = !nearbyTarget;
  const candidate = navigationStatus?.candidate ?? null;
  $('nav-target').textContent = nearbyTarget ? `${nearbyTarget.label} · SPACE / ENTER`
    : navigationStatus?.mode === 'swing' ? 'Swinging · let go of SHIFT to fly · SPACE to leap off'
      : candidate === 'perch' ? 'Hold SHIFT · zip to the gold perch ring'
        : candidate === 'swing' ? 'Hold SHIFT · swing from the glowing ring'
          : roomHint || 'Explore the home block';
  $('nav-target').dataset.state = nearbyTarget ? 'use' : candidate ? 'tether' : navigationStatus?.mode === 'swing' ? 'swing' : 'idle';
  const count = Number(explorationState.collected.includes('training-module'));
  $('nav-inventory').dataset.count = String(count);
  $('nav-inventory').lastChild!.textContent = ` Practice module: ${count} / 1`;
  const sparks = sparkCount(explorationState);
  $('nav-sparks').dataset.count = String(sparks);
  $('nav-sparks').lastChild!.textContent = ` Practice sparks: ${sparks} / ${SPARK_IDS.length}`;
  $('nav-speed').style.opacity = String(Math.max(0, Math.min(0.85, ((navigationStatus?.speed ?? 0) - 8) / 9)));
  document.body.dataset.heroMode = navigationStatus?.mode ?? 'ground';
  $('controls-legend').textContent = 'WASD / ARROWS · MOVE   SPACE · JUMP, AGAIN TO HOP   SHIFT · SPRINT / SWING   ENTER / F · USE   DRAG / Q E · CAMERA   R · RECENTER   ESC · PAUSE';
  if (displayedTarget !== (nearbyTarget?.id ?? null)) {
    displayedTarget = nearbyTarget?.id ?? null;
    currentPrompt = nearbyTarget ? `${nearbyTarget.prompt}. Press Space or Enter.` : 'Use W A S D or the arrows to move. Space jumps; press it again in the air to hop higher. Hold Shift to sprint, and hold it in the air to swing from a glowing ring. Move close to a glowing object, then press Space or Enter.';
    $('nav-message').textContent = currentPrompt;
    if (nearbyTarget && !paused) narrator.say(currentPrompt);
  }
}
function beginExploration() {
  assembly.clear(); assembly.pause(true, false);
  clearMovement();
  document.body.classList.add('playing');
  $('walk-hint').hidden = true;
  navigationMode = true; started = true; paused = false; displayedTarget = undefined;
  announcedSparks = sparkCount(explorationState);
  $('begin-screen').hidden = true; $('pause-screen').hidden = true; $('play-modes').hidden = false;
  clearTimeout(hintTimer); narrator.stop();
  $('save-status').textContent = explorationLoaded.notice || 'Your place and practice module save on this device.';
  view?.setExplorationState(explorationState);
  view?.setNavigationEnabled(true);
  view?.setPaused(false);
  renderNavigationHud();
  if (narrator.isEnabled()) say(currentPrompt);
  $('game').focus({ preventScroll: true });
}
function repeatPrompt() { narrator.setEnabled(true); soundButton(); if (!started) begin(true); else if (!paused) { say(currentPrompt); (navigationMode ? $('game') : $('action')).focus({ preventScroll: true }); } }
$('save-status').textContent = loaded.notice || 'Progress saves on this device.';
const walkButton = $('walk-forward');
walkButton.addEventListener('pointerdown', event => {
  if (event.button !== 0 || !started || navigationMode || !isWalkLeg(state.phase) || paused) return;
  event.preventDefault();
  walkButton.setPointerCapture(event.pointerId);
  touchWalking = true;
  syncMovement();
});
for (const name of ['lostpointercapture', 'pointerup', 'pointercancel']) {
  walkButton.addEventListener(name, () => { touchWalking = false; syncMovement(); });
}
$('begin-explore').addEventListener('click', beginExploration);
$('mode-explore').addEventListener('click', beginExploration);
$('mode-story').addEventListener('click', () => begin(narrator.isEnabled()));
$('begin-sound').addEventListener('click', () => begin(true));
$('begin-quiet').addEventListener('click', () => begin(false));
$('action').addEventListener('click', event => { if (event.detail < 2) action(); });
$('repeat').addEventListener('click', repeatPrompt);
$('help').addEventListener('click', () => { if (started && !paused) { if (navigationMode) say('Walk through the wide doorway to the backyard. The computer, glowing pod, and practice module work when you stand close: press Space or Enter. Outside, Space jumps and a second press hops higher. Step onto the trampoline for a big bounce. Hold Shift in the air to swing from a glowing ring; gold rings set you down on a roof. You cannot fail: the suit always brings you back.'); else if (state.mission) assembly.help(); else apply({ type: 'help', from: state.phase }); (navigationMode ? $('game') : $('action')).focus({ preventScroll: true }); } });
$('pause').addEventListener('click', () => setPaused(true));
$('resume').addEventListener('click', () => setPaused(false));
$('sound').addEventListener('click', () => { narrator.setEnabled(!narrator.isEnabled()); soundButton(); if (started && !paused) { if (narrator.isEnabled()) say(currentPrompt); $('action').focus({ preventScroll: true }); } });
$('restart').addEventListener('click', () => {
  if (navigationMode) {
    if (!window.confirm('Reset this walk? Your practice position and module will start again. First Contact story progress is kept.')) return;
    clearMovement(); explorationState = createExplorationState(); explorationCanSave = true; announcedSparks = 0;
    const notice = saveExploration(explorationState, undefined, { allowOverwriteUnsupported: true });
    $('save-status').textContent = notice;
    if (notice.startsWith('Practice position and module saved')) savedExplorationJson = JSON.stringify(explorationState);
    view?.setExplorationState(explorationState);
    if (paused) setPaused(false); renderNavigationHud(); $('game').focus({ preventScroll: true }); return;
  }
  if (!window.confirm('Start First Contact again? Your current checkpoint will be replaced.')) return;
  clearMovement(); state = createInitialState(); canSave = true; selectedTarget = 0;
  $('save-status').textContent = saveCheckpoint(state, undefined, { allowOverwriteUnsupported: true }); render();
  if (started) { if (paused) setPaused(false); else $('action').focus({ preventScroll: true }); }
});
document.querySelectorAll<HTMLButtonElement>('[data-target]').forEach(button => button.addEventListener('click', () => {
  if (paused || state.phase !== 'scan') return; selectedTarget = Number(button.dataset.target); render(false); $('action').focus({ preventScroll: true });
}));
document.addEventListener('keydown', event => {
  if (home.active()) { home.key(event); return; }
  const target = event.target as HTMLElement;
  if (event.altKey || event.ctrlKey || event.metaKey || target.closest('input,textarea,select,[contenteditable="true"],dialog[open]')) return;
  if (event.repeat) {
    if ([' ', 'Enter', 'F1', '?', 'h', 'H', 'ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'].includes(event.key)) event.preventDefault();
    return;
  }
  if (event.key === 'Escape') { event.preventDefault(); setPaused(!paused); return; }
  if (paused) { if ([' ', 'Enter'].includes(event.key)) { event.preventDefault(); setPaused(false); } return; }
  if (event.key === 'h' || event.key === 'H') { event.preventDefault(); repeatPrompt(); return; }
  if (event.key === 'F1' || event.key === '?') { event.preventDefault(); if (started) $('help').click(); return; }
  if (started && !navigationMode && state.mission) {
    if (event.key.startsWith('Arrow')) { event.preventDefault(); assembly.point(['ArrowLeft','ArrowUp'].includes(event.key) ? -1 : 1); return; }
    if (event.key.toLowerCase()==='l' && !['sort','complete'].includes(state.mission.stage)) { event.preventDefault(); action(); return; }
  }
  if (started && !navigationMode && isWalkLeg(state.phase)) {
    const key = event.key.toLowerCase();
    if (['w','s','a','d','arrowup','arrowdown','arrowleft','arrowright'].includes(key)) {
      event.preventDefault(); heldMovementKeys.add(key); syncMovement(); return;
    }
    if (key === 'q' || key === 'e') { event.preventDefault(); view?.rotateNavigationCamera(key === 'q' ? -.22 : .22); return; }
    if (key === 'r') { event.preventDefault(); view?.recenterNavigationCamera(); return; }
  }
  if (navigationMode && started) {
    const key = event.key.toLowerCase();
    if (['w', 'a', 's', 'd', 'arrowup', 'arrowdown', 'arrowleft', 'arrowright'].includes(key)) {
      event.preventDefault(); heldMovementKeys.add(key); syncMovement(); return;
    }
    if (key === 'q' || key === 'e') { event.preventDefault(); view?.rotateNavigationCamera(key === 'q' ? -0.22 : 0.22); return; }
    if (key === 'r') { event.preventDefault(); view?.recenterNavigationCamera(); return; }
    if (key === 'shift') { powerHeld = true; syncMovement(); return; }
    if (key === 'f') { event.preventDefault(); action(); return; }
    // Space uses a nearby object when one is offered; everywhere else it jumps.
    if (key === ' ' && !view?.navigationTarget() && !(target.closest('button') && !['action', 'game'].includes(target.id))) {
      event.preventDefault(); jumpHeld = true; view?.pressNavigationJump(); syncMovement(); return;
    }
  }
  if (['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'].includes(event.key)) {
    event.preventDefault();
    if (!started) {
      const focus = welcomeActions.indexOf(target.id);
      if (focus !== -1) menuChoice = focus;
      pointWelcome(['ArrowLeft', 'ArrowUp'].includes(event.key) ? -1 : 1);
      pointWelcome(0);
    } else if (state.phase === 'scan') { selectedTarget = (selectedTarget + (['ArrowLeft', 'ArrowUp'].includes(event.key) ? 2 : 1)) % 3; render(false); }
    else view?.point(event.key);
    return;
  }
  if ([' ', 'Enter'].includes(event.key)) {
    if (target.closest('button') && !target.closest('[data-target]') && !['action', 'game', 'begin-sound'].includes(target.id)) return;
    event.preventDefault();
    if (started) action();
    else if (target.id === 'begin-sound' || event.key === ' ') begin(true);
    else beginExploration();
  }
});
document.addEventListener('keyup', event => {
  if (home.active()) { home.up(event.key.toLowerCase()); return; }
  const key = event.key.toLowerCase();
  if (key === ' ' && jumpHeld) { jumpHeld = false; syncMovement(); }
  if (key === 'shift' && powerHeld) { powerHeld = false; syncMovement(); }
  if (heldMovementKeys.delete(key)) { syncMovement(); if (navigationMode) persistExploration(); }
});
document.addEventListener('visibilitychange', () => { if (document.hidden) setPaused(true); });
window.addEventListener('blur', () => setPaused(true));
controller = createControllerInput({
  onAdvance: () => {
    if (home.active()) { home.act(); return; }
    if (!started) { $(welcomeActions[menuChoice]).click(); controllerPressUsed = true; }
    // In the practice space the primary button uses a nearby object, otherwise it jumps while held.
    else if (navigationMode) { controllerPressUsed = Boolean(view?.navigationTarget()); if (controllerPressUsed) action(); else view?.pressNavigationJump(); }
    else action();
  },
  onCamera: (input, dt) => {
    if (paused || document.querySelector('dialog[open]')) return;
    if (home.active()) { home.stick(input.panX,input.panY); return; }
    if (!started) {
      const axis = Math.abs(input.panX) > Math.abs(input.panY) ? input.panX : input.panY;
      pointWelcome(Math.abs(axis) > .4 ? Math.sign(axis) : 0);
      return;
    }
    if (!navigationMode && isWalkLeg(state.phase)) {
      controllerMovement = { forward: -input.panY, right: input.panX }; syncMovement();
      view?.rotateNavigationCamera(input.lookX * 1.8 * dt, input.lookY * 1.25 * dt);
      return;
    }
    if (navigationMode) {
      const held = controller?.snapshot().advanceHeld ?? false;
      if (!held) controllerPressUsed = false;
      controllerJump = held && !controllerPressUsed; controllerPower = input.zoom > 0.35;
      controllerMovement = { forward: -input.panY, right: input.panX }; syncMovement();
      view?.rotateNavigationCamera(input.lookX * 1.8 * dt, input.lookY * 1.25 * dt); return;
    }
    if (state.phase === 'scan' || state.mission) {
      const point = Math.abs(input.panX) >= Math.abs(input.panY) ? input.panX : input.panY;
      const direction = Math.abs(point) > .25 ? Math.sign(point) : 0;
      if (direction && direction !== controllerPointed) {
        if (state.mission) assembly.point(direction);
        else { selectedTarget = (selectedTarget + (direction < 0 ? 2 : 1)) % 3; render(false); }
      }
      controllerPointed = direction;
      if (!state.mission) view?.controlCamera({ ...input, panX: 0, panY: 0 }, dt);
    } else { controllerPointed = 0; view?.controlCamera(input, dt); }
  },
  onStatus: connection => {
    controllerConnection = connection; renderControllerStatus();
    if (connection.status !== 'connected') { home.release(); controllerMovement = { forward: 0, right: 0 }; controllerJump = controllerPower = false; syncMovement(); }
  },
  isActive: () => !paused && !document.querySelector('dialog[open]'),
});
render(false);
if (import.meta.env.DEV) {
  Object.defineProperty(window, '__SPACE_DRAGON__', { value: Object.freeze({
    snapshot: () => ({ ...view?.snapshot(), state: JSON.parse(JSON.stringify(state)), exploration: copyExplorationState(explorationState), selectedTarget, paused, started, mode: navigationMode ? 'exploration' : 'story', speechEnabled: narrator.isEnabled(), controller: controller?.snapshot() }),
    resetPerformanceSample: () => view?.resetPerformanceSample(),
    // Art review helper for screenshots; play and tests move the hero with real input.
    reviewPose: (pose: { x: number; z: number; yaw: number; y?: number }, cameraYaw?: number, cameraPitch?: number) => view?.reviewPose(pose, cameraYaw, cameraPitch),
  }), configurable: true });
  void import('./ui/notebook').then(({ connectNotebook }) => connectNotebook(() => {
    clearMovement(); clearTimeout(hintTimer); narrator.stop(); view?.setPaused(true);
  }, () => { clearMovement(); view?.setPaused(paused); if (started && !paused) (navigationMode ? $('game') : $('action')).focus({ preventScroll: true }); scheduleHint(); }));
}
window.addEventListener('pagehide', event => { clearMovement(); if (!event.persisted) { clearTimeout(hintTimer); disposeVisualControls(); controller?.dispose(); home.dispose(); assembly.dispose(); narrator.dispose(); view?.dispose(); } });
