import type { ContextPoint } from './neighborhood-context.ts';

const tau = Math.PI*2;
const byte=(v:number)=>Math.round(Math.max(0,Math.min(v,255)));

/** A 32 m field over the 2.51 m grass scan. Integer periods in both axes
 * keep the mower passes and drying patches continuous between tiles. */
export function turfLight(u:number,v:number) {
  const x=u*tau, z=v*tau;
  const wet=.47*Math.sin(x+2*z)+.27*Math.sin(3*x-4*z)+.17*Math.cos(7*x+5*z)+.09*Math.sin(15*x-14*z);
  const line=Math.tanh(2.2*Math.sin(13*x+z+.28*Math.sin(z*2)+.13*Math.sin(7*z+x)));
  const tooth=Math.sin(27*x+2*z+.7*Math.sin(z));
  const light=194+36*wet+12*line+4*tooth;
  return [byte(light+14*wet),byte(light-10*wet),byte(light-19*wet)];
}

export function turfMap(size:number) {
  const data=new Uint8Array(size*size*4);
  for(let z=0;z<size;z++)for(let x=0;x<size;x++){
    const i=(z*size+x)*4,[r,g,b]=turfLight(x/size,z/size);
    data[i]=r;data[i+1]=g;data[i+2]=b;data[i+3]=255;
  }
  return data;
}

/** A continuous water normal field. Unlike a diagonal crop of a sine wave
 * every ripple has a matching phase along the opposite texture edge. */
export function waveNormal(u:number,v:number){
  const x=u*tau,z=v*tau;
  const a=.084*Math.sin(4*x+z+.42*Math.sin(3*z))+.044*Math.sin(9*x-7*z)+.033*Math.cos(17*x+9*z);
  const b=.078*Math.cos(7*z-2*x+.24*Math.cos(3*x))+.049*Math.sin(11*z+5*x)+.028*Math.cos(18*z-9*x);
  return [byte(128+127*a),byte(128+127*b),byte(128+127*Math.sqrt(1-a*a-b*b))];
}

/** Unit outward bisectors join adjacent bank strips even at concave corners.
 * Clipping the miter avoids long spikes where the shoreline doubles back. */
export function shoreline(points:readonly ContextPoint[]) {
  const orientation=Math.sign(points.reduce((sum,a,i)=>{
    const b=points[(i+1)%points.length];return sum+a.x*b.z-a.z*b.x;
  },0));
  const normals=points.map((a,i)=>{
    const b=points[(i+1)%points.length];
    const scale=orientation/(Math.hypot(b.x-a.x,b.z-a.z)||1);
    return {x:(b.z-a.z)*scale,z:(a.x-b.x)*scale};
  });
  return points.map((a,i)=>{
    const left=normals[(i+points.length-1)%points.length],right=normals[i];
    const dx=left.x+right.x,dz=left.z+right.z;
    const scale=1/Math.max(.6,dx*right.x+dz*right.z);
    return {x:a.x,z:a.z,nx:dx*scale,nz:dz*scale};
  });
}
