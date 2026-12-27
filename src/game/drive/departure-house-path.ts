import { NEIGHBORHOOD } from './neighborhood.ts';
import { pointAtDistance } from './route.ts';

/** Join the skew drive to the *edge* of the street. A rectangle ended
 * inside one lane at one corner and above the grass at its other corner. */
export function drivewaySections(){
  const {width,points:[garage,end]}=NEIGHBORHOOD.home.driveway;
  const length=Math.hypot(end.x-garage.x,end.z-garage.z);
  const along=(end.x-garage.x)/length, across=(end.z-garage.z)/length;
  function driveAt(distance:number){
    return [-1,1].map(side=>({
      x:garage.x+distance*along-side*across*width/2,
      y:.078, z:garage.z+distance*across+side*along*width/2,
    }));
  }
  // The garden edge is first in every pair, so the ribbon never crosses itself.
  const throat=(offset:number,height:number)=>[8,16].map(s=>{
    const p=pointAtDistance(s);
    return {x:p.x-Math.cos(p.yaw)*offset,y:height,z:p.z+Math.sin(p.yaw)*offset};
  });
  return [driveAt(-.1),driveAt(3.9),driveAt(7.36),driveAt(10.84),driveAt(13.14),
    throat(8.7,.078),throat(6.7,.078),throat(3.475,.022)];
}

export function clearEntryPlant(x:number,z:number){
  // Leave the accessible walk and its turn into the driveway free of trunks.
  if(x>8.5&&x<11.1&&z> -22.9&&z< -9.67)return false;
  if(x< -8.8||x>14.7)return true;
  return Math.abs(z-(-25+(13.95-x)*2/21.15))>4.48;
}
