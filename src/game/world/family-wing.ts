import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Color3 } from '@babylonjs/core/Maths/math';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { Scene } from '@babylonjs/core/scene';
import type { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { createKit } from './kit';
import { addFamilyKitchen } from './family-kitchen';
import { addFamilyDining } from './family-dining';
import { addEntryHall } from './entry-hall';
import { addFamilyGarage } from './family-garage';
import { HOME_FLOOR as F, GARAGE_FLOOR } from '../traversal/home-block';

/** A seamless, low-contrast aggregate for honed tile and polished concrete.
 * Texture coordinates and colours are independent for the two finishes. */
function aggregate(scene: Scene) {
  const size = 256;
  const map = new DynamicTexture('family.aggregate',size,scene,true);
  const ctx = map.getContext() as unknown as CanvasRenderingContext2D;
  const pixels = ctx.createImageData(size,size);
  let seed = 1727;
  const rand = () => (seed = seed * 16807 % 2147483647) / 2147483647;
  function field(n: number) {
    const samples = Float32Array.from({length:n*n}, () => rand()-.5);
    const at = (x:number, y:number) => samples[(x%n) + n*(y%n)];
    return (x:number,y:number) => {
      x *= n/size; y *= n/size;
      const u = Math.floor(x), v = Math.floor(y), a=x-u, b=y-v;
      return (at(u,v)*(1-a)+at(u+1,v)*a)*(1-b)+(at(u,v+1)*(1-a)+at(u+1,v+1)*a)*b;
    };
  }
  const haze=field(7), grit=field(44);
  for (let y=0;y<size;y++) for (let x=0;x<size;x++) {
    const i=(y*size+x)*4;
    const value = 231 + 21*haze(x,y) + 14*grit(x,y) + 18*(rand()-.5) - (rand()<.009 ? 33 : 0);
    pixels.data[i] = pixels.data[i+1] = pixels.data[i+2] = value;
    pixels.data[i+3] = 255;
  }
  ctx.putImageData(pixels,0,0);
  map.anisotropicFilteringLevel = 4;
  map.update();
  return map;
}

/** Room connections are an estimate. A continuous half-metre grid carries
 * the traveller from the living room to the two open exterior thresholds. */
export function furnishFamilyWing(scene: Scene, lamp: StandardMaterial) {
  const shell = createKit(scene), ceiling = createKit(scene), partition = createKit(scene);
  const entry = createKit(scene), overhead = createKit(scene);
  const paint = (name: string, hex: string, roughness=.78) => {
    const m = new PBRMaterial('family.' + name, scene);
    m.albedoColor = Color3.FromHexString(hex).toLinearSpace();
    m.roughness = roughness; m.metallic = 0;
    return m;
  };
  const white = paint('molding','#fff9ee'), plaster = paint('plaster','#c6c5c1');
  const grout = paint('grout','#886d58');
  const stone = paint('travertine','#f2c39c',.53);
  stone.albedoTexture = aggregate(scene);
  shell.extent(-17.5,-7.5,-.3,F-.004,-3,3,grout,'world',1,false);
  for (let x=0; x<20; x++) for (let z=0; z<12; z++) {
    const tile = shell.box([.494,.013,.494],[-17.25+x*.5,F-.004,z*.5-2.75],stone,'world',1.5,false);
    const uv = tile.getVerticesData('uv')!;
    const index = (x+12)%20*12+z;
    for (let i=0;i<uv.length;i+=2) {
      uv[i] += (.572*index)%1;
      uv[i+1] += (.173*index)%1;
    }
    tile.setVerticesData('uv',uv);
  }

  // The exterior walls use the same cutaway as the living room. Thin inner
  // finishes must disappear at the same time or they obscure the player.
  for (const side of [-1,1]) {
    partition.box([5.8,2.42,.035],[-10.4,1.36,side*2.901],plaster);
    partition.box([5.81,.13,.044],[-10.4,F+.065,side*2.863],white);
    partition.box([5.84,.108,.079],[-10.4,2.51,side*2.847],white);
  }
  for (const [lo,hi] of [[-2.9,.1],[1.8,2.9]]) {
    partition.box([.025,2.42,hi-lo],[-13.296,1.36,(lo+hi)/2],plaster);
    partition.box([.076,.125,hi-lo],[-13.269,F+.063,(lo+hi)/2],white);
  }
  partition.box([.09,.114,5.84],[-13.28,2.51,0],white);
  // Cased opening beside the TV.
  for (const [lo,hi] of [[-2.9,.84],[2.62,2.9]]) {
    partition.extent(-7.61,-7.4,F,2.575,lo,hi,plaster);
    partition.extent(-7.63,-7.59,F,.27,lo,hi,white);
  }
  partition.extent(-7.62,-7.38,2.42,2.575,.84,2.62,white);
  ceiling.box([9.89,.05,5.86],[-12.42,2.6,0],white);
  for (const [x,z] of [[-12.12,1.18],[-9.15,1.18],[-10.44,-1.41]]) {
    ceiling.cylinder(.019,.21,.21,[x,2.564,z],white,'world',24,false);
    ceiling.cylinder(.015,.172,.165,[x,2.553,z],lamp,'world',24,false);
  }
  addFamilyKitchen(scene,shell,ceiling);
  addFamilyDining(scene,shell,partition);

  const concrete = paint('garage.slab','#cbcac5',.64);
  concrete.albedoTexture = stone.albedoTexture;
  entry.extent(-17.5,-10.5,-.3,GARAGE_FLOOR,3,9,concrete,'world',2.8,false);
  const eggshell = paint('entry.paint','#ffffff',.67);
  const alloy = paint('entry.alloy','#ffffff',.33);
  alloy.metallic = .57;
  addEntryHall(scene,entry,overhead,eggshell,alloy,lamp);
  addFamilyGarage(scene,entry,overhead,eggshell,alloy,lamp);

  const rooms = shell.finish().merged.world, roof = ceiling.finish().merged.world;
  const boundary = partition.finish().merged.world;
  const furnishings = entry.finish().merged.world, finish = overhead.finish().merged.world;
  let previous = -1;
  return (cut: boolean) => {
    const eye = scene.activeCamera!.position;
    // Include views through the open front door from across the street.
    const inside = eye.x < 6 && eye.x > -42 && Math.abs(eye.z) < 13;
    const street = eye.x < -3 && eye.x > -45 && eye.z > -15 && eye.z < 26;
    const walls = !cut || eye.y < 2.43;
    const state = Number(inside) + 2 * Number(street) + 4 * Number(walls);
    if (state === previous) return;
    previous = state;
    for (const mesh of rooms) mesh.setEnabled(inside);
    for (const mesh of roof) mesh.setEnabled(inside && walls);
    for (const mesh of boundary) mesh.setEnabled(inside && walls);
    for (const mesh of furnishings) mesh.setEnabled(street);
    for (const mesh of finish) mesh.setEnabled(street && walls);
  };
}
