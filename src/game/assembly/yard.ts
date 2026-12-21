import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import type { Scene } from '@babylonjs/core/scene';
import { Forms, TAU, front, glow, plus, dir, up, yardPaint, type P } from './yard-forms';
import { climbingFrame, gooRun, rampU, rampStart, slideU, surroundings } from './yard-park';

type Pose={x:number,y:number,z:number,yaw:number};
const pose=([x,y,z]:P,yaw:number):Pose=>({x,y,z,yaw});
const mix=(p:P,q:P,s:number)=>plus(p,plus(q,p,-1),s);
const ease=(x:number)=>{
  const u=Math.max(0,Math.min(1,x));
  return u*u*(3-2*u);
};
const timeFor=(time:number,still:boolean)=>still?3:Math.max(0,time);

// The girls' paths share the actual ramp curve. All stage changes also
// work on a direct restore, including when motion is reduced mid-chase.
function poses(stage:string,time:number,still:boolean):[Pose,Pose]{
  const t=timeFor(time,still);
  const start:P=[-3.33,0,-.51], rest:P=[-1.67,0,-1.39];
  const bottom:P=[-.773,0,-.19];
  if(stage==='carry'){
    const u=ease(t/.54), arc=Math.sin(Math.PI*u);
    const left=mix(rest,[-1.32,0,-.95],u), right=mix(bottom,[1.19,.08,-.95],u);
    left[1]+=.071*arc;
    right[1]+=.26*arc;
    return [pose(left,1.75-.49*u),pose(right,2.54+2.47*u)];
  }
  const ride=stage==='ramp'?0:stage==='scan'?ease(t/.67):1;
  const skate=rampU(ride);
  skate[1]+=.046+.16*Math.sin(Math.PI*ride);
  if(stage==='ramp')skate[1]*=ease(t/.59);
  const jump=stage==='slip'?ease(t/.74):0;
  const exit=stage==='catch'||stage==='piece';
  const lyla=exit?bottom:mix(skate,bottom,jump);
  lyla[1]+=.28*Math.sin(Math.PI*jump);
  const look=.71+1.42*ease((ride-.57)/.43);
  const walk=exit?1:stage==='slip'?ease((t-.08)/.65):0;
  const luna=mix(start,rest,walk);
  luna[1]+=.06*Math.abs(Math.sin(walk*3*Math.PI));
  return [
    pose(luna,1.93-.83*ride+.36*walk+(stage==='piece' ? .29 : 0)),
    pose(lyla,look+(stage==='piece' ? .41*ease(t/.57) : 0))
  ];
}

const ink='#172c47', brass='#ffaf32',mint='#53e7b8',aqua='#06a58e',satin='#fff3bd',electric='#7bfff9';
function mechanicalIguana(scene:Scene,mat:ReturnType<typeof yardPaint>){
  const pivot=new TransformNode('yard.iguana',scene);
  const part=(forms:Forms,name:string,p:P)=>{
    const mesh=forms.mesh(scene,mat,name);
    mesh.parent=pivot;
    mesh.position.set(...p);
    return mesh;
  };
  const body=new Forms();
  body.ball([0,0,0],[.39,.207,.228],ink,.5,20);
  body.ball([.011,.051,0],[.35,.194,.231],aqua,.7,20);
  body.ball([0,-.077,0],[.326,.139,.218],satin,.28,18);
  for(let i=0;i<4;i++){
    const x=-.13+i*.119;
    body.rod([x,.18,0],[x+.091,.383-.035*i,0],.067,brass,.65,10,.014);
  }
  // Two lit power cells, inlaid into a small instrument panel.
  for(const side of [-1,1])body.ball([0,.059,side*.211],[.139,.089,.039],ink);
  const cells=[-.063,.063].map(x=>{
    const lamp=new Forms();
    for(const side of [-1,1]){
      const p:P=[x,.063,side*.244];
      body.ball(p,[.051,.057,.013],'#495e6e');
      lamp.ball(p,[.042,.049,.019],electric,glow);
    }
    return part(lamp,'spark',[0,0,0]);
  });
  part(body,'chassis',[0,0,0]);
  const head=new Forms();
  head.ball([-.096,.042,0],[.303,.232,.266],mint,.67,22);
  head.ball([-.232,-.031,0],[.255,.1,.245],ink,.42,18);
  head.ball([-.231,-.055,0],[.246,.097,.242],satin,.3,18);
  head.ball([-.25,.03,0],[.253,.119,.251],mint,.69,20);
  for(const s of [-1,1]){
    const n:P=[0,0,s], p:P=[-.142,.138,s*.214];
    head.ball([-.446,.088,s*.092],[.025,.019,.018],ink);
    head.rod(plus(p,n,-.054),plus(p,n,.042),.164,aqua,.62,20);
    head.ring(plus(p,n,.043),n,.141,.019,brass,.78);
    head.ball(plus(p,n,.043),[.136,.136,.075],ink,.85,20);
    head.ring(plus(p,n,.106),n,.078,.011,electric,glow,20);
    head.ball(plus(p,n,.119),[.052,.055,.016],'#2ccbcc',glow);
    head.ball(plus([-.17,.179,s*.214],n,.135),[.023,.023,.012],'#ffffff',glow);
    head.ball([-.03,-.002,s*.24],[.035,.025,.013],'#ff9677',.2);
  }
  head.rod([.039,.177,0],[.134,.354,0],.021,ink);
  head.ball([.134,.354,0],[.047,.047,.047],'#ff8458',glow);
  const face=part(head,'face',[-.237,.11,0]);
  const legs=[];
  for(const sx of [-1,1])for(const sz of [-1,1]){
    const leg=new Forms();
    leg.ball([0,0,0],[.086,.086,.089],ink);
    leg.rod([0,0,0],[sx*.063,-.02,.147*sz],.067,mint);
    leg.ball([sx*.063,-.02,sz*.147],[.068,.068,.068],brass);
    leg.rod([sx*.063,-.02,sz*.147],[.011,-.165,.18*sz],.047,ink);
    leg.ball([-.013,-.184,.18*sz],[.102,.039,.075],mint);
    for(const k of [-1,0,1])leg.ball([-.092,-.19,.18*sz+.052*k],[.06,.029,.028],aqua);
    legs.push({mesh:part(leg,'foot',[.204*sx,-.062,.12*sz]),phase:sx*sz});
  }
  const tail=new Forms();
  const point=(i:number):P=>[.078*i,.008*i*(i-4),.004*i*i];
  for(let i=0;i<8;i++){
    const r=.117-.012*i;
    tail.ball(point(i),[r*.88,r*.83,r*.83],ink,.46,10);
    tail.rod(point(i),point(i+1),r,i%3===1?brass:mint,.61,12,r-.024);
  }
  const rudder=part(tail,'tail',[.25,0,0]);
  return {pivot,face,legs,rudder,cells};
}

