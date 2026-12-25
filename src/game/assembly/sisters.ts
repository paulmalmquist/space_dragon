import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { Color3 } from '@babylonjs/core/Maths/math';
import type { Scene } from '@babylonjs/core/scene';
import { contactShadow, finish, Shell, suitMaterial } from './sisters-mesh';

export type Pose = { x:number; y:number; z:number; yaw:number };
type Sister = 'luna'|'lyla';

// Pearl is a neutral review material. Lyla's final suit colour is still open.
const pearl = finish('#fff4e9', .24);
const graphite = finish('#212139', .08);
const rubber = finish('#111223', .03);
const metal = finish('#69748e', .52);
const glass = finish('#061128', .92);
const glint = finish('#cefbff', .4, .46);
const colors = {
  luna: { shell:finish('#f84188', .36), trim:finish('#bd1459'), mark:pearl, power:finish('#ff71bf', .25, .91) },
  lyla: { shell:pearl, trim:finish('#465578'), mark:graphite, power:finish('#28eeff', .25, .87) },
};

function helmet(name:Sister) {
  const { shell, trim, power, mark } = colors[name];
  const luna = name==='luna';
  const head = new Shell();
  const radius = luna ? 1 : .73;
  head.oval(shell,[0,.145,-.013],[.176,.157,.168],24,radius);
  head.oval(trim,[0,.146,.062],[.174,.137,.139],24,radius);
  head.oval(luna?pearl:metal,[0,.149,.077],[.17,.129,.13],24,radius);
  head.oval(rubber,[0,.15,.082],[.163,.123,.13],24,radius);
  head.oval(glass,[0,.15,.098],[.156,.113,.124],32,radius);
  // Polarised visor catchlight and a narrow chin guard.
  head.stripe(glint,[-.102,.205,.171],[-.066,.226,.172],.005);
  head.oval(mark,[0,.04,.129],[.078,.028,.035],12,.66);
  head.oval(power,[0,.04,.163],[.036,.006,.004],10,.55);
  for(const s of [-1,1]) {
    head.oval(graphite,[s*.165,.135,-.016],[.032,.076,.075],16,.78);
    head.oval(mark,[s*.182,.136,-.015],[.027,.065,.06],16);
    head.oval(trim,[s*.2,.136,-.015],[.013,.049,.047],16);
    head.oval(power,[s*.211,.136,-.015],[.006,.031,.03],16);
    head.oval(graphite,[s*.216,.136,-.015],[.003,.02,.02]);
    if(luna) {
      // Two small reflected status lamps on the curve of the bubble.
      head.oval(power,[s*.064,.149,.211],[.012,.031,.006],12,.84);
    } else {
      // Flying suit's swept comms fins and split scan line.
      head.shape(shell,[[.133,.019,.042,-.054,s*.171],[.18,.023,.054,-.073,s*.17],
        [.265,.008,.016,-.161,s*.158]],.55);
      head.stripe(power,[s*.024,.156,.223],[s*.099,.156,.208],.006);
      head.stripe(power,[s*.099,.156,.208],[s*.128,.162,.175],.006);
    }
  }
  if(!luna) head.oval(glint,[0,.156,.223],[.01,.015,.004]);
  return head;
}

