import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial.js';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture.js';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Scene } from '@babylonjs/core/scene.js';
import { Joinery, type P } from './departure-house-batch.ts';

const steel='#666f6b', silver='#a6afa9', charcoal='#303936', cream='#fff3d9';
const orange='#f16a22', rust='#a34417', yellow='#eca62e', black='#242a2b';
const tau=Math.PI*2;

// The slab is generated once. Integer periods in every octave let the
// aggregate tile independently of the saw cuts and the painted wear marks.
function concrete(ctx:CanvasRenderingContext2D,n:number){
  let seed=394;
  const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
  const data=ctx.createImageData(n,n),noise=new Float32Array(n*n);
  for(const size of [4,16,64,256]){
    const field=Float32Array.from({length:size*size},()=>random()-.5);
    for(let j=0;j<n;j++){
      const y=size*j/n,b=Math.floor(y),v=y-b,b1=(b+1)%size;
      for(let i=0;i<n;i++){
        const x=size*i/n,a=Math.floor(x),u=x-a,a1=(a+1)%size;
        noise[j*n+i]+=(1-v)*((1-u)*field[b*size+a]+u*field[b*size+a1])
          +v*((1-u)*field[b1*size+a]+u*field[b1*size+a1]);
      }
    }
  }
  for(let i=0;i<n*n;i++){
    const base=178+noise[i]*23+(random()-.5)*37-(random()<.015?49:0);
    data.data[4*i]=base+5;data.data[4*i+1]=base+2;data.data[4*i+2]=base-6;data.data[4*i+3]=255;
  }
  ctx.putImageData(data,0,0);
  for(let i=0;i<55;i++){
    const radius=23+random()*93,x=radius+random()*(n-radius*2),y=radius+random()*(n-radius*2);
    const a=random()*tau;
    ctx.beginPath();ctx.arc(x,y,radius*.86,a,a+random()*1.3);
    ctx.strokeStyle=i%3?'rgba(72,63,52,.09)':'rgba(255,246,227,.14)';
    ctx.lineWidth=.7+random()*2.2;ctx.stroke();
  }
}

function slab(b:Joinery,detail:Joinery){
  const xs=[-12,-10,-6,-2,2,6,10,12];
  for(let i=1;i<xs.length;i++)for(let j=0;j<12;j++){
    const left=xs[i-1],right=xs[i],z=-4+j*4;
    const tint=['#f9f8f4','#ffffff','#f2f2f0','#f6f7f7'][(5*i+3*j+i*j)%4];
    const shade=z>22 ? .69 : z>19 ? .84 : 1;
    const inset=.009;
    b.face(tint,[[left+inset,0,z-2+inset],[left+inset,0,z+2-inset],
      [right-inset,0,z+2-inset],[right-inset,0,z-2+inset]],shade);
    detail.box((left+right)/2,-.015,z,right-left,.024,4,'#615d54');
    detail.box((left+right)/2,.0008,z-1.979,right-left-.046,.001,.017,z>22?'#938e86':'#c4beb5');
  }
  // Recessed trench drains under the watering station and the entry lip.
  for(const [x,z,w] of [[4.3,16.15,4.52],[0,20.33,5.59],[-4.48,5.56,3.97]]){
    detail.box(x,.002,z,w,.004,.184,black);
    for(const d of [-1,1])detail.box(x,.004,z+.091*d,w,.004,.014,silver);
    for(let u=.031;u<w-.015;u+=.062)detail.box(x+u-w/2,.005,z,.038,.008,.165,'#77796e');
  }
  for(const side of [-1,1]){
    for(let j=0;j<16;j++){
      const z=21.72+j*1.28;
      detail.box(2.11*side,.002,z,.081,.004,1.258,'#c48228');
    }
    detail.box(2.985*side,.002,19.12,.078,.004,2.06,yellow);
    detail.box(3.575*side,.002,18.12,1.187,.004,.076,yellow);
    for(let j=0;j<4;j++){
      const t=18.19+j*.462;
      detail.face(yellow,[[side*3.084,.004,t],[side*3.084,.004,t+.152],
        [side*3.653,.004,t+.565],[side*3.653,.004,t+.413]]);
    }
  }
}

