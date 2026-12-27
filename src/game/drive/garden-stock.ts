import type { Scene } from '@babylonjs/core/scene.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial.js';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture.js';
import { Joinery, type P } from './departure-house-batch.ts';

const orange='#ed6828', steel='#707979', navy='#264d7c', ink='#363b3c';
const paints=['#252329','#a02927','#efc02f'];
const stock=['BLACK MULCH','RED MULCH','PEA GRAVEL','PATIO PAVER','LANDSCAPE TIMBER','RETAINING BLOCK'];
const prices=['3.98','3.98','5.48','1.38','6.48','2.68'];
const random=(seed:number)=>{const n=Math.sin(seed*471.38+302)*8341.44;return n-Math.floor(n);};
const pitch=2.82, start=32-3.5*pitch, shelves=[0,2.08,3.86,5.59];

// A single original print sheet. Each sack wraps once around its 512px panel.
// The other rows hold the price rail tickets, picking labels and handling marks.
function printMaterial(scene:Scene) {
  const mat=new PBRMaterial('garden.stock.print',scene);
  mat.roughness=.48;
  mat.metallic=0;
  if(typeof document==='undefined')return mat;
  const tex=new DynamicTexture('garden.stock.packaging',2048,scene,true);
  const c=tex.getContext() as unknown as CanvasRenderingContext2D;
  function fill(x:number,y:number,w:number,h:number,col:string) {
    c.fillStyle=col;c.fillRect(x,y,w,h);
  }
  function text(x:number,y:number,label:string,size:number,col:string,width=470) {
    c.fillStyle=col;c.font='900 '+size+'px Arial, sans-serif';
    c.fillText(label,x,y,width);
  }
  function barcode(x:number,y:number,width:number,height:number){
    fill(x-3,y-3,width+6,height+6,'#f1eee4');
    for(let j=0;j<width;j+=4)fill(x+j,y,1+Math.floor(random(j+1)*3),height,'#191917');
  }
  fill(0,0,2048,2048,'#f5f1df');
  for(let i=0;i<3;i++){
    c.save();c.translate(i*512,0);
    const dark=i===2?'#3d3a27':'#fbf1d8';
    fill(0,0,512,512,paints[i]);
    for(let j=0;j<650;j++){
      const x=512*random(j+3),y=120*random(j+8)+117;
      c.fillStyle=['#9c6945','#c59263','#783d26','#623831','#ae8c71','#dac3a3'][Math.floor(random(j+72)*6)];
      c.beginPath();c.ellipse(x,y,6+random(j+103)*13,i===2?9:3,j*.55,0,2*Math.PI);c.fill();
    }
    fill(0,229,512,97,paints[i]);
    fill(0,224,512,7,i===2?'#3f6461':'#d3a24b');
    fill(0,323,512,5,dark);
    text(24,262,i===2?'DECORATIVE STONE':'NATURAL FOREST PRODUCTS',23,dark);
    text(21,312,stock[i],61,dark);
    text(22,395,stock[i],52,dark,350);
    text(382,389,i===2?'.5 CU FT':'2 CU FT',22,dark,105);
    fill(0,414,512,13,i===2?'#446364':'#c39958');
    barcode(314,42,133,41);
    for(let k=0;k<8;k++)fill(48,40+k*6,142+64*random(23+k),2,dark);
    for(const z of [6,501])for(let k=0;k<512;k+=7)fill(z,k,4,3,dark);
    // Irregular striations in the plastic catch the aisle light.
    for(let j=0;j<330;j++){
      c.strokeStyle=j%2?'#ffffff14':'#17121114';
      c.beginPath();c.moveTo(512*random(j+8),512*random(j+1));
      c.lineTo(512*random(j+8)+25,512*random(j+1)+4*Math.sin(j));c.stroke();
    }
    c.restore();
  }
  for(let i=0;i<stock.length;i++){
    c.save();c.translate((i%4)*512,512+Math.floor(i/4)*192);
    fill(0,0,512,192,'#f8f7ef');
    fill(12,13,11,60,orange);
    text(36,49,stock[i],32,'#212223',452);
    barcode(29,95,144,48);
    text(29,169,'SKU  10'+(152624+i*917),19,'#363534');
    text(211,154,'$'+prices[i],92,'#171717',270);
    c.restore();
  }
  c.save();c.translate(0,896);
  fill(0,0,512,248,'#eeeae1');
  text(23,53,'OUTDOOR  /  PLANTERS',33,'#333333');
  text(25,98,'QTY  04     •     LOT  2703',24,'#444444');
  barcode(27,130,232,74);
  text(321,192,'↑ ↑',94,'#222222');
  c.restore();
  tex.update(true);tex.anisotropicFilteringLevel=4;
  mat.albedoTexture=tex;
  return mat;
}

