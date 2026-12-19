import { Forms, TAU, up, front, plus, dir, cross, glow, turf, sand, sky } from './yard-forms';
import type { P } from './yard-forms';

const pool='#1596a1', dark='#195972', cream='#fff1cb', amber='#f5a934', coral='#ef6042';
const palette=[coral,amber,cream,pool];
const roof='#d74d38', rubber='#203b51';

/** X and Z mark the painted deck edge. Lyla's final pose shares this height. */
export const deck=1.5;
export const rampStart:P=[-2.34,.053,-1.21];
export const rampEnd:P=[-.71,deck+.01,.84];

export function rampU(t:number):P {
  const p=plus(rampStart,plus(rampEnd,rampStart,-1),t);
  p[1]-=.24*Math.sin(Math.PI*t);
  return p;
}

const side=dir([rampEnd[2]-rampStart[2],0,rampStart[0]-rampEnd[0]]);

/** A continuous bank of pink slime. The runner and the raised edges taper
 * into separate droplets at the foot of the launch. Pivot at the foot. */
export function gooRun(shape:Forms) {
  const point=(u:number,x:number,lift=0):P=>{
    const p=plus(rampU(u),rampStart,-1);
    p[1]+=lift;
    const width=.43+.18*Math.exp(-8*u)+.028*Math.sin(20*u);
    return plus(p,side,x*width);
  };
  for(let j=0;j<=18;j++){
    const t=j/18;
    const a=dir(plus(up,dir([1,0,1.2]),-(.55-.28*Math.cos(Math.PI*t))));
    let previous=0;
    for(let k=0;k<=10;k++){
      const x=(k-5)*.2;
      const i=shape.vertex(point(t,x,.042*Math.cos(x*1.8)),dir(plus(a,side,x*.3)),Math.abs(k-5)>3?'#ed318d':'#ff62b8',.95);
      if(j&&k)shape.quad(previous,i,i-11,previous-11);
      previous=i;
    }
  }
  // Keep the ribbon's eleven-vertex rows contiguous before adding the rails.
  for(let j=1;j<=18;j++){
    const t=j/18;
    for(const x of [-1,1]){
      const a=point((j-1)/18,x),b=point(t,x);
      shape.rod(a,b,.075,'#fa329c',1,8);
      shape.ball(a,[.076,.076,.076],'#fa329c',1,7);
      if(j%5!==0)shape.rod(point((j-1)/18,x*.93,.067),point(t,x*.93,.067),.015,'#ffccdf',glow,6);
    }
  }
  for(const t of [.21,.46,.71]){
    for(const x of [-1,1]){
      const p=point(t,.52*x,.072),q=point(t+.071,0,.072);
      shape.rod(p,q,.047,'#fff5e5',glow,7);
      shape.ball(p,[.046,.046,.046],'#fff5e5',glow,7);
    }
  }
  shape.ball([0,-.026,0],[.66,.07,.5],'#ff50a6',.87,18);
  for(let i=0;i<9;i++)shape.ball([.71*Math.cos(i*3.8),-.036,.54*Math.sin(i*3.8)],[.08,.041,.1],'#ff73be',1,9);
}

// The same centreline drives the steel tube and the iguana's emergence.
export function slideU(t:number):P {
  const a=t*Math.PI*.63;
  return [.16+2.06*Math.sin(a),1.99-1.48*t*t*(3-2*t),1.83-2.2*(1-Math.cos(a))*.76];
}
function slideBasis(t:number) {
  const n=dir(plus(slideU(t+.001),slideU(t-.001),-1));
  const v=dir([n[2],0,-n[0]]);
  const w=cross(n,v);
  return {n,v,w};
}