function post(b:Joinery,x:number,z:number,h:number,inside=false){
  const w=inside ? .315 : .203;
  b.box(x,h/2,z,w,h,w,inside?'#545e60':'#808981');
  b.box(x,.097,z,w+.179,.194,w+.18,'#857f70');
  for(const side of [-1,1]){
    b.box(x,h/2,z+side*w*.5,w+.084,h,.032,inside?steel:silver);
    for(const end of [-1,1])b.shaft([x+side*w*.672,.18,z+end*w*.59],[x+side*w*.672,.232,z+end*w*.59],.019,charcoal,.02,6);
  }
  b.box(x,.638,z,w+.089,.931,w+.065,inside?'#db8a25':'#737d71');
  b.box(x,1.118,z,w+.108,.05,w+.083,inside?yellow:steel);
  b.box(x,h-.116,z,w+.257,.165,w+.103,steel);
}

function shadeHouse(frame:Joinery,cloth:Joinery,wire:Joinery){
  const roof=(x:number)=>6.265-.061*Math.abs(x);
  for(const side of [-1,1]){
    const x=side*11.895;
    for(let z=-6;z<=21;z+=2.25){
      frame.box(x,2.064,z,.092,4.128,.092,charcoal);
      frame.box(x,3.987,z,.137,.045,.147,silver);
    }
    for(const h of [.119,1.242,3.966])frame.box(x,h,7.5,.114,.102,27,charcoal);
    wire.face('#ffffff',[[x,.14,-6],[x,3.98,-6],[x,3.98,21],[x,.14,21]]);
    frame.box(x+side*.07,.505,7.5,.039,.992,27,'#35493f');
    for(const a of [-4,4,12,20]){
      post(frame,side*7.8,a,5.764);
      post(frame,x,a,5.531);
      frame.shaft([side*7.8,3.988,a],[side*6.67,5.038,a],.061,steel,.061,6);
      frame.shaft([x,4.172,a],[side*10.956,5.093,a],.038,steel,.038,6);
    }
    for(const u of [0.206,3.875,7.8,11.895]){
      frame.box(side*u,roof(u)-.075,7.5,.084,.108,27,steel);
    }
    for(const z of [-6.0,4.0,12.0]){
      const end=Math.min(20.94,z+8);
      frame.shaft([side*7.8,5.69,z],[side*11.9,5.44,end],.014,charcoal,.014,5);
      frame.shaft([side*11.9,5.44,z],[side*7.8,5.69,end],.014,charcoal,.014,5);
    }
  }
  for(const h of [.15,1.22,3.99])frame.box(0,h,-5.955,24,.092,.083,charcoal);
  wire.face('#ffffff',[[-12,.139,-5.947],[-12,3.986,-5.947],[12,3.986,-5.947],[12,.139,-5.947]]);
  for(let x=-12;x<=12;x+=2.4)frame.box(x,2,-5.953,.091,4,.103,charcoal);
  frame.box(0,.506,-6,24,1.006,.031,'#35493f');
  // The shade mesh sits below the top chords, stitched to a tension cable.
  // Leave real gaps in the fabric so the sun can reach the plant tables.
  for(let bay=-1;bay<=6;bay++){
    const z=bay<0 ? -5.976 : -4+4*bay;
    frame.box(0,5.032,z,23.96,.086,.105,steel);
    for(const side of [-1,1]){
      frame.shaft([0,roof(0),z],[side*11.936,roof(12),z],.062,silver,.062,6);
      for(let i=0;i<8;i++){
        const x=side*i*1.49,u=x+side*1.49;
        frame.shaft([x,i%2?roof(x):5.035,z],[u,i%2?5.035:roof(u),z],.032,steel,.032,5);
        frame.box(x,(5.025+roof(x))*.5,z,.032,roof(x)-5.025,.046,silver);
      }
      if(bay===6)continue;
      for(let strip=0;strip<3;strip++){
        const start=[.254,3.972,7.882][strip],end=[3.782,7.64,11.862][strip];
        const short=bay<0||bay===2&&strip===0&&side>0;
        const length=short ? 1.36 : 3.316-.23*Math.sin(strip*3.77+bay);
        const pt=(u:number,j:number):P=>{
          const t=j/30,ripple=.032*Math.cos(t*tau*10);
          return [u*side,roof(u)-.074-.138*Math.sin(Math.PI*t)+ripple,z+.117+length*t];
        };
        for(let j=0;j<30;j++){
          const col=j%5===0?'#506259':j%5===1?'#46564e':'#313e39';
          cloth.face(col,[pt(start,j),pt(end,j),pt(end,j+1),pt(start,j+1)]);
        }
        for(const j of [0,30])frame.shaft(pt(start,j),pt(end,j),.035,charcoal,.035,7);
      }
    }
  }
}

