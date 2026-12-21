import { FreeCamera } from '@babylonjs/core/Cameras/freeCamera';
import type { Engine } from '@babylonjs/core/Engines/engine';
import { Layer } from '@babylonjs/core/Layers/layer';
import { DirectionalLight } from '@babylonjs/core/Lights/directionalLight';
import { HemisphericLight } from '@babylonjs/core/Lights/hemisphericLight';
import { RawTexture } from '@babylonjs/core/Materials/Textures/rawTexture';
import { Color3, Color4, Vector3 } from '@babylonjs/core/Maths/math';
import { Scene } from '@babylonjs/core/scene';
import type { MissionStage } from '../space-blocks';
import { createClassroom } from './classroom';
import { createForge } from './forge';
import { createSisters, type Pose } from './sisters';
import { createYard } from './yard';

const POP_DURATION = .78;

function set(engine: Engine, name: string) {
  const scene = new Scene(engine);
  scene.clearColor = new Color4(.647,.868,.991,1);
  scene.imageProcessingConfiguration.toneMappingEnabled = false;
  const camera = new FreeCamera(name, new Vector3(0,1.7,-5.6), scene);
  camera.minZ = .055;
  camera.maxZ = 80;
  scene.activeCamera = camera;

  const bounce = new HemisphericLight(name+'.ambient', Vector3.Up(), scene);
  bounce.diffuse = Color3.FromHexString('#fffbf3');
  bounce.groundColor = Color3.FromHexString('#baaaa0');
  bounce.intensity = .87;
  const key = new DirectionalLight(name+'.sun', new Vector3(.87,-1,.47).normalize(), scene);
  key.diffuse = Color3.FromHexString('#ffefd8');
  key.intensity = .79;

  const target = Vector3.Zero();
  function compose(y: number, z: number, lookY: number, lookZ: number, fov: number) {
    camera.position.set(0,y,z);
    camera.setTarget(target.set(0,lookY,lookZ));
    const aspect = Math.max(.55, engine.getAspectRatio(camera));
    camera.fov = 2*Math.atan(Math.tan(.5*fov)*Math.max(1,1.46/aspect));
  }
  return {scene,compose};
}

function schoolSet(engine: Engine) {
  const base = set(engine,'classroom');
  return {...base, room:createClassroom(base.scene), sisters:createSisters(base.scene)};
}

function yardSet(engine: Engine) {
  const base = set(engine,'yard');
  return {...base, yard:createYard(base.scene), sisters:createSisters(base.scene)};
}

function forgeSet(engine: Engine) {
  const base = set(engine,'assembly');
  // Keep the patio or playground colour buffer intact. Depth belongs to
  // this camera so distant background furniture cannot hide a Builder Bug.
  base.scene.autoClear = false;
  base.scene.autoClearDepthAndStencil = true;
  const shade = new Layer('assembly.shade',null,base.scene,true,new Color4(.028,.06,.14,.53));
  // Layer's fragment shader samples textureSampler even for a solid colour.
  shade.texture = RawTexture.CreateRGBATexture(new Uint8Array([255,255,255,255]),1,1,base.scene,false);
  return {...base, shade, forge:createForge(base.scene)};
}

function ease(t: number) {
  const u = Math.min(1, Math.max(0,t));
  return u*u*(3-2*u);
}

/** Pure presentation over a caller-owned mission. The clock is local to a
 * beat and input can advance the story even while the previous shot plays. */
export function createStage(engine: Engine) {
  let school: ReturnType<typeof schoolSet> | undefined;
  let playground: ReturnType<typeof yardSet> | undefined;
  let reunion: ReturnType<typeof forgeSet> | undefined;
  let current: MissionStage | undefined;
  let age = 0;
  let pop = false;

  function draw(stage: MissionStage, placed: number, active: 'luna'|'lyla', dt: number,
    still: boolean, fromSave: boolean, patio: () => void) {
    if (current !== stage) {
      pop = current==='cubby' && stage==='ramp' && !still && !fromSave;
      current = stage;
      age = 0;
    } else age += dt;
    if (still) pop = false;
    const opening = pop && age < POP_DURATION;
    if (stage==='arrive' || stage==='sort' || stage==='cubby' || opening) {
      const {room,sisters,scene,compose} = school ??= schoolSet(engine);
      const push = opening ? 1 : stage==='cubby' ? (still || fromSave ? 1 : ease(age/.81)) : 0;
      compose(1.7-.24*push,-5.6+3.6*push,1.32-.29*push,2.30*push,.82-.14*push);
      const poses:[Pose,Pose] = [
        {x:-1+.038*push, y:0, z:-.55+1.42*push, yaw:1.036-.36*push},
        {x:1.15-.067*push, y:0, z:-.55+1.11*push, yaw:-1.124+.57*push},
      ];
      room.update(stage,age,dt,still,placed);
      sisters.update(stage,age,dt,still,poses,active);
      scene.render();
      return;
    }

    if (stage==='install' || stage==='complete') patio();
    else {
      const {scene,compose,sisters,yard} = playground ??= yardSet(engine);
      compose(1.95,-7.2,1.45,0,.82);
      const t = age - (pop ? POP_DURATION : 0);
      yard.update(stage,t,dt,still,placed);
      sisters.update(stage,t,dt,still,yard.poses(stage,t,still),active);
      scene.render();
      if (stage!=='carry') return;
    }

    const {scene,compose,forge,shade} = reunion ??= forgeSet(engine);
    compose(1.8,-6.4,1.4,0,.79);
    shade.color.a = stage==='carry' ? .28 : .53;
    forge.update(stage,stage==='complete' && fromSave ? 10+age : age,dt,still,placed);
    scene.render();
  }

  function reset() {
    current = undefined;
    pop = false;
    age = 0;
  }
  function dispose() {
    school?.scene.dispose();
    playground?.scene.dispose();
    reunion?.scene.dispose();
    school = playground = reunion = undefined;
    reset();
  }
  return {draw,reset,dispose};
}
