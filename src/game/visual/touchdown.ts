import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import type { Scene } from '@babylonjs/core/scene';

/** One short-lived draw. Position stores radial velocity, rise and depth,
 * color holds size, delay, type and lifetime. Quads are camera-facing but
 * move in world space, so furniture and the capsule can occlude them. */
export function touchdownMist(scene: Scene) {
  const mesh = new Mesh('arrival.scatter',scene);
  const data = new VertexData();
  const positions:number[] = [], colors:number[] = [], uvs:number[] = [], indices:number[] = [];
  let seed=1712;
  const sample=()=> (seed=seed*16807%2147483647)/2147483647;
  for(let n=0;n<168;n++){
    const plume = n<38, dust = n>=38 && n<97;
    const angle = n*2.399963, speed=1.3+sample()*3.65;
    const size = plume ? .64+sample()*.63 : dust ? .23+sample()*.55 : .012+sample()*.039;
    const delay = plume ? n*.007 : sample()*.09;
    const life = plume ? .32 : .43+sample()*.64;
    const rise = sample() * (dust ? 1.04 : 4.2) + .35;
    for (const [u,v] of [[-1,-1],[1,-1],[1,1],[-1,1]]) {
      positions.push(Math.cos(angle)*speed,rise,Math.sin(angle)*speed);
      colors.push(size,delay,plume ? 0 : dust ? 1 : 2,life);
      uvs.push(u,v);
    }
    const i=4*n;
    indices.push(i,i+1,i+2,i,i+2,i+3);
  }
  Object.assign(data,{positions,colors,uvs,indices});
  data.applyToMesh(mesh);
  const material = new ShaderMaterial('arrival.mist',scene,{
    vertexSource: `
      precision highp float;
      attribute vec3 position;
      attribute vec4 color;
      attribute vec2 uv;
      uniform mat4 view,projection;
      uniform float age;
      varying vec2 point;
      varying vec4 light;
      void main() {
        float t=age-color.y;
        float left=max(-t,0.);
        vec3 center=vec3(3.5,.042,0.);
        float radius=color.x;
        if(color.z<.5) {
          center+=vec3(3.15*left,1.14+9.45*left+3.7*left*left,-1.84*left);
          center.xz+=position.xz*.12;
          light=vec4(.14,.71,1.,.31*(1.-smoothstep(.0,.31,age)));
        } else {
          float a=max(0.,t);
          float arc=1.-smoothstep(color.w*.2,color.w,a);
          center.xz+=normalize(position.xz)*.77;
          if(color.z<1.5){
            center.xz+=position.xz*(1.-exp(-3.4*a))*.56;
            center.y+=position.y*a;
            radius*=.7+1.43*a;
            light=vec4(.51,.78,.94,.31*arc);
          } else {
            center+=position*a;
            center.y-=4.9*a*a;
            light=vec4(1.,.73,.35,1.5*arc);
          }
          light.a*=step(0.,t)*step(0.,center.y);
        }
        point=uv;
        vec4 eye=view*vec4(center,1.);
        eye.xy+=uv*radius;
        gl_Position=projection*eye;
      }`,
    fragmentSource: `
      precision highp float;
      varying vec2 point;
      varying vec4 light;
      void main(){
        float fade=max(0.,1.-length(point));
        gl_FragColor=vec4(light.rgb,fade*fade*light.a);
      }`
  }, {attributes:['position','color','uv'],uniforms:['view','projection','age'],needAlphaBlending:true});
  material.alphaMode=1;
  material.backFaceCulling=false;
  material.disableDepthWrite=true;
  mesh.material=material;
  mesh.isPickable=false;
  mesh.alwaysSelectAsActiveMesh=true;
  mesh.setEnabled(false);
  return (age:number|null)=>{
    const visible=age!==null && age>=-.5 && age<1.16;
    if (visible !== mesh.isEnabled()) mesh.setEnabled(visible);
    if (visible) material.setFloat('age',age!);
  };
}