class Surface {
  position:number[]=[];
  color:number[]=[];
  uv:number[]=[];
  index:number[]=[];
  vertex(p:P,u:number,v:number,value:number,alpha=1){
    this.position.push(...p);
    this.uv.push(u/2048,1-v/2048);
    this.color.push(value,value,value,alpha);
  }
  quad(a:number,b:number,c:number,d:number){
    this.index.push(a,c,b,a,d,c);
  }
  ticket(side:number,x:number,y:number,z:number,kind:number,width=.29,height=.107) {
    const top=kind===6?896:512+Math.floor(kind/4)*192;
    const u=kind===6?0:(kind%4)*512;
    const first=this.position.length/3;
    for(const [i,j] of [[0,0],[1,0],[1,1],[0,1]])this.vertex(
      [x,y+height*(.5-j),z+side*width*(.5-i)],u+5+i*502,top+5+j*(kind===6?238:182),.94);
    this.quad(first,first+1,first+2,first+3);
  }
  // Flattened, crimped seams and pleated corners. Keep the art attached to the
  // deformed plastic, including the top of a partly sold-through pallet.
  sack(x:number,y:number,z:number,kind:number,seed:number,far:boolean){
    const n=far?6:12,m=far?8:16;
    const skew=.047*(random(seed)-.5), fade=.81+.18*random(seed+3);
    for(let i=0;i<=n;i++){
      const along=2*i/n-1;
      const taper=1-Math.pow(Math.abs(along),5)*.91;
      const twist=.082*Math.sin(seed+i);
      for(let j=0;j<=m;j++){
        const a=2*Math.PI*(j/m-.25);
        const rounded=(v:number)=>Math.sign(v)*Math.pow(Math.abs(v),.64);
        const wrinkle=(.003+.007*Math.abs(along))*Math.sin(5*a+seed+3.8*i);
        const dx=-.306*rounded(Math.cos(a+twist))*(.965+.035*taper)+wrinkle;
        const dy=.083*rounded(Math.sin(a+twist))*taper+wrinkle*.53;
        const dz=.29*along+.005*Math.sin(3*a+seed);
        this.vertex([x+dx+dz*skew,y+dy,z+dz-dx*skew],kind*512+6+500*(1-i/n),506-500*j/m,
          fade*(.82+.18*Math.sin(a))*(.94+wrinkle*9));
        if(i&&j){const k=this.position.length/3-1;this.quad(k-m-2,k-1,k,k-m-1);}
      }
    }
  }
  shade(x:number,z:number,w:number,d:number,density=.44,y=.006) {
    const k=this.position.length/3;
    for(const scale of [1,1.34]){
      for(const [a,b] of [[-1,-1],[-1,1],[1,1],[1,-1]])
        this.vertex([x+w*a*scale/2,y,z+d*b*scale/2],0,0,0,scale===1?density:0);
    }
    this.quad(k,k+1,k+2,k+3);
    for(let i=0;i<4;i++)this.quad(k+i,k+4+i,k+4+(i+1)%4,k+(i+1)%4);
  }
  attach(scene:Scene,name:string,mat:PBRMaterial|StandardMaterial,shadow=false){
    if(!this.index.length)return;
    const mesh=new Mesh('garden.scan.'+name,scene);
    const normals:number[]=[];
    VertexData.ComputeNormals(this.position,this.index,normals);
    Object.assign(new VertexData(),{positions:this.position,indices:this.index,uvs:this.uv,normals,colors:this.color}).applyToMesh(mesh);
    mesh.material=mat;
    mesh.isPickable=false;
    mesh.receiveShadows=!shadow;
    mesh.hasVertexAlpha=shadow;
    mesh.freezeWorldMatrix();
  }
}

