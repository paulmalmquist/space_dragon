import type { Scene } from '@babylonjs/core/scene.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial.js';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture.js';
import { Joinery } from './departure-house-batch.ts';

/** A distant landmark seen from Jog Road. The barricaded straight arm and
 * its sidewalks reach z=326.5. Keep the forecourt on the east side of them. */
export function createGardenExterior(scene:Scene):TransformNode {
  const root=new TransformNode('drive.garden-exterior',scene);
  root.position.set(-646,0,344);
  const structure=new Joinery(),box=structure.box.bind(structure);
  const orange='#f8620c', burnt='#bc410c', steel='#444747', concrete='#c9c4b8';
  const glass='#273c43', shadow='#27292b', curb='#aaa89c', white='#f5eddf';
  const lettering=new StandardMaterial('drive.garden-lettering',scene);
  lettering.disableLighting=true;lettering.emissiveColor.setAll(.96);
  if(typeof document!=='undefined'){
    const atlas=new DynamicTexture('drive.garden-type',{width:1024,height:512},scene,true);
    const ctx=atlas.getContext() as unknown as CanvasRenderingContext2D;
    for(const [row,label] of ['HOME DEPOT','GARDEN CENTER','PICKUP','ENTRANCE'].entries()){
      const top=row*128;
      ctx.fillStyle=row===1?'#254e34':'#f45e0e';ctx.fillRect(0,top,1024,128);
      ctx.fillStyle='#fffcf1';ctx.textAlign='center';ctx.font='900 116px Arial, sans-serif';
      ctx.fillText(label,512,top+106,978);
    }
    atlas.update(true);atlas.anisotropicFilteringLevel=4;lettering.diffuseTexture=atlas;
  }
  const labels=new Mesh('drive.garden-lettering',scene);
  const positions:number[]=[],uvs:number[]=[],indices:number[]=[];
  function sign(row:number,x:number,y:number,z:number,w:number,h:number){
    const i=positions.length/3,l=x-w/2,r=x+w/2,t=y+h/2,b=y-h/2,v=1-row*.25;
    positions.push(l,t,z,r,t,z,r,b,z,l,b,z);
    uvs.push(.004,v-.006,.996,v-.006,.996,v-.244,.004,v-.244);
    indices.push(i,i+2,i+1,i,i+3,i+2);
  }

  // Store shell, cast concrete fins, loading bays, fascia and rooftop units.
  box(12,6.2,34,128,12.6,66,'#d6bf9e');
  box(12,12.54,34,129,.34,67,'#8f8171');
  box(12,10.18,.84,128,.86,.49,orange);
  for(let x=-52;x<=76;x+=8){
    box(x,6,.61,.68,12,.86,'#b7a183');
    if(x%24===4)box(x,13.6,10,6,2.1,5,'#98958b');
  }
  for(const x of [-45,-36,-27]){
    box(x,3.04,.16,7,6,.54,steel);
    box(x,2.93,-.16,6.45,5.8,.18,'#817c74');
    for(let j=1;j<6;j++)box(x,j,-.29,6.45,.1,.14,steel);
  }
  box(-36,6.85,-1.6,28,1.18,5.5,orange);
  sign(2,-36,8.48,-.16,12,2.74);
  // Recessed doors, high orange portal, dark soffit and a projecting awning.
  box(0,12.28,-1.25,41,9.4,5,orange);
  box(0,17.05,-1.25,41.5,.4,5.54,burnt);
  sign(0,0,12.52,-3.77,40.75,7.03);
  box(0,4.04,.04,35,8.1,.74,glass);
  for(let x=-16;x<=16;x+=2)box(x,3.6,-.4,.14,7.2,.26,steel);
  for(const side of [-1,1]){
    box(side*18.52,4,-1.76,4.02,8.1,5.3,burnt);
    box(side*18.52,4,-4.45,3.68,8.1,.18,orange);
    box(side*9,3.3,-7.6,.69,6.6,.72,steel);
    box(side*9,.74,-7.6,.83,1.51,.8,'#ffb429');
    sign(3,side*8.6,4.56,-.7,8,1.42);
    for(const dx of [-2.4,0,2.4])box(side*8.6+dx,2,-.72,.17,4,.28,curb);
  }
  box(0,6.68,-4.3,34,1,9.1,steel);
  box(0,6.82,-8.92,34.1,.84,.48,orange);
  box(12,.045,-5.6,129,.17,13.08,concrete);
  for(let x=-49;x<=73;x+=3)box(x,.58,-10.4,.21,1.18,.21,'#f7b823');

  // Outdoor nursery, striped woven shade canopy and a screened water tank.
  box(45,7.9,-4.8,47,.45,11.7,'#344b3b');
  box(45,7.52,-10.61,47,.68,.37,steel);
  box(45,2.45,-4,46,5.12,1.5,'#285433');
  for(let x=22;x<=68;x++){
    box(x,3.89,-10,x%4===2?.25:.073,7.8,.15,steel);
    if(x%4===2){
      box(x,8.26,-4.9,.19,.3,12,steel);
      box(x,1.3,-7.4,3.2,2.6,1.8,x%8===2?'#808431':'#487033');
    }
  }
  for(const y of [1,3.6,6.2])box(45,y,-10,46,.12,.17,steel);
  box(42,7.4,-10.92,26,3.58,.55,steel);
  sign(1,42,7.4,-11.21,25.7,3.32);
  structure.shaft([72,.12,-5],[72,6.38,-5],3.23,'#b4bdba',3.23,14);
  for(const y of [.51,3.6,6.38])structure.shaft([72,y,-5],[72,y+.18,-5],3.31,steel,3.31,14);

  // Lot entrance is east of the closed Jog arm. A clear pedestrian path
  // connects both parking rows to the covered walk along the facade.
  box(46,.004,-50,65,.09,76,'#55585a');
  box(-6,.009,-14.45,83,.1,4.8,'#626367');
  box(21,.063,-50,2.65,.106,76,concrete);
  for(let i=0;i<9;i++)box(21,.125,-21+i,3.8,.016,.42,white);
  for(const x of [14,78])box(x,.16,-50,.29,.28,76,curb);
  for(const [x,width] of [[27,27],[65,26]]){
    box(x,.19,-87,width,.28,1.64,curb);
    for(let j=0;j<8;j++)box(x-width*.43+3.26*j,.6,-86.92,3.32,.9+.31*Math.sin(j*5),1.48,j%2?'#486038':'#426139');
  }
  for(const z of [-76,-55,-34]){
    for(let j=0;j<15;j++){
      const x=26+j*3.33;
      box(x,.064,z,.11,.018,6,white);
      if(j===14||j%4===0||(j*7-z)%5===0)continue;
      const cx=x+1.62+Math.cos(z+j)*.17,cz=z+.44*Math.sin(j*z);
      const paint=['#d9d4c5','#40596d','#a23822','#33383a','#abb3bb'][(j-z)%5];
      const h=j%3===1?1.73:1.44;
      box(cx,.065,cz,1.97,.019,4.46,shadow);
      box(cx,.64,cz,1.93,.77,4.4,paint);
      box(cx,h*.5+.49,cz+.27,1.69,h-1,2.63,glass);
      box(cx,h,cz+.27,1.76,.13,2.67,paint);
      for(const s of [-1,1]){
        box(cx+s*.66,.75,cz-2.21,.46,.21,.044,j%2?white:'#b02915');
        box(cx,.32,cz+s*1.45,1.98,.54,.51,shadow);
      }
    }
    for(const x of [16,74]){
      box(x,.64,z,.84,1.24,.84,curb);box(x,6.1,z,.19,12.2,.19,steel);
      box(x,12.16,z,4.2,.17,.24,steel);
      for(const a of [-1,1])box(x+a*1.72,12.16,z,.98,.35,.71,steel);
    }
  }
  // A road-facing monument remains legible from behind the traffic lights.
  box(21,1.24,-82,12.6,2.52,2,concrete);
  for(const x of [17.2,24.8])box(x,6,-82,.94,12,.88,steel);
  box(21,11.26,-82,14.8,7.7,1.4,steel);
  sign(0,21,12.7,-82.74,14.38,4.39);
  sign(1,21,8.91,-82.74,14.38,2.71);

  const shell=new PBRMaterial('drive.garden-exterior',scene);
  shell.roughness=.84;shell.metallic=.03;
  const mesh=structure.attach(root,'garden-exterior',shell);
  mesh.name='drive.garden-shell';mesh.metadata={castShadow:false};
  const normals:number[]=[];
  VertexData.ComputeNormals(positions,indices,normals);
  Object.assign(new VertexData(),{positions,indices,normals,uvs}).applyToMesh(labels);
  labels.parent=root;labels.material=lettering;labels.isPickable=false;labels.metadata={castShadow:false};
  return root;
}
