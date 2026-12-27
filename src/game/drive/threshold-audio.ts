import { flocks, sprinkler } from './street-life-motion.ts';
import type { DepartureCue as Cue } from './departure.ts';
import { nearbyTraffic, trafficPose, type TrafficState } from './traffic.ts';

type Surface = 'tile' | 'concrete' | 'grass';
type Sound = Cue | Surface | 'warbler' | 'reply' | 'wings';
interface ListenerPose {
  x: number; z: number; yaw: number;
  /** Continuous enclosure values. Open air is the default. */
  inside?: number; cabin?: number;
  walkSpeed?: number; surface?: Surface; paused?: boolean; reducedMotion?: boolean;
}

const unit = (x: number) => Math.max(0, Math.min(x, 1));
const tau = Math.PI * 2;
const rate = 24000;

/** Camera yaw is clockwise from world +Z. Keep some sound in the far ear.
 * The near-field floor avoids a pan flip as a passing source crosses the listener. */
export function pointMix(listener: ListenerPose, x: number, z: number, reach: number) {
  const dx = x-listener.x, dz = z-listener.z;
  const distance = Math.hypot(dx, dz);
  const side = dx*Math.cos(listener.yaw)-dz*Math.sin(listener.yaw);
  const pan = .90 * side / Math.max(distance, 2.2);
  const gain = (1-unit(distance/reach)) ** 2;
  return { distance, pan, gain };
}

export function enclosureMix(pose: ListenerPose) {
  const inside = unit(pose.inside ?? 0), cabin = unit(pose.cabin ?? 0);
  return {
    cutoff: 12000 * Math.pow(.09, inside) * Math.pow(.06, cabin),
    outside: (1 - .61 * inside) * (1 - .72 * cabin),
    room: inside * (1 - cabin),
  };
}

function randomSequence(seed:number) {
  return () => {
    seed = (Math.imul(1664525,seed)+1013904223)>>>0;
    return seed / 4294967296;
  };
}

/** Short original foley clips. Render once per variation. The heel, sole and
 * grit have separate envelopes, as do the handle, latch and door cavity. */
export function renderThresholdCue(name: Sound, variation=0) {
  const noise = randomSequence(731+variation*371);
  const samples = new Float32Array(Math.ceil(rate * (name==='ignition' ? 1.08 : .68)));
  const burst = (offset:number, duration:number, volume:number, hz:number, end=hz, grit=0, attack=.003) => {
    const start = Math.round(rate*offset);
    let phase=0, previous=0;
    for(let i=start; i<Math.min(samples.length,start+duration*rate); i++) {
      const t=(i-start)/rate, u=t/duration;
      const env=Math.min(1,t/attack)*Math.exp(-4*u)*Math.min(1,(1-u)*10);
      const f=hz+(end-hz)*u;
      phase+=tau*f/rate;
      // The cutoff of the filtered dust also falls away with the step.
      previous+=(2*noise()-1-previous)*Math.min(1,tau*f/rate);
      samples[i]+=env*volume*((1-grit)*Math.sin(phase)+grit*previous);
    }
  };
  const click = (at:number, pitch:number, level:number) => {
    burst(at,.039,level,2700,500,.86,.0009);
    burst(at,.047,level*.36,pitch,pitch*.78,.21);
  };
  switch(name) {
    case 'tile':
    case 'concrete':
    case 'grass': {
      const hard = name==='tile', soft=name==='grass';
      const pitch=(hard?135:soft?81:109)+variation*5;
      const toe=.081+noise()*.04;
      burst(0,.123,.078,pitch,pitch*.47,.32,.006);
      burst(.003,.085,soft?.027:.064,hard?2200:1450,510,1,.004);
      burst(toe,.139,.044,pitch*1.21,pitch*.72,.51,.009);
      burst(toe,.137,soft?.048:.026,1400,720,1,.016);
      if(hard)burst(.028,.126,.017,386,335,.33);
      if(!hard)for(let i=0;i<(soft?16:7);i++)
        burst(.018+noise()*.17,.036,.013,1100+noise()*3300,1000,1);
      break;
    }
    case 'front-open':
      click(.001,691,.104); click(.046,489,.078);
      burst(.028,.23,.072,134,89,.34);
      burst(.112,.39,.036,463,302,.9,.032);
      break;
    case 'front-close':
      burst(.01,.276,.14,117,61,.28);
      burst(.031,.195,.063,420,341,.91);
      click(.042,780,.102);
      break;
    case 'unlock':
      burst(0,.156,.078,934,420,.79);
      click(.119,720,.072);
      break;
    case 'van-open':
      click(.002,696,.116); click(.04,410,.08);
      burst(.047,.2,.078,88,72,.26);
      burst(.138,.4,.051,432,167,1,.036);
      break;
    case 'van-close':
      burst(0,.086,.036,2300,404,.98);
      burst(.018,.281,.16,102,47,.14);
      burst(.026,.16,.116,370,141,.79);
      click(.038,562,.071);click(.068,702,.047);
      break;
    case 'seat':
      burst(.006,.412,.037,1611,640,1,.044);
      burst(.076,.272,.042,124,94,.75,.019);
      break;
    case 'belt':
      burst(.002,.32,.039,2553,1683,1,.048);
      click(.254,1180,.116);click(.275,642,.092);
      break;
    case 'ignition':
      click(0,570,.062);
      for(let i=0;i<5;i++)burst(.035+i*.058,.089,.068,179+i*23,163,.73,.014);
      burst(.26,.78,.107,68,33,.18,.07);
      burst(.29,.59,.042,132,80,.35,.05);
      break;
    case 'warbler':
      burst(.015,.121,.029,2210,3400,0,.026);
      burst(.148,.128,.023,2720,1970,0,.02);
      burst(.315,.102,.018,2430,3140,0,.022);
      break;
    case 'reply':
      burst(.004,.163,.018,2470,1250,0,.028);
      burst(.208,.176,.023,1726,2665,0,.039);
      break;
    case 'wings':
      for(let i=0;i<4;i++)burst(i*.144,.143,.068-i*.008,728,310,1,.032);
      break;
  }
  return samples;
}