// Short extruded strokes form the channel letters. Each has a real front,
// dark return and an offset painted shadow, independent of available fonts.
function lettering(face:Joinery){
  const word='GARDEN CENTER';
  for(let i=0;i<word.length;i++){
    const x=(i-6)*.574,y=4.462;
    function stroke(a:number,b:number,c:number,d:number){
      const angle=Math.atan2(d-b,c-a);
      const u=-Math.sin(angle)*.056,v=Math.cos(angle)*.056;
      const p=(dx:number,dy:number):P=>[x+dx,y+dy,20.407];
      const front=[p(a+u,b+v),p(a-u,b-v),p(c-u,d-v),p(c+u,d+v)];
      const back=front.map(([px,py]):P=>[px,py,20.503]);
      face.face(rust,front.map(([px,py]):P=>[px+.019,py-.036,20.506]));
      face.face(cream,front);
      for(let j=0;j<4;j++){
        const k=(j+1)%4;
        face.face('#d5b798',[front[j],back[j],back[k],front[k]]);
      }
    }
    const l=-.174,r=.174,t=.291,b=-.291;
    const ls=()=>stroke(l,b-.048,l,t+.048);
    const top=()=>stroke(l-.045,t,r+.045,t);
    const bottom=()=>stroke(l-.045,b,r+.045,b);
    function quadrant(cx:number,cy:number,from:number){
      for(let j=0;j<6;j++){
        const a=from+j*Math.PI/12,k=from+(j+1)*Math.PI/12;
        stroke(cx+.126*Math.cos(a),cy+.126*Math.sin(a),cx+.126*Math.cos(k),cy+.126*Math.sin(k));
      }
    }
    switch(word[i]){
      case 'G':case 'C':
        for(const s of [-1,1]){
          stroke(-.051,t*s,.051,t*s);
          quadrant(l+.126,.165*s,s>0?Math.PI/2:Math.PI);
          quadrant(r-.126,.165*s,s>0?0:-Math.PI/2);
        }
        stroke(l,-.165,l,.165);
        if(word[i]==='G'){stroke(r,-.165,r,.009);stroke(.013,-.02,r+.045,-.02);}
        break;
      case 'A':
        stroke(l-.022,b-.035,-.02,t+.041);stroke(.02,t+.041,r+.022,b-.035);
        stroke(-.129,-.121,.129,-.121);break;
      case 'R':case 'D':{
        const low=word[i]==='D'?b:0;
        ls();stroke(l,t,r-.126,t);stroke(l,low,r-.126,low);
        quadrant(r-.126,.165,0);quadrant(r-.126,low+.126,-Math.PI/2);
        stroke(r,low+.125,r,.166);
        if(word[i]==='R')stroke(.016,-.007,r+.015,b-.037);
        break;
      }
      case 'E':ls();top();bottom();stroke(l,0,r-.012,0);break;
      case 'N':ls();stroke(r,b-.048,r,t+.048);stroke(l,t+.023,r,b-.023);break;
      case 'T':top();stroke(0,t,0,b-.048);break;
    }
  }
}

