import { Scene } from '@babylonjs/core/scene';
import type { Engine } from '@babylonjs/core/Engines/engine';
import { Vector3 } from '@babylonjs/core/Maths/math.vector';
import { Color3,Color4 } from '@babylonjs/core/Maths/math.color';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { FreeCamera } from '@babylonjs/core/Cameras/freeCamera';
import { DirectionalLight } from '@babylonjs/core/Lights/directionalLight';
import { HemisphericLight } from '@babylonjs/core/Lights/hemisphericLight';
import { PointLight } from '@babylonjs/core/Lights/pointLight';
import { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator';
import { createFrameGate } from './drive-performance';
import { createGardenBuilding } from './garden-building';
import { createGardenStock } from './garden-stock';
import { createGardenPlants } from './garden-plants';
import { GardenSearch,fragment } from './garden-search';
import type { DriveInput } from './simulation';

function createFragment(scene:Scene){
  const root=new TransformNode('garden.fragment',scene);
  const shell=new StandardMaterial('garden.scales',scene);
  shell.diffuseColor=new Color3(.18,.085,.34);
  shell.emissiveColor=new Color3(.08,.025,.15);
  shell.specularColor=new Color3(.93,.8,1);
  const vein=new StandardMaterial('garden.light',scene);
  vein.emissiveColor=new Color3(.45,1,.92);
  vein.disableLighting=true;
  // A short articulated spine, overlapping scales and a luminous seam.
  for(let i=-2;i<=2;i++){
    const scale=MeshBuilder.CreateSphere('garden.scale',{segments:6,diameter:.23},scene);
    scale.parent=root;scale.material=shell;
    scale.position.set(i*.076,.017*i*i,0);
    scale.scaling.set(.88,1-.1*Math.abs(i),.74);
    scale.rotation.z=i*.23;
    const band=MeshBuilder.CreateTorus('garden.seam',{diameter:.202,thickness:.011,tessellation:24},scene);
    band.parent=scale;band.rotation.z=Math.PI/2;band.position.x=.036;band.material=vein;
    const spike=MeshBuilder.CreateCylinder('garden.spike',{diameterBottom:.09,diameterTop:.002,height:.158,tessellation:7},scene);
    spike.material=i===0?vein:shell;spike.parent=scale;spike.position.set(-.025,.135,0);spike.rotation.z=.46;
  }
  const light=new PointLight('garden.signal',new Vector3(fragment.x-.45,fragment.y+.32,fragment.z-.26),scene);
  light.diffuse=new Color3(.3,1,.91);light.range=2.45;
  return {root,light};
}

function createGardenSound(sound:boolean){
  let ctx:AudioContext|undefined;
  try{if(sound)ctx=new AudioContext()}catch{/* Playable in silent mode. */}
  let last=-1,pace=0;
  // Wind through shade cloth gives way to fans and fluorescent hum.
  const air=ctx?.createGain(),fan=ctx?.createGain();
  if(ctx&&air&&fan){
    const buffer=ctx.createBuffer(1,ctx.sampleRate*3,ctx.sampleRate);
    const samples=buffer.getChannelData(0);
    let seed=5763;
    for(let i=0;i<samples.length;i++){
      seed=Math.imul(1664525,seed)+1013904223|0;
      samples[i]=seed/2147483648;
    }
    const wind=ctx.createBufferSource(),filter=ctx.createBiquadFilter();
    wind.buffer=buffer;wind.loop=true;
    filter.type='lowpass';filter.frequency.value=710;
    air.gain.value=.047;fan.gain.value=.001;
    wind.connect(filter);filter.connect(air);air.connect(ctx.destination);wind.start();
    fan.connect(ctx.destination);
    for(const frequency of [60,119.6,122.1]){
      const osc=ctx.createOscillator();osc.frequency.value=frequency;
      osc.connect(fan);osc.start();
    }
  }
  function tone(hz:number,duration:number,volume:number,delay=0,drop=1){
    if(!ctx||ctx.state==='closed')return;
    const start=ctx.currentTime+delay;
    const osc=ctx.createOscillator(),gain=ctx.createGain();
    osc.frequency.setValueAtTime(hz,start);osc.frequency.exponentialRampToValueAtTime(hz*drop,start+duration);
    gain.gain.setValueAtTime(0,start);gain.gain.linearRampToValueAtTime(volume,start+.017);
    gain.gain.exponentialRampToValueAtTime(.00005,start+duration);
    osc.connect(gain);gain.connect(ctx.destination);osc.start(start);osc.stop(start+duration+.01);
  }
  return {
    update(v:GardenSearch){
      if(!ctx||ctx.state!=='running')return;
      const indoor=Math.max(0,Math.min(1,(v.z-17)/8));
      air?.gain.setTargetAtTime(.047-.032*indoor,ctx.currentTime,.24);
      fan?.gain.setTargetAtTime(.001+.008*indoor,ctx.currentTime,.32);
      if(Math.floor(v.stride)>pace){
        pace=Math.floor(v.stride);tone(pace%2?126:112,.13,.052,0,.43);tone(279,.058,.009,.014,.52);
      }
      if(v.time<last||v.collected)return;
      const proximity=Math.max(0,1-v.distance/34);
      tone(392,.55,.012+.045*proximity);tone(588,.35,.009+.018*proximity,.115);
      last=v.time+2.4-proximity*1.59;
    },
    found(){[392,493.88,587.33,784].forEach((f,i)=>tone(f,1.55,.061,i*.115))},
    pause(paused:boolean){
      if(ctx)void (paused?ctx.suspend():ctx.resume()).catch(()=>{});
    },
    dispose(){if(ctx)void ctx.close().catch(()=>{});ctx=undefined},
  };
}

/** Lazily allocate a separate scene on the existing engine. The drive and
 * its traffic clock remain untouched throughout a visit. */
export function createGardenVisit(engine:Engine,sound:boolean,reduced:boolean){
  const canvas=engine.getRenderingCanvas()!;
  const scene=new Scene(engine);
  scene.clearColor=new Color4(.61,.76,.84,1);
  scene.ambientColor=new Color3(.13,.14,.16);
  scene.skipPointerMovePicking=true;
  const gate=createFrameGate(engine.webGLVersion>=2?canvas.getContext('webgl2'):null);
  const camera=new FreeCamera('garden.eye',new Vector3(0,1.57,0),scene);
  camera.inputs.clear();camera.minZ=.055;camera.maxZ=95;camera.fov=1.085;
  scene.activeCamera=camera;
  const sky=new HemisphericLight('garden.day',new Vector3(.1,1,0),scene);
  sky.intensity=.8;sky.groundColor=new Color3(.41,.37,.34);
  const sun=new DirectionalLight('garden.sun',new Vector3(-.5,-1,.2),scene);
  sun.position.set(23,46,9);sun.intensity=1.22;sun.diffuse=new Color3(1,.931,.803);
  sun.autoUpdateExtends=false;sun.shadowFrustumSize=54;sun.shadowMinZ=1;sun.shadowMaxZ=98;
  const shadow=new ShadowGenerator(1024,sun);
  shadow.usePercentageCloserFiltering=true;shadow.filteringQuality=ShadowGenerator.QUALITY_LOW;
  shadow.bias=.00065;shadow.normalBias=.025;
  createGardenBuilding(scene);createGardenStock(scene);createGardenPlants(scene);
  for(const mesh of scene.meshes){
    mesh.isPickable=false;
    mesh.receiveShadows=true;
    if(mesh.metadata?.castShadow!==false&&mesh.getBoundingInfo().boundingBox.maximumWorld.y>.12)
      shadow.addShadowCaster(mesh,false);
  }
  shadow.getShadowMap()!.refreshRate=0;
  const item=createFragment(scene);
  const aisle=new PointLight('garden.aisle-light',new Vector3(-.34,4.74,31.8),scene);
  aisle.diffuse=new Color3(1,.95,.85);aisle.range=13;aisle.intensity=.55;
  const s=new GardenSearch(),audio=createGardenSound(sound);
  let pointer=-1,ax=0,ay=0,drag=0,pitch=0,yaw=0,elevation=0;
  const bound=(a:number)=>Math.max(-1,Math.min(1,a));
  function down(e:PointerEvent){
    if(e.button!==0||pointer!==-1)return;
    pointer=e.pointerId;canvas.setPointerCapture(pointer);ax=e.clientX;ay=e.clientY;
  }
  function move(e:PointerEvent){
    if(e.pointerId!==pointer)return;
    drag=bound((e.clientX-ax)*.004)*2;pitch=bound((ay-e.clientY)*.005)*.7;
  }
  function up(){pointer=-1;drag=pitch=0}
  canvas.addEventListener('pointerdown',down);canvas.addEventListener('pointermove',move);
  canvas.addEventListener('pointerup',up);canvas.addEventListener('lostpointercapture',up);
  return {
    state:s,
    interact(){
      if(s.collected)return;
      s.interact();if(s.collected)audio.found();
    },
    pause(paused:boolean){s.automatic=false;up();audio.pause(paused)},
    update(input:DriveInput,look:number,dt:number){
      s.step(input,dt);audio.update(s);
      const focus=(s.collected?Math.max(0,1-(s.time-s.foundAt)/2):1)*s.focus;
      const gaze=focus*Math.atan2(fragment.x-s.x,Math.max(.01,fragment.z-s.z));
      const easing=1-Math.exp(-dt*9);
      yaw+=(gaze+drag+look*1.51-yaw)*easing;
      elevation+=(.06+focus*.13+pitch-elevation)*easing;
      camera.position.set(s.x,1.57+(s.walking&&!reduced?.018*Math.sin(2*Math.PI*s.stride):0),s.z);
      camera.rotation.set(elevation,yaw,0);
      const t=reduced?0:s.time;
      const fraction=s.collected?Math.min(1,(s.time-s.foundAt)/.86):0;
      const glow=.5+.5*Math.sin(t*3.6);
      item.root.position.set(fragment.x-fraction*.36,fragment.y+.038*glow+fraction*.37,fragment.z);
      item.root.rotation.set(-.25,t*.66,-.18);
      item.root.scaling.setAll(1-fraction);
      item.root.setEnabled(fraction<1);
      item.light.intensity=(1-fraction)*(1.05+glow*1.35);
      if(gate.available()){scene.render();gate.submit()}
    },
    dispose(){
      canvas.removeEventListener('pointerdown',down);canvas.removeEventListener('pointermove',move);
      canvas.removeEventListener('pointerup',up);canvas.removeEventListener('lostpointercapture',up);
      up();audio.dispose();gate.dispose();scene.dispose();
    },
  };
}
