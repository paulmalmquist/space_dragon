import { Color3 } from '@babylonjs/core/Maths/math';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { Scene } from '@babylonjs/core/scene';

export type P = [number, number, number];
export const TAU = 2 * Math.PI;
export const up:P=[0,1,0], front:P=[0,0,-1], right:P=[1,0,0];
export const plus=(p:P, d:P, s=1):P => [p[0]+s*d[0], p[1]+s*d[1], p[2]+s*d[2]];
export const cross=(p:P,q:P):P => [p[1]*q[2]-p[2]*q[1],p[2]*q[0]-p[0]*q[2],p[0]*q[1]-p[1]*q[0]];
export function dir(p:P) {
  const length=Math.hypot(...p)||1;
  return p.map(c=>c/length) as P;
}
function frame(axis:P) {
  const u=dir(cross(axis,Math.abs(axis[1])>.96 ? right : up));
  const v=cross(axis,u);
  return (a:number):P=>[0,1,2].map(k=>Math.cos(a)*u[k]+Math.sin(a)*v[k]) as P;
}

export const glow = 2, turf = 3, sand = 4, sky = 5;

// Vertex colours allow the many individual painted details to share a single
// material. Sunlight and bounce stay fixed in the world as the toys move.
export function yardPaint(scene:Scene, transparent=false) {
  const material=new ShaderMaterial('yard.enamel',scene,{
    vertexSource:`
      precision highp float;
      attribute vec3 position, normal;
      attribute vec4 color;
      attribute vec2 uv;
      uniform mat4 world, worldViewProjection;
      varying vec3 W,N;
      varying vec4 paint;
      varying vec2 finish;
      void main(){
        W=(world*vec4(position,1.)).xyz;
        N=mat3(world)*normal;
        paint=color;
        finish=uv;
        gl_Position=worldViewProjection*vec4(position,1.);
      }`,
    fragmentSource:`
      precision highp float;
      varying vec3 W,N;
      varying vec4 paint;
      varying vec2 finish;
      uniform vec3 cameraPosition;
      float hash(vec2 p) {
        vec3 s=fract(p.xyx*vec3(.1031,.103,.0973));
        s+=dot(s,s.yzx+33.33);
        return fract((s.x+s.y)*s.z);
      }
      void main(){
        vec3 v=normalize(cameraPosition-W);
        float k=finish.x;
        if(k>4.5) {
          vec3 air=mix(vec3(1.,.935,.804), vec3(.295,.716,.95), smoothstep(-.04,.42,-v.y));
          float sunset=pow(max(0.,dot(-v,normalize(vec3(-.68,.42,1.)))),7.);
          gl_FragColor=vec4(air+vec3(.24,.125,.05)*sunset,1.);
          return;
        }
        vec3 c=paint.rgb;
        if(k>2.5){
          vec2 p=W.xz;
          float rough=hash(floor(p*142.))*.11+hash(floor(p*55.))*.047;
          c*=.91+rough;
          if(k<3.5){
            c*=.95+.05*step(.5,fract(p.x*.27));
            c*=1.-.24*smoothstep(4.7,8.2,length(p));
          }
        }
        vec3 n=normalize(N);
        vec3 sun=normalize(vec3(-.61,.83,-.42));
        float key=max(0.,dot(sun,n));
        float hemi=.5+.5*n.y;
        vec3 light=mix(vec3(.56,.48,.47),vec3(.78,.855,.965),hemi)+vec3(.41,.35,.246)*key;
        vec3 lit=c*light*finish.y;
        float gloss=k>1.5 ? 0. : k;
        vec3 h=normalize(v+sun);
        float spec=pow(max(0.,dot(n,h)),mix(10.,75.,gloss));
        float rim=pow(1.-abs(clamp(dot(v,n),-1.,1.)),3.);
        lit+=gloss*(spec*vec3(.65,.59,.47)+rim*vec3(.25,.33,.39));
        if(k>1.5 && k<2.5) lit=c;
        gl_FragColor=vec4(mix(lit,vec3(1.,.945,.83),smoothstep(10.,34.,length(cameraPosition-W))*.57),paint.a);
      }`
  },{attributes:['position','normal','color','uv'], uniforms:['world','worldViewProjection','cameraPosition'],needAlphaBlending:transparent});
  material.backFaceCulling=false;
  material.disableDepthWrite=transparent;
  return material;
}

/** One indexed buffer per joint or static group. All normals point out of the
 * object, even on the interior of a bent slide. Radii are in metres. */
export class Forms {
  private xyz:number[]=[];
  private normals:number[]=[];
  private colors:number[]=[];
  private indices:number[]=[];
  private uv:number[]=[];
  private palette=new Map<string,Color3>();

