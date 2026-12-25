import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import type { Scene } from '@babylonjs/core/scene';
import type { Material } from '@babylonjs/core/Materials/material';
import { FrontageForms } from './frontage-forms';
import type { Point } from './frontage-forms';
import type { Kit } from './kit';
import { HOME_FLOOR as F, GARAGE_FLOOR as G } from '../traversal/home-block';

/** Reuse a cotton print for the small kitchen rug and the entry runner. */
function runners(scene: Scene, kit: Kit) {
  const print = new DynamicTexture('entry.woven', {width:512, height:256}, scene, true);
  const c = print.getContext() as unknown as CanvasRenderingContext2D;
  c.fillStyle='#e5cda8'; c.fillRect(0,0,512,256);
  for (const inset of [2,6,11,19]) {
    c.strokeStyle = inset===6 ? '#9a5144' : '#8c795b';
    c.lineWidth = inset===6 ? 5 : 2;
    c.strokeRect(inset,inset,512-2*inset,256-2*inset);
  }
  for (let y=0; y<8; y++) for (let x=0; x<17; x++) {
    c.save(); c.translate(33+x*27.65,31+y*27.7); c.rotate(Math.PI/4);
    c.fillStyle = (x+y)%2 ? '#678071' : '#b24939';
    c.fillRect(-5,-5,10,10);
    c.fillStyle = '#e3c585'; c.fillRect(-2,-2,4,4);
    for (let i=0;i<4;i++) {
      c.rotate(Math.PI/2); c.fillStyle = x%2 ? '#ae6d50' : '#795058';
      c.fillRect(-1,6,2,4); c.fillRect(-3,10,6,2);
    }
    c.restore();
  }
  c.fillStyle='#fffcdf50';
  for (let j=0;j<256;j+=2) c.fillRect(0,j,512,1);
  c.fillStyle='#634a4e28';
  for (let i=0;i<512;i+=4) c.fillRect(i,0,1,256);
  print.update(); print.anisotropicFilteringLevel=4;
  const fabric = new PBRMaterial('family.runner',scene);
  fabric.roughness=.96; fabric.metallic=0; fabric.albedoTexture=print;
  for (const [x,z,w,h] of [[-15.36,.736,2.59,1.19],[-10.95,1.58,1.537,.724]]) {
    const rug = MeshBuilder.CreateGround('entry.runner',{width:w,height:h},scene);
    rug.position.set(x,F+.006,z);
    kit.add(rug,fabric,'world',false);
  }
}

/** Hardware, hooks and hung bags at the bottom of the stairs, 00:49–00:56.
 * The small side room stays shut. Its location relative to the garage is estimated. */
