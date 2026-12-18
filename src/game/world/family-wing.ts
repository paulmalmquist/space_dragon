import { Color3 } from '@babylonjs/core/Maths/math';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { Scene } from '@babylonjs/core/scene';
import type { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { createKit } from './kit';
import { addFamilyKitchen } from './family-kitchen';
import { addFamilyDining } from './family-dining';
import { HOME_FLOOR as F } from '../traversal/home-block';

/** The connections behind the living room are an estimate. The new rooms
 * share the original floor level and use the existing opening's half-metre grid. */
export function furnishFamilyWing(scene: Scene, lamp: StandardMaterial,
    surface: (value: PBRMaterial, source: string, u: number, v?: number) => void) {
  const shell = createKit(scene), ceiling = createKit(scene), partition = createKit(scene);
  const paint = (name: string, hex: string, roughness=.78) => {
    const m = new PBRMaterial('family.' + name, scene);
    m.albedoColor = Color3.FromHexString(hex).toLinearSpace();
    m.roughness = roughness; m.metallic = 0;
    return m;
  };
  const white = paint('molding','#fff9ee'), plaster = paint('plaster','#c6c5c1');
  const grout = paint('grout','#8f786b');
  const stone = paint('travertine','#ffcea7',.58);
  surface(stone,'concrete',.75);
  // Pale warm limestone. Leave enough contrast between tiles and grout
  // under the lower exposure of the evening scene.
  stone.albedoColor.scaleInPlace(1.58);
  if (stone.bumpTexture) stone.bumpTexture.level=.13;
  shell.extent(-13.45,-7.5,0,F-.004,-3,3,grout,'world',1,false);
  for (let x=0; x<12; x++) for (let z=0; z<12; z++) {
    const tile = shell.box([.496,.013,.496],[-13.25+x*.5,F-.004,z*.5-2.75],stone,'world',1.5,false);
    const uv = tile.getVerticesData('uv')!;
    const index = x*12+z;
    for (let i=0;i<uv.length;i+=2) {
      uv[i] += (.572*index)%1;
      uv[i+1] += (.173*index)%1;
    }
    tile.setVerticesData('uv',uv);
  }
  for (const side of [-1,1]) {
    shell.box([5.9,2.42,.035],[-10.5,1.36,side*2.901],plaster);
    shell.box([5.91,.13,.044],[-10.5,F+.065,side*2.863],white);
    shell.box([5.94,.108,.079],[-10.5,2.51,side*2.847],white);
  }
  shell.box([.042,2.42,5.84],[-13.402,1.36,0],plaster);
  shell.box([.07,.125,5.84],[-13.37,F+.063,0],white);
  shell.box([.09,.114,5.84],[-13.37,2.51,0],white);
  // A cased opening beside the TV. The clear route is the gap between
  // the side of the range of cabinets and the wall return at z=.84.
  for (const [lo,hi] of [[-2.9,.84],[2.62,2.9]]) {
    partition.extent(-7.61,-7.4,F,2.575,lo,hi,plaster);
    partition.extent(-7.63,-7.59,F,.27,lo,hi,white);
  }
  partition.extent(-7.62,-7.38,2.42,2.575,.84,2.62,white);
  ceiling.box([6.01,.05,5.86],[-10.48,2.6,0],white);
  // Position the shallow recessed fittings at the centers of the light pools.
  for (const [x,z] of [[-12.12,1.18],[-9.15,1.18],[-10.44,-1.41]]) {
    ceiling.cylinder(.019,.21,.21,[x,2.564,z],white,'world',24,false);
    ceiling.cylinder(.015,.172,.165,[x,2.553,z],lamp,'world',24,false);
  }
  addFamilyKitchen(scene,shell);
  addFamilyDining(scene,shell);
  const rooms = shell.finish().merged.world, roof = ceiling.finish().merged.world;
  const boundary = partition.finish().merged.world;
  return (cut: boolean) => {
    const eye = scene.activeCamera!.position;
    const visible = eye.x < 5 && eye.x > -16 && Math.abs(eye.z) < 6;
    for (const mesh of rooms) mesh.setEnabled(visible);
    for (const mesh of roof) mesh.setEnabled(visible && (!cut || eye.y < 2.45));
    for (const mesh of boundary) mesh.setEnabled(visible && (!cut || eye.y < 2.45));
  };
}
