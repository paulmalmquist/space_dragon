import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import type { Scene } from '@babylonjs/core/scene';
import type { TransformNode } from '@babylonjs/core/Meshes/transformNode';

type Point = [number, number, number];
type Section = [y: number, halfWidth: number, halfDepth: number, z?: number, x?: number];

export const finish = (hex: string, shine = .32, light = 0) => ({
  rgb: Color3.FromHexString(hex).toLinearSpace(), shine, light,
});
type Finish = ReturnType<typeof finish>;
const rounded = (n: number, exponent: number) => Math.sign(n) * Math.pow(Math.abs(n), exponent);

/** Closed horizontal sections form curved armour, soft joint seals and visors.
 * One vertex buffer per articulated part, shared shader for both suits. The
 * two unused texture coordinates store lacquer weight and indicator intensity. */
export class Shell {
  private points: number[] = [];
  private colors: number[] = [];
  private surface: number[] = [];
  private triangles: number[] = [];

  shape(paint: Finish, bands: Section[], exponent = 1, slices = 12) {
    const start = this.points.length/3;
    for (const [y,w,d,z=0,x=0] of bands) {
      for (let j=0; j<slices; j++) {
        const t=j*2*Math.PI/slices;
        this.points.push(x+w*rounded(Math.sin(t), exponent), y, z+d*rounded(Math.cos(t), exponent));
        this.colors.push(paint.rgb.r,paint.rgb.g,paint.rgb.b,1);
        this.surface.push(paint.shine,paint.light);
      }
    }
    const end = start + (bands.length-1)*slices;
    for (let i=start; i<end; i+=slices) {
      for (let j=0; j<slices; j++) {
        const a=i+j, b=i+(j+1)%slices;
        this.triangles.push(a,a+slices,b,b,a+slices,b+slices);
      }
    }
    for (let j=1; j<slices-1; j++) {
      this.triangles.push(start,start+j,start+j+1,end,end+j+1,end+j);
    }
  }

  oval(paint: Finish, [x,y,z]: Point, [w,h,d]: Point, slices = 12, exponent = 1) {
    const steps = Math.max(4,Math.ceil(slices*.5));
    const bands: Section[] = [];
    for (let i=0; i<=steps; i++) {
      const angle=(i/steps-.5)*(Math.PI-.05);
      const r=rounded(Math.cos(angle),exponent);
      bands.push([y+h*rounded(Math.sin(angle),exponent),w*r,d*r,z,x]);
    }
    this.shape(paint,bands,exponent,slices);
  }

  /** Easy to read even when projected to just a few pixels. */
  stripe(paint: Finish, from: Point, to: Point, radius: number) {
    const base=this.points.length/3;
    const a=Vector3.FromArray(from), b=Vector3.FromArray(to);
    const normal=b.subtract(a).normalize();
    const u=Vector3.Cross(normal, Math.abs(normal.y)<.9 ? Vector3.Up() : Vector3.Right()).normalize();
    const v=Vector3.Cross(normal,u);
    for (const center of [a,b]) {
      for(let j=0;j<8;j++){
        const t=j*Math.PI/4;
        const p=center.add(u.scale(radius*Math.cos(t))).add(v.scale(radius*Math.sin(t)));
        this.points.push(p.x,p.y,p.z);
        this.colors.push(paint.rgb.r,paint.rgb.g,paint.rgb.b,1);
        this.surface.push(paint.shine,paint.light);
      }
    }
    for(let j=0;j<8;j++) {
      const i=base+j, k=base+(j+1)%8;
      this.triangles.push(i,i+8,k,k,i+8,k+8);
    }
    for(let j=1;j<7;j++) this.triangles.push(base,base+j,base+j+1,base+8,base+j+9,base+j+8);
  }

  connect(parent: TransformNode, name: string, material: ShaderMaterial, at: Point) {
    const mesh = new Mesh(name, parent.getScene());
    const normals:number[]=[];
    VertexData.ComputeNormals(this.points,this.triangles,normals);
    const data=new VertexData();
    data.positions=this.points;
    data.indices=this.triangles;
    data.normals=normals;
    data.uvs=this.surface;
    data.colors=this.colors;
    data.applyToMesh(mesh);
    mesh.material=material;
    mesh.parent=parent;
    mesh.position.set(...at);
    mesh.isPickable=false;
    return mesh;
  }
}

