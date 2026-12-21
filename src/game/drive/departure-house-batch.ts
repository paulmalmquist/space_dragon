import { Color3, Vector3 } from '@babylonjs/core/Maths/math.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import type { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Material } from '@babylonjs/core/Materials/material.js';

export type P = [number, number, number];

/** A single draw per finish. UVs are measured in metres, including on trim.
 * Keep colour in linear space so the house can use the same daylight as the road. */
export class Joinery {
  private positions:number[]=[];
  private indices:number[]=[];
  private colors:number[]=[];
  private uvs:number[]=[];
  private pigments=new Map<string,Color3>();

  face(color:string, points:P[], shade=1) {
    let c=this.pigments.get(color);
    if (!c) { c=Color3.FromHexString(color).toLinearSpace(); this.pigments.set(color,c); }
    const first=this.positions.length/3;
    const [a,b,d]=points.map(p=>Vector3.FromArray(p));
    const n=Vector3.Cross(b.subtract(a),d.subtract(a));
    const side=Math.abs(n.x)>Math.max(Math.abs(n.y),Math.abs(n.z));
    const top=Math.abs(n.y)>Math.max(Math.abs(n.x),Math.abs(n.z));
    for(const [x,y,z] of points) {
      this.positions.push(x,y,z);
      this.uvs.push(side?z:x,top?z:y);
      this.colors.push(c.r*shade,c.g*shade,c.b*shade,1);
    }
    for(let i=1;i<points.length-1;i++)this.indices.push(first,first+i+1,first+i);
  }
  private bridge(a:P[],b:P[],color:string) {
    this.face(color,[...a].reverse(),.82);
    this.face(color,b);
    for(let i=0;i<a.length;i++){
      const j=(i+1)%a.length;
      this.face(color,[a[i],a[j],b[j],b[i]]);
    }
  }
  box(x:number,y:number,z:number,w:number,h:number,d:number,color:string) {
    const ly=y-h/2,hy=y+h/2,lz=z-d/2,hz=z+d/2;
    const end=(u:number):P[]=>[[u,ly,lz],[u,hy,lz],[u,hy,hz],[u,ly,hz]];
    this.bridge(end(x-w/2),end(x+w/2),color);
  }
  shaft(a:P,b:P,r:number,color:string,endRadius=r,count=10) {
    const axis=Vector3.FromArray(b).subtract(Vector3.FromArray(a)).normalize();
    const u=Vector3.Cross(axis,Math.abs(axis.y)>.92?Vector3.Right():Vector3.Up()).normalize();
    const v=Vector3.Cross(axis,u);
    const ring=(p:P,radius:number):P[]=>Array.from({length:count},(_,i)=>{
      const angle=2*Math.PI*i/count;
      const q=Vector3.FromArray(p).addInPlace(u.scale(radius*Math.cos(angle))).addInPlace(v.scale(radius*Math.sin(angle)));
      return [q.x,q.y,q.z];
    });
    this.bridge(ring(a,r),ring(b,endRadius),color);
  }
  attach(parent:TransformNode,name:string,material:Material,castShadow=false){
    const mesh=new Mesh('drive.home.'+name,parent.getScene());
    const normals:number[]=[];
    VertexData.ComputeNormals(this.positions,this.indices,normals);
    Object.assign(new VertexData(),{positions:this.positions,indices:this.indices,uvs:this.uvs,normals,colors:this.colors}).applyToMesh(mesh);
    mesh.parent=parent;mesh.material=material;mesh.isPickable=false;mesh.receiveShadows=true;
    mesh.metadata={neighborhood:true,castShadow};
    return mesh;
  }
}
