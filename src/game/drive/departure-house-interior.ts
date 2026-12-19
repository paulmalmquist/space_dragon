import type { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Material } from '@babylonjs/core/Materials/material.js';
import type { buildHouse } from './house';
import { Joinery, type P } from './departure-house-batch.ts';

export function plant(batch:Joinery,x:number,y:number,z:number,h:number,pot:string|null){
  const at=(u:number,v:number,w:number):P=>[x+u*h,y+v*h,z+w*h];
  if(pot){
    batch.shaft(at(0,0,0),at(0,.34,0),.148*h,pot,.224*h,17);
    batch.shaft(at(0,.308,0),at(0,.364,0),.239*h,pot,.237*h,17);
    batch.shaft(at(0,.363,0),at(0,.365,0),.193*h,'#372f24',.193*h,17);
  }
  const base=pot ? .356 : .012;
  for(let i=0;i<(pot?16:20);i++){
    const theta=2.4*i+z, c=Math.cos(theta),s=Math.sin(theta);
    const length=pot ? .195+.02*(i%6) : .5+.04*(i%5);
    const height=.88-.079*(i%6);
    const a=at(0,base,0),b=at(c*length*.49,height,s*length*.49),d=at(c*length*1.36,height-.184,s*length*1.36);
    const color=['#396138','#849739','#507432','#648552','#294732'][i%5];
    for(const sign of [-1,1]){
      const p=at(c*length*.65-sign*.088*s,height-.069,s*length*.65+sign*.088*c);
      batch.face(color,[a,b,p],sign>0 ? .83 : 1);batch.face(color,[p,b,d],sign<0 ? .93 : 1.14);
    }
  }
}

const white='#fff9e9', putty='#e6e2db', shadow='#554640', dark='#273038';
const brass='#c3985c', walnut='#946749', marine='#2b6066', clay='#ae5437';

/** White trim, oatmeal tile and the orange and black school bags at the
 * bottom of the stairs echo the existing hallway study (00:49–00:56). */
function dropZone(paint:Joinery,oak:Joinery,cloth:Joinery) {
  const c=4.592;
  oak.box(-1.036,.271,c,.394,.042,1.75,walnut);
  oak.box(-1.036,.66,c,.439,.065,1.82,white);
  cloth.box(-1.036,.724,c,.423,.079,1.796,'#eed9ae');
  paint.box(-1.227,.469,c,.02,.37,1.74,shadow);
  for(let i=0;i<5;i++)paint.box(-1.034,.461,c+.432*(i-2),.387,.374,.028,white);
  oak.box(-1.198,1.981,c,.078,.107,1.852,'#ad8660');
  oak.box(-1.141,2.078,c,.214,.065,1.899,white);
  for(let i=0;i<4;i++){
    const z=c+.432*(i-1.5);
    for(const sign of [-1,1]){
      const at=z+sign*.081-.024*(i%2);
      const color=['#654634','#234777','#cf8768','#bc5893'][i];
      const toe=-.931+.018*Math.cos(i+sign),heel=-1.182;
      paint.box((toe+heel)/2,.317,at,toe-heel,.036,.114,white);
      paint.box((toe+heel)/2,.354,at,toe-heel,.044,.114,color);
      paint.box(heel+.069,.392,at,.14,.065,.119,color);
      paint.box(heel+.05,.426,at,.076,.007,.083,dark);
      for(let j=0;j<3;j++)paint.box(toe-.047-j*.018,.383,at,.008,.01,.08,white);
    }
    paint.shaft([-1.18,1.974,z],[-1.081,2.007,z],.012,brass);
    paint.shaft([-1.081,2.006,z],[-1.078,2.034,z],.016,brass);
    if(i===1 || i===2)continue;
    const color=i===3?'#f77632':'#353443',trim=i===3?'#ffe2a4':'#98a89f';
    for(const dir of [-1,1]){
      cloth.shaft([-1.125,2.015,z],[-1.129,1.866,z+dir*.079],.015,color);
      cloth.shaft([-1.179,1.818,z+dir*.11],[-1.19,1.471,z+dir*.206],.018,color);
      cloth.shaft([-1.19,1.471,z+dir*.206],[-1.184,1.511,z+dir*.1],.019,color);
    }
    // Tapered top, outward zip pocket with metal pull, twin webbing bands.
    cloth.shaft([-1.112,1.394,z],[-1.111,1.769,z],.149,color,.16,12);
    cloth.shaft([-1.111,1.768,z],[-1.109,1.893,z],.16,color,.103,12);
    cloth.box(-.958,1.538,z,.067,.159,.245,color);
    cloth.box(-.922,1.618,z,.012,.018,.238,trim);
    paint.box(-.908,1.591,z+.081,.012,.047,.019,brass);
    cloth.box(-.916,1.54,z,.011,.035,.069,trim);
    cloth.box(-.953,1.731,z,.016,.014,.157,trim);
  }
  // Drop a woven basket of practice balls on the top shelf.
  oak.shaft([-1.139,2.107,c],[-1.139,2.26,c],.106,'#d9b182',.127);
  for(let i=0;i<6;i++)oak.shaft([-1.139,2.11+i*.028,c],[-1.139,2.126+i*.028,c],.115+i*.004,'#e8c4a9');
  for(let i=0;i<3;i++){
    const at=c+.062*(i-1);
    paint.shaft([-1.133,2.251,at],[-1.133,2.284+i*.012,at],.033,white,.021);
  }
}

