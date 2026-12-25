import { Engine } from '@babylonjs/core/Engines/engine';
import { Scene } from '@babylonjs/core/scene';
import { Color3, Color4, Vector3 } from '@babylonjs/core/Maths/math';
import { Matrix } from '@babylonjs/core/Maths/math.vector';
import { HemisphericLight } from '@babylonjs/core/Lights/hemisphericLight';
import { DirectionalLight } from '@babylonjs/core/Lights/directionalLight';
import { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator';
import '@babylonjs/core/Lights/Shadows/shadowGeneratorSceneComponent';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { BackgroundMaterial } from '@babylonjs/core/Materials/Background/backgroundMaterial';
import { Texture } from '@babylonjs/core/Materials/Textures/texture';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { CubeTexture } from '@babylonjs/core/Materials/Textures/cubeTexture';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { LoadAssetContainerAsync } from '@babylonjs/core/Loading/sceneLoader';
import '@babylonjs/loaders/glTF/2.0/glTFLoader';
import '@babylonjs/loaders/glTF/glTFFileLoader';
import { createThirdPersonCamera } from '../third-person-camera';
import { createHeroEffects } from '../hero/hero-effects';
import { glowMaterial, softDotTexture } from '../world/kit';
import type { TraversalWorld } from '../traversal/world';
import { supportAt } from '../traversal/world';
import { buildCity } from './city';
import { buildStreet } from './street';
import { buildLandmarks } from './landmarks';
import { createSuit } from './suit';
import { GATES, guide } from './run';
import type { Run } from './run';

// The standalone build embeds the same files that Vite normally serves from public/.
function embedded(id: string) {
  const data = document.getElementById(id)?.textContent;
  if (!data) return undefined;
  const binary = atob(data);
  const bytes = new Uint8Array(binary.length);
  for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
  return bytes;
}

async function dragonFlight(scene: Scene, shadows: ShadowGenerator) {
  const model = embedded('flight-glb') ?? import.meta.env.BASE_URL + 'assets/dogfight/models/dragon-flight-v003.glb';
  const asset = await LoadAssetContainerAsync(model, scene, { pluginExtension: '.glb' });
  asset.addAllToScene();
  const ship = new TransformNode('relay.dragon', scene);
  for (const node of asset.rootNodes) node.parent = ship;
  // The imported muzzle points along -Z. Preserve every animated pivot and bone,
  // batching only rigid siblings of identical material in their shared local space.
  const groups = new Map<string, Mesh[]>();
  const renderable: Mesh[] = [];
  for (const mesh of asset.meshes) {
    if (!(mesh instanceof Mesh) || !mesh.getTotalVertices()) continue;
    if (mesh.skeleton || mesh.morphTargetManager || mesh.getChildren().length || !mesh.parent) {
      renderable.push(mesh);
      continue;
    }
    const key = mesh.parent.uniqueId + '/' + mesh.material?.uniqueId;
    const group = groups.get(key) ?? [];
    group.push(mesh);
    groups.set(key, group);
  }
  for (const group of groups.values()) {
    const parent = group[0].parent;
    if (group.length === 1) { renderable.push(group[0]); continue; }
    for (const mesh of group) mesh.parent = null;
    const batch = Mesh.MergeMeshes(group, true, true);
    if (batch) { batch.parent = parent; renderable.push(batch); }
    else for (const mesh of group) { mesh.parent = parent; renderable.push(mesh); }
  }
  // A 5.5 m wingspan leaves space for banking between the bridge supports.
  ship.scaling.setAll(.52);
  const glide = asset.animationGroups.find(group => group.name === 'Flight');
  for (const group of asset.animationGroups) group.stop();
  let launched = false;
  const body = asset.rootNodes[0] as TransformNode;
  const exhaust = glowMaterial(scene, 'relay.exhaust', '#70edff', 1.5);
  const jets = [-1, 1].map(side => {
    const plume = MeshBuilder.CreateCylinder('relay.jet', { diameterTop: 0.02, diameterBottom: 0.21, height: 1.8, tessellation: 10 }, scene);
    plume.parent = ship;
    plume.rotation.x = Math.PI / 2;
    plume.material = exhaust;
    plume.position.set(0.62 * side, 0.2, 2.1);
    return plume;
  });
  for (const mesh of renderable) {
    mesh.receiveShadows = true;
    if (mesh.getTotalVertices()) shadows.addShadowCaster(mesh, false);
  }
  ship.setEnabled(false);
  const lit = glowMaterial(scene, 'relay.gate', '#60ffff', 1.3);
  const gold = glowMaterial(scene, 'relay.gate.active', '#ffac27', 1.3);
  const gates = GATES.map(({x, y, z}) => {
    const gate = MeshBuilder.CreateTorus('relay.gate', { diameter: 5.6, thickness: 0.13, tessellation: 64 }, scene);
    gate.position.set(x, y, z);
    gate.rotation.x = Math.PI / 2;
    gate.setEnabled(false);
    return gate;
  });
  return (run: Run, seconds: number, reduced: boolean) => {
    const flying = run.phase === 'flight' || run.phase === 'finish';
    if (flying !== launched) {
      ship.setEnabled(flying);
      launched = flying;
      if (flying) glide?.start(true);
      else glide?.stop();
    }
    for (const [index, gate] of gates.entries()) {
      gate.setEnabled(flying && index >= run.flight.passed);
      gate.material = index === run.flight.passed ? gold : lit;
    }
    if (!flying) return;
    const flight = run.flight;
    ship.position.set(flight.x, flight.y, flight.z);
    const resting = run.phase === 'finish';
    if (glide) glide.speedRatio = resting ? .5 : flight.speed * .12;
    ship.rotation.set(resting ? 0 : flight.vy * 0.045, resting ? 0 : -flight.vx * 0.028, resting ? 0 : -flight.vx * 0.052);
    body.position.y = reduced ? 0 : 0.08 * Math.sin(seconds * 2.7);
    for (const jet of jets) {
      jet.scaling.y = flight.speed * 0.105 + (reduced ? 0 : 0.08 * Math.sin(seconds * 30));
      jet.position.z = 1.25 + 0.9 * jet.scaling.y;
    }
  };
}

export async function createView(canvas: HTMLCanvasElement, world: TraversalWorld) {
  const engine = new Engine(canvas, true, { stencil: true, preserveDrawingBuffer: false }, false);
  const scene = new Scene(engine);
  const follow = createThirdPersonCamera(scene, world, { distance: 4.25, pitch: 0.14, autoTurn: false });
  const camera = scene.activeCamera = follow.camera;
  scene.clearColor = new Color4(.61, .82, .97, 1);
  scene.fogColor = new Color3(.69, .82, .89);
  scene.fogMode = Scene.FOGMODE_EXP2;
  scene.fogDensity = .0068;
  scene.skipPointerMovePicking = true;
  const skyUrl = import.meta.env.BASE_URL + 'assets/drive/sky/daylight-512.env';
  const skyOptions = { buffer: embedded('daylight-env'), prefiltered: true, createPolynomials: false };
  const env = new CubeTexture(skyUrl, scene, skyOptions);
  scene.environmentTexture = env;
  scene.environmentIntensity = 0.85;
  const sky = MeshBuilder.CreateBox('relay.sky', { size: 600 }, scene);
  sky.infiniteDistance = true;
  sky.applyFog = false;
  const skyLight = new BackgroundMaterial('sky.daylight', scene);
  skyLight.backFaceCulling = false;
  skyLight.disableDepthWrite = true;
  skyLight.enableNoise = true;
  // Share the cached GPU data. The sky and suit need different reflection coordinates.
  const skyMap = new CubeTexture(skyUrl, scene, skyOptions);
  skyMap.coordinatesMode = Texture.SKYBOX_MODE;
  skyLight.reflectionTexture = skyMap;
  skyLight.primaryColor = new Color3(.84,.9,.96);
  sky.material = skyLight;
  const fill = new HemisphericLight('sky', Vector3.Up(), scene);
  fill.diffuse = new Color3(.86, .93, 1);
  fill.groundColor = new Color3(.44, .41, .40);
  fill.intensity = .77;
  const sun = new Vector3(-.48, 1, .4).normalize();
  const key = new DirectionalLight('afternoon', sun.negate(), scene);
  key.diffuse = new Color3(1, .912, .788);
  key.intensity = 1.11;
  key.autoUpdateExtends = false;
  key.orthoLeft = key.orthoBottom = -28;
  key.orthoRight = key.orthoTop = 28;
  key.shadowMinZ = 1;
  key.shadowMaxZ = 150;
  const software = /swiftshader|llvmpipe/i.test(engine.getGlInfo().renderer);
  const shadows = new ShadowGenerator(software ? 512 : 1536, key);
  shadows.usePercentageCloserFiltering = true;
  shadows.filteringQuality = ShadowGenerator.QUALITY_LOW;
  shadows.bias = .00034;
  shadows.normalBias = .036;
  shadows.darkness = .14;

  buildCity(scene);
  const street = buildStreet(scene);
  const landmarks = buildLandmarks(scene);
  const suit = createSuit(scene);
  const fx = createHeroEffects(scene, world);
  fx.setEnabled(true);
  // Soft contact occlusion stays attached to the actual support even on a low shadow tier.
  const contact = MeshBuilder.CreateGround('relay.contact', { width: 1.65, height: 1.24 }, scene);
  const contactMaterial = new StandardMaterial('contact', scene);
  contactMaterial.disableLighting = true;
  contactMaterial.opacityTexture = softDotTexture(scene, 'sole-shadow');
  contact.material = contactMaterial;
  for (const mesh of scene.meshes) if (mesh.metadata?.caster) shadows.addShadowCaster(mesh, false);
  const dragon = await dragonFlight(scene, shadows);
  const resize = () => {
    const area = Math.max(1, canvas.clientWidth * canvas.clientHeight);
    engine.setHardwareScalingLevel(Math.max(1 / Math.min(1.5, devicePixelRatio), Math.sqrt(area / (software ? 435000 : 1800000))));
    engine.resize();
  };
  resize();
  window.addEventListener('resize', resize);
  const marker = document.querySelector<HTMLElement>('#waypoint')!;
  const markerText = marker.querySelector('span')!;
  const identity = Matrix.Identity();
  function waypoint(run: Run) {
    const flying = run.phase === 'flight';
    const subject = flying ? run.flight : run.hero;
    const target = flying ? GATES[run.flight.passed] : guide(run);
    marker.hidden = !target;
    if (!target) return;
    const point = new Vector3(target.x, target.y + (flying ? 3.2 : 1.25), target.z);
    const projected = Vector3.Project(point, identity, scene.getTransformMatrix(), camera.viewport.toGlobal(canvas.clientWidth, canvas.clientHeight));
    const behind = projected.z > 1 || projected.z < 0;
    const distance = Math.hypot(target.x - subject.x, target.z - subject.z);
    marker.hidden = distance < 3.2;
    const x = behind ? canvas.clientWidth / 2 : Math.min(canvas.clientWidth - 48, Math.max(48, projected.x));
    marker.style.left = x + 'px';
    marker.style.top = (behind ? canvas.clientHeight * .77 : Math.max(canvas.clientHeight * .28, Math.min(canvas.clientHeight * .8, projected.y))) + 'px';
    markerText.textContent = (behind ? 'Turn back · ' : '') + Math.ceil(distance) + ' m';
  }
  let previousMode = '';
  function render(run: Run, intro: boolean, seconds: number, events: number, dt: number, reduced: boolean) {
    const { hero, flight } = run;
    const flying = run.phase === 'flight' || run.phase === 'finish';
    const subject = flying ? flight : hero;
    street(seconds, subject);
    landmarks(seconds, run.mask, run.phase !== 'run');
    const floor = supportAt(world, hero.x, hero.z, hero.y, .08).height;
    contact.position.set(hero.x, floor + .035, hero.z);
    contactMaterial.alpha = .82 / (1 + Math.max(0, hero.y - floor));
    suit.update(hero, events, dt);
    const anchor = world.anchors.find(a => a.id === hero.tetherId) ?? null;
    fx.update({ hero, x: hero.x, y: hero.y, z: hero.z, events, hand: suit.hand, anchor, candidateId: null, floor, collected: [] }, dt, reduced);
    dragon(run, seconds, reduced);
    const shadowCenter = Math.round((subject.z + (flying ? -8 : 8)) * 2) / 2;
    key.position.set(sun.x * 80, sun.y * 80, shadowCenter + sun.z * 80);
    if (run.phase === 'summit') {
      camera.position.set(-4.3, 8.2, 73.4);
      camera.setTarget(new Vector3(-.6, 9.4, 82.4));
      camera.fov = 1.08;
    } else if (run.phase === 'finish') {
      const portrait = canvas.clientWidth < canvas.clientHeight;
      camera.position.set(flight.x + 5.2, flight.y + 1.1, flight.z - 5.5);
      // Leave the result panel on the left in landscape, below the ship in portrait.
      camera.setTarget(new Vector3(flight.x - (portrait ? 1.6 : 6.4), flight.y - (portrait ? 3.8 : .35), flight.z + 1.7));
      camera.fov = portrait ? 1.31 : .84;
    } else if (intro) {
      const portrait = canvas.clientWidth < canvas.clientHeight;
      camera.position.set(-1.4, portrait ? 1.04 : 1.38, portrait ? -3.35 : -2.5);
      camera.setTarget(new Vector3(portrait ? 2.65 : 1.65, portrait ? .2 : 1.6, 7.5));
      camera.fov = .95;
    } else if (flying) {
      camera.position.set(flight.x * .83, Math.min(9.15, flight.y + 2.4), flight.z + 8.6);
      camera.setTarget(new Vector3(flight.x * .73, flight.y + .52, flight.z - 10));
      camera.fov = (canvas.clientWidth < canvas.clientHeight ? 1.32 : .98) + (reduced ? 0 : .014 * (flight.speed - 6));
    } else {
      follow.update({ hero, x: hero.x, y: hero.y, z: hero.z, events, cutaway: false }, dt, reduced, previousMode !== 'run');
    }
    previousMode = intro ? 'intro' : run.phase;
    scene.render();
    waypoint(run);
  }
  return {
    engine, render, follow, resize,
    dispose() { window.removeEventListener('resize', resize); fx.dispose(); scene.dispose(); engine.dispose(); },
  };
}