function buildPrize(){
  const s=new Forms();
  const edge=(i:number,r:number,z:number):P=>[r*Math.sin(i*Math.PI/2),r*Math.cos(i*Math.PI/2),z];
  for(let i=0;i<4;i++){
    s.rod(edge(i,.29,0),edge(i+1,.29,0),.026,brass,.94);
    s.ball(edge(i,.29,0),[.028,.028,.028],'#ffefac',glow);
    s.face([edge(i,.205,0),edge(i+1,.205,0),[0,0,-.136]],front,['#efffff','#38cbe6','#366bff','#67fff7'][i],glow);
    s.rod(edge(i,.207,0),edge(i+1,.207,0),.013,'#ffffff',glow);
  }
  for(let i=0;i<7;i++){
    const a=TAU*i/7+.31;
    const p:P=[.41*Math.sin(a),.41*Math.cos(a),0];
    s.ball(p,[.018,.049,.018],'#fffbac',glow,8);
    s.ball(p,[.038,.012,.015],'#fff9d4',glow,8);
  }
  return s;
}

export function createYard(scene:Scene){
  const paint=yardPaint(scene),transparent=yardPaint(scene,true);
  const solid=new Forms(),ao=new Forms(),goo=new Forms();
  surroundings(solid,ao);
  climbingFrame(solid,ao);
  solid.mesh(scene,paint,'playground');
  ao.mesh(scene,transparent,'contacts');
  gooRun(goo);
  const ramp=goo.mesh(scene,paint,'ramp');
  ramp.position.set(...rampStart);
  const rampGround=new Forms();
  rampGround.shade([.85,0,1.18],1.85,.81,.29,'#152346',.92);
  const rampShade=rampGround.mesh(scene,transparent,'ramp shade');
  rampShade.position.set(rampStart[0],.011,rampStart[2]);

  const robot=mechanicalIguana(scene,paint);
  const shadow=new Forms();
  shadow.shade([0,0,0],.86,.45,.39);
  const contact=shadow.mesh(scene,transparent,'iguana contact');
  const prize=buildPrize().mesh(scene,paint,'lost symbol');
  const halo=new Forms();
  halo.shade([0,0,0],.65,.65,.34,electric);
  const shine=halo.mesh(scene,transparent,'symbol light');
  shine.rotation.x=Math.PI/2;
  const splash=new Forms(),drops=new Forms();
  splash.ball([0,0,0],[.72,.062,.44],'#ff51a9',.86,20);
  for(let i=0;i<11;i++){
    const a=i*2.4;
    const x=Math.cos(a),z=Math.sin(a);
    splash.ball([.666*x,0,.4*z],[.146,.045,.106],'#fe66b4',.78);
    drops.ball([.87*x,.21+.44*((i*3)%11)/11,.48*z],[.037,.059,.038],i%3?'#ff77c7':'#ffeaf8',.87,9);
  }
  const puddle=splash.mesh(scene,paint,'goo skid'), spray=drops.mesh(scene,paint,'droplets');
  const sweep=new Forms();
  sweep.ring([0,0,0],up,.51,.012,electric,glow,32);
  sweep.ring([0,.05,0],up,.53,.006,'#e3ffff',glow,32);
  const scanner=sweep.mesh(scene,paint,'scanner beam');
  const pulse=new Forms();
  pulse.ring([0,0,0],up,.624,.023,electric,glow,34);
  pulse.ring([0,-.093,0],up,.61,.008,'#fffcec',glow,34);
  const trace=pulse.mesh(scene,paint,'tube highlight');
  const ghost=new Forms();
  ghost.shade([0,0,0],.72,.72,.29,electric);
  const disk=ghost.mesh(scene,transparent,'scanner light');

  function update(stage:string,time:number,_dt:number,still:boolean,_placed:number){
    const t=timeFor(time,still), clock=still?0:t;
    const casting=stage==='ramp',scan=stage==='scan',slip=stage==='slip',caught=stage==='catch',found=stage==='piece';
    const size=casting?ease(t/.61):scan?1:slip?1-ease(t/.39):0;
    for(const mesh of [ramp,rampShade]){
      mesh.setEnabled(size>.001);
      mesh.scaling.setAll(Math.max(.001,size));
    }
    const reveal=scan?ease((t-.38)/.44):slip?1-ease(t/.42):0;
    for(const mesh of [scanner,disk]){
      mesh.setEnabled(reveal>.001);
      mesh.position.set(2.06,.37+.37*(1+Math.sin(clock*4.21)),-.395);
      mesh.scaling.setAll(Math.max(.001,reveal));
    }
    trace.setEnabled(scan&&reveal>.05);
    if(scan){
      // Trace the bend, then keep the exit marked while waiting for Action.
      const u=.06+.835*ease((t-.38)/.78);
      const d=dir(plus(slideU(u+.001),slideU(u-.001),-1));
      trace.position.set(...slideU(u));
      trace.rotation.set(Math.acos(d[1]),Math.atan2(d[0],d[2]),0);
    }
    const escape=slip?ease(t/.56):0;
    const roll=caught?ease(t/.83):found?1:0;
    const recover=found?ease((t-.24)/.47):0;
    const leave=found?ease((t-.64)/1.12):0;
    const launch=slideU(.857);
    launch[1]-=.093;
    const sand:P=[1.288,.369,-1.024];
    const p=slip?mix(launch,sand,escape):mix(sand,[.865,.45,-1.22],roll);
    const flop=found?ease(t/.23)-recover:0;
    p[1]+=.182*Math.sin(Math.PI*escape)+.213*Math.sin(Math.PI*roll)+.212*flop-.081*recover;
    p[0]+=6.34*leave;
    p[2]+=.62*leave;
    const turn=slip?-1.43+1.02*escape:-.41-TAU*roll-2.51*recover;
    const {pivot,face,legs,rudder}=robot;
    pivot.setEnabled((slip||caught||found)&&leave<.999);
    robot.cells[0].setEnabled(!found);
    robot.cells[1].setEnabled(!found&&roll<.45);
    pivot.position.set(...p);
    const tilt=.27*(roll-recover)+2.59*flop;
    pivot.rotation.set(tilt+.06*Math.sin(clock*4)*flop,turn,.012*Math.cos(clock*4));
    face.rotation.set(0,.128*Math.sin(clock*2.4),-.06*Math.sin(clock*4.27));
    rudder.rotation.y=.29*Math.sin(clock*(slip?8:4));
    for(const {mesh,phase} of legs){
      const scamper=slip ? .67*(1-escape) : caught ? .34*Math.sin(roll*Math.PI) : 0;
      mesh.rotation.z=phase*Math.sin(clock*19)*(flop*.62+scamper+leave*.94);
    }
    contact.setEnabled((slip&&escape>.34)||caught||(found&&leave<.999));
    contact.position.set(p[0],p[0]>2.08 ? .016 : .099,p[2]);
    contact.rotation.y=turn;
    const spread=caught?ease(t/.31):found?1-ease((t-.49)/.64):0;
    puddle.setEnabled(spread>.001);
    puddle.position.set(.838,.106,-1.22);
    puddle.scaling.setAll(Math.max(.001,spread));
    const arc=ease((t-.07)/.52);
    spray.setEnabled(caught&&arc>0&&arc<1);
    spray.position.set(.793,.119,-1.22);
    spray.scaling.set(.28+.83*arc,Math.max(.001,Math.sin(arc*Math.PI)),.26+.74*arc);
    prize.setEnabled(slip||caught||found);
    shine.setEnabled(found);
    if(found){
      const drop=ease(t/.61);
      prize.position.set(.176-.146*drop,.555+.476*drop+.48*Math.sin(drop*Math.PI)+.043*Math.sin(clock*4),-1.542+.082*drop);
      prize.rotation.y=TAU*drop+.28*Math.sin(clock*3);
      prize.scaling.setAll(.354+.696*drop);
      shine.position.copyFrom(prize.position);
      shine.position.z+=.08;
      shine.scaling.setAll(.3+.69*drop+.05*Math.sin(clock*4));
    }else{
      // Remain gripped in the lower jaw until the second spark goes out.
      prize.position.set(p[0]-.744*Math.cos(turn),p[1]+.081,p[2]+.744*Math.sin(turn)-.018);
      prize.rotation.y=0;
      prize.scaling.setAll(.354);
    }
  }
  update('ramp',0,0,false,0);
  return {poses,update};
}