/** Repeated borders and stepped lozenges woven into a short living-room
 * runner. They stay just above the floor with no transparent decals. */
function runner(fabric:Joinery){
  const z=3.59, y=.263;
  fabric.box(0,.256,z,1.13,.012,4.56,'#e6d5b8');
  for(const sign of [-1,1]){
    for(const [j,shade] of [clay,marine,'#caae70'].entries()){
      fabric.box((.536-j*.036)*sign,y,z,.018,.003,4.52-j*.068,shade);
      fabric.box(0,y,z+(2.249-j*.034)*sign,1.07-j*.07,.003,.019,shade);
    }
    for(let i=0;i<33;i++)fabric.box(.032*(i-16),.255,z+sign*2.299,.017,.009,.072+.021*Math.sin(i),'#e6d5b8');
  }
  function lozenge(x:number,depth:number,d:number,color:string,h:number){
    fabric.face(color,[[x-d,h,depth],[x,h,depth+d],[x+d,h,depth],[x,h,depth-d]]);
  }
  for(let i=0;i<7;i++){
    const center=z+.606*(i-3);
    lozenge(0,center,.286,i%2?clay:marine,.266);
    lozenge(0,center,.224,'#f2d3a0',.268);
    lozenge(0,center,.18,i%2?clay:marine,.27);
    lozenge(0,center,.077,'#ffdfb7',.272);
    for(const sign of [-1,1])for(const f of [-1,1]){
      lozenge(sign*.316,center+.169*f,.109,f*sign<0?marine:clay,.266);
      lozenge(sign*.316,center+.169*f,.044,'#ffe2b3',.268);
    }
  }
}

function wallArt(paint:Joinery,oak:Joinery) {
  // A family of three matted coast prints. Each print has its own horizon,
  // sand bar, sky tone and sun, visible past the turned dining chairs.
  for(const [i,x] of [1.64,2.353,3.064].entries()){
    const y=1.876;
    oak.box(x,y,.153,.638,.859,.081,'#6f4531');
    paint.box(x,y,.202,.585,.796,.023,white);
    const sky=['#598c9c','#e9b689','#97afb5'][i];
    const horizon=1.811+.048*i;
    paint.box(x,y,.218,.49,.67,.012,sky);
    paint.shaft([x-.081+i*.053,2.069-i*.042,.226],[x-.081+i*.053,2.069-i*.042,.23],.077,'#ffdfa3',.077,26);
    paint.box(x,(1.54+horizon)/2,.229,.49,horizon-1.54,.006,marine);
    paint.face('#8eaa97',[[x-.244,1.54,.235],[x-.244,horizon-.052,.235],[x+.245,horizon-.169,.235],[x+.245,1.54,.235]]);
    paint.face('#f5d4ab',[[x-.244,1.54,.24],[x-.244,1.583,.24],[x+.245,horizon-.112,.24],[x+.245,1.54,.24]]);
    for(let g=0;g<4;g++)paint.box(x-.13+.037*g,horizon-.016-.019*g,.239,.112,.005,.002,'#fff2b9');
  }
  // The hall switch plate, twin rockers and small door chime.
  paint.box(-.996,1.44,.14,.194,.152,.026,white);
  for(const s of [-1,1])paint.box(-.996+s*.041,1.44,.161,.055,.085,.019,'#dcdad7');
  paint.box(-1.06,2.485,.176,.192,.237,.117,putty);
  for(let i=0;i<6;i++)paint.box(-1.06,2.431+i*.023,.239,.143,.008,.011,shadow);
}

