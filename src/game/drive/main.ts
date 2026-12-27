import { labelReference } from '../../reference-label.ts';
import { Departure, threshold, walkLength } from './departure';
import { parkedDrive, stepDriveway, stepFirstBend, drivewayGuide } from './driveway';
import { createThresholdAudio } from './threshold-audio';
import { createGardenVisit } from './garden';
import { fragment, gardenNearby, gardenStop, readGardenFind, saveGardenFind } from './garden-search';
import './style.css';
import { createDriveWorld } from './world';
import { parseHouseLayout, FICTIONAL_HOUSE } from './house';
import referenceHouse from './reference-house.json';
import { DEFAULT_DRIVE_CONFIG, DRIVE_STEP, validDriveConfig } from './config';
import type { DriveConfig } from './config';
import { ROUTE, lanePoseAt } from './route';
import { stepDrive, resetDrive, createDriveState } from './simulation';
import type { DriveInput } from './simulation';
import { loadDrive, saveDrive } from './checkpoint';
import { createDriveInput } from './input';
import { createTrafficState, stepTraffic, trafficPose, nearbyTraffic, TRAFFIC_SIGNALS, signalPhase } from './traffic';
import { interpolateDrivePose } from './presentation';
import { createInset, driveFeedback, roadName, turnGuide } from './route-guide';
import { createPowertrain } from './powertrain';
import { NEIGHBORHOOD_CONTEXT } from './neighborhood-context';
import { DRIVE_JUNCTIONS } from './junctions';

labelReference('Town Drive');

