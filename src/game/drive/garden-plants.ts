import { Color3 } from '@babylonjs/core/Maths/math.js';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture.js';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import type { Material } from '@babylonjs/core/Materials/material.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import type { Scene } from '@babylonjs/core/scene.js';

type Point = [number,number,number];
const tau = Math.PI*2;
const white = Color3.White();
const tint = (hex:string) => Color3.FromHexString(hex).toLinearSpace();
function seeded(seed:number) {
  return () => ((seed = (Math.imul(1664525,seed)+1013904223) >>> 0) / 4294967296);
}

const varieties = [
  ['Marigold', '3.98', '#ce5307','#ffb516','#ffe969'],
  ['Geranium', '5.98', '#920622','#fa2031','#ff7960'],
  ['Vinca', '3.98', '#c8bcb1','#fff6ee','#fffefa'],
  ['Petunia', '4.98', '#7b1153','#d92478','#ff9ecb'],
  ['Boxwood', '14.98'], ['Croton', '12.98'], ['Canna', '9.98'], ['Dracaena', '16.98'],
];

/** Each plant has several sunk stems, separate leaf masses and a crown. Paint
 * cutouts only once, including the tiny markings on the plastic and shelf tags. */
function nurseryAtlas(scene:Scene) {
  const texture = new DynamicTexture('garden.nursery',2048,scene,true);
  const ctx = texture.getContext() as unknown as CanvasRenderingContext2D;
  const random = seeded(48627);
  const fill = (paint:string|CanvasGradient,x:number,y:number,w:number,h:number) => {
    ctx.fillStyle=paint;ctx.fillRect(x,y,w,h);
  };
  function tile(i:number,draw:()=>void,span=1) {
    ctx.save();ctx.translate(i%8*256,Math.floor(i/8)*256);
    ctx.beginPath();ctx.rect(0,0,span*256,256);ctx.clip();draw();ctx.restore();
  }
  function leaf(x:number,y:number,len:number,r:number,angle:number,kind:number,sun:number) {
    ctx.save();ctx.translate(x,y);ctx.rotate(angle);
    const colors = [
      ['#193424','#43742f','#9fbd4b'],['#133525','#417d47','#90bb68'],
      ['#1d3724','#568134','#b6c855'],['#1f3025','#456239','#8dab46'],
      ['#122f20','#285932','#7ba63c'],['#301b19','#8e4125','#edac31'],
      ['#153d31','#3e8b50','#a2cb58'],['#123d28','#2b673c','#a1b743'],
    ][kind];
    const g=ctx.createLinearGradient(-r,-len*.35,r,-len*.65);
    g.addColorStop(0,colors[0]);g.addColorStop(.48,colors[1]);
    g.addColorStop(.51,sun>.42?colors[2]:colors[0]);g.addColorStop(1,colors[1]);
    ctx.fillStyle=g;ctx.beginPath();ctx.moveTo(0,2);
    ctx.bezierCurveTo(-r,-len*.22,-r*1.5,-len*.78,0,-len);
    ctx.bezierCurveTo(r*.8,-len*.73,r*1.4,-len*.4,0,2);ctx.fill();
    ctx.strokeStyle=kind===5?'#ffce66':'rgba(211,232,119,.6)';
    ctx.lineWidth=Math.max(.55,len/90);
    ctx.beginPath();ctx.moveTo(0,0);ctx.lineTo(0,-len*.96);ctx.stroke();
    if(len>52){
      ctx.lineWidth=1;
      for(let j=2;j<16;j++){
        const reach=Math.sin(Math.PI*j/19)*r*.66;
        ctx.beginPath();ctx.moveTo(-reach,-len*(j+2)/19);ctx.lineTo(0,-len*j/19);
        ctx.lineTo(reach,-len*(j+3)/19);ctx.stroke();
      }
    }
    ctx.restore();
  }
  function flower(x:number,y:number,r:number,kind:number){
    const colors=varieties[kind], petals=[19,8,5,6][kind];
    ctx.save();ctx.translate(x,y);ctx.scale(r,r*(.58+.42*random()));ctx.rotate(random()*tau);
    const shine=ctx.createLinearGradient(-.4,0,0,-1.1);
    shine.addColorStop(0,colors[2]);shine.addColorStop(.54,colors[3]);shine.addColorStop(1,colors[4]);
    for(let j=0;j<petals;j++){
      ctx.rotate(tau/petals);ctx.fillStyle=shine;
      ctx.beginPath();ctx.ellipse(0,-.57,kind===0?.16:.52,.41+.15*random(),0,0,tau);ctx.fill();
      ctx.strokeStyle='rgba(113,48,22,.32)';ctx.lineWidth=.031;ctx.stroke();
      ctx.beginPath();ctx.moveTo(0,0);ctx.lineTo(.08,-.81);ctx.stroke();
    }
    ctx.fillStyle=kind===2?'#b13d63':'#b86511';ctx.beginPath();ctx.arc(0,0,.24,0,tau);ctx.fill();
    for(let j=0;j<9;j++){ctx.rotate(2.4);fill('#ffd847',.15*random(),-.13,.064,.08);}
    ctx.restore();
  }
  for(let i=0;i<32;i++)tile(i,()=>{
    const kind=Math.floor(i/4), tropical=kind>=6;
    for(let j=0;j<(tropical?9:16);j++){
      const fraction=random()*2-1, x=128+fraction*87;
      const y=46+Math.abs(fraction)*53+random()*(tropical?85:117);
      const origin=128+(random()-.5)*34;
      ctx.strokeStyle=j<7?'#284221':'#657237';ctx.lineWidth=2+random()*2;
      ctx.beginPath();ctx.moveTo(origin,253);ctx.quadraticCurveTo((x+origin)*.5,163,x,y);ctx.stroke();
      for(let k=0;k<(tropical?3:11);k++){
        const t=random()*.85;
        leaf(x+(origin-x)*t,y+(247-y)*t, (tropical?50:19)+random()*(tropical?36:22),
          (tropical?10:6)+random()*8,(k%2?-1:1)*(.27+random()*1.32),kind,random()-.18*t);
      }
    }
    if(kind<4)for(let j=0;j<7;j++){
      const x=49+random()*158,y=28+Math.abs(127-x)*.43+random()*83;
      ctx.strokeStyle='#609036';ctx.lineWidth=2.4;
      ctx.beginPath();ctx.moveTo(128+(x-128)*.65,y+45);ctx.lineTo(x,y);ctx.stroke();
      flower(x,y,13+random()*13,kind);
    }
  });
  for(let i=0;i<8;i++)tile(32+i,()=>{
    const kind=i%4;
    for(let j=0;j<26;j++)leaf(128,128,65+random()*51,16+random()*15,j*2.4,kind,random());
    for(let j=0;j<6;j++){
      const a=j*2.4,d=64*Math.sqrt(j/5);
      flower(128+Math.cos(a)*d,128+Math.sin(a)*d,27+random()*18,kind);
    }
  });
  for(let i=0;i<4;i++)tile(40+i,()=>leaf(128,251,245,i%2?51:107,0,i+4,.75));
  tile(44,()=>{
    const shade=ctx.createRadialGradient(128,128,0,128,128,127);
    shade.addColorStop(0,"#000000ff");shade.addColorStop(.48,"#000000a0");shade.addColorStop(1,"#00000000");
    fill(shade,0,0,256,256);
  });
  for(const [i,title] of ['Annuals','Shrubs'].entries())tile(48+2*i,()=>{
    const green=ctx.createLinearGradient(0,0,0,256);
    green.addColorStop(0,'#246348');green.addColorStop(1,'#103a28');fill(green,0,0,512,256);
    ctx.strokeStyle='#90ac81';ctx.lineWidth=2;ctx.strokeRect(15,17,482,222);
    ctx.textAlign='center';ctx.fillStyle='#fffef0';ctx.font='bold 100px Arial, sans-serif';
    ctx.fillText(title,256,162,429);
  },2);
  function barcode(x:number,y:number,w:number,h:number){
    for(let p=0;p<w;p+=3+random()*4) fill('#221d16',x+p,y,1+random()*3,h);
  }
  for(const [i,[name,price]] of varieties.entries())tile(52+i,()=>{
    fill('#f3eddc',0,0,256,256);fill('#f6b539',0,0,256,20);
    ctx.fillStyle='#242018';ctx.font='bold 35px Arial';ctx.fillText(name,15,59,222);
    ctx.font='bold 86px Arial';ctx.fillText('$'+price,13,147,230);
    barcode(17,174,159,41);ctx.font='17px monospace';ctx.fillText('1003 295 70'+i,17,236);
    fill('#baac93',226,224,30,32);
  });
  for(let i=60;i<=61;i++)tile(i,()=>{
    fill(i===60?'#acb6b4':'#ada9a1',0,0,256,256);
    for(let n=0;n<7200;n++)fill(random()>.45?'#26302836':'#fff8dc52',random()*255,random()*255,random()*2,random()*3);
    if(i===60) for(let j=0;j<256;j+=16){
      fill('#444c49',j,0,6,256);fill('#eff0e4',j+6,0,2,256);
    }
  });
  tile(62,()=>{
    fill('#f0f0e4',0,0,256,256);fill('#47704b',0,0,256,47);
    barcode(11,67,231,133);ctx.font='24px monospace';ctx.fillText('0  170 195  03',21,235);
  });
  tile(63,()=>fill('#ffffff',0,0,256,256));
  texture.hasAlpha=true;texture.anisotropicFilteringLevel=4;texture.update(true);
  return texture;
}