function rack(b:Joinery,side:number,edge:number,bay:number,back=false) {
  const a=start+pitch*bay, z=a+pitch/2;
  const x=(depth:number)=>side*(edge+depth);
  // Open channel uprights, slotted faces, column guards and diagonal web.
  for(const post of bay===5?[a,a+pitch]:[a]){
    for(const col of [.06,1.44]){
      b.box(x(col),3.58,post,.109,7.16,.117,steel);
      if(back)continue;
      b.box(x(col),.015,post,.235,.03,.206,'#4e5254');
      if(col>.5)continue;
      for(const offset of [-.049,.049])b.box(x(.004),3.58,post+offset,.008,7.16,.015,'#959d99');
      for(let i=0;i<40;i++){
        const y=i<25?.38+.109*i:3.17+(i-25)*.261;
        b.face('#293538',[[x(-.001),y,post-side*.014],[x(-.001),y+.034,post-side*.014],
          [x(-.001),y+.034,post+side*.014],[x(-.001),y,post+side*.014]]);
      }
      b.box(x(.054),.158,post,.16,.302,.158,'#d49628');
      b.box(x(.054),.302,post,.169,.018,.165,'#efb73f');
      for(const dz of [-.048,.048])b.shaft([x(-.026),.085,post+dz],[x(-.04),.085,post+dz],.013,ink,.013,6);
    }
    for(let i=0;i<5;i++){
      b.shaft([x(i%2?.1:1.4),.07+i*1.4,post],[x(i%2?1.4:.1),1.47+i*1.4,post],.03,steel,.03,4);
    }
  }
  for(const y of shelves.slice(1)){
    b.box(x(.75),y-.045,z,1.32,.081,pitch-.11,'#525555');
    for(const col of [.06,1.44]){
      b.box(x(col),y-.078,z,.1,.156,pitch-.112,orange);
      if(back||col>.5)continue;
      b.box(x(.003),y-.014,z,.015,.021,pitch-.112,'#ff9650');
      b.box(x(.004),y-.148,z,.013,.017,pitch-.112,'#af4827');
      for(const s of [-1,1]){
        b.box(x(.002),y-.085,z+s*(pitch/2-.082),.026,.169,.081,'#da5823');
        b.shaft([x(-.009),y-.081,z+s*(pitch/2-.082)],[x(-.019),y-.081,z+s*(pitch/2-.082)],.016,steel,.016,6);
      }
    }
  }
}

function pallet(b:Joinery,x:number,y:number,z:number,blue:boolean,seed:number) {
  const timber=blue?['#234b79','#355f8a','#436793']:['#9c7955','#b28e62','#c09d71'];
  for(let i=-1;i<=1;i++){
    b.box(x+i*.55,y+.012,z,.17,.024,1.206,timber[0]);
    for(const s of [-1,0,1])b.box(x+i*.55,y+.068,z+s*.509,.158,.095,.15,timber[1]);
    b.box(x,y+.123,z+i*.51,1.273,.027,.167,timber[0]);
  }
  for(let j=-3;j<=3;j++)b.box(x+j*.19,y+.146,z,.157,.026,1.201,timber[Math.floor(random(j+seed)*3)]);
  if(y===0){
    for(let j=0;j<8;j++){
      const y0=j%2?.139:.023;
      b.box(x-Math.sign(x)*(j%2?.649:.636),y0,z+.968*(random(j+seed*3)-.5),.003,.006,.025+.046*random(seed+j*7),'#b49873');
    }
  }
}

function mulch(b:Joinery,print:Surface,x:number,y:number,z:number,kind:number,seed:number) {
  pallet(b,x,y,z,true,seed);
  const layers=kind===2?4:y===0?6+Math.floor(random(seed)*4):7;
  for(let layer=0;layer<layers;layer++)for(let row=0;row<2;row++)for(let col=0;col<2;col++){
    const n=seed*150+layer*13+row*5+col;
    if(kind!==2&&layer===layers-1&&random(n)<.37)continue;
    const dx=(row-.5)*.629+(random(n+5)-.5)*.042;
    const dz=(col-.5)*.593+(random(n+18)-.5)*.039;
    print.sack(x+dx,y+.24+layer*.156,z+dz,kind,n,y>2.2||row>0);
  }
}

function paving(b:Joinery,x:number,y:number,z:number,seed:number,shade:number) {
  pallet(b,x,y,z,false,seed);
  const colors=[['#8b7662','#9d8a77','#a18d7c'],['#a35841','#934f40','#aa6047'],['#797a76','#84837d','#908d84']][shade];
  const high=4+Math.floor(random(seed)*4), h=shade===2?.184:.128;
  for(let k=0;k<high;k++)for(let row=0;row<3;row++)for(let col=0;col<3;col++){
    if(k===high-1&&y===0&&random(seed+row*3+col)<.36)continue;
    const color=colors[Math.floor(random(seed+k*31+row*3+col)*colors.length)];
    const px=x+(row-1)*.402, py=y+.159+k*h, pz=z+(col-1)*.388;
    b.box(px,py+h*.46,pz,.397,h*.92,.383,color);
    b.box(px,py+h*.96,pz,.381,h*.08,.367,color);
  }
  if(y>0){
    const height=high*h;
    for(const dz of [-.387,.387]){
      b.box(x+.604,y+.16+height/2,z+dz,.014,height,.027,'#464946');
      b.box(x,y+.163+height,z+dz,1.214,.01,.027,'#4b4d49');
    }
  }
}

