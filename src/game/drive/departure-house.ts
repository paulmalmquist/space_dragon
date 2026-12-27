import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import type { Scene } from '@babylonjs/core/scene.js';
import type { buildHouse } from './house';
import { plantYard } from './departure-house-yard.ts';
import { Joinery } from './departure-house-batch.ts';
import { furnishGallery, plant } from './departure-house-interior.ts';

/** Geometry relative to the hinge-side face of the front wall. The first
 * coordinate increases toward the garage. The third increases into the house. */
export function arrivalEntry(scene:Scene,root:TransformNode,surfaces:ReturnType<typeof buildHouse>['finishes']) {
  const main = new TransformNode('drive.home.entry',scene);
  main.parent=root;main.position.set(13.34,0,-11);main.rotation.y=Math.PI/2;
  const yard=new TransformNode('drive.home.yard',scene);yard.parent=root;
  const inside = new TransformNode('drive.home.entry.interiors',scene);
  inside.parent=main;
  const hinge=new TransformNode('drive.home.front-door-hinge',scene);
  hinge.parent=main;hinge.position.set(-.669,0,-.115);
  const painted=new PBRMaterial('drive.home.entry.paint',scene);
  painted.metallic=.04;painted.roughness=.53;painted.environmentIntensity=.7;
  painted.backFaceCulling=false;painted.twoSidedLighting=true;
  const glow=new PBRMaterial('drive.home.entry.lanterns',scene);
  glow.emissiveColor.set(.93,.64,.30);glow.metallic=0;glow.roughness=.7;

  const jamb=new Joinery(),door=new Joinery(),light=new Joinery();
  const hardware=new Joinery(),glass=new Joinery(),garden=new Joinery();
  const white='#fff8e7',silver='#f0ded0',shadow='#443936',deep='#22575b',accent='#486f6c';
  const mid=.669;
  // The glass is a real aperture, with separate muntins on both faces.
  for(const sign of [-1,1]){
    jamb.box(sign*.705,1.38,0,.07,2.26,.25,white);
    for(const face of [-1,1]){
      jamb.box(sign*.738,1.39,.142*face,.118,2.28,.045,white);
      jamb.box(sign*.779,1.39,.173*face,.018,2.28,.023,'#f9eacf');
      jamb.box(sign*.676,1.39,.154*face,.016,2.28,.018,shadow);
    }
    door.box(mid+sign*.573,1.365,0,.184,2.20,.067,deep);
    door.box(mid+sign*.475,1.855,0,.018,1.04,.095,accent);
  }
  jamb.box(0,2.513,0,1.486,.09,.27,white);
  for(const sign of [-1,1])jamb.box(0,2.535,.141*sign,1.6,.119,.058,white);
  jamb.box(0,.257,0,1.34,.012,.31,'#a29272');
  for(const z of [-.116,-.093,-.07])jamb.box(0,.265,z,1.315,.007,.009,shadow);
  door.box(mid,.805,0,.965,1.08,.065,deep);
  door.box(mid,2.41,0,.965,.114,.067,deep);
  glass.box(mid,1.85,0,.947,1.012,.015,'#ffffff');
  for(const face of [-1,1]){
    const panel=face===1?'#f2e8d6':deep;
    const trim=face===1?'#d2c5ad':accent;
    door.box(mid,.809,.036*face,1.329,1.087,.009,panel);
    for(const s of [-1,1]){
      door.box(mid+s*.565,1.902,.036*face,.198,1.121,.009,panel);
      door.box(mid+s*.221,.811,.044*face,.40,.842,.025,trim);
      door.box(mid+s*.221,.811,.057*face,.366,.806,.021,panel);
      door.box(mid+s*.221,.811,.065*face,.317,.747,.021,trim);
      door.box(mid+s*.221,.811,.073*face,.306,.73,.021,panel);
    }
    door.box(mid,2.405,.036*face,.945,.115,.009,panel);
    for(const x of [mid-.46,mid+.46,mid])door.box(x,1.85,face*.024,.035,1.02,.031,panel);
    for(const y of [1.34,1.69,2.024,2.356])door.box(mid,y,face*.026,.95,.031,.031,panel);
    for(const y of [1.19,1.347]){
      hardware.shaft([1.24,y,face*.035],[1.24,y,face*.071],.05,silver,.045,20);
      hardware.shaft([1.24,y,face*.071],[1.24,y,face*.093],.022,silver);
    }
    hardware.shaft([1.24,1.19,.09*face],[1.24,1.19,.122*face],.021,silver);
    hardware.shaft([1.24,1.19,.123*face],[1.075,1.19,.123*face],.019,silver,.016);
    hardware.box(1.24,1.348,.095*face,.004,.021,.008,shadow);
  }
  for(const y of [.49,1.39,2.245])hardware.shaft([.008,y,-.046],[.008,y+.115,-.046],.013,silver);
  // Hardware, button, mat and the apron lip sit clear of the full out-swing.
  jamb.box(.944,1.547,-.122,.084,.19,.048,shadow);
  jamb.shaft([.944,1.535,-.15],[.944,1.535,-.161],.026,silver,.024,18);
  jamb.box(0,.255,-.658,1.26,.01,.681,'#9a7150');
  for(const sign of [-1,1]){
    jamb.box(.57*sign,.261,-.658,.029,.003,.56,shadow);
    jamb.box(0,.261,-.658+.269*sign,1.15,.003,.029,shadow);
  }
  light.shaft([0,2.824,-1.413],[0,2.834,-1.413],.116,white,.133,20);
  jamb.shaft([0,2.831,-1.413],[0,2.856,-1.413],.14,shadow,.164,24);
  plant(garden,1.316,.256,-.59,.92,'#b57953');
  plant(garden,-1.133,.256,-.31,.59,'#deb586');
  for(let i=0;i<7;i++){
    const at=2.056+.998*i;
    plant(garden,at,.078,-.682,.58+.13*Math.cos(i*3.4),null);
    if(i<6)plant(garden,at+.501,.078,-1.27,.314+.084*Math.sin(i),null);
  }
  jamb.box(5.064,.008,-.922,7.085,.174,1.49,'#634832');
  for(let i=0;i<12;i++)jamb.box(1.822+.59*i,.044,-1.753,.57,.239,.162,'#b4a088');
  jamb.attach(main,'porch-trim',painted);
  garden.attach(main,'porch-planting',painted);
  door.attach(hinge,'door-panels',painted,true);
  hardware.attach(hinge,'door-hardware',surfaces.metal);
  glass.attach(hinge,'door-panes',surfaces.glass);
  light.attach(main,'porch-lantern',glow);
  furnishGallery(inside,surfaces,painted,glow);
  plantYard(yard,painted);
  return {
    setOpen(fraction:number,near=true) {
      hinge.rotation.y=Math.max(0,Math.min(fraction,1))*Math.PI*.54;
      inside.setEnabled(near);
    },
    setVisible(visible:boolean){main.setEnabled(visible);yard.setEnabled(visible);},
    dispose(){yard.dispose();main.dispose();painted.dispose();glow.dispose();},
  };
}