export function createThresholdAudio(ctx: AudioContext) {
  const master=ctx.createGain(), outside=ctx.createGain(), shell=ctx.createBiquadFilter();
  const clips=new Map<string,AudioBuffer>();
  const playing=new Set<AudioBufferSourceNode>();
  const random=randomSequence(65539);
  let elapsed=0, stepDistance=.195, stepIndex=0, nextCall=1.1, lastTraffic=-1, disposed=false;
  master.connect(ctx.destination);
  shell.type='lowpass';
  outside.connect(shell).connect(master);
  const set=(p:AudioParam,v:number,lag=.12)=>p.setTargetAtTime(v,ctx.currentTime,lag);

  function oneShot(name:Sound, volume:number, pan:number, outdoors=false, variation=0, delay=0) {
    if(disposed||volume<.01)return;
    const key=name+variation;
    let clip=clips.get(key);
    if(!clip) {
      const pcm=renderThresholdCue(name,variation);
      clip=ctx.createBuffer(1,pcm.length,rate);
      clip.getChannelData(0).set(pcm);clips.set(key,clip);
    }
    const source=ctx.createBufferSource(), level=ctx.createGain(), stereo=ctx.createStereoPanner();
    stereo.pan.value=pan;level.gain.value=volume;
    source.buffer=clip;source.connect(level).connect(stereo).connect(outdoors?outside:master);
    source.onended=()=>{playing.delete(source);source.disconnect();level.disconnect();stereo.disconnect();};
    playing.add(source);source.start(ctx.currentTime+delay);
  }
  function cue(name:Cue) {
    const pan=name==='van-close'||name==='van-open'?-.47:name==='belt'?.22:0;
    oneShot(name,1,pan);
  }

  // A shared source buffer with staggered playback offsets keeps the beds
  // decorrelated. Traffic uses two stable slots, never a new node per tick.
  const air=ctx.createBuffer(1,rate*4,rate), pcm=air.getChannelData(0);
  for(let i=0;i<pcm.length;i++)pcm[i]=random()*2-1;
  function noiseBed(cutoff:number, pan:number, room=false) {
    const source=ctx.createBufferSource(), filter=ctx.createBiquadFilter();
    const gain=ctx.createGain(), stereo=ctx.createStereoPanner();
    gain.gain.value=0;stereo.pan.value=pan;
    source.buffer=air;source.loop=true;
    filter.type='lowpass';filter.frequency.value=cutoff;filter.Q.value=.38;
    source.connect(filter).connect(gain).connect(stereo).connect(room?master:outside);
    source.start(0,random()*3);playing.add(source);
    return {filter,gain:gain.gain,pan:stereo.pan};
  }
  const blower=noiseBed(215,-.29,true), leaves=noiseBed(889,.45), water=noiseBed(3360,0);
  const lanes=[-1,1].map(()=>({id:'',...noiseBed(1200,0)}));
  const birds=flocks.map(p=>({...p,armed:true}));

  function nearbyVehicles(pose: ListenerPose,traffic?:TrafficState) {
    const cars=traffic?nearbyTraffic(traffic,pose.x,pose.z,44).map(v=>{
      const point=trafficPose(v),rel=pointMix(pose,point.x,point.z,44);
      const approach=((pose.x-point.x)*Math.sin(point.yaw)+(pose.z-point.z)*Math.cos(point.yaw))/Math.max(rel.distance,1);
      const pace=unit(v.speed/23), level=rel.gain*(.012+.107*pace);
      return {id:v.id,level,pan:rel.pan,hz:(441+2973*pace)*(1+.11*approach)};
    }).sort((a,b)=>b.level-a.level).slice(0,2):[];
    for(const lane of lanes) {
      const car=cars.find(c=>c.id===lane.id)??cars.find(c=>!lanes.some(l=>l.id===c.id));
      set(lane.gain,car?.level??0);
      lane.id=car?.id??'';
      if(car) {set(lane.pan,car.pan,.064);set(lane.filter.frequency,car.hz);}
    }
  }

  function update(dt:number,pose:ListenerPose,traffic?:TrafficState) {
    if(disposed)return;
    const delta=Math.max(0,Math.min(.12,dt));
    set(master.gain,pose.paused?0:1,.025);
    if(pose.paused)return;
    elapsed+=delta;
    const mix=enclosureMix(pose);
    set(outside.gain,mix.outside);set(shell.frequency,mix.cutoff);
    set(blower.gain,.028*mix.room);
    set(leaves.gain,.012+.004*Math.sin(elapsed*.89)+.003*Math.sin(elapsed*1.41));
    const spray=pointMix(pose,sprinkler.x,sprinkler.z,26);
    set(water.gain,pose.reducedMotion?0:spray.gain*(.032+.026*Math.cos(tau*elapsed/sprinkler.period)**2));
    set(water.pan,spray.pan);
    if(elapsed-lastTraffic>=.06) {lastTraffic=elapsed;nearbyVehicles(pose,traffic);}
    if(elapsed>=nextCall) {
      // Sparse calls from either side. Even stopped at the threshold the
      // listener can hear the yard change as the front door opens.
      const side=random()>.5?1:-1;
      const bird=pointMix(pose,pose.x+side*(7+random()*7),pose.z+random()*16-8,33);
      oneShot(side>0?'warbler':'reply',bird.gain,bird.pan,true);
      nextCall=elapsed+3+random()*6;
    }
    for(const flock of birds) {
      const loc=pointMix(pose,flock.x,flock.z,55);
      if(loc.distance>140)flock.armed=true;
      if(flock.armed&&loc.distance<flock.trigger) {
        flock.armed=false;
        if(pose.reducedMotion)continue;
        oneShot('wings',loc.gain,loc.pan,true);
        oneShot('wings',loc.gain*.86,loc.pan,true,0,flock.gap);
      }
    }
    const speed=Math.max(0,pose.walkSpeed??0);
    // One heel strike at each trough of the walking camera. The same
    // distance clock continues when reduced motion disables the bob.
    if(speed<.1)return;
    stepDistance+=speed*delta;
    const stride=.78;
    if(stepDistance>=stride) {
      stepDistance%=stride;
      const side=(stepIndex++%2===0?-.1:.1);
      oneShot(pose.surface??((pose.inside??0)>.5?'tile':'concrete'),.53+.36*unit(speed/2.2),side,false,stepIndex%3);
    }
  }

  return {cue,update,dispose(){
    if(disposed)return;
    disposed=true;master.disconnect();
    for(const src of playing){src.stop();src.disconnect();}
    playing.clear();clips.clear();outside.disconnect();shell.disconnect();
  }};
}