function torso(name:Sister) {
  const { shell, trim, power, mark } = colors[name];
  const luna = name==='luna';
  const body = new Shell();
  body.shape(graphite,[[-.059,.104,.074],[.012,.13,.095],[.143,.116,.088],[.286,.155,.095],[.34,.098,.07]],.8);
  body.shape(shell,[[.116,.106,.085],[.17,.137,.106],[.274,.16,.109],[.318,.148,.094],[.346,.11,.088]],.79);
  body.shape(rubber,[[.32,.1,.094],[.333,.12,.106],[.36,.116,.102],[.375,.09,.082]]);
  body.shape(metal,[[.343,.121,.109],[.352,.121,.109]]);
  body.shape(trim,[[.02,.129,.098],[.036,.137,.102],[.072,.13,.097]],.74);
  body.oval(mark,[0,.052,.098],[.045,.028,.015],12,.55);
  body.oval(power,[0,.052,.114],[.02,.009,.003],8,.65);
  // Drop badge versus four-point locator on a recessed breast plate.
  body.oval(graphite,[0,.246,.108],[.062,.064,.016],16,.77);
  if (luna) {
    body.oval(power,[0,.235,.123],[.032,.029,.009]);
    body.shape(power,[[.24,.032,.01,.123],[.288,.002,.001,.124]]);
    body.oval(glint,[-.011,.233,.133],[.005,.008,.002]);
  } else {
    body.shape(power,[[.199,.003,.002,.125],[.246,.039,.009,.125],[.293,.003,.002,.125]]);
    body.oval(glass,[0,.246,.134],[.012,.015,.003]);
  }
  for (const s of [-1,1]) {
    body.stripe(mark,[s*.056,.248,.108],[s*.136,.296,.066],.012);
    body.oval(shell,[s*.115,.039,0],[.034,.041,.061],12,.65);
    if (luna) {
      const x=s*.083;
      body.oval(graphite,[x,.2,-.122],[.08,.177,.07],14,.64);
      body.oval(trim,[x,.2,-.144],[.071,.178,.07],14,.79);
      body.oval(power,[x,.201,-.157],[.065,.124,.067],14);
      for (const y of [.092,.31]) body.shape(pearl,[[y-.015,.069,.071,-.15,x],[y+.015,.069,.071,-.15,x]]);
    } else {
      const x=s*.084;
      body.shape(trim,[[.024,.042,.03,-.124,x],[.12,.066,.07,-.118,x],[.32,.065,.046,-.113,x],[.37,.042,.02,-.122,x]],.65);
      body.shape(shell,[[.07,.01,.026,-.128,x],[.201,.063,.042,-.146,s*.117],[.384,.012,.02,-.16,s*.19]],.56);
      body.stripe(power,[s*.114,.188,-.189],[s*.17,.33,-.186],.008);
      body.oval(power,[x,.03,-.123],[.033,.018,.026]);
    }
  }
  return body;
}

function limbs(name:Sister, s:number) {
  const { shell, trim, power, mark } = colors[name];
  const shoulder = new Shell(), elbow = new Shell();
  shoulder.shape(graphite,[[-.2,.042,.041],[-.089,.052,.049],[.01,.048,.054]]);
  shoulder.oval(shell,[0,0,0],[.072,.072,.078],16,.8);
  shoulder.shape(mark,[[-.065,.061,.064],[-.044,.065,.07]]);
  shoulder.oval(power,[s*.067,.004,0],[.008,.021,.035],10,.69);
  elbow.oval(rubber,[0,0,0],[.052,.05,.054]);
  elbow.shape(shell,[[-.159,.042,.045],[-.14,.054,.059],[-.068,.063,.063],[-.029,.058,.056]],.79);
  elbow.shape(trim,[[-.17,.045,.045],[-.142,.055,.055]]);
  elbow.oval(graphite,[s*.035,-.099,.019],[.036,.065,.052],12,.7);
  elbow.oval(power,[s*.067,-.098,.016],[.009,.042,.031],12,.65);
  if(name==='luna') {
    elbow.stripe(metal,[0,-.075,.053],[0,-.167,.062],.032);
    elbow.stripe(power,[0,-.164,.062],[0,-.184,.066],.023);
  } else {
    for(const y of [-.112,-.087]) elbow.stripe(pearl,[s*.076,y,-.005],[s*.076,y,.037],.004);
  }
  elbow.oval(graphite,[0,-.195,0],[.043,.05,.046],12,.81);
  elbow.oval(shell,[s*.024,-.198,0],[.024,.039,.046],12,.82);
  elbow.oval(trim,[-s*.019,-.198,.041],[.019,.034,.02]);
  for(const z of [-.029,-.009,.011,.031]) elbow.oval(graphite,[-s*.012,-.232,z],[.024,.023,.012],8);

  const hip = new Shell(), knee = new Shell(), boot = new Shell();
  hip.shape(graphite,[[-.244,.051,.051],[-.099,.066,.069],[.003,.066,.067],[.027,.05,.051]]);
  hip.shape(shell,[[-.176,.057,.061],[-.151,.064,.067],[-.072,.069,.071],[-.05,.063,.067]],.83);
  hip.oval(trim,[s*.061,-.106,0],[.012,.053,.04],10,.62);
  knee.oval(rubber,[0,0,0],[.057,.059,.061]);
  knee.oval(mark,[0,-.013,.049],[.05,.058,.021],12,.69);
  knee.shape(shell,[[-.234,.056,.064],[-.185,.06,.067],[-.098,.071,.075],[-.058,.061,.06]],.83);
  knee.shape(trim,[[-.118,.071,.076],[-.091,.072,.076]],.8);
  knee.oval(power,[0,-.105,.076],[.033,.007,.004],10,.7);
  boot.shape(rubber,[[-.1,.068,.111,.04],[-.092,.08,.123,.04],[-.065,.079,.121,.04]],.59);
  boot.shape(shell,[[-.067,.078,.12,.04],[-.045,.077,.116,.04],[-.009,.069,.092,.018],[.033,.059,.064]],.7);
  boot.oval(mark,[0,-.044,.121],[.067,.031,.045],12,.7);
  boot.oval(power,[0,-.043,-.076],[.045,.009,.006],10,.76);
  return { shoulder, elbow, hip, knee, boot };
}