// Quads are ordered top-left clockwise when viewed from the aisle.
class Rack {
  positions:number[]=[];indices:number[]=[];uvs:number[]=[];colors:number[]=[];
  face(a:Point,b:Point,c:Point,d:Point,cell:number,color=white,shade=1){
    const start=this.positions.length/3;
    this.positions.push(...a,...b,...c,...d);
    this.indices.push(start,start+2,start+1,start,start+3,start+2);
    const left=cell%8/8, top=1-Math.floor(cell/8)/8;
    const inset=cell===63?.05:.002;
    const right=left+((cell===48||cell===50) ? .25 : .125);
    const u=left+inset,v=top-inset,r=right-inset,s=top-.125+inset;
    this.uvs.push(u,v,r,v,r,s,u,s);
    for(let i=0;i<4;i++){
      const light=i<2?1:shade;
      this.colors.push(color.r*light,color.g*light,color.b*light,1);
    }
  }
  box(x:number,y:number,z:number,w:number,h:number,d:number,color:Color3,cell=63){
    const l=x-w/2,r=x+w/2,a=y+h/2,b=y-h/2,f=z-d/2,k=z+d/2;
    this.face([l,a,f],[r,a,f],[r,b,f],[l,b,f],cell,color,.78);
    this.face([r,a,k],[l,a,k],[l,b,k],[r,b,k],cell,color,.78);
    this.face([r,a,f],[r,a,k],[r,b,k],[r,b,f],cell,color,.78);
    this.face([l,a,k],[l,a,f],[l,b,f],[l,b,k],cell,color,.78);
    this.face([l,a,k],[r,a,k],[r,a,f],[l,a,f],cell,color);
    this.face([l,b,f],[r,b,f],[r,b,k],[l,b,k],cell,color);
  }
  attach(scene:Scene,name:string,material:Material) {
    const mesh=new Mesh('garden.'+name,scene), normals:number[]=[];
    VertexData.ComputeNormals(this.positions,this.indices,normals);
    const {positions,indices,colors,uvs}=this;
    Object.assign(new VertexData(),{positions,indices,colors,uvs,normals}).applyToMesh(mesh);
    mesh.material=material;mesh.receiveShadows=true;mesh.isPickable=false;mesh.freezeWorldMatrix();
    return mesh;
  }
}