function dining(paint:Joinery,oak:Joinery,glow:Joinery){
  // A suspended frame with three bulbs. Lower bulbs sit over the table.
  const x=3.4,z=2.16;
  paint.box(x,2.913,z,.138,.058,1.364,dark);
  for(const s of [-1,1])paint.shaft([x,2.903,z+s*.625],[x,2.614,z+s*.625],.008,dark);
  paint.box(x,2.614,z,.046,.034,1.722,brass);
  for(const s of [-1,0,1]){
    const v=z+.645*s;
    paint.shaft([x,2.624,v],[x,2.302,v],.013,dark);
    paint.shaft([x,2.321,v],[x,2.241,v],.037,brass);
    paint.shaft([x,2.252,v],[x,2.091,v],.106,'#dad2bf',.244,22);
    glow.shaft([x,2.087,v],[x,2.117,v],.229,white,.216,22);
    for(let i=0;i<17;i++){
      const a=i*2*Math.PI/17;
      oak.shaft([x+.107*Math.sin(a),2.252,v+.107*Math.cos(a)],
        [x+.246*Math.sin(a),2.091,v+.246*Math.cos(a)],.007,walnut);
    }
  }
  for(const s of [-1,1])for(const end of [-1,1]){
    const u=x+.514*s,v=z+.594*end;
    paint.box(u,1.031,v,.448,.006,.559,s*end<0?'#738e86':'#c7a78a');
    paint.shaft([u,1.038,v],[u,1.055,v],.112,white,.14,20);
    paint.shaft([u,1.055,v],[u,1.056,v],.11,'#dad9ca',.108,20);
    paint.shaft([u-.17*s,1.034,v+.168],[u-.17*s,1.172,v+.168],.043,marine,.049,12);
    paint.shaft([u-.17*s,1.174,v+.168],[u-.17*s,1.176,v+.168],.039,dark,.039);
    paint.box(u,1.04,v-.181,.208,.009,.037,brass);
  }
  for(let i=0;i<5;i++){
    const a=i*Math.PI*.4;
    const u=x+.085*Math.cos(a),v=z+.085*Math.sin(a);
    paint.shaft([u,1.111,v],[u,1.17,v],.04,i%2?'#da9128':'#e1b63f',.057);
    paint.shaft([u,1.17,v],[u,1.206,v],.057,'#e7a133',.028);
  }
}

export function furnishGallery(root:TransformNode,m:ReturnType<typeof buildHouse>['finishes'],painted:Material,glow:Material){
  const paint=new Joinery(),oak=new Joinery(),textile=new Joinery(),light=new Joinery();
  const tile=new Joinery(),walls=new Joinery();
  paint.box(4.4,2.98,4.66,11.48,.08,9.19,white);
  // A grouted porcelain grid takes the place of the review cutaway's flat plank floor.
  for(let i=0;i<19;i++)for(let j=0;j<15;j++){
    const color=['#fff5df','#f8efde','#fcf7ec','#f9f0e2'][(7*i+j*j)%4];
    tile.box(-.954+.598*i,.242,.416+.608*j,.595,.016,.605,color);
  }
  for(const sign of [-1,1]){
    const x=4.4+5.22*sign,z=4.66+4.065*sign;
    // Base, beaded skirting and continuous crown along side walls.
    for(const [y,h,inset] of [[.321,.129,0],[.391,.027,.01],[2.87,.136,.007],[2.802,.021,.024]]){
      paint.box(x+.391*sign-sign*inset,y,4.66,.07,h,9.132,white);
      const left=y>2?-1.24:.815;
      paint.box((left+10.05)/2,y,z+.442*sign-sign*inset,10.05-left,h,.079,white);
    }
    // White jamb liners and slatted plantation shutters, open toward the garden.
    for(const center of [2.33,6.99]){
      const edge=4.4+sign*5.55;
      paint.box(edge,1.141,center,.264,.068,1.732,white);
      for(let j=0;j<7;j++)paint.box(edge,2.619-.066*j,center,.11,.021,1.51,white);
      for(const d of [-1,1])paint.box(edge,1.946,center+d*.777,.101,1.59,.082,white);
      paint.box(edge,1.947,center,.103,1.59,.048,white);
    }
    for(const x of [4.6,8.51]){
      paint.box(x+.847*sign,1.95,.202,.083,1.696,.109,white);
      paint.box(x,1.923+.759*sign,.202,1.78,.08,.115,white);
    }
  }
  // Corners of the entry retained as open transitions into dining and living.
  walls.box(1.244,1.583,.349,.206,2.68,.49,putty);
  walls.box(1.244,2.743,2.161,.206,.39,3.455,putty);
  walls.box(1.244,1.583,3.894,.206,2.68,.246,putty);
  walls.box(1.244,2.739,6.527,.206,.394,5.046,putty);
  for(const z of [.566,3.795,4.025]){
    paint.box(1.244,1.424,z,.282,2.363,.095,white);
    paint.box(1.244,.318,z,.305,.133,.123,white);
  }
  paint.box(1.244,2.545,2.19,.294,.117,3.546,white);
  paint.box(1.244,2.545,6.54,.294,.117,5.142,white);
  for(const [x,z] of [[0,1.518],[0,5.372],[3.7,6.5],[7.8,2.2],[8.1,6.5]]){
    paint.shaft([x,2.914,z],[x,2.941,z],.169,brass,.171,24);
    light.shaft([x,2.908,z],[x,2.917,z],.146,white,.158,24);
  }
  runner(textile);dropZone(paint,oak,textile);
  wallArt(paint,oak);dining(paint,oak,light);
  plant(paint,.78,1.156,5.525,.695,'#396778');
  plant(paint,5.788,.251,.834,1.429,'#bd7950');
  plant(paint,-.704,.251,8.541,1.222,'#8a775c');
  tile.attach(root,'gallery-tiles',m.plaster);
  walls.attach(root,'gallery-plaster',m.plaster);
  paint.attach(root,'gallery',painted);
  oak.attach(root,'oak',m.wood);
  textile.attach(root,'textile',m.cloth);
  light.attach(root,'interior-light',glow);
}