function lumber(b:Joinery,x:number,y:number,z:number,seed:number) {
  const shades=['#d1a875','#bd915f','#a77a50','#d6af80','#bd966b'];
  const wide=2.49+random(seed)*.1;
  for(let i=0;i<3;i++){
    const floor=y+i*.401;
    for(const dz of [-.906,.906])b.box(x,floor+.036,z+dz,1.233,.072,.08,'#9c734b');
    for(let k=0;k<4;k++){
      const h=floor+.113+k*.082,n=seed+12*i+k;
      b.box(x,h,z,1.172,.079,wide,shades[Math.floor(random(n)*5)]);
      for(const side of [-1,1]){
        for(let row=0;row<5;row++)b.box(x+(row-2)*.234,h,z+side*(wide/2+.006),.229,.077,.015,shades[Math.floor(random(n*5+row)*5)]);
      }
      for(let j=0;j<2;j++) b.box(x+.587,h+.04*(random(n+j)-.5),z+random(j+n*2)-.5,.003,.003,.17+.68*random(n*13+j),'#9c714a');
    }
  }
  for(const dz of [-.908,.908]){
    for(const side of [-1,1])b.box(x+side*.593,y+.605,z+dz,.009,1.201,.025,'#46675e');
    b.box(x,y+1.204,z+dz,1.195,.01,.025,'#46675e');
  }
}

function cartons(b:Joinery,print:Surface,x:number,y:number,z:number) {
  pallet(b,x,y,z,false,187);
  const height=.379;
  for(let layer=0;layer<3;layer++)for(let row=0;row<2;row++)for(let col=0;col<2;col++){
    const a=x+(row-.5)*.619,h=y+.159+layer*height,u=z+(col-.5)*.588;
    const face=row===0?-1:1;
    const color=['#c39763','#b38a58','#cb9f68','#b98952'][Math.floor(random(layer*7+row+col*12)*4)];
    b.box(a,h+.188,u,.612,.376,.581,color);
    b.box(a,h+.377,u,.612,.003,.06,'#d8b07b');
    b.box(a,h+.379,u,.611,.002,.003,'#94714a');
    b.box(a+face*.307,h+.329,u,.003,.099,.06,'#d6a471');
    if(row===0)print.ticket(1,a-.308,h+.185,u+.064,6,.22,.106);
    for(const mark of [-.17,.17])b.box(a+face*.307,h+.055,u+mark,.003,.016,.091,'#795a40');
  }
  const top=y+.159+height*3;
  for(const s of [-1,1]){
    const blue='#1968b8';
    for(const t of [-1,1]){
      b.box(x+t*.625,(y+top)/2,z+s*.416,.011,top-y,.036,blue);
      b.box(x+s*.398,(y+top)/2,z+t*.59,.036,top-y,.01,blue);
    }
    b.box(x,top+.004,z+s*.416,1.26,.008,.036,blue);
    b.box(x+s*.398,top+.009,z,.036,.008,1.19,blue);
  }
}