function curvedSlide(s:Forms) {
  const steps=40, angleSteps=32;
  const point=(t:number,a:number,r:number)=>{
    const {v,w}=slideBasis(t);
    const normal=plus(plus([0,0,0],v,Math.sin(a)),w,Math.cos(a));
    return {normal,p:plus(slideU(t),normal,r)};
  };
  for(const exterior of [true,false]){
    for(let j=0;j<=steps;j++){
      const t=j/steps;
      const start=Math.max(0,Math.min(1,(t-.72)*9))*1.31;
      for(let k=0;k<=angleSteps;k++){
        const angle=start+k*(TAU-2*start)/angleSteps;
        const {p,normal}=point(t,angle,exterior ? .555 : .512);
        const n=exterior?normal:plus([0,0,0],normal,-1);
        const color=exterior?(j<10?'#f19226':'#ffad29'):'#ffc945';
        const id=s.vertex(p,n,color,.52,exterior ? .97 : j<31 ? .53 : .94);
        if(j&&k)s.quad(id-1,id,id-angleSteps-1,id-angleSteps-2);
      }
    }
  }
  for(const t of [.025,.237,.476,.696]){
    const center=slideU(t),{n,v,w}=slideBasis(t);
    s.ring(center,n,.556,.047,t>.5?'#ed6926':coral,.54,32);
    for(let i=0;i<8;i++){
      const a=TAU*(i+.3)/8;
      s.ball(plus(plus(center,v,.59*Math.sin(a)),w,.59*Math.cos(a)),[.029,.029,.029],cream,.62,7);
    }
  }
  for(const sign of [1,-1]){
    const edge=(i:number)=>point(i/steps,sign*Math.min(1,Math.max(0,(i/steps-.72)*9))*1.31,.533).p;
    for(let i=29;i<=steps;i++){
      s.rod(edge(i-1),edge(i),.052,'#ffce4c',.54,8);
      s.ball(edge(i),[.053,.053,.053],'#ffce4c',.59,8);
    }
  }
  for(let i=0;i<18;i++){
    const tip=(j:number)=>point(1,1.31+j*(TAU-2.62)/18,.532).p;
    s.rod(tip(i),tip(i+1),.051,'#e9781c',.59,9);
  }
  // A pedestal underneath the bend.
  const [x,y,z]=slideU(.51);
  s.rod([x,.025,z],[x,y-.38,z],.095,dark);
  s.rod([x,.023,z],[x,.15,z],.148,pool);
}

/** Faceted striped shade, open railings and brass bolt heads. */
export function climbingFrame(s:Forms,ao:Forms) {
  const x=-.7,z=1.75;
  ao.shade([x+.54,.006,z+.45],2.55,2.03,.36);
  ao.shade([x+2.28,.007,z+1.45],2.14,1.91,.22);
  ao.shade([x+1.16,.007,z+.66],1.84,1.34,.2);
  ao.shade([1.66,.008,.61],1.52,2.34,.25,'#142d45',.29);
  ao.shade([1.95,.01,-.4],.79,.72,.48);
  for(const px of [x-.91,x+.91])for(const pz of [z-.96,z+.96]){
    s.rod([px,0,pz],[px,3.16,pz],.083,dark,.61);
    for(const h of [.18,1.35,1.55,2.98])s.rod([px,h-.066,pz],[px,h+.066,pz],.112,h<1?rubber:pool);
    s.ball([px,3.13,pz],[.125,.125,.125],amber,.56);
    ao.shade([px,.014,pz],.34,.37,.42);
    ao.shade([px+.83,.01,pz+.55],1.44,.16,.26,'#142d45',.588);
  }
  for(let i=0;i<9;i++)s.box([x,deck-.076,.892+i*.212],[1.99,.15,.205],i%2?'#af674a':'#bd7855');
  s.box([x,deck-.121,.737],[2.12,.195,.095],pool);
  for(let i=-5;i<=5;i++)s.ball([x+.17*i,1.387,.672],[.028,.028,.023],cream,.58,7);
  for(let i=0;i<8;i++){
    const px=x+(i-3.5)*.208;
    s.rod([px,deck,2.65],[px,2.21,2.65],.034,amber);
    if(i>=2 && i<=5)continue;
    s.rod([px,deck,.78],[px,2.14,.78],.034,coral);
  }
  for(const sign of [-1,1]){
    s.rod([x+.91*sign,2.14,.78],[x+.477*sign,2.14,.78],.057,coral);
    s.ball([x+.477*sign,2.14,.78],[.058,.058,.058],coral);
    s.rod([x+.477*sign,1.51,.78],[x+.477*sign,2.14,.78],.054,coral);
  }
  s.rod([x-.91,2.21,2.65],[x+.91,2.21,2.65],.06,amber);
  // Slanted ladder with alternating climbing holds.
  for(const z0 of [1.35,2.16])s.rod([-2.73,.03,z0],[-1.63,1.55,z0],.068,pool);
  for(let i=0;i<6;i++){
    const y=.216+i*.226,px=-2.73+.71*y;
    s.rod([px,y,1.35],[px,y,2.16],.046,i%2?coral:amber);
  }
  s.rod([x,3.04,z],[x,3.23,z],1.455,'#145772',.4,32);
  s.rod([x,3.18,z],[x,3.26,z],1.49,cream,.45,32);
  // Stitched canopy over the launch platform.
  const edge=(i:number,r:number,y:number):P=>[x+Math.cos(i*TAU/24)*r,y,z+Math.sin(i*TAU/24)*r];
  for(let i=0;i<24;i++){
    const c=Math.floor(i/3)%2?roof:coral;
    const n=dir([Math.cos((i+.5)*TAU/24),1.55,Math.sin((i+.5)*TAU/24)]);
    s.face([edge(i,1.5,3.25),edge(i+1,1.5,3.25),edge(i+1,.1,4.1),edge(i,.1,4.1)],n,c,.46);
    if(i%3===0)s.rod(edge(i,1.5,3.26),edge(i,.08,4.11),.019,'#ff9a5d');
  }
  s.ball([x,4.12,z],[.145,.145,.145],amber,.74);
  s.rod([x,4.18,z],[x,4.62,z],.024,dark);
  s.face([[x,4.62,z],[x+.58,4.48,z],[x,4.32,z]],front,'#ffc245');
  // Star medallion on the awning's front rim.
  const badge:P=[x,3.16,z-1.48];
  s.rod(badge,plus(badge,front,.11),.27,pool,.4,22);
  s.ring(plus(badge,front,.119),front,.231,.022,cream);
  for(let i=0;i<10;i++){
    const p=(n:number):P=>[x+Math.sin(n*TAU/10)*(n%2 ? .085 : .186),3.16+Math.cos(n*TAU/10)*(n%2 ? .085 : .186),z-1.61];
    s.face([p(i),p(i+1),[x,3.16,z-1.61]],front,'#ffce52',glow);
  }
  curvedSlide(s);
}