  vertex(p:P,n:P,colour:string,finish=.22,occlusion=1,opacity=1) {
    let c=this.palette.get(colour);
    if(!c){c=Color3.FromHexString(colour);this.palette.set(colour,c);}
    const i=this.xyz.length/3;
    this.xyz.push(...p);this.normals.push(...n);this.uv.push(finish,occlusion);
    this.colors.push(c.r,c.g,c.b,opacity);
    return i;
  }
  quad(a:number,b:number,c:number,d:number) {
    this.indices.push(a,b,c,a,c,d);
  }
  face(corners:P[],normal:P,colour:string,finish=.22,occlusion=1) {
    const start=this.xyz.length/3;
    for(const p of corners)this.vertex(p,normal,colour,finish,occlusion);
    for(let i=2;i<corners.length;i++)this.indices.push(start,start+i-1,start+i);
  }
  box(p:P,span:P,colour:string,finish=.22,occlusion=1) {
    for(let k=0;k<3;k++)for(const sign of [-1,1]){
      const n:P=[0,0,0];n[k]=sign;
      const corners=Array.from({length:4},(_,i):P=>{
        const v=plus(p,n,span[k]/2);
        const a=(k+1)%3,b=(k+2)%3;
        v[a]+=span[a]*(i===1||i===2 ? .5 : -.5);
        v[b]+=span[b]*(i>1 ? .5 : -.5);
        return v;
      });
      this.face(corners,n,colour,finish,occlusion);
    }
  }
  rod(a:P,b:P,r:number,c:string,finish=.48,sides=12,far=r) {
    const axis=plus(b,a,-1),len=Math.hypot(...axis);
    if(len<.00001)return;
    const n=dir(axis),around=frame(n);
    const bottom:P[]=[],top:P[]=[];
    const start=this.xyz.length/3;
    for(let i=0;i<sides;i++){
      const radial=around(i*TAU/sides);
      const normal=dir(plus(radial,n,(r-far)/len));
      const p=plus(a,radial,r),q=plus(b,radial,far);
      bottom.push(p);top.push(q);
      this.vertex(p,normal,c,finish,.94);
      this.vertex(q,normal,c,finish);
      const h=start+2*i,j=start+2*((i+1)%sides);
      this.quad(h,h+1,j+1,j);
    }
    this.face(bottom,[-n[0],-n[1],-n[2]],c,finish);
    this.face(top,n,c,finish);
  }
  ball(p:P,r:P,c:string,finish=.42,n=12) {
    const start=this.xyz.length/3;
    const steps=Math.max(4,Math.floor(n*.57));
    for(let i=0;i<=steps;i++){
      const a=(i/steps-.5)*Math.PI;
      for(let j=0;j<n;j++){
        const b=TAU*j/n, x=Math.cos(a)*Math.sin(b), y=Math.sin(a), z=Math.cos(a)*Math.cos(b);
        this.vertex([p[0]+x*r[0],p[1]+y*r[1],p[2]+z*r[2]],dir([x/r[0],y/r[1],z/r[2]]),c,finish,.91+.09*y);
        if(i<steps){
          const u=start+i*n+j,v=start+i*n+(j+1)%n;
          this.quad(u,v,v+n,u+n);
        }
      }
    }
  }
  ring(p:P,n:P,r:number,w:number,c:string,finish=.55,segments=28,fraction=1) {
    const around=frame(n),sides=7;
    const start=this.xyz.length/3;
    for(let i=0;i<=segments;i++){
      const radial=around(i*TAU*fraction/segments);
      const centre=plus(p,radial,r);
      for(let j=0;j<sides;j++){
        const a=TAU*j/sides;
        const norm=plus(plus([0,0,0],radial,Math.cos(a)),n,Math.sin(a));
        this.vertex(plus(centre,norm,w),norm,c,finish);
        if(i<segments){
          const u=start+i*sides+j,v=start+i*sides+(j+1)%sides;
          this.quad(u,v,v+sides,u+sides);
        }
      }
    }
  }
  // Soft contact patches on the turf and sand. The outer two rings feather to zero.
  shade(p:P,x:number,z:number,alpha=.35,colour='#1d2b3b',yaw=0) {
    const count=18,start=this.xyz.length/3;
    const levels=[[0,1],[.54,.75],[.79,.25],[1,0]];
    for(let i=0;i<levels.length;i++){
      const [r,weight]=levels[i];
      for(let j=0;j<count;j++){
        const a=TAU*j/count;
        const dx=x*r*Math.cos(a),dz=z*r*Math.sin(a);
        this.vertex([p[0]+dx*Math.cos(yaw)-dz*Math.sin(yaw),p[1],p[2]+dx*Math.sin(yaw)+dz*Math.cos(yaw)],up,colour,glow,1,weight*alpha);
        if(i<levels.length-1){
          const u=start+i*count+j,v=start+i*count+(j+1)%count;
          this.quad(u,v,v+count,u+count);
        }
      }
    }
  }
  mesh(scene:Scene,material:ShaderMaterial,name:string) {
    const mesh=new Mesh('yard.'+name,scene);
    const data=new VertexData();
    Object.assign(data,{positions:this.xyz,normals:this.normals,indices:this.indices,colors:this.colors,uvs:this.uv});
    data.applyToMesh(mesh);
    mesh.material=material;
    mesh.isPickable=false;
    return mesh;
  }
}