const $ = <T extends HTMLElement = HTMLElement>(id: string) => document.getElementById(id) as T;
document.querySelector('#app')!.innerHTML = `<div class="drive-shell">
  <canvas id="drive-canvas" aria-label="Town Drive Lab road and car" tabindex="0"></canvas>
  <header class="drive-top">
    <div class="drive-cue" id="cue">
      <svg class="arrow" id="turn-arrow" viewBox="0 0 48 48" aria-label="Turn right" role="img">
        <path d="M11 40V24Q11 15 20 15H38M29 6L38 15L29 24" />
        <path d="M37 39V19a12 12 0 0 0-24 0v12M5 23l8 8 8-8" />
        <path d="M6 22L24 7l18 15M12 18v21h24V18M21 39V28h6v11" />
      </svg>
      <div class="maneuver"><strong id="turn-distance"></strong><span id="turn-label"></span></div>
      <div class="feedback" id="feedback" role="status" hidden></div>
    </div>
    <div class="drive-actions">
      <button class="drive-button" id="camera" title="Cycle camera · C">Chase · C</button>
      <button class="drive-button" id="first-person" aria-label="Toggle first-person view" aria-pressed="false">Cabin · V</button>
      <button class="drive-button" id="pause">Ⅱ Pause</button>
    </div>
  </header>
  <div class="walk-strip" id="walk-strip" hidden>
    <button id="walk-action" type="button"><kbd id="walk-key">W</kbd><span id="walk-text">Walk to the front door</span></button>
    <span id="walk-look">Drag to look around</span>
  </div>
  <button class="drive-button" id="garden-arrive" hidden>Visit Home Depot</button>
  <section id="garden-panel" hidden aria-label="Garden center">
    <header><div><small>HOME DEPOT</small>Garden Center</div>
      <button class="drive-button" id="garden-return">Back · Esc</button></header>
    <div class="walk-strip">
      <button type="button" id="garden-action"><kbd id="garden-key">W</kbd><span id="garden-hint" role="status">Follow the signal</span></button>
      <span id="garden-tip">WASD to walk · Drag to look</span>
    </div>
  </section>
  <div class="drive-toast" id="toast" hidden role="status"></div>
  <div class="drive-bottom">
    <div class="speed-cluster">
      <svg class="dial" viewBox="0 0 152 152" aria-hidden="true">
        <path class="track" d="M28 124A67.9 67.9 0 1 1 124 124" pathLength="100"/>
        <path id="speed-fill" d="M28 124A67.9 67.9 0 1 1 124 124" pathLength="100"/>
        <path class="ticks" d="M34 118A59.4 59.4 0 1 1 118 118" pathLength="100"/>
      </svg>
      <div class="speed-reading"><strong id="speed">0</strong><span>MPH</span></div>
      <div class="drive-sub" id="gear">DRIVE</div>
    </div>
  </div>
  <button type="button" class="drive-map" id="map" aria-label="Show the whole loop · M" aria-expanded="false">
    <canvas id="local-map" width="416" height="280" aria-hidden="true"></canvas>
    <span class="map-caption"><span id="route-label">STARPASS COURT</span><kbd>M</kbd></span>
    <span class="overview-title">Town Drive <span id="progress"></span></span>
    <svg id="loop-map" role="img" aria-label="Mapped home exit and compressed road loop">
      <path id="route-path"/><path id="journey" pathLength="100"/>
      <g id="map-checkpoints"></g>
        <g id="garden-pin"><rect x="-15" y="-15" width="30" height="30" rx="5" transform="rotate(45)"/>
          <text x="0" y="-36" text-anchor="middle">Home Depot</text></g><path id="map-car" d="M0 -10L7 7L0 4L-7 7Z"/>
    </svg>
  </button>
  <a class="drive-attribution" href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">© OpenStreetMap</a>
  <div class="drive-overlay" id="welcome">
    <div class="drive-card">
      <div class="drive-intro">
        <a class="drive-brand" href="${import.meta.env.BASE_URL}"><svg viewBox="0 0 28 28" aria-hidden="true"><path d="M14 0L17 10L28 14L17 17L14 28L11 17L0 14L11 10Z"/></svg>SPACE DRAGON</a>
        <h1>Town Drive</h1>
      </div>
      <h2>Out the<br>front door.</h2>
      <p class="walk-intro">Start in the hall. Take the van out for a drive.</p>
      <div class="choose-start">
        <button class="primary" id="from-home" disabled>Loading the house…</button>
        <button class="drive-button" id="begin" disabled>Quick drive</button>
      </div>

      <button class="drive-button" id="garden-start" disabled><i></i>Home Depot <span>Find a dragon piece →</span></button>
      <div class="key-row"><span><kbd>W</kbd> Walk</span><span><kbd>Space</kbd> Open / get in</span><span><kbd>V</kbd> View</span></div>
      <label id="fresh-start-option" hidden><input type="checkbox" id="fresh-start"> Start a fresh loop from Starpass Court</label>
      <div class="drive-options">
        <label><input type="checkbox" id="cabin-start"> Quick drive in cabin</label>
        <label><input type="checkbox" id="assist"> Gentle steering assist</label>
        <label><input type="checkbox" id="sound" checked> Sound</label>
        <label><input type="checkbox" id="motion"> Less camera motion</label>
      </div>

      <details class="drive-help">
        <summary>All controls and map details</summary>
        <p>On foot, W and S follow the path in either direction. A and D step sideways. Space or F opens the front door and gets you into the van. You can also click the prompt to walk or interact.</p>
        <p>Hold W to pull out, release to coast, S to brake. The van helps steer left out of the driveway and stops at the first sign. Check both ways, then press W again for the right turn. A and D take over at any point.</p>
        <p>Slow to a stop near Jog and Lantana to visit the Home Depot garden center. You can also visit directly from this menu. Find the piece with Space and use Esc to return. This find saves separately on your device when storage is available.</p>
        <p id="welcome-route">Head out of Starpass Court, right onto Green Island Boulevard, then left onto Winston Trails South. Turn right at the gate onto Hypoluxo Road.</p>
        <p>WASD or arrow keys drive. Space slides. Hold Q or E or drag to look around. Release to look ahead. C cycles cameras and V switches cabin view.</p>
        <p>Use M for the full map, R to reset, F2 for handling and Esc to pause.</p>
        <p>Controller · R2 go, L2 brake, left stick steer, Cross slide, R1 camera, Triangle reset, Options pause.</p>
        <div id="layout-label">HOME & TOWN · REFERENCE STUDY</div>
        <p>The main roads are compressed. The return and neighboring buildings are representative. Map by <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">© OpenStreetMap contributors</a>.</p>
      </details>
    </div>
  </div>
  <div class="drive-overlay" id="paused" hidden>
    <div class="drive-card">
      <div class="eyebrow">TOWN DRIVE</div><h2>Parked for a moment.</h2>
      <p id="pause-notice">Release the controls, then carry on.</p>
      <button class="primary" id="resume">Continue driving →</button>
      <button class="drive-button" id="reset">Back to checkpoint · R</button>
      <p id="checkpoint-label"></p><div id="save-status"></div>
      <button id="restart-walk" class="drive-button">Walk from home again</button>
      <p id="walking-help" class="small" hidden>W and S follow the path · A and D step sideways · Space opens doors · Drag or Q and E to look</p>
      <p id="driving-help" class="small">WASD or arrows · Drive &nbsp; Space · Slide &nbsp; Q / E or drag · Look<br>V · Cabin &nbsp; C · Camera &nbsp; M · Map &nbsp; F2 · Handling</p>
      <a class="drive-button" href="${import.meta.env.BASE_URL}">Return to First Contact</a>
    </div>
  </div>
  <aside class="drive-tuning" id="tuning" hidden><h2>Handling · F2</h2><div id="tuning-fields"></div><p class="drive-stamp">Session tuning · no learner profile</p><button class="drive-button" id="close-tuning">Return to road</button></aside>
  <div id="drive-error" class="drive-error" role="alert" hidden></div>
</div>`;

