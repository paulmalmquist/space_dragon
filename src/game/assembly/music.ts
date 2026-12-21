type Cue = 'place'|'bounce'|'lift'|'hop'|'scan'|'slip'|'catch'|'found'|'home'|'install';

const rate=24000;
const turn=2*Math.PI;

/** Render each short toy sound once, on demand. A single source owns all of
 * its partials, so mute can also cancel the outstanding music-box strike. */
function sound(ctx:AudioContext,name:Cue){
  const samples=ctx.createBuffer(1,Math.ceil(rate*(name==='install'?2.14:1)),rate);
  const pcm=samples.getChannelData(0);
  function note(delay:number,hz:number,life:number,amp:number,end=hz,attack=.004){
    const start=Math.round(rate*delay);
    let phase=0;
    for(let i=start;i<Math.min(pcm.length,start+rate*life);i++){
      const t=(i-start)/rate;
      const envelope=Math.min(1,t/attack)*Math.exp(-6*t/life)*Math.min(1,(life-t)/.02);
      const pitch=end+(hz-end)*Math.exp(-4*t/life);
      pcm[i]+=amp*envelope*Math.sin(phase);
      phase+=turn*pitch/rate;
    }
  }
  function bell(delay:number,hz:number,duration=.55){
    // The tine's higher modes decay well before its fundamental.
    note(delay,hz,duration,.185);
    note(delay,2.006*hz,.4*duration,.045);
    note(delay,5.27*hz,.146*duration,.029);
    note(delay,8.66*hz,.051*duration,.012);
  }
  function wood(delay:number,hz:number){
    note(delay,hz,.335,.187);
    note(delay,3.95*hz,.127,.068);
    note(delay,6.07*hz,.045,.037);
  }
  function pluck(delay:number,hz:number){
    for(let i=1;i<=5;i++)note(delay,hz*i*1.012,.73/Math.sqrt(i),.165/(i*i),hz*i);
  }
  switch(name){
    case 'place': bell(0,784); break;
    case 'bounce': note(0,282,.21,.086,377,.011); break;
    case 'lift':
      note(0,132,.265,.139,396,.013);
      pluck(.113,392);
      break;
    case 'hop':
      wood(0,294); wood(.074,440); wood(.142,587);
      bell(.337,880);
      break;
    case 'scan': bell(0,988,.34); bell(.154,988); break;
    case 'slip':
      note(0,766,.252,.102,146);
      note(.106,179,.294,.15,494);
      break;
    case 'catch':
      note(0,346,.404,.154,177,.011);
      note(.02,692,.227,.037,354,.011);
      break;
    case 'found': pluck(0,523); bell(.117,1046,.725); break;
    case 'home': pluck(0,196); pluck(.055,293.66); pluck(.094,392); break;
    case 'install': bell(0,659.255,2.14); break;
  }
  return samples;
}

export function createChimes(){
  let context:AudioContext|undefined;
  let muted=false;
  const clips=new Map<Cue,AudioBuffer>();
  const live=new Set<AudioBufferSourceNode>();
  function unlock(){
    try{
      const Audio=window.AudioContext??(window as Window & {webkitAudioContext?:typeof AudioContext}).webkitAudioContext;
      if(!Audio)return;
      context??=new Audio();
      if(context.state!=='running')void context.resume().catch(()=>{});
    }catch{ /* A sound-disabled browser can still play the entire mission. */ }
  }
  function mute(value:boolean){
    muted=value;
    if(!value)return;
    for(const source of live){
      source.stop();
      source.disconnect();
    }
    live.clear();
  }
  function cue(name:Cue){
    const ctx=context;
    if(muted||!ctx||ctx.state==='closed')return;
    const at=ctx.currentTime+(name==='install'?1.15:0);
    const clip=clips.get(name)??sound(ctx,name);
    clips.set(name,clip);
    const source=ctx.createBufferSource();
    source.buffer=clip;
    source.onended=()=>{
      source.disconnect();
      live.delete(source);
    };
    source.connect(ctx.destination);
    live.add(source);
    source.start(at);
  }
  return {unlock,mute,cue};
}