/** Five bays split by cross aisles. Group by finish within each bay for culling
 * instead of building an individual mesh and material for every pot. */
export function createGardenPlants(scene:Scene):void {
  const random=seeded(93510), atlas=typeof document==='undefined' ? null : nurseryAtlas(scene);
  const fixtures=new PBRMaterial('garden.fixtures',scene);
  fixtures.albedoTexture=atlas;fixtures.metallic=.06;fixtures.roughness=.72;
  const foliage=new StandardMaterial('garden.plants',scene);
  foliage.diffuseTexture=atlas;foliage.backFaceCulling=false;foliage.twoSidedLighting=true;
  // Explicit alpha-test mode checks the final opacity. Feed the cutout's
  // coverage into it so the empty space between leaves stays transparent.
  foliage.useAlphaFromDiffuseTexture=true;
  foliage.transparencyMode=StandardMaterial.MATERIAL_ALPHATEST;foliage.alphaCutOff=.35;
  // Soft sky fill through the canopy, modulated by each leaf's pigment.
  foliage.emissiveColor.set(.36,.38,.33);
  foliage.specularColor.setAll(.035);
  const ambient=new StandardMaterial('garden.ambient',scene);
  ambient.diffuseTexture=atlas;ambient.disableLighting=true;ambient.emissiveColor.set(.018,.016,.012);
  ambient.useAlphaFromDiffuseTexture=true;ambient.transparencyMode=StandardMaterial.MATERIAL_ALPHABLEND;
  ambient.alpha=.66;ambient.disableDepthWrite=true;
  const steel=tint('#8e9999'), rim=tint('#c8cdca'), dark=tint('#474f4f'), soil=tint('#322519');
  const pots=['#1b3329','#16513b','#26292a','#363837','#236041'].map(tint);
  const bays=[[-4.45,-.6],[.53,3.08],[4.4,8.14],[9.25,13.24],[14.4,18.43]];
  for(const [bay,[begin,end]] of bays.entries()){
    const rack=new Rack(),plants=new Rack(),shadows=new Rack();
    function shadow(x:number,y:number,z:number,w:number,d:number){
      shadows.face([x-w,y,z+d],[x+w,y,z+d],[x+w,y,z-d],[x-w,y,z-d],44);
    }
    function ticket(x:number,y:number,z:number,side:number,w:number,h:number,cell:number){
      const a=z+side*w/2,b=z-side*w/2;
      rack.face([x,y+h,a],[x,y+h,b],[x,y,b],[x,y,a],cell);
    }
    function pot(x:number,y:number,z:number,r:number,side:number,kind:number,near:boolean,front:boolean) {
      const height=r*1.54, lip=y+height, color=pots[(kind+bay+(random()<.1?1:0))%pots.length];
      const sides=near?10:6;
      const point=(j:number,scale:number,level:number):Point=>{
        const a=tau*j/sides;
        return [x+r*Math.cos(a)*scale,level,z+r*Math.sin(a)*scale];
      };
      // Tapered polypropylene with a proud, rolled lip and recessed soil.
      for(let j=0;j<sides;j++){
        const a=point(j,.96,lip-r*.18),b=point(j+1,.96,lip-r*.18);
        rack.face(a,b,point(j+1,.74,y),point(j,.74,y),63,color,.45);
        if(near)rack.face(point(j,1,lip),point(j+1,1,lip),b,a,63,color.scale(1.55),.68);
      }
      const u=r*.705;
      rack.face([x-u,lip-.01,z+u],[x+u,lip-.01,z+u],[x+u,lip-.01,z-u],[x-u,lip-.01,z-u],63,soil);
      if(near)shadow(x,y+.003,z,r*1.64,r*1.64);
      if(front&&random()<.86)ticket(x-side*r*.93,y+height*.28,z,side,r*.65,r*.41,62);

      const tropical=kind>=6,annual=kind<4;
      const spread=r*(annual?2.95:tropical?3.4:2.82)*(.86+random()*.26);
      const h=r*(annual?2.35:tropical?4.75:3.2)*(.79+random()*.45);
      const phase=tau*random(),base=lip-.038;
      const light=white.scale(1.01+random()*.36);
      // Three leaning crown planes with distinct profiles and overhead blooms.
      const count=near?3:2;
      for(let j=0;j<count;j++){
        const a=phase+Math.PI*j/count,dx=Math.cos(a)*spread/2,dz=Math.sin(a)*spread/2;
        const tx=x-dz*.17,tz=z+dx*.17,top=base+h*(.89+.18*random());
        plants.face([tx-dx,top,tz-dz],[tx+dx,top,tz+dz],[x+dx,base,z+dz],[x-dx,base,z-dz],
          kind*4+Math.floor(random()*4),light,.56);
      }
      if(annual){
        const w=spread*.36,crown=base+h*(.7+.12*random());
        const p=(i:number):Point=>[x+w*Math.cos(phase+i*Math.PI/2),crown+(i<2?.042:-.042),z-w*Math.sin(phase+i*Math.PI/2)];
        plants.face(p(0),p(1),p(2),p(3),32+kind+(random()<.48?4:0),light);
      }else if(tropical||near){
        for(let j=0;j<(tropical?8:4);j++){
          const a=phase+j*2.4, dx=Math.sin(a),dz=Math.cos(a);
          const bx=x+dx*r*.4,bz=z+dz*r*.4,by=base+.18*h;
          const len=r*(.7+random()*1.34),top=by+h*(.57+.48*random()),w=r*.45;
          const tx=x+dx*len,tz=z+dz*len;
          plants.face([tx-w*dz,top,tz+w*dx],[tx+w*dz,top,tz-w*dx],
            [bx+w*dz,by,bz-w*dx],[bx-w*dz,by,bz+w*dx],40+kind-4,light,.58);
        }
      }
      if(front&&random()<.4){
        const tag=lip+h*(.45+.41*random());
        rack.box(x-side*r*.75,(tag+lip)/2,z,.005,tag-lip,.024,rim);
        ticket(x-side*r*.78,tag-.025,z,side,.066,.088,52+kind);
      }
    }

    for(const side of [-1,1]){
      // Keep the pallet, roof supports and propane tank clear.
      if(side===1&&bay===1)continue;
      for(const [row,[edge,width]] of [[1.96,1.38],[4.72,1.43],[8.22,.9]].entries()){
        if(side===1&&row===2&&bay===4)continue;
        const center=side*(edge+width/2),z=(begin+end)/2,length=end-begin;
        const near=row===0;
        const blocks=near?3:2,deck=.195*blocks+.085;
        shadow(center,.005,z,width*.83,length*.59);
        for(const at of [begin+.28,end-.28]){
          for(const dx of [-1,1]){
            const foot=center+dx*(width/2-.24);
            shadow(foot,.006,at,.42,.26);
            for(let i=0;i<blocks;i++){
              rack.box(foot,.098+i*.195,at,.381,.19,.196,white.scale(.55+.08*i),61);
            }
          }
          rack.box(center,deck-.068,at,width-.08,.038,.1,dark);
        }
        rack.box(center,deck-.032,z,width,.058,length,steel);
        for(let j=0;j<Math.ceil(length/.75);j++){
          const dz=length/Math.ceil(length/.75),a=begin+j*dz;
          const x=center-width/2,q=center+width/2;
          rack.face([x,deck,a+dz],[q,deck,a+dz],[q,deck,a],[x,deck,a],60);
        }
        for(const dx of [-1,1]){
          const rail=center+dx*(width/2-.01);
          rack.box(rail,deck-.034,z,.036,.086,length,rim);
          rack.box(rail,deck-.063,z,.041,.014,length,dark);
        }
        const kind=near?(side<0?[1,0,3,4,6]:[5,0,0,1,4])[bay]:(4+(bay+row+(side===1?1:0))%4);
        const rows=kind<4?5:row===2?2:3;
        const across=width/rows,slots=Math.floor(length/across),step=length/slots;
        for(let j=0;j<slots;j++){
          const plantKind=kind<4&&j>slots*.62?(kind+1)%4:kind;
          for(let i=0;i<rows;i++){
            if(random()<(i===0?.09:.024))continue;
            const x=side*(edge+across*(i+.49+(random()-.5)*.04));
            const at=begin+step*(j+.5+(random()-.5)*.07);
            pot(x,deck,at,across*.462,side,plantKind,near,i===0);
          }
          if(j===1||j===slots-2){
            const at=begin+step*(j+.5);
            rack.box(side*(edge-.03),deck-.043,at,.022,.138,.23,dark);
            ticket(side*(edge-.043),deck-.105,at,side,.208,.125,52+plantKind);
          }
        }
        if(near&&((bay===2&&side<0)||(bay===4&&side>0))){
          const x=side*2.42,at=begin+.13;
          rack.box(x,1.53,at,.046,3.06-deck*2,.046,steel);
          rack.box(x,2.49,at,1.5,.53,.056,tint('#244637'));
          for(const direction of [1,-1]){
            const a=x-.748*direction,b=x+.748*direction,f=at-direction*.029;
            rack.face([a,2.75,f],[b,2.75,f],[b,2.23,f],[a,2.23,f],side<0?48:50);
          }
        }
      }
    }
    rack.attach(scene,'displays.'+bay,fixtures);
    plants.attach(scene,'foliage.'+bay,foliage);
    shadows.attach(scene,'contacts.'+bay,ambient).metadata={castShadow:false};
  }
}
