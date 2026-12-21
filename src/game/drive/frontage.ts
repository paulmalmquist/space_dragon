import { NEIGHBORHOOD_CONTEXT, neighborhoodContextRoadContains, neighborhoodWaterContains } from './neighborhood-context.ts';
import { NEIGHBORHOOD } from './neighborhood.ts';
import { nearestRoutePoint, ROUTE } from './route.ts';
import { junctionRoadContains } from './junctions.ts';

export type Tree = {kind:'canopy'|'palm'|'hedge';x:number;z:number;height:number;seed:number;yaw:number};
const random=(n:number)=>{const v=Math.sin(n*35.43)*50178.63;return v-Math.floor(v);};

/** Estimated landscaping. Vary height and setback along the first leg of
 * the route. Exclude driveways, walking paths, turn sight lines and water. */
export function plantFrontage(){
  const result:Tree[]=[];
  const lots=NEIGHBORHOOD_CONTEXT.lots;
  function add(x:number,z:number,seed:number,kind:Tree['kind'],height:number,yaw:number){
    if (underRoof(x,z)||Math.hypot(x-NEIGHBORHOOD.culdesac.x,z-NEIGHBORHOOD.culdesac.z)<14 ||
      neighborhoodContextRoadContains(x,z,2.2)||neighborhoodWaterContains(x,z,2)||
      junctionRoadContains(x,z,2.1))return;
    const p=nearestRoutePoint(x,z),section=ROUTE.sections[p.sectionIndex];
    if(p.distance<section.laneWidth*section.lanes+section.medianWidth/2+4.6)return;
    if(NEIGHBORHOOD.junctions.some(j=>Math.hypot(j.x-x,j.z-z)<12))return;
    if(result.some(tree=>Math.hypot(tree.x-x,tree.z-z)<(tree.kind==='hedge'||kind==='hedge'?2.1:5.4)))return;
    for(const lot of lots){
      const dx=x-lot.x,dz=z-lot.z,lx=dx*Math.cos(lot.yaw)-dz*Math.sin(lot.yaw),lz=dx*Math.sin(lot.yaw)+dz*Math.cos(lot.yaw);
      if(Math.abs(lx)<9.3&&Math.abs(lz)<7.4)return;
      if(lz<-6&&lz>-7-lot.driveLength&&lx>-.55&&lx<8.2)return;
    }
    result.push({x,z,kind,height,yaw,seed});
  }
  for(const lot of lots){
    const {x,z,seed,yaw}=lot;
    const near=nearestRoutePoint(x,z);
    if(near.distance>88||near.s>395&&near.s<ROUTE.length-230)continue;
    const u=Math.cos(yaw),v=Math.sin(yaw);
    const place=(a:number,b:number,i:number,kind:Tree['kind'],height:number)=>
      add(x+u*a+v*b,z-v*a+u*b,seed+i,kind,height,yaw+random(seed+i)*.25);
    const palm=random(seed+7)>.38;
    place(-9.55,-4-random(seed+8)*4,201,palm?'palm':'canopy',7.7+random(seed)*4.3);
    place(9.64,1+random(seed+9)*4,202,'canopy',9+random(seed+3)*4.5);
    if(near.distance<49) {
      place(-5+random(seed+6)*8,10,203,'canopy',10+random(seed+6)*4);
      // The inside corner of the first bend backs onto the walking path.
      const hedgeFront = seed === 11206577 ? -6.62 : -9;
      for(let j=0;j<3;j++)place(-9.8,hedgeFront+j*2.95,211+j,'hedge',1.06+random(seed+j)*.32);
    }
  }
  // Frame the first right turn with the open grass and palms seen beyond it.
  for(const [i,[x,z]] of [[-5,-31],[3,-34],[-27,-25],[-37,-23],[-8,-51],[-34,-50],[-46,-53],
    [-42,-63],[-12,-71],[-26,-74],[0,-65],[-52,-27],[-61,-24],[-75,-21],[-92,-24],[-109,-29]].entries()){
    add(x,z,8600+i,i%4===3?'canopy':'palm',7.4+random(i)*4.85,i*.82);
  }
  // Hand-placed breaks between lots and the far banks frame the view from
  // the driver's seat. Leave the open water, stop signs and gate itself clear.
  const groups = [
    // Across the lake at the end of Green Island.
    [[-241,-20],[-249,-24],[-244,-32],[-241,-46],[-242,-55],[-236,-65],[-240,-73],
      [-229,-84],[-233,-95],[-221,-104],[-211,-117],[-212,-128],[-208,-135],[-201,-134]],
    // Beside the collector and the entrance to the divided road.
    [[-161,-49],[-165,-55],[-158,-75],[-155,-92],[-151,-112],[-153,-147],
      [-163,-179],[-174,-177],[-186,-176],[-213,-174],[-237,-171],[-251,-175],
      [-112,-194],[-101,-190],[-110,-216],[-116,-249],[-93,-229],[-110,-264]],
    // Far side of the main road, beyond moving traffic and signal heads.
    [[-101,-321],[-118,-317],[-127,-323],[-141,-324],[-151,-318],[-162,-324],
      [-179,-319],[-201,-323],[-214,-329],[-226,-324]],
    // Through the gaps in the rows to either side of the court.
    [[-29,-85],[-10,-76],[7,-74],[12,-86],[35,-69],[-46,-89],[-54,-105],
      [-74,-96],[-83,-76],[-82,-98],[-68,-129],[-26,-135]],
  ];
  for(const [group,sites] of groups.entries())for(const [i,[x,z]] of sites.entries()){
    const seed=9200+group*100+i,palm=random(seed+43)>.75;
    add(x,z,seed,palm?'palm':'canopy',(palm?10:8)+random(seed)*6,random(seed+3)*Math.PI*2);
  }
  return result;
}

/** Compact lots have a 15 m setback to the asphalt. Match the actual depth
 * of the varied shells. The three hand-fitted court lengths stay independent. */
export function apronLength(depth:number,specified:number){
  return specified===7.6 ? 15.1-depth/2 : specified;
}

/** Offset to the outside of the inbound lane as well as the outbound bend.
 * A symmetric 6.8 m offset put the first six posts in opposing traffic. */
export function gateFenceX(side:number) { return side<0 ? -15.2 : 9.4; }

/** Check the older roadside generator, the estimated lots and garden trees
 * against one another. Side setbacks alone miss a rotating roof corner. */
export function underRoof(x:number,z:number) {
  const home=NEIGHBORHOOD.home;
  if(Math.abs(x-home.x)<6.1&&Math.abs(z-home.z)<6.9)return true;
  if(Math.abs(x-home.garage.x)<5&&Math.abs(z-home.garage.z)<4.3)return true;
  return NEIGHBORHOOD_CONTEXT.lots.some(site=>{
    const a=x-site.x,b=z-site.z;
    if(Math.abs(a)>13||Math.abs(b)>13)return false;
    const c=Math.cos(site.yaw),s=Math.sin(site.yaw);
    return Math.abs(a*c-b*s)<9.35&&Math.abs(a*s+b*c)<7.5;
  });
}