function gardenCart(b:Joinery,shadows:Surface,x:number,z:number) {
  const bar=(a:P,c:P,r=.018,color=orange)=>b.shaft(a,c,r,color,r,8);
  shadows.shade(x,z,.768,1.423,.31);
  // Steel flatbed with a wire deck, rubber casters and a swept-back push rail.
  for(const side of [-1,1]){
    const col=x+side*.394;
    b.box(col,.247,z,.054,.082,1.494,orange);
    b.box(col,.3,z,.054,.025,1.491,'#ff904c');
    b.box(x,.246,z+side*.714,.783,.089,.054,orange);
    for(const end of [-1,1]){
      const cz=z+end*.586, cx=x+.316*side;
      shadows.shade(cx,cz,.164,.251,.61,.008);
      bar([cx,.158,cz],[cx,.223,cz],.047,steel);
      bar([cx-.044,.096,cz],[cx+.044,.096,cz],.096,ink);
      bar([cx-.046,.096,cz],[cx+.046,.096,cz],.057,'#969891');
      for(const s of [-1,1])bar([cx+s*.051,.097,cz],[cx+s*.051,.2,cz-.031],.016,steel);
    }
    bar([col,.28,z-.583],[col,1.007,z-.802],.025);
    bar([col,.28,z-.2],[col,.858,z-.755],.018);
    bar([col,1.007,z-.802],[col-side*.052,1.057,z-.815],.025);
    bar([col,.31,z-.42],[col,.31,z+.583],.017);
  }
  for(let j=-6;j<=6;j++)bar([x+j*.059,.258,z-.7],[x+j*.059,.258,z+.7],.009);
  for(let j=-10;j<=10;j++)bar([x-.382,.278,z+j*.065],[x+.382,.278,z+j*.065],.008);
  bar([x-.35,1.057,z-.815],[x+.35,1.057,z-.815],.026);
  bar([x-.308,1.057,z-.815],[x+.308,1.057,z-.815],.03,'#553c30');
  b.box(x,.833,z-.752,.788,.108,.035,orange);
  b.box(x,.833,z-.771,.181,.051,.006,'#eadcc3');
}

export function createGardenStock(scene:Scene):void {
  const root=new TransformNode('garden.stock',scene);
  const paint=new PBRMaterial('garden.stock.enamel',scene);
  paint.roughness=.74;paint.metallic=.085;
  const paper=printMaterial(scene), shadows=new Surface();
  function place(b:Joinery,name:string) {
    const mesh=b.attach(root,'garden.'+name,paint,true);
    mesh.name='garden.stock.'+name;
    mesh.freezeWorldMatrix();
  }
  const entry=new Joinery(), labels=new Surface();
  cartons(entry,labels,3,0,1);
  shadows.shade(3,1,1.29,1.237,.51);
  gardenCart(entry,shadows,4.05,19.65);
  place(entry,'entry');
  labels.attach(scene,'entry',paper);

  for(const side of [-1,1]){
    const reserve=new Joinery();
    for(let bay=0;bay<6;bay++){
      const z=start+pitch*(bay+.5), b=new Joinery(), print=new Surface();
      const stone=bay%3;
      rack(b,side,2.065,bay);
      rack(reserve,side,7.05,bay,true);
      shadows.shade(side*2.82,z,1.56,2.725,.51);
      shadows.shade(side*7.8,z,1.56,2.725,.46);
      for(let tier=0;tier<shelves.length;tier++){
        const y=shelves[tier],seed=bay*57+tier*121;
        const wood=side<0&&tier>=2;
        const pickup=side>0&&tier===0&&bay===3;
        const mulchType=pickup?2:(bay+tier)%2;
        const ticket=side<0?(wood?4:stone===2?5:3):mulchType;
        const priceY=tier===3?y-.082:shelves[tier+1]-.082;
        if(tier<3){
          for(const sign of [-1,1]){
            b.box(side*2.053,priceY,z+sign*.648,.029,.122,.317,'#a3a39c');
            print.ticket(side,side*2.037,priceY,z+sign*.648,ticket);
          }
        }
        if(wood)lumber(b,-2.809,y,z,seed);
        else for(const sign of [-1,1]){
          const pz=z+sign*.649;
          if(side<0)paving(b,-2.809,y,pz,seed+sign,stone);
          else if(tier<2)mulch(b,print,2.809,y,pz,mulchType,seed+sign);
          else if(tier===2||random(seed+sign)>.23)cartons(b,print,2.809,y,pz);
        }
        // Sealed overstock behind the first row catches light through empty bays.
        for(const sign of [-1,1]){
          const pz=z+sign*.646,h=1.22+random(seed+sign)*.23;
          reserve.box(side*7.8,y+h/2,pz,1.21,h,1.202,['#ae8d66','#94764e','#a38667'][Math.floor(random(seed-sign)*3)]);
          for(const u of [-.412,.412])reserve.box(side*7.189,y+h/2,pz+u,.022,h,.036,navy);
        }
      }
      place(b,'bay.'+side+'.'+bay);
      print.attach(scene,'bay.'+side+'.'+bay,paper);
    }
    place(reserve,'reserve.'+side);
  }
  const shadow=new StandardMaterial('garden.stock.contact',scene);
  shadow.disableLighting=true;
  shadow.disableDepthWrite=true;
  shadow.backFaceCulling=false;
  shadow.alpha=.92;
  shadows.attach(scene,'contact',shadow,true);
}
