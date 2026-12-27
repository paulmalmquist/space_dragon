import { ROUTE } from './route.ts';
import type { DriveInput } from './simulation.ts';

// The street loop compresses Jog and Lantana. This is a visit from the
// retail district, not a claim about a particular surveyed parking space.
export const gardenStop=ROUTE.checkpoints.find(point=>point.id==='leg-3')!;
export function gardenNearby(s:number){
  return s>=gardenStop.s-155 && s<=gardenStop.s+95;
}
export const fragment={x:1.96,y:1.27,z:32};
const limit=(n:number,a:number,b:number)=>Math.max(a,Math.min(b,n));
const ease=(t:number)=>{const u=limit(t,0,1);return u*u*(3-2*u)};

export class GardenSearch {
  x=0;
  z=0;
  time=0;
  stride=0;
  walking=false;
  automatic=false;
  collected=false;
  foundAt=0;
  get distance(){return Math.hypot(fragment.x-this.x,fragment.z-this.z)}
  get close(){return this.distance<=3.35}
  get focus(){return ease((this.z-24)/6)}
  get hint(){
    if(this.collected)return 'Dragon piece recovered';
    if(this.close)return 'Pick up the dragon piece';
    if(this.z>fragment.z)return 'Back up to the yellow bags';
    if(this.automatic)return 'Stop walking';
    if(this.z<9)return 'Follow the signal past the flowers';
    if(this.z<20)return 'Go through the covered entrance';
    return 'Look for yellow bags on the right';
  }
  interact(){
    if(this.collected)return;
    if(!this.close){this.automatic=!this.automatic;return;}
    this.automatic=false;
    this.collected=true;
    this.foundAt=this.time;
  }
  step(input:DriveInput,dt:number){
    if(input.paused||!Number.isFinite(dt)||dt<=0)return;
    this.time+=dt;
    const z=input.throttle-input.brake, x=input.steer;
    if(Math.abs(z)>.05)this.automatic=false;
    const forward=this.automatic?1:z;
    const length=Math.max(1,Math.hypot(x,forward));
    const oldX=this.x,oldZ=this.z;
    const step=dt*(this.z>26?1.57:2.04)/length;
    this.x=limit(oldX+step*x,-1.36,1.36);
    // Stay at the discovery until the player explicitly collects or walks back.
    this.z=limit(oldZ+step*forward,-1.9,this.collected?37.4:31.94);
    const travel=Math.hypot(this.x-oldX,this.z-oldZ);
    this.walking=travel>.0001;
    this.stride+=travel/.76;
    if(this.automatic&&((this.z>=30.5&&this.close)||!this.walking))this.automatic=false;
  }
}

// A single independent lab find. Never write a campaign reward, replace
// foreign data or increment a count on revisiting the bay.
const findKey='space-dragon.drive.garden.v1';
const findValue='garden-fragment';
type LocalStore=Pick<Storage,'getItem'|'setItem'>;
export function readGardenFind(storage?:LocalStore){
  try{return (storage??window.localStorage).getItem(findKey)===findValue}
  catch{return false}
}
export function saveGardenFind(storage?:LocalStore){
  try{
    const target=storage??window.localStorage;
    if(target.getItem(findKey)===null)target.setItem(findKey,findValue);
    return readGardenFind(target);
  }catch{return false}
}