export function addEntryHall(scene: Scene, kit: Kit, overhead: Kit,
    paint: PBRMaterial, alloy: PBRMaterial, lamp: Material) {
  const walls = new FrontageForms(), furniture = new FrontageForms(), hardware = new FrontageForms();
  const white = '#fff9ef', putty = '#deddd8', chrome='#bdb7ae', gray='#b9bbb8';
  const ink = '#24232c', oak='#b57447';

  // Line the insides of the structural walls and return the moulding into
  // the jambs. All casing lies outside the physical opening.
  for (const [x,a,b,d] of [[-17.3,-2.9,-.1,1],[-17.3,1.5,2.9,1],[-13.5,-2.9,.1,-1],[-13.5,1.8,2.9,-1]]) {
    walls.box([x+d*.009,1.361,(a+b)/2],[.022,2.424,b-a],putty);
    walls.box([x+d*.026,.215,(a+b)/2],[.045,.129,b-a],white);
    walls.box([x+d*.041,.289,(a+b)/2],[.025,.033,b-a],white);
  }
  for (const [x,dir,z0,z1] of [[-17.3,1,-.1,1.5],[-13.5,-1,.1,1.8],[-13.3,1,.1,1.8]]) {
    for (const z of [z0-.046,z1+.046]) {
      walls.box([x+dir*.031,1.322,z],[.075,2.354,.088],white);
      walls.box([x+dir*.069,1.322,z],[.011,2.348,.05],'#f0e8dc');
    }
    walls.box([x+dir*.021,2.48,(z0+z1)/2],[.09,.117,z1-z0+.185],white);
    walls.box([x+dir*.033,2.546,0],[.107,.066,5.785],white);
  }
  for (const z of [.092,1.808]) walls.box([-13.4,1.285,z],[.203,2.269,.014],white);
  walls.box([-13.4,2.424,.95],[.212,.011,1.702],white);
  for (const [z,a,b,d] of [[-2.9,-17.3,-13.5,1],[2.9,-17.3,-16.2,-1],[2.9,-14.5,-13.5,-1]]) {
    walls.box([(a+b)/2,1.361,z+d*.011],[b-a,2.424,.027],putty);
    walls.box([(a+b)/2,.22,z+d*.026],[b-a,.14,.045],white);
  }
  for (const z of [-2.851,2.851]) {
    walls.box([-15.385,2.511,z],[3.818,.105,.087],white);
    walls.box([-15.385,2.556,z*.991],[3.818,.032,.069],white);
  }
  for (const z of [2.87,3.13]) {
    for (const x of [-16.245,-14.455]) walls.box([x,1.276,z],[.09,2.47,.081],white);
    walls.box([-15.35,2.464,z],[1.891,.09,.083],white);
  }
  for (const x of [-16.206,-14.494]) walls.box([x,1.226,3],[.016,2.39,.205],white);
  walls.box([-15.35,2.431,3],[1.7,.027,.221],white);
  // Tile-to-concrete threshold. The vertical face closes the 11.5 cm drop.
  furniture.box([-15.35,(F+G)/2,3.002],[1.691,F-G,.012],'#8d6c51');
  furniture.box([-15.35,F+.003,2.977],[1.691,.012,.062],'#ceaa76');
  furniture.box([-17.48,.091,.7],[.07,.129,1.594],'#b9aba1');
  furniture.box([-17.47,F+.004,.7],[.061,.012,1.59],chrome);

  // White six-panel door, brushed lever, lock, hinges and nearby switches.
  const door = -14.197;
  walls.box([door,1.24,-2.866],[1.049,2.199,.019],'#5a5756');
  walls.box([door,1.25,-2.847],[1.01,2.158,.021],'#f9f6ed');
  for (const s of [-1,1]) {
    walls.box([door+s*.551,1.275,-2.829],[.089,2.258,.076],white);
    for (const [y,h] of [[.635,.672],[1.448,.694],[2.078,.278]]) {
      const x = door + s*.226;
      walls.box([x,y,-2.83],[.37,h,.024],'#c4c1bc');
      walls.box([x,y,-2.819],[.345,h-.023,.016],white);
      walls.box([x,y,-2.81],[.301,h-.063,.012],'#efebe3');
    }
  }
  walls.box([door,2.37,-2.825],[1.189,.09,.081],white);
  for (const y of [.38,1.22,2.116]) hardware.bar([door+.5,y,-2.798],[door+.5,y+.082,-2.798],.01,chrome);
  for (const y of [1.063,1.207]) {
    hardware.bar([door-.441,y,-2.841],[door-.441,y,-2.785],.043,gray,16);
    hardware.bar([door-.441,y,-2.791],[door-.441,y,-2.773],.027,chrome,16);
  }
  hardware.bar([door-.443,1.063,-2.772],[door-.304,1.066,-2.767],.013,chrome);
  walls.box([-14.119,1.369,2.864],[.176,.138,.023],white);
  for (const x of [-14.16,-14.08]) walls.box([x,1.369,2.849],[.044,.072,.018],'#e5dccc');

  // Recessed lantern and brass lip share the centre of the hall light pool.
  hardware.bar([-15.33,2.562,0],[-15.33,2.574,0],.22,'#936840',28);
  overhead.cylinder(.031,.393,.363,[-15.33,2.545,0],lamp,'world',32,false);

  // Cubby bench with individual trainers and a pegged rail for bags.
  const bench = -15.878;
  furniture.box([bench,.373,-2.87],[1.778,.426,.059],'#685142');
  furniture.box([bench,.175,-2.677],[1.785,.049,.406],oak);
  furniture.box([bench,.563,-2.675],[1.81,.064,.419],oak);
  furniture.box([bench,.617,-2.674],[1.77,.052,.394],'#c5b19a');
  for (let i=0;i<=4;i++) furniture.box([bench-.873+i*.437,.38,-2.675],[.036,.378,.402],white);
  walls.box([bench,1.928,-2.844],[1.782,.12,.075],'#5b392d');
  for (let i=0;i<4;i++) {
    const x=bench-.655+i*.437;
    for (const sign of [-1,1]) {
      const sx=x+sign*.077, upper=['#322b29','#8d5360','#6c6d68','#314976'][i];
      furniture.box([sx,.22,-2.65],[.116,.037,.26],white);
      furniture.box([sx,.253,-2.643],[.114,.041,.241],upper);
      furniture.box([sx,.299,-2.697],[.11,.059,.126],upper);
      furniture.box([sx,.331,-2.724],[.081,.009,.079],ink);
      for (let k=0;k<3;k++) furniture.box([sx,.275,-2.617+k*.019],[.084,.006,.008],white);
    }
    walls.bar([x,1.91,-2.811],[x,1.945,-2.706],.012,chrome);
    walls.bar([x,1.94,-2.717],[x,1.975,-2.718],.019,chrome);
  }
  // The dark bag hangs over a folded grey top on the small white door.
  const hook = door-.055;
  hardware.box([hook,2.141,-2.781],[.034,.399,.017],chrome);
  hardware.bar([hook,1.939,-2.781],[hook,1.963,-2.709],.012,chrome);
  hardware.bar([hook,1.953,-2.709],[hook,1.984,-2.709],.015,chrome);
  for (let i=0; i<7; i++) {
    const h = .69+.041*Math.sin(i*1.93);
    const x = hook+.049+i*.021;
    walls.box([x,1.84-h/2,-2.774+(i%2)*.012],[.028,h,.026],i%2 ? '#87868c' : '#76787e');
  }
  for (const [x,hue,edge] of [[hook,ink,'#dc986e'],[bench+.219,'#373440','#6c6e78'],[bench+.656,'#d64f24','#f79832']] as const) {
    for (const sign of [-1,1]) {
      walls.bar([x,1.959,-2.735],[x+sign*.066,1.819,-2.75],.012,hue);
      walls.bar([x+sign*.107,1.65,-2.807],[x+sign*.18,1.337,-2.805],.013,hue);
      walls.bar([x+sign*.18,1.337,-2.805],[x+sign*.092,1.471,-2.779],.013,hue);
    }
    const section = (y: number,w: number,d: number): Point[] => [
      [x-w,y,-2.809],[x-w,y,-2.81+d],[x-.73*w,y,-2.786+d],
      [x+.73*w,y,-2.786+d],[x+w,y,-2.81+d],[x+w,y,-2.809],
    ];
    walls.extrusion(section(1.41,.152,.131),section(1.718,.168,.145),hue);
    walls.extrusion(section(1.718,.168,.145),section(1.828,.131,.086),hue);
    walls.box([x,1.519,-2.627],[.237,.159,.056],hue);
    walls.box([x,1.598,-2.598],[.228,.013,.008],edge);
    walls.box([x,1.723,-2.633],[.266,.015,.019],edge);
    walls.box([x,1.537,-2.597],[.071,.032,.009],edge);
  }
  runners(scene,kit);
  walls.submit(scene,overhead,paint,'world');
  hardware.submit(scene,overhead,alloy,'world');
  furniture.submit(scene,kit,paint,'world');
}