function entry(door:Joinery,letters:Joinery){
  // Portal, steel jambs, overhead roll-up housing, track and scuff plates.
  door.box(0,4.449,20.933,8.162,1.197,.827,orange);
  door.box(0,5.072,20.876,8.338,.076,1.033,'#e58947');
  door.box(0,3.853,20.939,8.155,.064,.874,rust);
  door.box(0,4.439,21.538,7.002,1.214,.708,charcoal);
  door.shaft([-3.24,4.297,21.806],[3.24,4.297,21.806],.361,steel,.361,24);
  for(const side of [-1,1]){
    door.box(side*3.618,1.935,20.984,.84,3.869,.924,orange);
    door.box(side*3.175,1.928,21.33,.105,3.857,.39,steel);
    door.box(side*3.106,1.87,21.184,.052,3.739,.083,silver);
    door.box(side*3.613,.369,20.495,.857,.735,.078,'#735a43');
    // Low yellow impact posts are outside the central lane.
    for(const z of [20.225,21.844]){
      const x=side*3.027;
      door.shaft([x,.009,z],[x,.084,z],.198,black,.19,16);
      door.shaft([x,.075,z],[x,1.016,z],.102,yellow,.102,16);
      door.shaft([x,1.012,z],[x,1.06,z],.101,'#ffcd52',.072,16);
      for(const y of [.736,.876])door.shaft([x,y,z],[x,y+.058,z],.105,black,.105,16);
    }
    for(const x of [3.284,3.911])for(const y of [1.432,2.842,3.954,4.891])
      door.shaft([x*side,y,20.52],[x*side,y,20.494],.018,'#914422',.018,6);
  }
  lettering(letters);
  door.box(0,.007,21.196,6.208,.014,.404,silver);
  for(let i=0;i<5;i++)door.box(0,.016,21.04+i*.078,6.206,.009,.012,steel);
}

function warehouse(shell:Joinery,b:Joinery,lights:Joinery){
  const top=(x:number)=>9.29-.061*Math.abs(x);
  for(const side of [-1,1]){
    shell.box(side*11.94,4.24,31.445,.167,8.48,21.11,'#69716e');
    shell.box(side*7.57,4.234,21.061,8.856,8.468,.287,'#a69f8f');
    shell.box(side*7.975,1.033,20.855,7.87,2.066,.18,'#b0a996');
    shell.box(side*7.975,2.081,20.848,7.89,.078,.252,'#737563');
    for(let j=1;j<8;j++)shell.box(side*7.975,j*.254,20.76,7.87,.016,.012,'#8a8675');
    for(let j=0;j<26;j++){
      shell.box(side*(4.08+j*.307),5.282,20.87,.059,6.388,.133,'#b5b09f');
    }
    for(let j=0;j<70;j++)shell.box(side*11.821,5.325,21.132+j*.3,.12,6.29,.053,'#585f5b');
    for(const z of [28,35])post(b,side*8.8,z,8.758,true);
    for(const x of [1.994,5.992,9.962]){
      b.box(x*side,top(x)-.18,31.432,.112,.239,20.979,steel);
    }
    // Sprinkler mains with drop heads and pairs of small conduits.
    b.shaft([side*3.884,7.345,21.284],[side*3.884,7.345,41.75],.063,'#914339',.063,9);
    for(let j=0;j<8;j++){
      const z=22.79+j*2.535;
      b.shaft([side*3.884,7.332,z],[side*3.884,7.082,z],.016,'#ac563b');
      b.shaft([side*3.884,7.079,z],[side*3.884,7.042,z],.011,'#be995d',.062,8);
    }
    for(const x of [2.57,2.775])b.shaft([side*x,7.579,21.29],[side*x,7.579,41.8],.034,silver,.034,8);
  }
  shell.box(0,6.924,21.059,6.502,3.987,.272,'#96917e');
  for(let i=-10;i<=10;i++)shell.box(i*.307,6.828,20.872,.059,3.461,.13,'#b5b09f');
  shell.box(0,4.302,41.989,24,8.625,.204,'#656961');
  shell.box(0,2.19,41.742,5.806,4.38,.314,'#444c4a');
  for(let i=0;i<38;i++)shell.box(0,i*.109+.106,41.543,5.43,.089,.116,'#616866');
  shell.box(0,4.453,41.62,6.116,.327,.72,charcoal);
  for(const z of [21.076,41.98]){
    shell.face('#70746d',[[-12,8.443,z],[12,8.443,z],[0,9.291,z]]);
  }
  for(let j=0;j<144;j++){
    const x=-12+j/6,u=x+1/6;
    const y=top(x)-.066*(j%2),v=top(u)-.066*((j+1)%2);
    shell.face(j%2?'#676d67':'#555f5c',[[x,y,21],[u,v,21],[u,v,42],[x,y,42]]);
  }
  for(let i=0;i<=6;i++){
    const z=21.15+i*3.438;
    b.box(0,7.74,z,23.872,.126,.193,charcoal);
    b.box(0,7.819,z,23.872,.031,.254,steel);
    for(const side of [-1,1])for(let j=0;j<8;j++){
      const a=side*j*1.477,c=a+side*1.477;
      b.shaft([a,j%2?top(a)-.159:7.763,z],[c,j%2?7.763:top(c)-.159,z],.05,'#444d4c',.05,5);
      b.shaft([a,top(a)-.16,z],[c,top(c)-.16,z],.072,steel,.072,5);
    }
  }
  for(let j=0;j<5;j++)for(const x of [-7.23,-1.635,1.635,7.23]){
    const z=23.09+j*4.046;
    for(const k of [-1,1]){
      b.box(x,7.191,z+k*.942,.012,1.093,.012,'#424949');
      lights.box(x+k*.052,6.536,z,.045,.049,2.303,'#fff7de');
    }
    b.box(x,6.618,z,.251,.094,2.382,'#dad9cb');
  }
}

