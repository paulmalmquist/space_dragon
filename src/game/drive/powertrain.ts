/** Speed is signed m/s. Automatic shifts drop the motor note while the wet
 * tire hiss keeps tracking the ground. The dashboard softens outside sound.
 * These values are for presentation only and never feed the driving model. */
export function driveMix(speed:number,gas:number,brake:number,cabin:boolean,paused:boolean) {
  const v=Math.abs(speed), throttle=Math.max(0,Math.min(1,gas)), stop=Math.max(0,Math.min(1,brake));
  const shift=v<6?0:v<12?1:v<19?2:v<26?3:4;
  const ratio=speed<0?135:[210,135,98,75,60][shift];
  const rpm=Math.min(4100,690+v*ratio+(310+Math.min(v*16,170))*throttle);
  const rolling=Math.min(1,v/28);
  return {
    firing:rpm/20, // three pulses per revolution
    engine:paused?0:(.012+.032*throttle+.016*rolling)*(cabin?.77:1),
    tire:paused?0:rolling**.78*(.17+.063*stop)*(cabin?.44:1),
    cutoff: (cabin?430:800)+rolling*(cabin?540:1490),
    wind:paused?0:rolling*rolling*(cabin?.052:.09),
  };
}

export function createPowertrain(ctx:AudioContext) {
  const bus=ctx.createGain();
  const engine=ctx.createGain(),road=ctx.createGain(),air=ctx.createGain();
  const filter=ctx.createBiquadFilter(),wind=ctx.createBiquadFilter();
  filter.type='lowpass';wind.type='bandpass';wind.frequency.value=347;wind.Q.value=.58;
  for(const amp of [engine,road,air]){amp.gain.value=0;amp.connect(bus);}
  bus.connect(ctx.destination);
  const partials=[1,2,3,.5].map((multiple,i)=>{
    const voice=ctx.createOscillator(),vol=ctx.createGain();
    vol.gain.value=[.83,.48,.22,.25][i];voice.type=i===0?'triangle':'sine';
    voice.frequency.value=35*multiple;
    voice.connect(vol).connect(engine);voice.start();
    return {multiple,voice};
  });
  // Share one quiet deterministic noise loop, avoiding allocation on each frame.
  const noise=ctx.createBuffer(1,ctx.sampleRate*3,ctx.sampleRate);
  const pcm=noise.getChannelData(0);
  let seed=731;
  for(let i=0;i<pcm.length;i++){seed=(Math.imul(seed,1664525)+1013904223)>>>0;pcm[i]=seed/2147483648-1;}
  const src=ctx.createBufferSource();src.buffer=noise;src.loop=true;
  src.connect(filter).connect(road);src.connect(wind).connect(air);src.start();
  let last=-1;
  function update(speed:number,gas:number,brake:number,cabin:boolean,paused:boolean){
    const t=ctx.currentTime;
    if(t-last<1/40&&!paused)return;
    last=t;
    const m=driveMix(speed,gas,brake,cabin,paused);
    const set=(param:AudioParam,x:number,rate=.085)=>param.setTargetAtTime(x,t,rate);
    for(const {voice,multiple} of partials)set(voice.frequency,multiple*m.firing,.105);
    set(filter.frequency,m.cutoff);set(engine.gain,m.engine);set(road.gain,m.tire);set(air.gain,m.wind);
  }
  return {update};
}
