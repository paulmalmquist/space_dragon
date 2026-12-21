import { onVan, PARKED, apronLift } from './driveway.ts';
import { MINIVAN_DRIVER_EYE } from './minivan-config.ts';
import type { DriveInput } from './simulation.ts';
import { angleDelta } from './simulation.ts';

const clamp=(v:number,a:number,b:number)=>Math.max(a,Math.min(b,v));
const smooth=(n:number)=>{const t=clamp(n,0,1);return t*t*(3-2*t)};
const mix=(a:number,b:number,t:number)=>a+(b-a)*t;
const ease=(a:number,b:number,t:number)=>smooth((t-a)/(b-a));
type Position={x:number;z:number};
const stop=onVan(-1.78,-.43);
const ground=(p:Position)=>.08+.17*ease(10.3,10.79,p.x)*ease(-13,-12,p.z);
const vanY=apronLift(PARKED.x,PARKED.z);
const len=(a:Position,b:Position)=>Math.hypot(a.x-b.x,a.z-b.z);
const lerp=(a:Position,b:Position,t:number)=>({x:mix(a.x,b.x,t),z:mix(a.z,b.z,t)});
type Waypoint=Position&{s:number};

// Corner radii keep the walk clear of the porch columns, palm and bumper.
// Parametrize by distance so a corner, a backstep and an open stretch
// all have the same stride. Lateral freedom narrows through the jamb.
function makePath(){
  const track:Waypoint[]=[{x:19.8,z:-11,s:0}];
  function add(p:Position){
    const a=track[track.length-1];
    track.push({...p,s:a.s+len(a,p)});
  }
  function bend(x:number,z:number,end:Position){
    const a=track[track.length-1],b={x,z};
    for(let i=1;i<=32;i++)add(lerp(lerp(a,b,i/32),lerp(b,end,i/32),i/32));
  }
  add({x:11.03,z:-11});
  bend(9.8,-11,{x:9.8,z:-12.29});
  add({x:9.8,z:-19.6});
  bend(9.8,-20.6,{x:10.36,z:-21.46});
  bend(10.98,-22.3,{x:10.98,z:-23.18});
  add({x:10.98,z:-25.18});
  bend(10.98,-26.34,{x:9.72,z:-26.34});
  add(stop);
  return track;
}
const path=makePath();
export const walkLength=path[path.length-1].s;
export const threshold=19.8-13.34;
const doorStop=threshold-1.04;
export function walkPosition(s:number,side=0){
  let i=1;
  while(i<path.length-1 && path[i].s<s)i++;
  const a=path[i-1],b=path[i],p=lerp(a,b,clamp((s-a.s)/(b.s-a.s),0,1));
  const yaw=Math.atan2(b.x-a.x,b.z-a.z);
  const width=(.32+.20*ease(7.2,9,s)+.24*ease(11,12,s)*(1-ease(15.8,17.3,s)))*(1-ease(walkLength-2.7,walkLength,s));
  const d=width*clamp(side,-1,1);
  return {x:p.x+Math.cos(yaw)*d,z:p.z-Math.sin(yaw)*d};
}

export type DepartureCue='front-open'|'front-close'|'unlock'|'van-open'|'seat'|'van-close'|'belt'|'ignition';
export type DepartureFrame=Position&{
  y:number;yaw:number;pitch:number;fov:number;frontDoor:number;vanDoor:number;inside:number;cabin:number;
  walkSpeed:number;surface:'tile'|'grass'|'concrete';engineOn:boolean;
};
export type WalkAction='door'|'van'|'walk'|'seating'|'drive';

/** A walking and seating action in the same world as the player vehicle.
 * The fixed tick owns progress. No browser timers or navigation are involved. */