function tank(b:Joinery){
  const x=7.8,z=17.15;
  const ring=(y:number,h:number,r:number,t:number,color:string)=>
    b.shaft([x,y,z],[x,y+h,z],r,color,t,40);
  ring(0,.127,1.51,1.49,'#7f7c6b');
  ring(.127,.15,1.269,1.377,steel);
  ring(.259,2.509,1.374,1.374,'#cad1c6');
  for(let j=0;j<7;j++){
    const y=.326+j*.376;
    ring(y,.031,1.379,1.415,steel);
    ring(y+.028,.052,1.413,1.41,'#bac3bb');
    ring(y+.08,.023,1.41,1.377,'#e2e6dc');
  }
  for(let i=0;i<8;i++){
    const a=i*Math.PI/16,t=a+Math.PI/16;
    ring(2.766+.512*Math.sin(a),.512*(Math.sin(t)-Math.sin(a)),1.374*Math.cos(a),Math.max(.018,1.374*Math.cos(t)),'#c0c6bb');
  }
  ring(3.199,.133,.267,.268,charcoal);
  ring(3.327,.028,.296,.301,silver);
  // Fill pipe, level sight tube and brass wheel.
  b.shaft([x,.12,z-1.47],[x,3.659,z-1.47],.058,'#668277');
  b.shaft([x,3.642,z-1.47],[x,3.642,z],.058,'#668277');
  b.shaft([x,3.642,z],[x,3.312,z],.059,'#668277');
  for(const y of [.438,1.292,2.294,3.507])
    b.shaft([x,y,z-1.47],[x,y+.078,z-1.47],.079,steel,.079,12);
  b.shaft([x,.928,z-1.447],[x,.928,z-1.747],.039,'#be9758');
  const wheel=(a:number):P=>[x+.15*Math.cos(a),.928+.15*Math.sin(a),z-1.758];
  for(let j=0;j<15;j++){
    b.shaft(wheel(j*tau/15),wheel((j+1)*tau/15),.017,'#bf3d29',.017,6);
    if(j%3===0)b.shaft(wheel(j*tau/15),[x,.928,z-1.758],.012,'#bf3d29',.012,5);
  }
  b.box(x-1.434,1.485,z,.073,2.071,.188,charcoal);
  b.box(x-1.481,1.485,z,.029,2.013,.129,'#ddd8c4');
  b.box(x-1.498,1.127,z,.009,1.284,.083,'#4b909a');
  for(let i=0;i<20;i++)b.box(x-1.505,.576+i*.095,z-.042,.008,.008,i%5 ? .034 : .072,black);
  for(const side of [-1,1]){
    const u=x+side*1.27;
    b.shaft([u,0,z-1.584],[u,1.117,z-1.584],.063,yellow);
    b.shaft([u,.03,z-1.584],[u,.085,z-1.584],.115,charcoal);
    b.shaft([u,1.091,z-1.584],[u,1.091,z-.915],.062,yellow);
  }
}

