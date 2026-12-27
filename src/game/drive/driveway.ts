import { NEIGHBORHOOD } from './neighborhood.ts';
import { lanePoseAt, nearestRoutePoint } from './route.ts';
import { angleDelta, createDriveState, stepDrive } from './simulation.ts';
import type { DriveInput, DriveObstacle, DriveState } from './simulation.ts';
import type { DriveConfig } from './config.ts';
import type { TurnGuide } from './route-guide.ts';

const [garage,street] = NEIGHBORHOOD.home.driveway.points;
const yaw = Math.atan2(street.x - garage.x,street.z - garage.z);
export const PARKED = Object.freeze({x:7,z:garage.z+(7-garage.x)/Math.tan(yaw),yaw});

export function onVan(side:number,forward:number) {
  const c=Math.cos(yaw),s=Math.sin(yaw);
  return {x:PARKED.x+c*side+s*forward,z:PARKED.z-s*side+c*forward};
}

export function fromVan(x:number,z:number) {
  const dx=x-PARKED.x,dz=z-PARKED.z,c=Math.cos(yaw),s=Math.sin(yaw);
  return {side:dx*c-dz*s,forward:dx*s+dz*c};
}

export function parkedDrive(assist:boolean):DriveState {
  return {...createDriveState(assist),...PARKED,routeS:nearestRoutePoint(PARKED.x,PARKED.z,0).s};
}

// The road is lower than the concrete pad. Let both axles leave the apron
// gradually. No jump at the boundary between the drive and the mapped road.
export function apronLift(x:number,z:number){
  const {side,forward}=fromVan(x,z);
  const rise=(along:number)=>Math.max(0,Math.min(1,(15.1-along)/1.6));
  return .031*Math.max(0,Math.min(1,forward+7))*(rise(forward-1.5)+rise(forward+1.5))*Math.max(0,Math.min(1,4.5-Math.abs(side)));
}

export const drivewayGuide:TurnGuide = {
  action:'left', street:'Starpass Court', index:-1, distance:12, instruction:'Left at the curb',
};
const join=lanePoseAt(18.9);
const c1=onVan(0,15), c2={x:join.x-6*Math.sin(join.yaw),z:join.z-6*Math.cos(join.yaw)};
export const drivewayLine=Array.from({length:65},(_,i)=>{
  const t=i/64,b=1-t;
  const axis=(k:'x'|'z')=>b*b*b*PARKED[k]+3*b*b*t*c1[k]+3*b*t*t*c2[k]+t*t*t*join[k];
  return {x:axis('x'),z:axis('z')};
});
export function exitLineIndex(p:{x:number;z:number}){
  let best=Infinity,index=0;
  for (let i=0;i<drivewayLine.length;i++){
    const a=drivewayLine[i],dist=(p.x-a.x)**2+(p.z-a.z)**2;
    if(dist<best){index=i;best=dist;}
  }
  return index;
}

export function stepDriveway(state:DriveState,input:DriveInput,config:DriveConfig,obstacles:readonly DriveObstacle[]){
  // Gentle wheel assistance only on the initial left. Accelerator and brakes
  // belong to the player. A steering input always has full authority.
  const idx=exitLineIndex(state);
  let target=idx;
  const reach=1.5+Math.abs(state.speed)*.38;
  while(target<drivewayLine.length-1 && Math.hypot(drivewayLine[target].x-state.x,drivewayLine[target].z-state.z)<reach)target++;
  const p=drivewayLine[target];
  const delta=angleDelta(Math.atan2(p.x-state.x,p.z-state.z),state.yaw);
  const turn=state.speed<-.01 ? 0 : Math.max(-.93, Math.min(.93, delta*2.7));
  const steer=input.steer || turn;
  // Slow for the stop sign immediately beyond the curb. State.routeS
  // also passes 16 while far away from the street, so gate on the line.
  const stopping=idx>51 && state.routeS>15.8 && !input.steer && state.speed>=0;
  const braking=stopping?Math.max(.18,Math.min(.65,state.speed**2/(2*Math.max(.25,18.45-state.routeS)*config.braking))):0;
  const cap=stopping||state.speed>4.6 ? 0:input.throttle;
  const retreat=fromVan(state.x,state.z).forward < -3.1;
  const next=stepDrive({...state,assist:false},{...input,steer,throttle:cap,brake:retreat?0:Math.max(input.brake,braking)},
    {...config,reverseSpeed:retreat ? 0:2.2,offroadMultiplier:1},obstacles);
  const stopped=stopping&&next.speed<=.08;
  if(stopped)next.speed=next.velocityX=next.velocityZ=0;
  return {state:{...next,assist:state.assist},steer,stopped,joined:
    nearestRoutePoint(next.x,next.z,next.routeS).distance<2.25 &&
    (stopped || next.routeS>=19.5 || Math.abs(input.steer)>.1 || next.routeS<9)};
}

// Two consecutive tight corners leave little time to reorient on a
// keyboard. Carry the optional guidance through the immediate right bend.
export function stepFirstBend(state:DriveState,input:DriveInput,config:DriveConfig,obstacles:readonly DriveObstacle[]){
  const target=lanePoseAt(state.routeS+2.6+Math.abs(state.speed)*.28);
  const delta=angleDelta(Math.atan2(target.x-state.x,target.z-state.z),state.yaw);
  const steer=input.steer || Math.max(-.93,Math.min(.93,delta*2.9));
  const throttle=state.speed<6.5 ? input.throttle:0;
  const next=stepDrive({...state,assist:false},{...input,steer,throttle},config,obstacles);
  return {state:{...next,assist:state.assist},steer,finished:next.routeS>=45 || next.routeS<14 ||
    nearestRoutePoint(next.x,next.z,next.routeS).distance>4};
}
