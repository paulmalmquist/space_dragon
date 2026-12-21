import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import { VertexBuffer } from '@babylonjs/core/Buffers/buffer.js';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial.js';
import type { Scene } from '@babylonjs/core/scene.js';
import type { createDriveMaterials } from './materials';
import { figure } from './street-life-geometry.ts';
import { createAnimals } from './street-life-animals.ts';
import { carts, sprinkler } from './street-life-motion.ts';

type Palette = Pick<ReturnType<typeof createDriveMaterials>, 'white'>;

function wheelieBin(scene: Scene, palette: Palette, index: number) {
  const cart = carts[index];
  const { box, cylinder, finish } = figure();
  const body = index === 0 ? '#27554a' : '#225682';
  const lid = index === 2 ? '#d3a44a' : body;
  const dark = '#192727';
  // Moulded body, recessed grips, raised lid lip, axle and wheel hubs.
  box(body,[0,.56,0],.57,.92,.63);
  box(body,[0,.538,.32],.44,.84,.056);
  box(dark,[0,1.01,0],.642,.038,.72);
  box(lid,[0,1.05,0],.646,.061,.72);
  box(lid,[0,1.09,0],.53,.04,.59,-.04);
  box(dark,[0,1.012,.36],.18,.04,.035);
  box('#d7d4be',[0,.807,.352],.172,.082,.012);
  box(body,[0,.81,.36],.129,.022,.009);
  cylinder(dark,[0,.96,-.41],.043,.043,.57,Math.PI/2);
  for (const side of [-1,1]) {
    const x = side * .28;
    box(body,[x,.96,-.362],.063,.117,.157);
    box(body,[x,.56,.24],.046,.91,.058);
    box(body,[x,.62,-.199],.032,.76,.044);
    box(dark,[side*.24,.053,.234],.072,.106,.073);
    cylinder(dark,[x,.133,-.249],.266,.266,.094,Math.PI/2,16);
    cylinder('#717876',[side*.331,.133,-.249],.109,.109,.012,Math.PI/2);
    cylinder(dark,[side*.339,.133,-.249],.053,.053,.012,Math.PI/2);
  }
  const { mesh } = finish(scene,'collection.'+index,palette.white,false);
  mesh.position.set(cart.x,cart.y,cart.z);
  mesh.rotation.y = cart.yaw;
  mesh.addLODLevel(95,null);
  mesh.freezeWorldMatrix();
  return mesh;
}

function lawnSpray(scene: Scene, palette: Palette) {
  const {x,y,z,period} = sprinkler;
  const base = figure();
  base.cylinder('#252924',[0,.024,0],.186,.164,.048);
  base.cylinder('#303d38',[0,.123,0],.061,.061,.205);
  base.cylinder('#aba586',[0,.214,0],.092,.092,.055);
  const nozzle = base.finish(scene,'rotor',palette.white,false).mesh;
  nozzle.position.set(x,y,z);
  nozzle.freezeWorldMatrix();
  nozzle.addLODLevel(50,null);

  // Individual droplets retain the nozzle angle at launch. Slow reversals
  // leave short curved fans in the air, even when the driver stops to look.
  const mist = new Mesh('drive.street-life.spray',scene);
  const mat = new StandardMaterial('drive.spray',scene);
  mat.disableLighting = true;
  mat.emissiveColor.set(.84,.93,1);
  mat.alpha = .61;
  mat.backFaceCulling = false;
  mat.disableDepthWrite = true;
  mist.isPickable = false;
  mist.material = mat;
  mist.position.set(x,y,z);
  mist.metadata = {neighborhood:true,castShadow:false};
  const count = 180, indices: number[] = [], colors: number[] = [];
  const positions = new Float32Array(count*12);
  const droplets = Array.from({length:count},(_,i) => {
    const k = 4*i, speed = 3.4 + .88*Math.sin(i*39.23);
    const lifetime = (speed+Math.sqrt(speed*speed+2*9.81*.23))/9.81;
    indices.push(k,k+1,k+2,k,k+2,k+3);
    for(let j = 0; j < 4; j++) colors.push(1,1,1,.28+.7*Math.abs(Math.cos(i*13.5)));
    return { speed, lifetime, phase:i*.618034, fan:.115*Math.sin(i*5.55),
      vx:4.87+.48*Math.cos(i*4.27), width:.007+.007*Math.sin(i*.4)**2 };
  });
  Object.assign(new VertexData(),{positions,indices,colors}).applyToMesh(mist,true);
  mist.hasVertexAlpha = true;
  let last = -1;
  function update(clock: number, enabled: boolean) {
    mist.setEnabled(enabled);
    if(!enabled || clock === last)return;
    last=clock;
    for(let i=0;i<count;i++) {
      const d = droplets[i], t = (clock/d.lifetime+d.phase)%1*d.lifetime;
      const angle = .98*Math.sin((clock-t)*2*Math.PI/period) + d.fan;
      const dx = -d.vx*Math.cos(angle), dz = d.vx*Math.sin(angle);
      const x0=dx*t, z0=dz*t, y0=.23+t*(d.speed-4.905*t);
      const end = Math.min(d.lifetime,t+.014);
      const x1=dx*end, z1=dz*end, y1=.23+end*(d.speed-4.905*end);
      const s = d.width, k=i*12;
      positions[k]=x0; positions[k+1]=y0+s; positions[k+2]=z0-s;
      positions[k+3]=x0; positions[k+4]=y0-s; positions[k+5]=z0+s;
      positions[k+6]=x1; positions[k+7]=y1-s; positions[k+8]=z1+s;
      positions[k+9]=x1; positions[k+10]=y1+s; positions[k+11]=z1-s;
    }
    mist.updateVerticesData(VertexBuffer.PositionKind,positions,true);
  }
  return { update, dispose() { mist.dispose(); mat.dispose(); nozzle.dispose(); } };
}

export function createStreetLife(scene: Scene, palette: Palette) {
  const bins = carts.map((_,i)=>wheelieBin(scene,palette,i));
  const animals = createAnimals(scene,palette.white);
  const spray = lawnSpray(scene,palette);
  const obstacles = carts.map(({x,z},i) => ({x,z,radius:.42,id:'collection.'+i}));
  let clock = 0;
  return {
    obstacles,
    update(dt: number, x: number, z: number, reducedMotion: boolean, walkerTime?: number) {
      if(dt>0)clock += dt;
      animals.update(clock,walkerTime??clock,x,z,reducedMotion);
      const close = Math.hypot(x-sprinkler.x,z-sprinkler.z)<50;
      spray.update(clock,close&&!reducedMotion);
    },
    dispose(){
      animals.dispose();
      spray.dispose();
      for(const bin of bins)bin.dispose();
    }
  };
}