/** Local enamel response for these small meshes. A broad key, a reflected
 * horizon and narrow highlights keep the visor curved in both play spaces. */
export function suitMaterial(scene: Scene) {
  const material=new ShaderMaterial('assembly.suit',scene,{
    vertexSource:`
      precision highp float;
      attribute vec3 position,normal;
      attribute vec4 color;
      attribute vec2 uv;
      uniform mat4 world,worldViewProjection;
      varying vec3 p,n,albedo;
      varying vec2 finish;
      void main() {
        n=mat3(world)*normal;
        p=(world*vec4(position,1.)).xyz;
        albedo=color.rgb;
        finish=uv;
        gl_Position=worldViewProjection*vec4(position,1.);
      }`,
    fragmentSource:`
      precision highp float;
      varying vec3 p,n,albedo;
      varying vec2 finish;
      uniform vec3 cameraPosition;
      uniform float beam;
      void main() {
        vec3 N=normalize(n), V=normalize(cameraPosition-p);
        vec3 L=normalize(vec3(-.53,.77,-.42));
        vec3 R=reflect(-V,N);
        float facing=clamp(dot(N,V),0.,1.);
        float rim=pow(1.-facing,3.);
        vec3 bounce=mix(vec3(.25,.16,.15),vec3(.54,.69,.87),.5+.5*N.y);
        vec3 light=bounce+vec3(.89,.78,.65)*max(0.,dot(N,L));
        float glint=pow(max(0.,dot(L,R)),46.);
        float strip=smoothstep(.72,.98,dot(R,normalize(vec3(-.53,.78,.04))));
        strip*=1.-smoothstep(.04,.12,abs(R.z-.08));
        vec3 reflection=mix(vec3(.018,.019,.029),vec3(.075,.141,.256),smoothstep(.0,.12,R.y));
        reflection+=vec3(.82,.94,1.)*strip+.88*glint;
        vec3 rgb=albedo*light+finish.x*reflection;
        rgb+=vec3(.66,.86,1.)*rim*(.095+.32*finish.x);
        rgb+=albedo*finish.y*(1.+.36*beam);
        rgb*=mix(.70,1.,smoothstep(0.,.28,p.y));
        gl_FragColor=vec4(pow(rgb,vec3(1./2.2)),1.);
      }`,
  },{
    attributes:['position','normal','uv','color'],
    uniforms:['world','worldViewProjection','cameraPosition','beam'],
  });
  material.setFloat('beam',0);
  return material;
}

/** Vertex alpha shadow carpet with two narrow shoe contacts. */
export function contactShadow(scene: Scene, parent: TransformNode) {
  const positions:number[]=[], colors:number[]=[], indices:number[]=[];
  function oval(x:number,z:number,rx:number,rz:number,alpha:number) {
    const start=positions.length/3;
    for(const radius of [0,.32,.69,1]) {
      for(let i=0;i<20;i++) {
        const angle=i*Math.PI/10;
        positions.push(x+rx*radius*Math.cos(angle),.006,z+rz*radius*Math.sin(angle));
        colors.push(.027,.031,.07,alpha*(1-radius*radius)**3);
      }
    }
    for(let j=0;j<3;j++)for(let i=0;i<20;i++){
      const a=start+j*20+i,b=start+j*20+(i+1)%20;
      indices.push(a,a+20,b,b,a+20,b+20);
    }
  }
  oval(.018,.032,.55,.32,.29);
  for(const side of [-1,1]) oval(side*.102,.041,.147,.216,.65);
  const shadow=new Mesh('assembly.sole-shadow',scene);
  const data=new VertexData();
  data.positions=positions;
  data.indices=indices;
  data.colors=colors;
  data.applyToMesh(shadow);
  shadow.parent=parent;
  shadow.isPickable=false;
  shadow.hasVertexAlpha=true;
  return shadow;
}
