import { BREAKUP, CUT_TO_YARD, TOUCHDOWN, HANDOFF, launchShot, smooth } from './launch-timing';
import { touchdownMist } from './visual/touchdown';
import { Engine } from '@babylonjs/core/Engines/engine';
import { Scene } from '@babylonjs/core/scene';
import { ArcRotateCamera } from '@babylonjs/core/Cameras/arcRotateCamera';
import { Vector3, Color3, Color4 } from '@babylonjs/core/Maths/math';
import { SpotLight } from '@babylonjs/core/Lights/spotLight';
import { lightCourtyard, contactShade } from './visual/courtyard-light';
import { addRoomLight } from './visual/room-light';
import { PointLight } from '@babylonjs/core/Lights/pointLight';
import { DirectionalLight } from '@babylonjs/core/Lights/directionalLight';
import { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator';
import '@babylonjs/core/Lights/Shadows/shadowGeneratorSceneComponent';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import type { Mesh } from '@babylonjs/core/Meshes/mesh';
import type { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { addArrivalGroundDetail } from './world/arrival-ground';
import { createFirstContactVisuals, VISUAL_SHOTS } from './visual/first-contact-visuals';
import { HOUSE_VIEWS, isHouseView } from './visual/home-tour';
import type { VisualShot } from './visual/first-contact-visuals';
import { createRenderQualityController } from './runtime/quality-controller';
import { isVisualQuality } from './runtime/quality';
import type { VisualQuality } from './runtime/quality';
import { createRenderPerformanceMonitor } from './runtime/performance';
import { createInitialState } from './state';
import type { GameState } from './state';
import { loadPodAsset } from './pod-asset';
import { createThirdPersonCamera } from './third-person-camera';
import { collectSparks, copyExplorationState, createExplorationState, nearestInteraction, interact, INTERACTION_TARGETS, savablePose, sparkCount, SPARK_IDS } from './navigation';
import type { ExplorationState, InteractionTarget } from './navigation';
import type { CameraInput } from './gamepad';
import { HOME_BLOCK, HOME_FLOOR, HOUSES, PATIO, indoorsAt } from './traversal/home-block';
import { createHero, HERO_EVENT, selectAnchor, settleHero, stepHero, travelDirection } from './traversal/hero';
import type { HeroMode, HeroState } from './traversal/hero';
import { MAX_FRAME_SECONDS, TRAVERSAL_STEP, TUNING } from './traversal/tuning';
import { supportAt } from './traversal/world';
import { createHomeBlockView } from './world/home-block-view';
import { MOON_DIRECTION } from './world/scenery';
import { loadContactCompanion } from './contact-companion';
import { createHeroAvatar } from './hero/hero-avatar';
import { loadPersonAvatar } from './hero/person-avatar';
import type { PersonAvatar } from './hero/person-avatar';
import { createHeroEffects } from './hero/hero-effects';
import { createDragonSignal } from './visual/dragon-signal';
import { createFirstContactAudio } from './first-contact-audio';
import { atPod, desk, isWalkLeg, reachedLandmark, startOfLeg, stepContactWalk } from './contact-walk';
import type { WalkLeg } from './contact-walk';
import { createHeroAudio } from './hero/hero-audio';

export interface NavigationInput { forward: number; right: number; jump?: boolean; power?: boolean }
/** What the page needs to describe the practice run; presentation data, never a save. */
export interface NavigationStatus {
  mode: HeroMode;
  moving: boolean;
  /** Kind of anchor a tether would take now. */
  candidate: 'swing' | 'perch' | null;
  sparks: number;
  totalSparks: number;
  speed: number;
  /** Where the hero is now, for place names; the saved pose can lag behind while airborne. */
  x: number;
  z: number;
}
export interface NavigationSnapshot {
  enabled: boolean;
  state: ExplorationState;
  target: InteractionTarget | null;
  cameraYaw: number;
  cameraPosition: { x: number; y: number; z: number };
  focusPosition: { x: number; y: number; z: number };
  cameraClipped: boolean;
  moving: boolean;
  hero: { x: number; y: number; z: number; vx: number; vy: number; vz: number; mode: HeroMode; groundId: string; tetherId: string; hopAvailable: boolean; speed: number };
  status: NavigationStatus;
  cutaway: boolean;
}
type NavigationListener = (state: ExplorationState, target: InteractionTarget | null, status: NavigationStatus) => void;

export function createFirstContact(canvas: HTMLCanvasElement) {
  const engine = new Engine(canvas, true, { stencil: true }, true);
  const quality = createRenderQualityController(engine, canvas, 'balanced');
  const scene = new Scene(engine);
  scene.clearColor = new Color4(0.012, 0.03, 0.058, 1);
  const camera = new ArcRotateCamera('first-contact.camera', -Math.PI / 2.6, 1.05, 12, new Vector3(0, 1, 0), scene);
  camera.lowerRadiusLimit = 1.6;
  camera.minZ = .045;
  camera.upperRadiusLimit = 20;
  camera.lowerBetaLimit = 0.35;
  camera.upperBetaLimit = 1.45;
  camera.maxZ = 900;
  camera.attachControl(canvas, true);
  camera.inputs.removeByType('ArcRotateCameraKeyboardMoveInput');
  camera.wheelPrecision = 30;
  const follow = createThirdPersonCamera(scene);
  let cameraAnchor = new Vector3(-3.3, 1.1, 0);
  const cameraPan = new Vector3();
  scene.activeCamera = camera;
  const presentation = createFirstContactVisuals(scene, [camera, follow.camera], true);
  presentation.setQuality(quality.profile);
  const performanceMonitor = createRenderPerformanceMonitor(scene, engine, canvas);
  // Keep to four direct lights. The photographed sky supplies diffuse fill.
  const screenLight = new PointLight('monitor.light', new Vector3(-4.16, 1.43, .88), scene);
  screenLight.diffuse = new Color3(.19, .59, 1);
  screenLight.intensity = 1.15;
  screenLight.radius = .43;
  screenLight.falloffType = PointLight.FALLOFF_GLTF;
  screenLight.range = 2.6;
  const glow = new PointLight('arrival.light', new Vector3(3.18, 1.43, -.68), scene);
  glow.diffuse = new Color3(0.18, 0.7, 1);
  glow.intensity = 8;
  glow.falloffType = PointLight.FALLOFF_GLTF;
  glow.radius = .34;
  glow.range = 8;
  const warm = new SpotLight('home.light', new Vector3(-3.6, 2.29, -1.1), new Vector3(-.05, -1, .12), 2.82, 1, scene);
  warm.innerAngle = 1.97;
  warm.radius = .27;
  warm.shadowMinZ = .14; warm.shadowMaxZ = 6;
  warm.diffuse = new Color3(1, 0.61, 0.306);
  warm.intensity = 9.6;
  warm.falloffType = PointLight.FALLOFF_GLTF;
  warm.range = 5.6;
  const moon = new DirectionalLight('moon.key', MOON_DIRECTION.scale(-1), scene);
  moon.intensity = 1.34;
  moon.diffuse = new Color3(0.43, 0.63, 1);
  // The shadow box follows the action instead of stretching one map over the whole block.
  moon.autoUpdateExtends = false;
  moon.orthoLeft = -13; moon.orthoRight = 13; moon.orthoBottom = -13; moon.orthoTop = 13;
  moon.shadowMinZ = 1; moon.shadowMaxZ = 130;
  const shadows = new ShadowGenerator(quality.profile.shadowMapSize, moon);
  shadows.usePercentageCloserFiltering = true;
  shadows.filteringQuality = ShadowGenerator.QUALITY_LOW;
  shadows.darkness = 0.28;
  shadows.bias = 0.0012;
  shadows.normalBias = 0.03;
  // Moonlit shadows move slowly; redrawing the map every other frame halves its cost.
  const shadowMap = shadows.getShadowMap();
  if (shadowMap) shadowMap.refreshRate = 2;
  const aimShadows = (x: number, z: number) => {
    // Whole-metre steps keep shadow edges from crawling as the hero moves.
    const cx = Math.round(x / 2) * 2;
    const cz = Math.round(z / 2) * 2;
    moon.position.set(cx + MOON_DIRECTION.x * 60, MOON_DIRECTION.y * 60, cz + MOON_DIRECTION.z * 60);
  };
  aimShadows(0, 0);
  const material = presentation.material;
  const block = createHomeBlockView(scene, material, presentation.surface, shadows);
  if (engine.webGLVersion >= 2) addRoomLight(scene);
  // Keep the ceiling bulb itself out of the projection. Only furniture, actors
  // and architectural fittings in reach of the lamp enter the indoor pass.
  const lampShadows = new ShadowGenerator(Math.min(1024, quality.profile.shadowMapSize), warm);
  lampShadows.usePercentageCloserFiltering = true;
  lampShadows.filteringQuality = ShadowGenerator.QUALITY_LOW;
  lampShadows.bias = .00035;
  lampShadows.normalBias = .014;
  lampShadows.darkness = .34;
  for (const mesh of scene.meshes) {
    if (/^(home\.(details|hardware|worktop)|block\.sofa)$/.test(mesh.material?.name ?? '')) lampShadows.addShadowCaster(mesh);
  }
  const contact = createFirstContactAudio();
  const armor = material('pod.armor', '#788c9c', undefined, 0.38, 0.72);
  armor.emissiveColor = new Color3(0.025, 0.045, 0.065);
  const dark = material('pod.joints', '#19232d', undefined, 0.52, 0.4);
  const cyan = material('signal.energy', '#61d9ef', '#63d9ff', 0.27, 0.1);
  cyan.emissiveColor.scaleInPlace(2.1);
  const gold = material('home.warm', '#cbaa80', undefined, 0.62);
  const prop = (name: string, size: [number, number, number], pos: [number, number, number], mat: PBRMaterial) => {
    const mesh = MeshBuilder.CreateBox(name, { width: size[0], height: size[1], depth: size[2] }, scene);
    mesh.position.set(...pos);
    mesh.material = mat;
    mesh.receiveShadows = true;
    mesh.isPickable = false;
    return mesh;
  };
  // Fallback pod, shown only until (or unless) the Blender asset loads.
  const pod = MeshBuilder.CreateCylinder('pod.shell', { height: 2.2, diameterTop: 1.15, diameterBottom: 1.75, tessellation: 8 }, scene);
  pod.position.set(3.5, 1.35, 0);
  pod.scaling.set(1, 1.25, 1);
  pod.material = armor;
  pod.rotation.z = 0.2;
  const ring = MeshBuilder.CreateTorus('pod.energy-ring', { diameter: 2, thickness: 0.065, tessellation: 48 }, scene);
  ring.position.set(3.5, 1.35, 0);
  ring.rotation.z = 0.2;
  ring.material = cyan;
  const beacon = MeshBuilder.CreateCylinder('pod.beacon', { height: 2.4, diameter: 0.045, tessellation: 10 }, scene);
  beacon.position.set(3.5, 3.3, 0);
  beacon.material = cyan;
  const fallbackPanels: Mesh[] = [];
  for (let i = 0; i < 3; i++) {
    const panel = prop(`pod.panel.${i}`, [0.55, 0.15, 1.4], [3.5, 0.28, 0], dark);
    fallbackPanels.push(panel);
    panel.rotation.y = i * Math.PI * 2 / 3;
    panel.position.x += Math.sin(panel.rotation.y) * 1.2;
    panel.position.z += Math.cos(panel.rotation.y) * 1.2;
  }
  const projection = createDragonSignal(scene);
  const markers = [0, 1, 2].map(index => {
    const mesh = MeshBuilder.CreateBox(`scan.target.${index}`, { size: index === 1 ? 0.2 : 0.12 }, scene);
    mesh.position.set(2.8 + index * 0.7, 0.9, -0.9);
    mesh.rotation.z = index === 1 ? Math.PI / 4 : 0;
    mesh.material = index === 1 ? cyan : gold;
    return mesh;
  });
  addArrivalGroundDetail(scene, material, presentation.surface);
  lightCourtyard(scene);
  const shade = contactShade(scene);
  // The suited proxy shows first and stays as the fallback; the realistic stand-in replaces
  // it as soon as its model has loaded. Both only read the hero.
  const proxy = createHeroAvatar(scene);
  let person: PersonAvatar | null = null;
  let avatar: Pick<PersonAvatar, 'update' | 'handPosition' | 'setEnabled'> & { snapshot(): object } = proxy;
  proxy.shadowCasters().forEach(mesh => shadows.addShadowCaster(mesh));
  proxy.setEnabled(false);
  const effects = createHeroEffects(scene, HOME_BLOCK);
  const audio = createHeroAudio();
  const practiceRoot = prop('practice.module', [0.48, 0.48, 0.48], [6, 0.7, -2.8], gold);
  practiceRoot.rotation.z = Math.PI / 4;
  const practiceCore = prop('practice.module-core', [0.19, 0.19, 0.19], [6, 1.02, -2.8], cyan);
  const navigationMarkers = INTERACTION_TARGETS.map(target => {
    const marker = MeshBuilder.CreateTorus(`navigation.target.${target.id}`, { diameter: target.id === 'training-module' ? 1.15 : 2.5, thickness: 0.045, tessellation: 36 }, scene);
    marker.position.set(target.x, target.id === 'computer' ? HOME_FLOOR + 0.03 : 0.05, target.id === 'computer' ? 0 : target.z);
    marker.material = cyan;
    marker.isPickable = false;
    marker.setEnabled(false);
    return { target, marker };
  });
  practiceRoot.setEnabled(false);
  practiceCore.setEnabled(false);
  presentation.syncGlow();
  let state: GameState = createInitialState();
  let exploration = createExplorationState();
  let hero: HeroState = createHero(HOME_BLOCK, exploration.player);
  let previousHero = hero;
  let accumulator = 0;
  let navigationEnabled = false;
  let walking: WalkLeg | null = null;
  let onArrival: ((leg: WalkLeg) => void) | undefined;
  let storyInitialized = false;
  let phaseTime = 0;
  const mist = touchdownMist(scene);
  let launchActive = false;
  let impactPending = false;
  const actingBeat = () => ({phase: state.phase, time: phaseTime, impact: launchActive ? TOUCHDOWN : undefined});
  const settleImpact = () => {
    if (!impactPending) return;
    impactPending = false;
    contact.cue('impact');
  };
  const filmTarget = new Vector3();
  function frameLaunch(time: number) {
    const outside = time >= CUT_TO_YARD;
    const aspect = canvas.clientWidth / Math.max(1,canvas.clientHeight);
    const push = smooth(time / CUT_TO_YARD);
    // Cut on signal loss. The outdoor camera watches the object descend
    // past the roofline, then settles back to the height of a child.
    const ease = smooth((time-CUT_TO_YARD)/(HANDOFF-CUT_TO_YARD));
    if (outside) filmTarget.set(3.52, 2.22-1.04*smooth((time-1.34)/.53), 0);
    else filmTarget.set(-3.99, 1.48, 1.24);
    camera.setTarget(filmTarget);
    camera.upperBetaLimit = 1.96;
    camera.alpha = outside ? -2.02 + .13*ease : -2.09+.034*push;
    camera.beta = outside ? 1.89-.49*smooth((time-1.36)/.59) : 1.49;
    camera.radius = outside ? 4.27-.43*ease : 2.42-.44*push;
    const fov = outside ? .98 : .70;
    camera.fov = 2*Math.atan(Math.tan(fov/2)*Math.min(2.45, Math.max(1,1.25/aspect)));
  }
  let reachTime = 0;
  const landingMarks = scene.meshes.filter(m => m.name === 'arrival.landing-mark' || m.name === 'arrival.batched-stones');
  const podPieces = [pod, ring, beacon, ...fallbackPanels];
  let podVisible = true;
  function showPod(visible: boolean) {
    if (visible === podVisible) return;
    podVisible = visible;
    if (podAsset) podAsset.root.setEnabled(visible);
    else podPieces.forEach(m => m.setEnabled(visible));
  }
  let navigationInput: Required<NavigationInput> = { forward: 0, right: 0, jump: false, power: false };
  // A press that begins and ends between two rendered frames must still reach the fixed-step hero.
  let pendingJump = false;
  let moving = false;
  let navigationListener: NavigationListener | undefined;
  let lastStatus = '';
  let lastTargetId: string | null = null;
  let candidateId: string | null = null;
  let navigationPodOpen = false;
  let computerSignalUntil = 0;
  let drag: { id: number; x: number; y: number } | undefined;
  let selected = 0;
  let paused = false;
  let soundEnabled = false;
  let visualShot: VisualShot | null = null;
  let reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  let podAsset: Awaited<ReturnType<typeof loadPodAsset>> | undefined;
  let assetError = '';
  canvas.dataset.assetLoaded = 'loading';
  void loadPodAsset(scene).then(asset => {
    podAsset = asset;
    asset.root.position.set(3.5, 0.01, 0);
    asset.root.setEnabled(podVisible);
    asset.container.meshes.forEach(mesh => shadows.addShadowCaster(mesh));
    presentation.includeInGlow(asset.container.meshes);
    pod.setEnabled(false);
    ring.setEnabled(false);
    beacon.setEnabled(false);
    fallbackPanels.forEach(panel => panel.setEnabled(false));
    asset.setOpen(navigationEnabled ? navigationPodOpen : !['living-room', 'signal', 'backyard'].includes(state.phase));
    canvas.dataset.assetLoaded = 'true';
    performanceMonitor.reset();
  }).catch(error => {
    assetError = error instanceof Error ? error.message : 'Pod asset failed to load';
    canvas.dataset.assetLoaded = 'false';
    console.error('Pod asset load failed:', assetError);
  });
  let frames = 0;
  let elapsed = 0;
  const frameTimes: number[] = [];
  let rendered = false;
  let visualReadyFrames = 0;
  let savedStoryCamera: { alpha: number; beta: number; radius: number; target: Vector3 } | undefined;
  const home = HOUSES[0];
  const heroIndoors = () => indoorsAt(hero.x, hero.z) && hero.y < 2;
  const clearVisualShot = () => {
    if (!visualShot) return;
    visualShot = null;
    if (savedStoryCamera) {
      camera.setTarget(savedStoryCamera.target);
      camera.alpha = savedStoryCamera.alpha;
      camera.beta = savedStoryCamera.beta;
      camera.radius = savedStoryCamera.radius;
      savedStoryCamera = undefined;
    }
    camera.upperBetaLimit = 1.45;
    camera.inertialAlphaOffset = camera.inertialBetaOffset = camera.inertialRadiusOffset = 0;
    if (!walking && !navigationEnabled) camera.attachControl(canvas,true);
    frameStory();
    if (navigationEnabled || walking) { camera.detachControl(); scene.activeCamera = follow.camera; }
    else scene.activeCamera = camera;
    navigationInput = { forward: 0, right: 0, jump: false, power: false };
    performanceMonitor.reset();
  };
  /** Interactions are offered only to a hero standing at ground level beside the object. */
  const currentTarget = () => navigationEnabled && hero.mode === 'ground' && savablePose(hero) ? nearestInteraction(exploration) : null;
  const currentStatus = (): NavigationStatus => {
    const anchor = candidateId ? HOME_BLOCK.anchors.find(candidate => candidate.id === candidateId) : undefined;
    return {
      mode: hero.mode, moving, candidate: anchor ? (anchor.perch ? 'perch' : 'swing') : null,
      sparks: sparkCount(exploration), totalSparks: SPARK_IDS.length, speed: Math.hypot(hero.vx, hero.vy, hero.vz), x: hero.x, z: hero.z,
    };
  };
  const emitNavigation = () => navigationListener?.(copyExplorationState(exploration), currentTarget(), currentStatus());
  const refreshNavigationProps = () => {
    const hasModule = exploration.collected.includes('training-module');
    practiceRoot.setEnabled(navigationEnabled && !hasModule);
    practiceCore.setEnabled(navigationEnabled && !hasModule);
    const nearest = currentTarget();
    for (const { target, marker } of navigationMarkers) marker.setEnabled(nearest?.id === target.id);
  };
  const subject = (events = 0) => {
    const alpha = Math.max(0, Math.min(1, accumulator / TRAVERSAL_STEP));
    // A safety catch or reset teleports between steps; never draw the hero sliding across the map.
    const jump = Math.abs(hero.x - previousHero.x) + Math.abs(hero.y - previousHero.y) + Math.abs(hero.z - previousHero.z) > 2;
    const from = jump ? hero : previousHero;
    return { hero, events, cutaway: block.cutaway,
      x: from.x + (hero.x - from.x) * alpha, y: from.y + (hero.y - from.y) * alpha, z: from.z + (hero.z - from.z) * alpha };
  };
  const placeHero = (pose: { x: number; z: number; yaw: number; y?: number }) => {
    hero = createHero(HOME_BLOCK, pose);
    previousHero = hero;
    accumulator = 0;
    pendingJump = false;
    candidateId = null;
    block.setCutaway(walking ? false : navigationEnabled ? heroIndoors() && hero.x < -0.5 : block.cutaway);
    follow.recenter(hero);
    follow.update(subject(), 0, reducedMotion, true);
    avatar.update({ ...subject(), anchor: null }, 0, reducedMotion, true);
  };
  // A companion never owns progress, blocks the doorway or gates the playable hero.
  let companion: Awaited<ReturnType<typeof loadContactCompanion>> | undefined;
  void loadContactCompanion(scene).then(actor => {
    companion = actor;
    actor.meshes.forEach(mesh => { shadows.addShadowCaster(mesh); lampShadows.addShadowCaster(mesh); });
    presentation.includeInGlow(actor.meshes);
  }).catch(error => { if (!scene.isDisposed) console.warn('Companion unavailable', error); });
  canvas.dataset.heroModel = 'loading';
  void loadPersonAvatar(scene).then(loaded => {
    person = loaded;
    proxy.shadowCasters().forEach(mesh => shadows.removeShadowCaster(mesh));
    proxy.setEnabled(false);
    loaded.shadowCasters().forEach(mesh => { shadows.addShadowCaster(mesh); lampShadows.addShadowCaster(mesh); });
    // Non-emissive meshes join the glow pass only to hide halos behind the body.
    presentation.includeInGlow(loaded.meshes);
    avatar = loaded;
    loaded.setEnabled(!visualShot);
    loaded.update({ ...subject(), anchor: null }, 0, reducedMotion, true);
    canvas.dataset.heroModel = 'person';
  }).catch(error => {
    console.error('The realistic hero model did not load; the suited proxy stays in use.', error);
    canvas.dataset.heroModel = 'proxy';
  });
  const getNavigationSnapshot = (): NavigationSnapshot => {
    const value = follow.snapshot();
    return {
      enabled: navigationEnabled, state: copyExplorationState(exploration), target: currentTarget(),
      cameraYaw: value.yaw, cameraPosition: value.position, focusPosition: value.focus, cameraClipped: value.clipped, moving,
      hero: { x: hero.x, y: hero.y, z: hero.z, vx: hero.vx, vy: hero.vy, vz: hero.vz, mode: hero.mode, groundId: hero.groundId,
        tetherId: hero.tetherId, hopAvailable: hero.hopAvailable, speed: Math.hypot(hero.vx, hero.vy, hero.vz) },
      status: currentStatus(), cutaway: block.cutaway,
    };
  };
  const pointerDown = (event: PointerEvent) => {
    if (!(navigationEnabled || walking) || visualShot || paused || event.button !== 0) return;
    drag = { id: event.pointerId, x: event.clientX, y: event.clientY };
    canvas.setPointerCapture(event.pointerId);
    canvas.focus({ preventScroll: true });
  };
  const pointerMove = (event: PointerEvent) => {
    if (!drag || drag.id !== event.pointerId || !(navigationEnabled || walking) || visualShot || paused) return;
    follow.rotate((event.clientX - drag.x) * 0.007, (event.clientY - drag.y) * 0.005);
    drag.x = event.clientX;
    drag.y = event.clientY;
  };
  const pointerUp = (event: PointerEvent) => {
    if (drag?.id !== event.pointerId) return;
    drag = undefined;
    if (canvas.hasPointerCapture(event.pointerId)) canvas.releasePointerCapture(event.pointerId);
  };
  const cancelDrag = () => {
    const id = drag?.id;
    drag = undefined;
    if (id !== undefined && canvas.hasPointerCapture(id)) canvas.releasePointerCapture(id);
  };
  canvas.addEventListener('pointerdown', pointerDown);
  canvas.addEventListener('pointermove', pointerMove);
  canvas.addEventListener('pointerup', pointerUp);
  canvas.addEventListener('pointercancel', pointerUp);
  canvas.addEventListener('lostpointercapture', pointerUp);
  function startWalk(leg: WalkLeg) {
    if (leg === 'signal') {
      // Taking control early cuts straight to a settled pod. Never make
      // the player wait for the camera or put a moving prop in their path.
      if (phaseTime < HANDOFF) {
        settleImpact();
        launchActive = false;
      }
      camera.upperBetaLimit = 1.45;
    }
    walking = leg;
    camera.detachControl();
    scene.activeCamera = follow.camera;
    follow.setApproach(true);
    placeHero(startOfLeg(leg));
    avatar.setEnabled(true);
  }
  function stopWalk() {
    if (walking) follow.setApproach(false);
    walking = null;
    moving = false;
    navigationInput = { forward: 0, right: 0, jump: false, power: false };
    cancelDrag();
  }
  function updateWalk(leg: WalkLeg, dt: number) {
    const oldX = hero.x, oldZ = hero.z;
    accumulator += dt;
    while (accumulator >= TRAVERSAL_STEP) {
      previousHero = hero;
      hero = stepContactWalk(hero, follow.yaw, navigationInput.forward, navigationInput.right);
      accumulator -= TRAVERSAL_STEP;
      if (reachedLandmark(leg, hero)) {
        // Emit only once. The state machine owns this transition, not the camera.
        stopWalk();
        onArrival?.(leg);
        return;
      }
    }
    moving = Math.hypot(hero.vx, hero.vz) > .05;
    const frame = subject();
    block.setCutaway(false);
    follow.update(frame, dt, reducedMotion);
    avatar.setEnabled(!follow.insideAvatar);
    avatar.update({ ...frame, beat: actingBeat(), anchor: null, focus: leg === 'signal'
      ? { x: 3.5, y: 1.1, z: 0 } : { x: -4, y: 1.51, z: 1.2 } }, dt, reducedMotion);
    contact.step(dt, Math.hypot(hero.x - oldX, hero.z - oldZ), heroIndoors() || (hero.x >= PATIO.minX && hero.x < PATIO.maxX && hero.z > PATIO.minZ && hero.z < PATIO.maxZ));
    aimShadows(frame.x, frame.z);
  }
  scene.onBeforeRenderObservable.add(() => {
    const delta = Math.min(engine.getDeltaTime(), MAX_FRAME_SECONDS * 1000);
    const dt = delta / 1000;
    elapsed += dt;
    const still = reducedMotion || visualShot !== null;
    if (!visualShot && !navigationEnabled) {
      phaseTime += dt;
      if (state.phase === 'signal' && !walking) {
        const playFilm = launchActive && !still;
        if (!playFilm || phaseTime >= TOUCHDOWN) settleImpact();
        if (playFilm && phaseTime < HANDOFF) frameLaunch(phaseTime);
        else startWalk('signal');
      }
    }
    if (walking && !visualShot) {
      updateWalk(walking, dt);
    } else if (navigationEnabled && !visualShot) {
      accumulator += dt;
      let events = 0;
      const before = exploration;
      const wasMoving = moving;
      while (accumulator >= TRAVERSAL_STEP) {
        const yaw = follow.yaw;
        const { forward, right } = navigationInput;
        previousHero = hero;
        // Deliver a latched press as a real edge: let go for one step if still held, then press.
        let jump = navigationInput.jump;
        if (pendingJump) {
          if (hero.jumpHeld) jump = false;
          else { jump = true; pendingJump = false; }
        }
        hero = stepHero(HOME_BLOCK, hero, {
          moveX: Math.sin(yaw) * forward + Math.cos(yaw) * right,
          moveZ: Math.cos(yaw) * forward - Math.sin(yaw) * right,
          jump, power: navigationInput.power,
        });
        events |= hero.events;
        exploration = collectSparks(exploration, hero);
        accumulator -= TRAVERSAL_STEP;
      }
      const pose = savablePose(hero);
      if (pose && (pose.x !== exploration.player.x || pose.z !== exploration.player.z || pose.yaw !== exploration.player.yaw)) exploration = { ...exploration, player: pose };
      moving = Math.hypot(hero.vx, hero.vz) > 0.05 || hero.mode !== 'ground';
      if (exploration.collected.length !== before.collected.length) {
        audio.chime(sparkCount(exploration) === SPARK_IDS.length);
        person?.celebrate();
      }
      // Offer a tether target while airborne, or on the ground while sprinting on suit power.
      const aiming = hero.mode === 'air' || (hero.mode === 'ground' && navigationInput.power && Math.hypot(hero.vx, hero.vz) > 3);
      if (aiming) {
        const dir = travelDirection(hero, hero.vx, hero.vz);
        const probe = hero.mode === 'ground' ? { ...hero, y: hero.y + 1.2 } : hero;
        candidateId = selectAnchor(HOME_BLOCK, probe, dir.x, dir.z, hero.lastAnchorAge < TUNING.tetherForget ? hero.lastAnchorId : '')?.id ?? null;
      } else candidateId = null;
      // Hysteresis at the doorway keeps the roof from flickering on the threshold.
      block.setCutaway(heroIndoors() && (block.cutaway ? hero.x < -0.3 : hero.x < -0.8));
      effects.setAnchorVisible('roof-mast', !block.cutaway);
      const view = subject(events);
      const anchor = hero.tetherId ? HOME_BLOCK.anchors.find(candidate => candidate.id === hero.tetherId) ?? null : null;
      avatar.update({ ...view, anchor }, dt, reducedMotion);
      follow.update(view, dt, reducedMotion);
      avatar.setEnabled(!follow.insideAvatar);
      effects.update({ ...view, anchor, hand: avatar.handPosition(), candidateId,
        floor: supportAt(HOME_BLOCK, view.x, view.z, view.y + 0.05, 0).height, collected: exploration.collected }, dt, reducedMotion);
      audio.update(hero, events, dt);
      if (events & HERO_EVENT.bounce) block.pulseTrampoline();
      aimShadows(view.x, view.z);
      refreshNavigationProps();
      const status = currentStatus();
      const signature = `${status.mode}|${status.candidate}|${status.sparks}`;
      const targetId = currentTarget()?.id ?? null;
      if (exploration !== before || wasMoving !== moving || signature !== lastStatus || targetId !== lastTargetId) {
        lastStatus = signature; lastTargetId = targetId;
        emitNavigation();
      }
      practiceRoot.rotation.y = reducedMotion ? 0 : elapsed * 0.7;
      practiceCore.position.y = reducedMotion ? 1.02 : 1.02 + Math.sin(elapsed * 2) * 0.06;
    } else {
      avatar.setEnabled(!visualShot);
      if (!visualShot) {
        const homeView = state.phase === 'living-room' || state.phase === 'signal' || state.phase === 'map';
        const focus = homeView ? { x: -4, y: 1.51, z: 1.2 } : { x: 3.5, y: state.flags.coreAwake ? 2.72 : 1.35, z: 0 };
        const interaction = still ? 0 : Math.sin(Math.PI * Math.min(1, (elapsed - reachTime) / .94));
        avatar.update({ ...subject(), beat: actingBeat(), anchor: null, focus, interaction: reachTime ? interaction : 0 }, dt, reducedMotion);
      }
      // Story and review cameras look into the living room through the section cut.
      const position = camera.position;
      const inside = position.x > home.minX - 1.5 && position.x < home.maxX + 1.5 && position.z > home.minZ - 1.5 && position.z < home.maxZ + 1.5 && position.y < home.ridge + 1;
      block.setCutaway(!isHouseView(visualShot) && (camera.target.x < -0.5 || inside));
      aimShadows(camera.target.x, camera.target.z);
    }
    companion?.update(state.phase, walking, hero, dt, reducedMotion, navigationEnabled || !!visualShot, actingBeat());
    block.update(dt, elapsed, still);
    ring.rotation.y = still ? 0 : elapsed * 0.35;
    const arrival = !navigationEnabled && !visualShot && state.phase === 'signal';
    const tour = isHouseView(visualShot);
    block.setTourExterior(visualShot);
    const film = arrival && launchActive && !still && phaseTime < TOUCHDOWN+1.16 ? launchShot(phaseTime) : null;
    const shot = film && !walking ? film.shot : '';
    if (canvas.dataset.launch !== shot) canvas.dataset.launch = shot;
    const onMonitor = film && phaseTime < BREAKUP;
    block.setLaunchTime(onMonitor ? phaseTime : null);
    const falling = shot === 'descent';
    showPod(!tour && (navigationEnabled || !!visualShot || (state.phase !== 'living-room' && (!impactPending || (falling && !!podAsset)))));
    if (podAsset) {
      if (film) podAsset.root.position.set(film.x,film.y,film.z);
      else podAsset.root.position.set(3.5,.01,0);
    }
    const grounded = podVisible && !falling;
    for (const mark of landingMarks) if (mark.isEnabled() !== grounded) mark.setEnabled(grounded);
    shade(hero, companion?.snapshot(), !navigationEnabled && !visualShot, grounded);
    mist(film?.age ?? null);
    const afterglow = film?.glow ?? 0;
    glow.position.set(film ? film.x-.32 : 3.18,film ? film.y+1.42 : 1.43,film ? film.z-.68 : -.68);
    glow.intensity = podVisible ? 8 + afterglow * 46 + (still ? 0 : Math.sin(elapsed * 2) * .35) : 0;
    warm.intensity = 9.6 - 6 * afterglow;
    const launchLight = onMonitor ? smooth(phaseTime/.32) : 0;
    screenLight.diffuse.set(.19+.81*launchLight,.59,.99-.81*launchLight);
    screenLight.intensity = arrival ? 1.62 + launchLight*.85 + afterglow * 1.25 : 1.18;
    block.setMapActive(!tour && !navigationEnabled && state.flags.mapRevealed);
    block.setSignalActive(!tour && !onMonitor && (navigationEnabled ? elapsed < computerSignalUntil : state.phase === 'signal' || state.phase === 'archive'));
    const nearPod = Math.hypot(hero.x - 3.5, hero.z) < 2.6;
    contact.update(heroIndoors(), nearPod && !visualShot);
    markers.forEach((marker, index) => {
      marker.isVisible = !tour && !navigationEnabled && state.phase === 'scan';
      marker.scaling.setAll(index === selected ? 1.7 + (still ? 0 : Math.sin(elapsed * 3) * 0.1) : 1);
    });
    projection.update(dt, !tour && (navigationEnabled ? navigationPodOpen : state.flags.coreAwake),
      !tour && !navigationEnabled && state.flags.archiveCardSymbol, still, selected);
    frames++;
    frameTimes.push(engine.getDeltaTime());
    if (frameTimes.length > 120) frameTimes.shift();
  });
  scene.onAfterRenderObservable.add(() => {
    const ready = !!podAsset && presentation.snapshot().environment !== 'loading' && scene.isReady();
    visualReadyFrames = ready ? visualReadyFrames + 1 : 0;
    canvas.dataset.visualReady = String(visualReadyFrames >= 3);
  });
  scene.onAfterRenderObservable.addOnce(() => { rendered = true; canvas.dataset.rendered = 'true'; });
  let alternate: ((dt: number) => void) | null = null;
  engine.runRenderLoop(() => {
    if (paused) return;
    if (alternate) alternate(Math.min(.08, engine.getDeltaTime() / 1000));
    else scene.render();
  });
  // The static shots use a vertical FOV. Widen the lens on a tall screen so
  // both people and the object they are looking at stay within the frame.
  function frameStory() {
    if (isHouseView(visualShot)) {
      const ratio = canvas.clientWidth / Math.max(1,canvas.clientHeight);
      camera.fov = 2 * Math.atan(Math.tan(HOUSE_VIEWS[visualShot].fov/2)*Math.min(1.72, Math.max(1,1.25/ratio)));
      return;
    }
    if (navigationEnabled || visualShot) return;
    const atHome = ['living-room', 'signal', 'map'].includes(state.phase);
    const aspect = canvas.clientWidth / Math.max(1, canvas.clientHeight);
    const widen = Math.max(1, Math.min(2.36, 1.14 / Math.max(aspect, .4)));
    camera.fov = 2 * Math.atan(Math.tan((atHome ? .98 : .88) / 2) * widen);
  }
  const resize = () => { quality.resize(); engine.resize(); frameStory(); performanceMonitor.reset(); };
  window.addEventListener('resize', resize);
  return {
    engine,
    drawBackdrop() { scene.render(); },
    setRenderer(next: typeof alternate) { alternate = next; if(next) camera.detachControl(); else if (!navigationEnabled && !walking && !visualShot) camera.attachControl(canvas,true); },
    onStoryArrival(listener: (leg: WalkLeg) => void) { onArrival = listener; },
    setStoryState(value: GameState, target = 0, fromAction = false) {
      const changed = !storyInitialized || value.phase !== state.phase;
      state = value;
      selected = target;
      if (!changed || navigationEnabled) return;
      storyInitialized = true;
      clearVisualShot();
      stopWalk();
      phaseTime = 0;
      if (fromAction) settleImpact();
      launchActive = fromAction && state.phase === 'signal' && !reducedMotion;
      impactPending = fromAction && state.phase === 'signal';
      camera.upperBetaLimit=1.45;
      reachTime = fromAction && ['signal', 'suits', 'archive', 'map'].includes(state.phase) ? elapsed : 0;
      if (fromAction) {
        if (state.phase === 'signal') contact.cue('signal');
        else if (state.phase === 'suits') contact.cue('open');
        else if (state.phase === 'archive' || state.phase === 'map') contact.cue('scan');
      }
      const atHome = ['living-room', 'signal', 'map'].includes(state.phase);
      const reveal = ['scan', 'archive', 'suits'].includes(state.phase);
      avatar.setEnabled(true);
      placeHero(atHome ? desk : atPod);
      scene.activeCamera = camera;
      camera.attachControl(canvas, true);
      if (launchActive) camera.detachControl();
      cameraPan.setAll(0);
      camera.inertialAlphaOffset = camera.inertialBetaOffset = camera.inertialRadiusOffset = 0;
      cameraAnchor = atHome ? new Vector3(-3.59, 1.17, .39) : new Vector3(3.12, reveal ? 1.83 : 1.13, 0);
      camera.setTarget(cameraAnchor);
      frameStory();
      camera.radius = atHome ? 3.27 : reveal ? 5.3 : 4.3;
      camera.alpha = atHome ? -2.67 : -1.87;
      camera.beta = atHome ? 1.40 : reveal ? 1.47 : 1.33;
      podAsset?.setOpen(reveal || state.phase === 'map', fromAction && state.phase === 'suits' && !reducedMotion);
    },
    setNavigationEnabled(value: boolean) {
      clearVisualShot();
      stopWalk();
      storyInitialized = false;
      impactPending = false;
      launchActive = false;
      navigationEnabled = value;
      block.setPractice(value);
      navigationInput = { forward: 0, right: 0, jump: false, power: false };
      moving = false;
      cancelDrag();
      avatar.setEnabled(value);
      effects.setEnabled(value);
      audio.setEnabled(value && soundEnabled);
      if (value) {
        camera.detachControl();
        scene.activeCamera = follow.camera;
        placeHero(exploration.player);
      } else {
        scene.activeCamera = camera;
        camera.attachControl(canvas, true);
      }
      podAsset?.setOpen(value ? navigationPodOpen : !['living-room', 'signal', 'backyard'].includes(state.phase));
      refreshNavigationProps();
      emitNavigation();
    },
    setExplorationState(value: ExplorationState) {
      exploration = copyExplorationState(value);
      navigationInput = { forward: 0, right: 0, jump: false, power: false };
      moving = false;
      placeHero(exploration.player);
      refreshNavigationProps();
      emitNavigation();
    },
    setNavigationInput(value: NavigationInput) {
      if (!navigationEnabled && !walking && !paused && !visualShot && isWalkLeg(state.phase) &&
        Math.hypot(value.forward, value.right) > .05) startWalk(state.phase);
      navigationInput = (navigationEnabled || !!walking) && !visualShot && !paused
        ? { forward: value.forward, right: value.right, jump: value.jump === true, power: value.power === true }
        : { forward: 0, right: 0, jump: false, power: false };
    },
    /** Latch one jump press so a quick tap or a slow frame can never swallow it. */
    pressNavigationJump() { if (navigationEnabled && !visualShot && !paused) pendingJump = true; },
    rotateNavigationCamera(deltaYaw: number, deltaPitch = 0) { if ((navigationEnabled || walking) && !visualShot && !paused) follow.rotate(deltaYaw, deltaPitch); },
    recenterNavigationCamera() { if (navigationEnabled || walking) follow.recenter(hero); },
    /** The interaction a context key would perform now, or null when the key should jump instead. */
    navigationTarget: currentTarget,
    interactNavigation() {
      const target = currentTarget();
      const result = interact(exploration, navigationEnabled && !visualShot && !paused ? target?.id ?? '' : '');
      exploration = result.state;
      if (result.status === 'success' && target?.id === 'pod') { if (!navigationPodOpen) contact.cue('open'); navigationPodOpen = true; podAsset?.setOpen(true, !reducedMotion); }
      if (result.status === 'success' && target?.id === 'computer') { computerSignalUntil = elapsed + 4; contact.cue('signal'); }
      refreshNavigationProps();
      emitNavigation();
      return { ...result, state: copyExplorationState(result.state) };
    },
    onNavigationUpdate(listener: NavigationListener) {
      navigationListener = listener;
      emitNavigation();
      return () => { if (navigationListener === listener) navigationListener = undefined; };
    },
    getNavigationSnapshot,
    /** Development review only: stand the hero somewhere to inspect the art. Never used by play or saves. */
    reviewPose(pose: { x: number; z: number; yaw: number; y?: number }, cameraYaw?: number, cameraPitch = 0) {
      if (!navigationEnabled) return;
      placeHero(pose);
      if (cameraYaw !== undefined) { follow.rotate(cameraYaw - follow.yaw, cameraPitch); follow.update(subject(), 0, reducedMotion, true); }
    },
    setSoundEnabled(value: boolean) { soundEnabled = value; audio.setEnabled(value && navigationEnabled); contact.setEnabled(value); },
    setVisualQuality(value: VisualQuality) {
      if (!isVisualQuality(value)) return;
      const profile = quality.setQuality(value);
      presentation.setQuality(profile);
      shadows.mapSize = profile.shadowMapSize;
      lampShadows.mapSize = Math.min(1024, profile.shadowMapSize);
      shadows.filteringQuality = value === 'low' || value === 'balanced' ? ShadowGenerator.QUALITY_LOW : ShadowGenerator.QUALITY_MEDIUM;
      visualReadyFrames = 0;
      canvas.dataset.visualReady = 'false';
      performanceMonitor.reset();
    },
    setVisualShot(value: VisualShot | null) {
      if (value === null) { clearVisualShot(); return; }
      if (navigationEnabled) return;
      if (!Object.hasOwn(VISUAL_SHOTS, value)) return;
      if (!visualShot) savedStoryCamera = { alpha: camera.alpha, beta: camera.beta, radius: camera.radius, target: camera.target.clone() };
      visualShot = value;
      navigationInput = { forward: 0, right: 0, jump: false, power: false };
      moving = false;
      cancelDrag();
      const shot = VISUAL_SHOTS[value];
      scene.activeCamera = camera;
      camera.upperBetaLimit = isHouseView(value) ? 1.73 : 1.45;
      camera.setTarget(shot.target.clone());
      camera.alpha = shot.alpha;
      camera.beta = shot.beta;
      camera.radius = shot.radius;
      camera.inertialAlphaOffset = camera.inertialBetaOffset = camera.inertialRadiusOffset = 0;
      if (isHouseView(value)) {
        camera.detachControl();
        frameStory();
      } else camera.attachControl(canvas, true);
      visualReadyFrames = 0;
      canvas.dataset.visualReady = 'false';
      performanceMonitor.reset();
    },
    resetPerformanceSample() { performanceMonitor.reset(); },
    setReducedMotion(value: boolean) { reducedMotion = value; },
    setPaused(value: boolean) {
      paused = value;
      performanceMonitor.setPaused(value);
      audio.setPaused(value); contact.setPaused(value);
      if (value) {
        navigationInput = { forward: 0, right: 0, jump: false, power: false };
        pendingJump = false;
        cancelDrag();
        // Returning must not continue a run the player is no longer holding.
        hero = settleHero(hero); previousHero = hero; accumulator = 0;
        moving = hero.mode !== 'ground';
      }
    },
    point(key: string) {
      if (paused) return;
      if (key === 'ArrowLeft') camera.alpha -= 0.12;
      if (key === 'ArrowRight') camera.alpha += 0.12;
      if (key === 'ArrowUp') camera.beta = Math.max(0.35, camera.beta - 0.08);
      if (key === 'ArrowDown') camera.beta = Math.min(1.45, camera.beta + 0.08);
    },
    controlCamera(input: CameraInput, deltaSeconds: number) {
      if (paused || walking || navigationEnabled || visualShot || !Number.isFinite(deltaSeconds) || deltaSeconds <= 0) return;
      const dt = Math.min(deltaSeconds, 0.05);
      camera.alpha += input.lookX * 1.8 * dt;
      camera.beta = Math.max(0.35, Math.min(1.45, camera.beta + input.lookY * 1.25 * dt));
      camera.radius = Math.max(1.6, Math.min(20, camera.radius - input.zoom * 5 * dt));
      if (input.panX || input.panY) {
        const rightAngle = camera.alpha + Math.PI / 2, speed = 3 * dt;
        cameraPan.x += (Math.cos(rightAngle) * input.panX + Math.cos(camera.alpha) * input.panY) * speed;
        cameraPan.z += (Math.sin(rightAngle) * input.panX + Math.sin(camera.alpha) * input.panY) * speed;
        const distance = cameraPan.length();
        if (distance > 2.5) cameraPan.scaleInPlace(2.5 / distance);
        camera.target.copyFrom(cameraAnchor.add(cameraPan));
      }
    },
    snapshot: () => ({
      rendered, scene: 'first-contact', phase: state.phase, frames, paused, reducedMotion,
      pod: podAsset?.metrics ?? { loaded: false, error: assetError },
      meanFrameMs: frameTimes.length ? frameTimes.reduce((a, b) => a + b, 0) / frameTimes.length : 0,
      meshes: scene.meshes.length, activeMeshes: scene.getActiveMeshes().length,
      triangles: scene.meshes.reduce((total, mesh) => total + mesh.getTotalIndices(), 0) / 3,
      renderer: `WebGL ${engine.webGLVersion}`,
      visual: { ...presentation.snapshot(), ...quality.snapshot(), shot: visualShot, ready: visualReadyFrames >= 3,
        camera: { alpha: camera.alpha, beta: camera.beta, radius: camera.radius, target: camera.target.asArray() } },
      performance: performanceMonitor.snapshot(quality.profile.targetFrameMs),
      walking, launch: canvas.dataset.launch, navigation: getNavigationSnapshot(),
      world: { ...block.counts(), companion: companion?.snapshot(), contactAudio: contact.snapshot(), effects: effects.snapshot(), audio: audio.snapshot(), avatar: avatar.snapshot() },
      camera: { alpha: camera.alpha, beta: camera.beta, radius: camera.radius,
        target: { x: camera.target.x, y: camera.target.y, z: camera.target.z } },
    }),
    dispose() {
      window.removeEventListener('resize', resize);
      canvas.removeEventListener('pointerdown', pointerDown);
      canvas.removeEventListener('pointermove', pointerMove);
      canvas.removeEventListener('pointerup', pointerUp);
      canvas.removeEventListener('pointercancel', pointerUp);
      canvas.removeEventListener('lostpointercapture', pointerUp);
      navigationListener = undefined;
      companion?.dispose();
      contact.dispose(); audio.dispose(); effects.dispose(); block.dispose();
      performanceMonitor.dispose(); presentation.dispose();
      podAsset?.dispose(); scene.dispose(); engine.dispose();
    },
  };
}