function ease(t:number) {
  t=Math.max(0,Math.min(1,t));
  return t*t*(3-2*t);
}

function createRig(scene:Scene, name:Sister, paint:ReturnType<typeof suitMaterial>, shade:StandardMaterial) {
  const luna=name==='luna';
  const root=new TransformNode(name,scene);
  const shadow=contactShadow(scene,root);
  shadow.material=shade;
  const pelvis=new TransformNode(name+'.pelvis',scene);
  pelvis.parent=root;
  const chest=torso(name).connect(pelvis,name+'.chest',paint,[0,0,0]);
  const head=helmet(name).connect(chest,name+'.helmet',paint,[0,.36,0]);
  const joints=[-1,1].map(s=>{
    const part=limbs(name,s);
    const side=name+(s===1?'.left.':'.right.');
    const shoulder=part.shoulder.connect(chest,side+'arm',paint,[s*.164,.281,0]);
    const elbow=part.elbow.connect(shoulder,side+'glove',paint,[0,-.182,0]);
    const hip=part.hip.connect(pelvis,side+'thigh',paint,[s*.084,0,0]);
    const knee=part.knee.connect(hip,side+'shin',paint,[0,-.24,0]);
    const boot=part.boot.connect(knee,side+'boot',paint,[0,-.24,0]);
    return {s,shoulder,elbow,hip,knee,boot};
  });
  let attention=0;
  return (stage:string,time:number,dt:number,still:boolean,pose:Pose,active:Sister)=>{
    const t=still ? 5 : Math.max(0,time);
    const beat=(begin:number,peak:number,end:number,rest:number)=>
      ease((t-begin)/(peak-begin))*(1-ease((t-end)/(rest-end)));
    // The supplied feet transform owns navigation. All actions here are cosmetic.
    root.position.set(pose.x,pose.y,pose.z);
    root.rotation.y=pose.yaw;
    attention+=((active===name?1:0)-attention)*(still?1:1-Math.exp(-9*dt));
    const phase=luna?0:2.3;
    const breath=still?0:Math.sin(3.3*t+phase);
    const glance=still?0:Math.sin(1.75*t+phase);
    const bin=stage==='arrive'||stage==='sort';
    const read=!luna && bin ? (stage==='arrive' ? beat(.06,.37,.78,1.23) : .34) : 0;
    const pull=luna && stage==='cubby'?beat(.04,.29,.43,.73):0;
    const shoot=luna && stage==='ramp'?beat(0,.17,.6,.87):0;
    const save=luna && stage==='catch'?beat(0,.1,.62,1.18):0;
    const skate=!luna && stage==='scan'?beat(0,.13,.47,.68):0;
    const seek=!luna && stage==='scan'?ease((t-.36)/.34):0;
    const jump=!luna && stage==='slip'?beat(.01,.18,.54,.74):0;
    const land=!luna && stage==='slip'?beat(.62,.76,.8,1.16):0;
    const startle=stage==='slip'?beat(.01,.14,.42,.92):0;
    // Match the three footfalls authored into the yard path. The classroom
    // camera pushes forward with two quick steps toward the cubby.
    const run=luna && stage==='slip'?ease((t-.08)/.65):0;
    const walk=stage==='cubby'?ease(t/.81):0;
    const stridePhase=Math.PI*(run*3+walk*2);
    const strideWeight=Math.sin(Math.PI*(run+walk));
    const step=Math.cos(stridePhase)*strideWeight;
    const lift=stage==='piece'?beat(.04,.32,.47,.89):0;
    const carry=stage==='carry'?1:stage==='piece'?ease((t-.47)/.42):0;
    const lookUp=(luna && stage==='scan'?ease(t/.52):0)+carry;
    const aim=read+pull+shoot+save+seek;
    const squat=.021+.003*breath+.06*pull+.106*shoot+.082*save+.072*skate+.053*jump+.11*land+.128*lift;
    pelvis.position.set(0,.58-squat,-squat*.32);
    shadow.setEnabled(skate+jump<.035 && !(stage==='carry' && pose.y>.1));
    shadow.position.y=luna && stage==='slip'?-pose.y:0;
    const lean=.047+.016*attention+.014*breath+.096*read+.24*pull+.46*shoot+.26*save
      +.34*skate+.28*land+.48*lift-.16*startle-.063*carry;
    chest.rotation.set(lean,-.113*aim+.025*glance,-.027*glance+.1*skate);
    head.rotation.set((bin?.20:0)+.075*read+.25*shoot+.17*lift-.31*lookUp-.71*lean+.05*breath,
      .049*glance+.11*aim+.1*seek*glance, .055*glance-.075*attention-.14*startle);

    for(const {s,shoulder,elbow,hip,knee,boot} of joints) {
      const primary=s===1;
      const reach=primary?aim:0;
      const balance=skate+jump+.5*startle;
      const spread=.15+.027*glance*s+.97*balance+.13*reach+.28*(primary?0:aim)-.45*(carry+lift);
      const swing=primary?-.16:.013;
      shoulder.rotation.set(-lean+swing+.047*breath*s-.92*reach+.42*shoot*(primary?1:0)
        +.55*balance*s+.36*step*s-.54*startle-.74*carry-.36*lift,0,s*spread);
      elbow.rotation.x=-.343-.092*attention-.19*reach-.266*carry-.11*lift+.047*glance*s;

      // Solve both equal-length leg links against the planted ankle, so the
      // boots stay flat through a squat. The trailing skate only lifts in air.
      const stride=s*(skate*.157+jump*.12+step*.144);
      const rise=.11*Math.max(0,s*Math.sin(stridePhase))+(s===1?skate*.139:skate*.034)+jump*(s===1?.15:.038);
      const down=.48-squat-rise;
      const forward=stride+squat*.32;
      const bend=Math.acos(Math.min(1,Math.hypot(down,forward)/.48));
      const pitch=-Math.atan2(forward,down);
      hip.rotation.x=pitch-bend;
      knee.rotation.x=bend*2;
      boot.rotation.x=-pitch-bend+.41*rise;
    }
  };
}

/** Pose arrays are always ordered Luna then Lyla. Y is the sole plane.
 * No scene observers or autonomous timers survive the mission camera. */
export function createSisters(scene:Scene) {
  const paint=suitMaterial(scene);
  const shade=new StandardMaterial('assembly.contact-shadow',scene);
  shade.disableLighting=true;
  shade.emissiveColor=new Color3(.05,.032,.081);
  shade.disableDepthWrite=true;
  shade.backFaceCulling=false;
  const luna=createRig(scene,'luna',paint,shade), lyla=createRig(scene,'lyla',paint,shade);
  return {
    update(stage:string,time:number,dt:number,still:boolean,poses:[Pose,Pose],active:Sister) {
      paint.setFloat('beam',still?0:.5+.5*Math.sin(time*6));
      luna(stage,time,dt,still,poses[0],active);
      lyla(stage,time,dt,still,poses[1],active);
    },
  };
}