export class Departure {
  distance=0;
  private side=0;
  private velocity=0;
  private pace=0;
  private door=0;
  private opening=false;
  private boardingTime=-1;
  private unlocked=false;
  private auto=false;
  private settle=0;
  private standingSide=0;
  private facing=-Math.PI/2;
  private doorDirection=1;
  private cue:(event:DepartureCue)=>void;
  constructor(cue:(event:DepartureCue)=>void=()=>{}){this.cue=cue}
  get automatic(){return this.auto}
  cancelWalk(){this.auto=false}
  get inSeat(){return this.boardingTime>=3.2}
  get action():WalkAction {
    if(this.inSeat)return 'drive';
    if(this.boardingTime>=0)return 'seating';
    if(this.distance>=walkLength-.02)return 'van';
    if(!this.opening&&Math.abs(this.distance-threshold)<1.78)return 'door';
    return 'walk';
  }
  interact(){
    if(this.action==='door'){this.opening=true;this.cue('front-open');}
    else if(this.action==='van'){this.auto=false;this.boardingTime=0;this.cue('van-open');}
    else if(this.action==='walk')this.auto=!this.auto;
  }
  step(input:DriveInput,dt:number){
    if(input.paused||!Number.isFinite(dt)||dt<=0||this.inSeat)return;
    if(this.boardingTime>=0){
      const before=this.boardingTime;
      this.boardingTime=Math.min(3.2,before+dt);
      const sound=(time:number,cue:DepartureCue)=>{if(before<time&&this.boardingTime>=time)this.cue(cue)};
      sound(.87,'seat');sound(1.84,'van-close');sound(2.25,'belt');sound(2.71,'ignition');
      return;
    }
    if(this.opening&&Math.abs(this.distance-threshold)>3.7){
      this.opening=false;this.cue('front-close');
    }
    this.door=clamp(this.door+(this.opening?1:-1)*dt*1.45,0,1);
    const walk=input.throttle-input.brake;
    if(Math.abs(walk)>.05)this.auto=false;
    const travel=this.auto?1:walk;
    const before=this.distance;
    const target=travel*(travel>0?1.92:1.35);
    this.velocity+=clamp(target-this.velocity,-dt*11,dt*11);
    this.distance=clamp(before+this.velocity*dt,0,walkLength);
    // The door swings outwards. Keep room on its outside for the full arc.
    if(this.door<.88){
      if(before<threshold)this.distance=Math.min(this.distance,doorStop);
      else this.distance=Math.max(this.distance,threshold+1.62);
    }
    if(this.distance===before){
      this.velocity=0;
      if(!this.opening||this.door>=.88)this.auto=false;
    }
    this.doorDirection=before<threshold?1:-1;
    this.side=clamp(this.side+input.steer*dt*1.9,-1,1);
    this.standingSide+=(this.side-this.standingSide)*(1-Math.exp(-dt*10));
    this.pace+=Math.abs(this.distance-before)*Math.PI/.78;
    this.settle+=(Math.min(1,Math.abs(this.velocity)) - this.settle)*(1-Math.exp(-dt*12));
    const a=walkPosition(this.distance-.6),b=walkPosition(this.distance+1.3);
    const yaw=Math.atan2(b.x-a.x,b.z-a.z);
    // Keep the van in peripheral view while rounding the rear bumper.
    const glance=ease(16.8,21.5,this.distance)*(1-ease(walkLength-3.6,walkLength,this.distance));
    const direction=yaw+.79*glance;
    const approach=direction+angleDelta(PARKED.yaw+.92,direction)*ease(walkLength-2.1,walkLength,this.distance);
    this.facing+=angleDelta(approach,this.facing)*(1-Math.exp(-dt*8));
    if(!this.unlocked&&this.distance>walkLength-7){this.unlocked=true;this.cue('unlock')}
  }
  get outsideDoor(){return this.doorDirection===-1}
  frame(reduced=false):DepartureFrame{
    const p=walkPosition(this.distance,this.standingSide);
    const bob=reduced?0:this.settle;
    const lookDown=ease(walkLength-3.2,walkLength,this.distance);
    const t=this.boardingTime;
    const inside=1-ease(threshold-1.5,threshold+.8,this.distance);
    const eye:DepartureFrame={...p,y:ground(p)+1.61+.023*Math.sin(this.pace*2)*bob,
      yaw:this.facing+.004*Math.sin(this.pace)*bob,pitch:.076+.24*lookDown,
      fov:1.14,frontDoor:smooth(this.door),vanDoor:0,inside,cabin:0,
      walkSpeed:Math.abs(this.velocity),surface:inside>.5?'tile':Math.abs(this.standingSide)>.9&&p.z<-13&&p.z>-18?'grass':'concrete',engineOn:false};
    if(t<0)return eye;
    const e=MINIVAN_DRIVER_EYE;
    // Duck under the header, cross the sill behind the open door, then
    // settle on the exact camera mount the steering simulation uses.
    const keys=[
      [0,-1.78,1.69,-.43,.92,.316],
      [.58,-1.78,1.66,-.43,1.06,.245],
      [.94,-1.53,1.5,.31,1.29,.19],
      [1.19,-1.03,1.38,.43,1.16,.21],
      [1.46,-.68,1.34,.47,.6,.18],
      [1.86,e.x,e.y+vanY,e.z,0,.035],
    ];
    let i=1;while(i<keys.length-1&&keys[i][0]<t)i++;
    const a=keys[i-1],b=keys[i],u=clamp((t-a[0])/(b[0]-a[0]),0,1);
    const v=(k:number)=>mix(a[k],b[k],u*.66+smooth(u)*.34);
    const aim=1-ease(0,.42,t);
    return {...eye,...onVan(v(1),v(3)),y:v(2),pitch:v(5),
      yaw:PARKED.yaw+v(4)+angleDelta(this.facing,PARKED.yaw+.92)*aim,
      vanDoor:ease(.04,.59,t)*(1-ease(1.50,1.86,t)),cabin:ease(1.1,1.87,t),
      fov:mix(1.14,1.12,ease(.5,1.75,t)),engineOn:t>=2.71,walkSpeed:0};
  }
}