export function surroundings(s:Forms,ao:Forms) {
  let seed=92024;
  function rnd(){return (seed=seed*16807%2147483647)/2147483647;}
  s.face([[-65,-5,28],[65,-5,28],[65,55,28],[-65,55,28]],front,'#ffffff',sky);
  s.face([[-40,0,-8],[40,0,-8],[40,0,28],[-40,0,28]],up,'#399881',turf);
  // A pale sport surface and stitched safety perimeter.
  for(let i=0;i<100;i++){
    const a=i*TAU/100;
    const point=(a:number,r:number,y:number):P=>[r*Math.sin(a),y,r*Math.cos(a)+.45];
    s.face([point(a,4.23,.004),point(a+TAU/100,4.23,.004),point(a+TAU/100,4.15,.004),point(a,4.15,.004)],up,'#eae5ae');
    s.face([[0,.002,.45],point(a,4.13,.002),point(a+TAU/100,4.13,.002)],up,'#31899a',turf);
  }
  // Sandbox edged with painted sleepers and inset round bolt heads.
  const sx=.48,sz=-1.15;
  s.box([sx,.043,sz],[2.92,.073,1.34],'#e5b963',sand);
  ao.shade([sx,.007,sz],2.27,1.22,.28);
  for(const sign of [-1,1]){
    s.box([sx,.075,sz+.674*sign],[3.04,.15,.094],sign<0?'#c77a3a':'#aa6332');
    s.box([sx,.146,sz+.674*sign],[3.04,.024,.108],'#ffca72');
    s.box([sx+1.484*sign,.075,sz],[.103,.15,1.25],'#df944b');
    for(let j=0;j<8;j++)s.ball([sx+.4*(j-3.5),.081,sz+sign*(.49+rnd()*.094)],[rnd()*.13+.13,rnd()*.021+.012,.14],j%2?'#efc277':'#e5bd72',.07,7);
    for(const dx of [-1.425,-.7,.7,1.425])s.ball([sx+dx,.15,sz+.675*sign],[.024,.019,.024],dark,.22,7);
  }
  // Pitched roofs, classroom windows and privacy fence.
  for(let i=0;i<3;i++){
    const x=(i-1)*10,z=12+rnd()*3;
    s.box([x,1.75,z],[9.8,3.5,5.3],i===1?'#ebca92':'#e8d1b2');
    s.box([x,3.35,z-2.72],[9.96,.3,.38],cream);
    s.face([[x-5,3.51,z-2.91],[x+5,3.51,z-2.91],[x+3.78,4.72,z],[x-3.78,4.72,z]],dir([0,1,-.42]),'#9f6046');
    for(let k=0;k<7;k++){
      const px=x+(k-3)*1.26;
      s.box([px,2.22,z-2.66],[1.12,1.78,.15],cream);
      s.box([px,2.22,z-2.76],[.99,1.61,.094],'#4a6f7e');
      s.box([px,2.22,z-2.81],[.053,1.61,.04],cream);
      s.box([px,2.44,z-2.81],[.99,.061,.04],cream);
    }
  }
  for(let i=-46;i<=46;i++){
    const x=i*.265,h=1.36+rnd()*.032;
    s.box([x,h/2,6.73],[.242,h,.1],i%3?'#d0b483':'#dbbf8f',.12);
    if(i%8===0){
      s.box([x,.771,6.6],[.19,1.54,.19],cream);
      s.ball([x,1.589,6.6],[.132,.132,.132],cream,.3,8);
    }
  }
  for(const y of [.32,1.18])s.box([0,y,6.627],[24.6,.11,.11],'#bf9965');
  // Leaf masses and dappled patches under the trees.
  for(const x of [-9,-6,-3.8,1.25,5.1,8.3,11]){
    const z=7.58+rnd()*.47;
    s.rod([x,.02,z],[x,3.65,z],.24,'#856340',.08,8,.135);
    for(let k=0;k<20;k++){
      const a=k*2.4,r=1.92*Math.sqrt(rnd()),y=4.7+rnd()*1.32-r*.64;
      s.ball([x+r*Math.cos(a),y,z+r*Math.sin(a)],[.97,.85,.92],y<4?'#326e54':k%2?'#47904c':'#6ca347',.07,7);
    }
    ao.shade([x,.008,z-1.61],2.8,1.84,.32);
  }
  for(let k=0;k<54;k++){
    const x=-10+k*.37,y=.26+rnd()*.21;
    s.ball([x,y*.67,6.19],[.51,y,.44],k%3?'#60974c':'#35774f',.06,7);
  }
  for(const x of [-9.2,-2.65,4.23,9]){
    const h=6+rnd()*1.85;
    s.rod([x,0,10],[x-.33,h,10],.22,'#8b6b50',.06,8,.12);
    for(let k=0;k<13;k++){
      const a=TAU*k/13,r=1.44+rnd()*1.15;
      const origin:P=[x-.33,h,10];
      const edge=(t:number,side:number):P=>plus(plus(origin,[r*Math.sin(a),.82*Math.sin(t*Math.PI)-t*(k%2 ? .9 : .1),r*Math.cos(a)],t),[Math.cos(a),0,-Math.sin(a)],side*.36*Math.sin(t*Math.PI));
      for(let j=0;j<5;j++){
        const a0=j/5,a1=(j+1)/5;
        s.face([edge(a0,-1),edge(a0,1),edge(a1,1),edge(a1,-1)],up,k%3?'#497f4a':'#3b704b',.02);
      }
    }
  }
  // Swing set, colourful climbing steps and bunting.
  for(const x of [-6.04,-2.82]){
    for(const z of [3,5.12]){
      s.rod([x,0,z],[x,2.75,4.06],.064,coral);
      ao.shade([x,.01,z],.32,.33,.3);
      const dx=1.94,dz=5.31-z;
      ao.shade([x+dx*.5,.012,z+dz*.5],Math.hypot(dx,dz)*.75,.112,.24,'#142d45',Math.atan2(dz,dx));
    }
    s.ball([x,2.75,4.06],[.116,.116,.116],amber);
  }
  s.rod([-6.17,2.75,4.06],[-2.69,2.75,4.06],.072,amber);
  for(const x of [-5.08,-3.79]){
    s.box([x,.56,3.94],[.68,.098,.36],dark);
    for(const d of [-.294,.294])s.rod([x+d,.56,3.94],[x+d,2.74,4.06],.018,rubber,.65,7);
    ao.shade([x+.2,.01,4.06],.53,.36,.43);
  }
  for(let k=0;k<4;k++){
    const x=3.29+k*.67,h=.23+.16*(k%3),z=1.8+.46*Math.sin(k);
    s.rod([x,0,z],[x,h,z],.246,rubber);
    s.rod([x,h-.1,z],[x,h+.04,z],.29,palette[k],.4,18);
    ao.shade([x,.01,z],.49,.42,.4);
  }
  for(const side of [-1,1]){
    const position=(t:number):P=>[-.7+side*(1.18+7.4*t),3.28-.61*Math.sin(Math.PI*t)+t*.94,2.1+t*4.32];
    const end=position(1);
    s.rod([end[0],0,end[2]],end,.042,dark);
    s.ball(end,[.079,.079,.079],amber);
    for(let i=0;i<15;i++){
      const a=position(i/15),b=position((i+1)/15);
      s.rod(a,b,.011,dark,.3,5);
      if(!i)continue;
      s.face([a,b,plus(plus(a,plus(b,a,-1),.5),up,-.34)],front,palette[i%4],.15);
    }
  }
}