// A service door, caged stock bays, conduit returns and safety rails finish
// the wall beyond the last uprights. All stay outside the search corridor.
function receivingBays(scene:Scene,root:TransformNode,b:Joinery,wire:Joinery,lights:Joinery){
  const blue='#526b78',enamel='#b5b8ae';
  for(const side of [-1,1]){
    const x=2.82*side;
    b.box(x,2.162,41.429,.211,4.308,.328,steel);
    b.box(x,2.159,41.244,.083,4.271,.047,silver);
    b.box(x,1.051,41.21,.26,2.114,.206,yellow);
    for(let j=0;j<5;j++)b.box(x,.241+j*.346,41.098,.261,.136,.021,black);
    // Recessed wire service cages extend around the back corners.
    for(let bay=0;bay<3;bay++){
      const end=3.149+bay*2.819;
      const u=side*(end+1.381);
      b.box(u,1.501,41.802,2.761,3.008,.06,'#374849');
      wire.face('#c2c4be',[[u-1.37,.159,41.242],[u-1.37,3.24,41.242],[u+1.37,3.24,41.242],[u+1.37,.159,41.242]]);
      b.box(side*end,1.625,41.251,.133,3.25,.15,silver);
      for(const h of [.153,1.093,3.227])b.box(u,h,41.245,2.794,.113,.132,steel);
      for(let i=0;i<2;i++){
        b.box(u+(i-.5)*1.194,.677,41.575,1.089,1.279,.439,i?'#8b6b52':'#ab825a');
        b.box(u+(i-.5)*1.194,.942,41.344,1.085,.035,.032,'#6b493b');
      }
    }
    for(const z of [24.79,31.58,38.543]){
      const sx=side*11.649;
      b.box(sx,1.725,z,.151,3.45,4.81,'#354747');
      wire.face('#c8c3bb',[[sx-side*.37,.113,z-2.392],[sx-side*.37,.113,z+2.392],
        [sx-side*.37,3.35,z+2.392],[sx-side*.37,3.35,z-2.392]]);
      for(const u of [-2.387,0,2.387])b.box(sx-side*.37,1.744,z+u,.131,3.482,.127,silver);
      for(const y of [.181,1.072,3.366])b.box(sx-side*.37,y,z,.142,.12,4.831,steel);
      b.box(sx-side*.558,3.621,z,.676,.198,5.316,blue);
      lights.box(sx-side*.577,3.504,z,.117,.042,2.317,cream);
    }
    b.box(side*1.82,4.787,41.259,2.432,.122,.445,enamel);
    lights.box(side*1.82,4.699,41.145,2.317,.065,.102,cream);
    // Low runs of cable tray and box sections below the corrugated ceiling.
    for(let j=0;j<4;j++){
      const u=side*(2.276+j*.076);
      b.box(u,6.464,31.617,.029,.051,20.136,j===1?'#b7583d':silver);
    }
    for(let i=0;i<6;i++){
      const z=22.786+i*3.51;
      b.box(side*2.407,6.427,z,.521,.052,.083,steel);
      b.box(side*2.399,7.083,z,.029,1.293,.036,steel);
    }
  }
  b.box(0,.115,41.421,5.428,.214,.112,yellow);
  for(const x of [-1.835,-.897,.041,.979,1.917]){
    b.box(x,2.022,41.441,.811,.433,.123,silver);
    b.box(x,2.022,41.372,.716,.341,.037,blue);
    b.box(x,2.038,41.347,.704,.019,.021,'#82959b');
  }
  b.box(0,4.424,41.282,1.295,.552,.228,'#e6ded0');
  for(const x of [-.694,.694])lights.box(x,4.423,41.231,.143,.158,.187,cream);
  if(typeof document!=='undefined'){
    const tex=new DynamicTexture('garden.building.exit-face',{width:512,height:192},scene,true);
    const c=tex.getContext() as unknown as CanvasRenderingContext2D;
    c.fillStyle='#ab2924';c.fillRect(0,0,512,192);
    c.textAlign='center';c.font='bold 164px Arial, sans-serif';c.fillStyle='#fff5e3';c.fillText('EXIT',256,151,475);
    tex.update();
    const mat=new StandardMaterial('garden.building.exit',scene);
    mat.emissiveTexture=tex;mat.disableLighting=true;
    const plane=MeshBuilder.CreatePlane('garden.building.exit',{width:1.204,height:.459},scene);
    plane.position.set(0,4.424,41.159);plane.material=mat;plane.parent=root;
    plane.metadata={castShadow:false};plane.isPickable=false;plane.freezeWorldMatrix();
  }
}