async function launch() {
  const layout = parseHouseLayout(referenceHouse) ?? FICTIONAL_HOUSE;
  const referenceLayout = layout !== FICTIONAL_HOUSE;
  const shell = document.querySelector<HTMLElement>('.drive-shell')!;
  const canvas = $<HTMLCanvasElement>('drive-canvas');
  $<HTMLButtonElement>('begin').disabled = true;
  $('begin').textContent = 'Loading the neighborhood…';
  const world = await createDriveWorld(canvas, { houseLayout: layout });
  const loaded = loadDrive();
  let state = loaded.state;
  let previousState = state;
  $('fresh-start-option').hidden = state.checkpointId === 'home' && state.visited.length === 1;
  let traffic = createTrafficState(state.elapsedSeconds);
  const titlePose=parkedDrive(false);
  function frameTitle(){
    world.update(titlePose,0,traffic,{steer:0,brake:0,throttle:0,paused:true});
    const camera=world.cameraRig.camera;
    camera.position.set(-2.1,1.64,-28.3);
    if ('rotation' in camera)camera.rotation.set(-.06,.81,0);
    camera.fov=.88;
  }
  frameTitle();
  world.render();
  await world.scene.whenReadyAsync().catch(error => { world.dispose(); throw error; });
  world.render();
  canvas.dataset.ready = 'true';
  $<HTMLButtonElement>('begin').disabled = false;
  $('begin').textContent = state.checkpointId==='home'?'Quick drive':'Resume drive';
  $('from-home').textContent='Walk from home →';
  $<HTMLButtonElement>('from-home').disabled=!referenceLayout;
  $('from-home').hidden=$('restart-walk').hidden=!referenceLayout;
  $<HTMLButtonElement>('garden-start').disabled=false;
  let garden:ReturnType<typeof createGardenVisit>|undefined;
  let savedFind=readGardenFind(), recovered=savedFind, gardenPaused=false;
  function showFind(){
    $('garden-start').querySelector('span')!.textContent='Piece recovered ✓ · Replay';
    $('garden-pin').classList.add('found');
  }
  if(recovered)showFind();
  let walk:Departure|undefined;
  let driveway=false;
  let firstBend=false;
  let protectCheckpoint=false;
  let steering=0;
  let brakeReleased=false;
  let paused = true;
  let begun = false;
  let config: DriveConfig = { ...DEFAULT_DRIVE_CONFIG };
  let accumulator = 0;
  let lastTime = performance.now();
  let lastRenderedAt = 0;
  let toastUntil = 0;
  let lastChime = -1;
  let audio: AudioContext | null = null;
  let powertrain: ReturnType<typeof createPowertrain> | undefined;
  let ambience:ReturnType<typeof createThresholdAudio>|undefined;
  function silence() {
    ambience?.dispose(); ambience=undefined;
    const context = audio;
    audio = null;
    powertrain = undefined;
    if (context) void context.close().catch(() => {});
  }
  function audioPause(value: boolean) {
    if (!audio) return;
    try { void (value ? audio.suspend() : audio.resume()).catch(silence); }
    catch { silence(); }
  }
  let disposed = false;
  let controls: DriveInput = { throttle: 0, brake: 0, steer: 0, handbrake: false };
  const frames: number[] = [];
  $<HTMLInputElement>('assist').checked = state.assist;
  $('save-status').textContent = loaded.notice;
  const notice = (message: string) => { $('toast').textContent = message; $('toast').hidden = false; toastUntil = performance.now() + 3500; };
  function persist() {
    if(protectCheckpoint)return {saved:false,message:'Your previous loop is saved. This drive is for practice.'};
    const message = loaded.canSave ? saveDrive(state) : loaded.notice;
    $('save-status').textContent = message;
    return { message, saved: message === 'Drive checkpoint saved on this device.' };
  }
  function setPaused(value: boolean) {
    paused = value; accumulator = 0; input.release(); world.cameraRig.releaseLook();
    state = { ...state, speed: 0, velocityX: 0, velocityZ: 0 };
    previousState = state;
    $('paused').hidden = !value || !begun;
    if (!value) $('tuning').hidden = true;
    if(value)walk?.cancelWalk();
    $('resume').textContent=walk?'Continue →':'Continue driving →';
    $('reset').hidden=!!walk;
    $('walking-help').hidden=!walk;
    $('driving-help').hidden=!!walk;
    $('checkpoint-label').hidden=!!walk;
    $('walk-strip').hidden=value||!walk||walk.action==='seating';
    $('pause').textContent = value ? '▶ Continue' : 'Ⅱ Pause';
    $('checkpoint-label').textContent = `Saved stop: ${ROUTE.checkpoints.find(c => c.id === state.checkpointId)?.label ?? 'Home'}`;
    if (!value) canvas.focus();
    audioPause(value);
  }
  function reset() {
    if(!begun)return;
    if(walk){restartWalk();return;}
    lastChime = -1;
    if(driveway)state={...parkedDrive(state.assist),elapsedSeconds:state.elapsedSeconds};
    else {firstBend=false; state=resetDrive(state);}
    previousState = state; accumulator = 0; input.release();
    controls = { throttle: 0, brake: 0, steer: 0, handbrake: false };
    // Paused rendering is throttled. Move the car and its camera together now,
    // so reset cannot expose a new camera pose against the previous car pose.
    world.cameraRig.snap(state); world.update(state, 0, traffic, { ...controls, paused }, state);
    hud(true); world.render(); lastRenderedAt = performance.now(); notice('Back on the road');
  }
  function syncCameraUi() {
    const cabin = world.cameraRig.mode === 'dashboard';
    const label = cabin ? 'First person' : world.cameraRig.mode === 'chase' ? 'Chase' : 'Orbit';
    $('camera').textContent = `${label} · C`;
    $('first-person').setAttribute('aria-pressed', String(cabin));
    $('first-person').textContent = cabin ? 'Chase · V' : 'Cabin · V';
    $<HTMLInputElement>('cabin-start').checked = cabin;
    document.querySelector('.drive-shell')!.classList.toggle('is-cabin', cabin);
  }
  function cycleCamera() { if(walk||!begun)return;world.cameraRig.cycle(); syncCameraUi(); }
  function firstPerson() { if(walk||!begun)return;world.cameraRig.setMode(world.cameraRig.mode === 'dashboard' ? 'chase' : 'dashboard'); syncCameraUi(); }
  function tune() {
    if (!begun||walk) return;
    const open = !!$('tuning').hidden;
    $<HTMLInputElement>('tune-assist').checked = state.assist;
    $('tuning').hidden = !open; setPaused(open);
  }
  const input = createDriveInput(window, {
    pause: () => { if(garden)leaveGarden();else if (begun) setPaused(!paused); },
    reset:()=>{if(!garden)reset()}, camera:()=>{if(!garden)cycleCamera()},
    firstPerson:()=>{if(!garden)firstPerson()},map:()=>{if(!walk&&!garden)toggleMap()},
    tuning:()=>{if(!garden)tune()}, interact:takeAction,
  });
  function enterGarden(){
    if(garden||walk||(begun&&(paused||Math.abs(state.speed)>.35||!gardenNearby(state.routeS))))return;
    if(begun)setPaused(true);
    input.release();world.cameraRig.releaseLook();
    $('garden-arrive').hidden=true;
    $('garden-panel').hidden=false;
    $('garden-return').textContent=begun?'Return to van · Esc':'Back · Esc';
    shell.classList.add('visiting');
    gardenPaused=false;
    garden=createGardenVisit(world.engine,$<HTMLInputElement>('sound').checked,$<HTMLInputElement>('motion').checked);
    canvas.focus({preventScroll:true});showGarden();
  }
  function leaveGarden(){
    if(!garden)return;
    garden.dispose();garden=undefined;input.release();world.cameraRig.releaseLook();
    $('garden-panel').hidden=true;shell.classList.remove('visiting');
    lastTime=performance.now();lastRenderedAt=-Infinity;
    if(begun){setPaused(false);hud(true)}
    else{$('garden-start').focus({preventScroll:true})}
  }
  function showGarden(){
    if(!garden)return;
    const s=garden.state;
    label('garden-key',gardenPaused?'F':s.collected?'✓':s.close?'Space':s.z>fragment.z?'S':s.automatic?'F':'W');
    label('garden-hint',gardenPaused?'Continue':s.hint);
    label('garden-tip',s.collected?(savedFind?'Saved on this device · Esc to leave':'Stored for this session · Esc to leave'):s.close?'Space or click to collect':'WASD to walk · Drag to look');
  }
  function takeAction(){
    if(garden){
      if(gardenPaused){gardenPaused=false;garden.pause(false);input.release()}
      else if(garden.state.collected){leaveGarden();return}
      else{
        garden.interact();
        if(garden.state.collected){
          recovered=true;
          savedFind=saveGardenFind();
          showFind();
        }
      }
      canvas.focus({preventScroll:true});showGarden();return;
    }
    if(begun&&!walk&&!paused&&gardenNearby(state.routeS)&&Math.abs(state.speed)<=.35){enterGarden();return}
    if(!walk||paused||walk.action==='seating')return;
    walk.interact();
    canvas.focus({preventScroll:true});
    showWalk();
  }
  function showWalk(){
    if(!walk)return;
    const action=walk.action;
    const near=action==='door'||action==='van';
    const returning=walk.outsideDoor && action==='door';
    $('walk-strip').hidden=paused||action==='seating';
    label('walk-key',near?'Space':walk.automatic?'F':'W');
    label('walk-text',action==='door'?(returning?'Open the door to go back':'Open the front door')
      :action==='van'?'Get in the van':walk.automatic?'Stop walking'
      :walk.distance<threshold-1.5?'Walk to the front door'
      :walk.distance<threshold+3?'Step outside'
      :walk.distance>walkLength-9?'Walk around to the driver’s side':'Walk to the van');
    label('walk-look',near?'or click to interact':'Drag to look around');
  }
  function restartWalk(){
    firstBend=false;
    driveway=false;
    protectCheckpoint=!$<HTMLInputElement>('fresh-start').checked && (protectCheckpoint||state.visited.length>1||state.completed);
    if(protectCheckpoint)label('save-status','Practice drive · Your saved loop is safe');
    walk=new Departure(cue=>ambience?.cue(cue));
    lastMapAt=-Infinity;lastChime=-1;
    if($('map').classList.contains('expanded'))toggleMap();
    $('toast').hidden=true;
    state=parkedDrive(state.assist); previousState=state;
    traffic=createTrafficState();
    world.cameraRig.setMode('chase');
    shell.classList.add('on-foot');

    syncCameraUi();setPaused(false);showWalk();
  }
  function start(atHome:boolean){
    if(begun)return;
    const assist=$<HTMLInputElement>('assist').checked;
    if ($<HTMLInputElement>('fresh-start').checked) {
      state=createDriveState(assist); traffic=createTrafficState();
    }
    state={...state,assist};previousState=state;
    begun=true;$('welcome').hidden=true;
    shell.classList.add('driving');
    if ($<HTMLInputElement>('sound').checked) {
      try {
        audio=new AudioContext();
        powertrain=createPowertrain(audio);
        ambience=createThresholdAudio(audio);
      } catch { silence(); }
    }
    if(atHome)restartWalk();
    else{
      world.cameraRig.setMode($<HTMLInputElement>('cabin-start').checked?'dashboard':'chase');
      syncCameraUi();setPaused(false);
    }
    world.cameraRig.snap(state);
    persist();
    lastTime=performance.now();lastRenderedAt=0;
  }
  $('from-home').onclick = ()=>start(true);
  $('begin').onclick = ()=>start(false);
  $('restart-walk').onclick = restartWalk;
  $('garden-start').onclick=enterGarden;
  $('garden-arrive').onclick=enterGarden;
  $('garden-action').onclick=takeAction;
  $('garden-return').onclick=leaveGarden;
  $('walk-action').onclick = takeAction;
  $('pause').onclick = () => { if (begun) setPaused(!paused); };
  $('resume').onclick = () => { $('tuning').hidden = true; setPaused(false); };
  $('reset').onclick = reset;
  $('camera').onclick = cycleCamera;
  $('first-person').onclick = firstPerson;
  $<HTMLInputElement>('cabin-start').onchange = event => {
    world.cameraRig.setMode((event.target as HTMLInputElement).checked ? 'dashboard' : 'chase'); syncCameraUi();
  };
  $('close-tuning').onclick = () => { $('tuning').hidden = true; setPaused(false); };
  const tunables: [keyof DriveConfig, string, number, number, number][] = [
    ['topSpeed', 'Top speed · m/s', 15, 35, 1], ['acceleration', 'Acceleration · m/s²', 2, 8, .1],
    ['braking', 'Brake · m/s²', 5, 18, .5], ['steeringRate', 'Steering', .5, 2.5, .05],
    ['highSpeedSteering', 'High speed steering', .15, .6, .01], ['grip', 'Grip', 3, 14, .5],
    ['handbrakeGrip', 'Slide grip', .5, 5, .1],
  ];
  $('tuning-fields').innerHTML = tunables.map(([key, label, min, max, step]) => `<label>${label}<output id="value-${key}">${config[key].toFixed(2)}</output><input aria-label="${label}" data-tune="${key}" type="range" min="${min}" max="${max}" step="${step}" value="${config[key]}"></label>`).join('') + '<label>Assist<input id="tune-assist" type="checkbox"></label>';
  $<HTMLInputElement>('tune-assist').checked = state.assist;
  $<HTMLInputElement>('tune-assist').onchange = event => { state = { ...state, assist: (event.target as HTMLInputElement).checked }; persist(); };
  document.querySelectorAll<HTMLInputElement>('[data-tune]').forEach(element => {
    element.oninput = () => {
      const key = element.dataset.tune as keyof DriveConfig;
      const candidate = { ...config, [key]: Number(element.value) };
      if (validDriveConfig(candidate)) { config = candidate; $(`value-${key}`).textContent = config[key].toFixed(2); }
    };
  });
  const loop = ROUTE.samples.map((point, index) => `${index ? 'L' : 'M'}${point.x},${-point.z}`).join(' ');
  $('route-path').setAttribute('d', loop);
  $('journey').setAttribute('d', loop);
  const mapX = ROUTE.samples.map(point => point.x); const mapY = ROUTE.samples.map(point => -point.z);
  const mapMinX = Math.min(...mapX) - 80; const mapMinY = Math.min(...mapY) - 145;
  $('loop-map').setAttribute('viewBox', `${mapMinX} ${mapMinY} ${Math.max(...mapX) - mapMinX + 80} ${Math.max(...mapY) - mapMinY + 80}`);
  $('map-checkpoints').innerHTML = ROUTE.checkpoints.map(point => `<circle cx="${point.x}" cy="${-point.z}" r="14"/>`).join('');
  const pin=lanePoseAt(gardenStop.s-107);
  $('garden-pin').setAttribute('transform',`translate(${pin.x+22} ${-262})`);
  const localMap = $<HTMLCanvasElement>('local-map');
  const inset = createInset(localMap, {
    lakes: NEIGHBORHOOD_CONTEXT.waters.map(water => water.points),
    lots: NEIGHBORHOOD_CONTEXT.lots,
    streets: [
      ...NEIGHBORHOOD_CONTEXT.roads.map(road => road.points),
      ...DRIVE_JUNCTIONS.flatMap(j => j.arms.filter(arm => arm.use !== 'route').map(arm => [
        j, { x:j.x + arm.length*Math.sin(arm.yaw), z:j.z + arm.length*Math.cos(arm.yaw) },
      ])),
    ],
  });
  function toggleMap() {
    if(!begun)return;
    const expanded = $('map').classList.toggle('expanded');
    $('map').setAttribute('aria-expanded', String(expanded));
    $('map').setAttribute('aria-label', expanded ? 'Close the whole loop · M' : 'Show the whole loop · M');
    hud();
  }
  $('map').onclick = toggleMap;
  const onBlur = () => {
    if(garden){gardenPaused=true;garden.pause(true);input.release();showGarden()}
    else if (begun) setPaused(true);
    else input.release();
  };
  const onVisibility = () => { if (document.hidden) onBlur(); };
  window.addEventListener('blur', onBlur);
  document.addEventListener('visibilitychange', onVisibility);
  window.addEventListener('resize', world.resize);
  function tick(semantic: DriveInput) {
    const previousCheckpoint = state.checkpointId;
    if(!semantic.brake)brakeReleased=false;
    const completed = state.completed;
    traffic = stepTraffic(traffic, state);
    previousState=state;
    if(walk){
      state={...state,elapsedSeconds:state.elapsedSeconds+DRIVE_STEP};
      walk.step(semantic,DRIVE_STEP);
      if(walk.inSeat){
        walk=undefined;driveway=true;steering=0;
        shell.classList.remove('on-foot');

        $('walk-strip').hidden=true;
        world.cameraRig.setMode('dashboard');
        world.cameraRig.snap(state);syncCameraUi();
        // Require a fresh press before moving the van. The key held to walk
        // must not double as throttle at the end of the seating animation.
        input.release();
        lastMapAt=-Infinity;
      }
      return;
    }
    world.setTraffic(traffic, state);
    if(driveway){
      const step=stepDriveway(state,semantic,config,world.obstacles);
      state=step.state;steering=step.steer;
      if(step.joined){
        driveway=false;firstBend=step.stopped;
        if(firstBend)input.release();
        lastMapAt=-Infinity;
      }
    }else if(firstBend){
      const step=stepFirstBend(state,semantic,config,world.obstacles);
      state=step.state;steering=step.steer;
      if(step.finished)firstBend=false;
    }else{
      // Holding the brake near a visit should leave time to read the prompt.
      // A separate press from rest remains available for reversing.
      if(gardenNearby(state.routeS)&&state.speed>0&&semantic.brake>0&&state.speed<=config.braking*semantic.brake*DRIVE_STEP){
        state={...state,speed:0,velocityX:0,velocityZ:0};
        brakeReleased=true;
      }
      state=stepDrive(state,brakeReleased?{...semantic,brake:0}:semantic,config,world.obstacles);
    }
    if (state.checkpointId !== previousCheckpoint || state.completed !== completed) {
      const saved = persist();
      notice(state.completed && !completed
        ? `⌂ Back home. A lovely little loop.${saved.saved ? '' : ` ${saved.message}`}`
        : saved.saved ? '✓ Checkpoint saved' : saved.message);
    }
  }
  function label(id: string, value: string) {
    const element = $(id);
    if (element.textContent !== value) element.textContent = value;
  }
  let lastMapAt = -Infinity;
  function hud(forceMap = false) {
    const mph = Math.abs(state.speed) * 2.236936;
    const limit = state.assist ? Math.min(config.topSpeed,config.assistTopSpeed) : config.topSpeed;
    label('speed', String(Math.round(mph)));
    $('speed-fill').style.strokeDasharray = Math.min(100, Math.abs(state.speed) / limit * 100).toFixed(1) + ' 100';
    label('gear', paused ? 'Parked' : state.speed < -.2 ? 'Reverse' : state.assist ? 'Assist' : 'Drive');
    const next = driveway || walk ? drivewayGuide : turnGuide(state.routeS);
    label('route-label', roadName(state.routeS).toUpperCase());
    label('turn-distance', next.instruction);
    label('turn-label', next.street);
    if ($('cue').dataset.action !== next.action) {
      $('cue').dataset.action = next.action;
      $('turn-arrow').setAttribute('aria-label', next.action === 'home' ? 'Straight home' : next.action === 'around' ? 'Circle left' : 'Turn ' + next.action);
    }
    $('cue').classList.toggle('imminent', next.distance <= 1.5);
    const feedback = firstBend ? (Math.abs(state.speed)<.3?'Check both ways · Press W again':'Right turn assist · A / D to steer')
      : driveway ? (Math.abs(state.speed)<.3?'W  Pull out  ·  S  Brake':'Steering assist  ·  A / D to steer')
      : !paused && !walk ? driveFeedback(state,traffic.elapsedSeconds,controls.handbrake) : '';
    const nearGarden=begun&&!walk&&!paused&&gardenNearby(state.routeS);
    $('garden-arrive').hidden=!nearGarden;
    if(nearGarden){
      const parked=Math.abs(state.speed)<=.35;
      $<HTMLButtonElement>('garden-arrive').disabled=!parked;
      label('garden-arrive',parked?(recovered?'Home Depot · Revisit':'Home Depot · Visit garden center · F'):'Home Depot · Stop to visit');
    }
    label('feedback',feedback);
    $('feedback').hidden = !feedback;
    if ($('map').classList.contains('expanded')) {
      label('progress', state.completed ? 'Loop complete' : `${state.visited.length-1} / ${ROUTE.checkpoints.length-1} checkpoints`);
      $('journey').style.strokeDasharray = (state.completed ? 100 : state.routeS / ROUTE.length * 100).toFixed(2) + ' 100';
      $('map-car').setAttribute('transform', `translate(${state.x} ${-state.z}) rotate(${state.yaw * 180 / Math.PI}) scale(3)`);
      const checkpoints = $('map-checkpoints').children;
      for (let i=0; i<checkpoints.length; i++) checkpoints[i].classList.toggle('visited',i<state.visited.length);
    }
    const cabin = world.cameraRig.mode === 'dashboard' || !!walk;
    // The dashboard shares the inset backing canvas, even under the full
    // loop map. Limit dynamic texture uploads to instrument cadence.
    if (cabin ? forceMap || paused || state.elapsedSeconds - lastMapAt >= 1/15 : begun) {
      const revision = inset(state,traffic.elapsedSeconds,driveway||!!walk);
      if (cabin) {
        world.car.displayNavigation(localMap,revision,next);
        lastMapAt = state.elapsedSeconds;
      } else lastMapAt = -Infinity;
    }
    if (!walk && !paused && next.index !== -1 && next.distance < 100 && next.index !== lastChime) {
      lastChime = next.index;
      if (audio?.state === 'running') {
        const tone = audio.createOscillator(); const gain = audio.createGain(); tone.connect(gain); gain.connect(audio.destination);
        tone.frequency.setValueAtTime(next.action === 'right' ? 660 : 523.25, audio.currentTime);
        gain.gain.setValueAtTime(.0001, audio.currentTime); gain.gain.exponentialRampToValueAtTime(.07, audio.currentTime + .03);
        gain.gain.exponentialRampToValueAtTime(.0001, audio.currentTime + .45); tone.start(); tone.stop(audio.currentTime + .5);
        tone.onended = () => { tone.disconnect(); gain.disconnect(); };
      }
    }
    if (performance.now() > toastUntil) $('toast').hidden = true;
  }
  world.cameraRig.snap(state);
  if (import.meta.env.DEV) {
    const debug = {
      snapshot: () => ({ walking: walk?.frame(), walkDistance:walk?.distance, driveway, firstBend, state: { ...state, visited: [...state.visited] }, controls: { ...controls }, paused, begun, camera: world.cameraRig.mode, look: world.cameraRig.look, config: { ...config }, referenceLayout, traffic:{count:traffic.vehicles.length,elapsedSeconds:traffic.elapsedSeconds,vehicles:nearbyTraffic(traffic,state.x,state.z,450).map(vehicle=>({...vehicle,...trafficPose(vehicle)})),signals:TRAFFIC_SIGNALS.map(signal=>({...signal,phase:signalPhase(signal,traffic.elapsedSeconds)}))}, metrics: world.metrics(), frameMs: frames.slice(-600) }),
      scene: world.scene,
      setHomeCutaway: (enabled: boolean) => { world.setHomeCutaway(enabled); world.render(); },
      advance: (semantic: DriveInput, steps: number) => { if (!paused) for (let i = 0; i < Math.min(36000, Math.max(0, steps)); i++) tick(semantic); },
      inspectAt: (s: number, mode: 'chase' | 'dashboard' | 'orbit' = 'dashboard') => {
        const pose = lanePoseAt(s); state = { ...state, ...pose, routeS: pose.s, speed: 0, velocityX: 0, velocityZ: 0 };
        previousState = state; accumulator = 0;
        paused = true; input.release(); world.cameraRig.setMode(mode); syncCameraUi(); world.cameraRig.snap(state); world.update(state, 1, traffic, { ...controls, paused }); hud(true); world.render();
      },
    };
    Object.assign(window, { __TOWN_DRIVE__: debug });
  }
  world.engine.runRenderLoop(() => {
    if (disposed) return;
    const now = performance.now(); const rawDt = (now - lastTime) / 1000; lastTime = now;
    if (import.meta.env.DEV && rawDt > 0 && rawDt < 1) { frames.push(rawDt * 1000); if (frames.length > 1800) frames.shift(); }
    const dt = Math.min(.1, rawDt);
    const visiting=garden;
    const semantic = input.sample(!!garden||begun&&!paused);
    if(visiting!==garden)return;
    if(garden){
      if(!gardenPaused){garden.update(semantic,input.look(),dt);showGarden()}
      return;
    }
    if(!begun){
      // Static title composition. Let late textures settle without running
      // the entire street behind an idle menu.
      if(canvas.dataset.rendered!=='true'||now-lastRenderedAt>=1500){
        frameTitle();
        if(world.render(true,false)){canvas.dataset.rendered='true';lastRenderedAt=now;}
      }
      return;
    }
    world.cameraRig.setLookInput(walk?.action==='seating'?0:input.look());
    controls = semantic;
    if (begun && !paused) {
      accumulator = Math.min(.1, accumulator + dt);
      while (accumulator >= DRIVE_STEP) {
        const before=walk,approaching=driveway;
        tick(semantic); accumulator -= DRIVE_STEP;
        if((before&&!walk)||(approaching&&firstBend)){accumulator=0;break;}
      }
    } else accumulator = 0;
    // Paused scenes are static; avoid spending a full GPU budget behind menus or another window.
    if (paused && world.cameraRig.mode !== 'orbit' && now - lastRenderedAt < 100) return;
    const presentationDelta = Math.min(.1, (now - lastRenderedAt) / 1000);
    lastRenderedAt = now;
    world.cameraRig.setReducedMotion($<HTMLInputElement>('motion').checked);
    // Only presentation blends adjacent ticks. Collisions, traffic, saves and HUD
    // continue to observe the authoritative fixed-step state above.
    const renderPose = interpolateDrivePose(previousState, state, accumulator / DRIVE_STEP, { paused: paused || !begun });
    const reduced=$<HTMLInputElement>('motion').checked;
    const eye=walk?.frame(reduced);
    const cabin=world.cameraRig.mode==='dashboard';
    powertrain?.update(state.speed,walk?0:controls.throttle,walk?0:controls.brake,cabin||!!walk,
      paused||!!eye&&!eye.engineOn);
    world.update(state,presentationDelta,traffic,{ ...controls,steer:driveway||firstBend?steering:controls.steer,paused },
      renderPose,eye,reduced);
    const listener=eye??{...renderPose,cabin:cabin?1:0};
    ambience?.update(presentationDelta,{...listener,yaw:listener.yaw+world.cameraRig.look.yaw,paused,reducedMotion:reduced},traffic);
    if(walk)showWalk();
    hud();
    if(world.render(true,!paused))canvas.dataset.rendered='true';
  });
  window.addEventListener('pagehide', () => {
    disposed = true; garden?.dispose(); input.dispose(); world.dispose(); silence();
    window.removeEventListener('blur', onBlur); window.removeEventListener('resize', world.resize);
    document.removeEventListener('visibilitychange', onVisibility);
  }, { once: true });
}
void launch().catch(error => {
  $('drive-error').hidden = false;
  $('drive-error').textContent = `The drive could not load: ${error instanceof Error ? error.message : 'graphics unavailable'}. Reload to try again.`;
  console.error(error);
});
