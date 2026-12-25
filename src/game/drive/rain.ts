import { ROUTE, NEIGHBORHOOD_ROUTE } from './route.ts';

/** The phone movie shows unstriped housing streets, double yellow on the
 * gate approach and white margins on the main roads. The exact change of
 * paint within each junction is an estimate. Keep the shared return bare. */
export function striping(s:number) {
  const home=s<ROUTE.sections[0].endS || s>=NEIGHBORHOOD_ROUTE.returnMappedStartS;
  const approach=home && s>=ROUTE.turns[1].exitS! && s<NEIGHBORHOOD_ROUTE.gateS-21;
  return {edge:!home,center:!home||approach};
}

/** Non-repeating width along the gutter in metres. Strip ends collapse
 * gradually at dry high spots. Sampling in route coordinates joins chunks. */
export function rainEdge(s:number,side:number) {
  const t=s+side*295.6;
  return .018+.43*Math.max(0, .21+.49*Math.sin(.19*t)+.27*Math.sin(.58*t)+.16*Math.sin(1.15*t));
}

const mix=(a:number,b:number,t:number)=>a+(b-a)*t;
const smooth=(x:number)=>x*x*(3-2*x);
function noise(u:number,v:number,n:number,m:number){
  const x=u*n,z=v*m,i=Math.floor(x),j=Math.floor(z);
  function sample(dx:number,dz:number) {
    let h=Math.imul((i+dx)%n+11,0x3d20adea)^Math.imul((j+dz)%m+31,0x05526c56);
    h=Math.imul(h^(h>>>16),0x45d9f3b);
    return ((h^(h>>>16))>>>0)/4294967296;
  }
  const a=smooth(x-i),b=smooth(z-j);
  return mix(mix(sample(0,0),sample(1,0),a),mix(sample(0,1),sample(1,1),a),b);
}

/** Two channels for a thin film on the existing measured asphalt maps.
 * Broad drying patches and fine broken edges. All octaves join at the seams. */
export function clearCoatMap(size:number) {
  const map=new Uint8Array(size*size*4);
  for(let y=0;y<size;y++)for(let x=0;x<size;x++){
    const u=x/size,v=y/size;
    const a=noise(u,v,7,9)*.56+noise(u,v,15,21)*.28+noise(u,v,47,47)*.13+noise(u,v,94,113)*.03;
    const film=smooth(Math.max(0,Math.min(1,(a-.38)*4.7)));
    const i=(y*size+x)*4;
    map[i]=Math.round(30+217*film);map[i+1]=Math.round(244-190*film);
    map[i+2]=0;map[i+3]=255;
  }
  return map;
}