function baySign(scene:Scene,root:TransformNode,frame:Joinery){
  const mat=new StandardMaterial('garden.building.enamel',scene);
  mat.diffuseColor.set(.09,.37,.225);mat.emissiveColor.set(.022,.026,.022);
  mat.specularColor.setAll(.044);
  if(typeof document!=='undefined'){
    const tex=new DynamicTexture('garden.building.aisle-face',512,scene,true);
    const c=tex.getContext() as unknown as CanvasRenderingContext2D;
    c.fillStyle='#19513b';c.fillRect(0,0,512,512);
    c.fillStyle='#2e7850';c.fillRect(10,10,492,129);
    c.lineWidth=5;c.strokeStyle='#fbf5da';c.strokeRect(10,10,492,492);
    c.fillStyle='#fff8df';c.textAlign='center';
    c.font='bold 87px Arial, sans-serif';c.fillText('Garden',256,103,435);
    c.font='bold 368px Arial, sans-serif';c.fillText('55',250,451,431);
    tex.update();mat.diffuseTexture=tex;mat.diffuseColor.setAll(1);
    mat.emissiveTexture=tex;mat.emissiveColor.setAll(.17);
  }
  for(const [x,y,z,beam,w] of [[-4.28,3.645,15.986,5.038,1.53],[0,3.728,28.027,7.762,1.586]]){
    for(const side of [-1,1]){
      frame.box(x+side*w*.361,(beam+y)/2,z,.015,beam-y,.015,charcoal);
      const plane=MeshBuilder.CreatePlane('garden.building.aisle',{size:w},scene);
      plane.position.set(x,y,z+side*.051);plane.rotation.y=side===1?Math.PI:0;
      plane.parent=root;plane.material=mat;plane.isPickable=false;plane.receiveShadows=true;
      plane.metadata={castShadow:false};plane.freezeWorldMatrix();
    }
    frame.box(x,y,z,w+.035,w+.035,.09,charcoal);
  }
}

/** One material batch for each finish and shadow treatment. All world-space
 * dimensions are metres. Keep the walking lane and doorway completely open. */
export function createGardenBuilding(scene:Scene):void{
  const root=new TransformNode('garden.building',scene);
  const slabTop=new Joinery(),detail=new Joinery(),frame=new Joinery(),mesh=new Joinery();
  const fabric=new Joinery(),shell=new Joinery(),interior=new Joinery(),tubes=new Joinery();
  const door=new Joinery(),letters=new Joinery(),cistern=new Joinery();
  slab(slabTop,detail);
  shadeHouse(frame,fabric,mesh);
  entry(door,letters);
  baySign(scene,root,frame);
  warehouse(shell,interior,tubes);
  tank(cistern);
  receivingBays(scene,root,interior,mesh,tubes);

  function finish(name:string,group:Joinery,shadow=true){
    const material=new StandardMaterial('garden.building.'+name,scene);
    material.specularColor.setAll(.041);material.diffuseColor.setAll(.81);
    material.backFaceCulling=false;material.twoSidedLighting=true;
    const m=group.attach(root,name,material,shadow);
    m.name='garden.building.'+name;m.metadata={castShadow:shadow};
    // Joinery normally feeds the house's linear PBR finishes. Convert the
    // shared vertex tints for Babylon StandardMaterial at upload time.
    const colors=m.getVerticesData('color')!;
    for(let i=0;i<colors.length;i++)if(i%4!==3)colors[i]=Math.pow(colors[i],1/2.2);
    m.setVerticesData('color',colors);
    m.freezeWorldMatrix();
    return material;
  }
  // Sightlines continue behind the chain-link fence in both directions.
  // A service lane, parked lumber, adjoining bays and lot lights ground it.
  const service=new Joinery();
  service.box(0,-.18,6,136,.16,128,'#969490');
  for(const side of [-1,1]){
    for(let j=0;j<6;j++){
      const z=-12+j*7.3;
      const h=4.5+(j%3)*.8;
      service.box(side*40,h/2,z,14,h,7.28,j%2?'#c6b9a8':'#ccbaa4');
      service.box(side*33,h-.65,z,.56,.36,7.28,'#c77b45');
      service.box(side*32.97,1.51,z,.18,3.1,4.41,'#a4a3a0');
      service.box(side*32.83,3.21,z,.52,.14,4.6,'#767676');
      const x=side*18;
      if(j%2===0){
        service.box(x,4.35,z,.11,8.7,.11,'#656967');
        service.box(x,8.7,z,1.65,.13,.62,'#505c5b');
        service.box(x,.52,z,.46,1.08,.46,'#c3beb0');
      }
      for(let i=0;i<4;i++){
        service.box(side*14.5,.12+i*.25,z+1.8,1.45,.21,3.2,'#ceb48a');
        service.box(side*14.5,.235+i*.25,z+1.8,1.46,.026,3.21,'#846b4a');
      }
    }
  }
  service.box(0,1.39,-22,84,2.8,.32,'#afac9b');
  service.box(0,2.84,-22,84,.18,.41,'#d3cfc3');
  finish('service-lane',service,false);
  const floor=finish('concrete',slabTop,false);
  floor.diffuseColor.setAll(.78);floor.specularColor.setAll(.027);
  finish('grates',detail,false);
  finish('framework',frame);
  const fence=finish('fence',mesh,false);
  const shade=finish('shade',fabric);
  shade.emissiveColor.set(.042,.06,.053);
  const panels=finish('cladding',shell);
  panels.emissiveColor.set(.036,.036,.032);
  finish('rafters',interior);
  const lit=finish('lamps',tubes,false);
  lit.disableLighting=true;lit.emissiveColor.set(1,.976,.867);
  const portal=finish('portal',door);
  portal.diffuseColor.setAll(.93);portal.emissiveColor.set(.066,.023,.005);
  const sign=finish('letters',letters,false);
  sign.diffuseColor.setAll(1);sign.emissiveColor.set(.217,.169,.126);
  const metal=finish('tank',cistern);
  metal.specularColor.setAll(.21);metal.specularPower=39;
  if(typeof document==='undefined')return;

  const tile=new DynamicTexture('garden.building.cement',1024,scene,true);
  concrete(tile.getContext() as unknown as CanvasRenderingContext2D,1024);
  tile.update();tile.uScale=tile.vScale=1/8;tile.anisotropicFilteringLevel=8;
  floor.diffuseTexture=tile;
  const net=new DynamicTexture('garden.building.chain-link',256,scene,true);
  const c=net.getContext() as unknown as CanvasRenderingContext2D;
  c.clearRect(0,0,256,256);
  c.strokeStyle='#1f2c29';c.lineWidth=1.81;c.beginPath();
  for(let i=-8;i<=16;i++){
    c.moveTo(i*32,0);c.lineTo((i+8)*32,256);
    c.moveTo(i*32,0);c.lineTo((i-8)*32,256);
  }
  c.stroke();net.hasAlpha=true;net.update();
  net.uScale=1.29;net.vScale=1.08;
  fence.diffuseTexture=net;fence.useAlphaFromDiffuseTexture=true;fence.transparencyMode=StandardMaterial.MATERIAL_ALPHATEST;fence.alphaCutOff=.26;
  const textile=new DynamicTexture('garden.building.woven',128,scene,true);
  const ctx=textile.getContext() as unknown as CanvasRenderingContext2D;
  ctx.fillStyle='#f3f3f1';ctx.fillRect(0,0,128,128);
  for(let i=0;i<128;i+=4){
    ctx.fillStyle='#989995';ctx.fillRect(i,0,1,128);
    ctx.fillStyle='#bbbdb9';ctx.fillRect(0,i,128,1);
  }
  textile.update();textile.uScale=1.2;textile.vScale=2;
  shade.diffuseTexture=textile;
  // These meshes store world metres. Canvas textures otherwise extend
  // their outermost texel, stretching floor grain and closing the fence.
  for(const texture of [tile,net,textile]){
    texture.wrapU=texture.wrapV=DynamicTexture.WRAP_ADDRESSMODE;
  }
}
