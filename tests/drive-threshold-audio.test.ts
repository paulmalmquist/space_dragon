import test from 'node:test';
import assert from 'node:assert/strict';
import { enclosureMix, pointMix, renderThresholdCue, createThresholdAudio } from '../src/game/drive/threshold-audio.ts';
import { sprinkler, flocks } from '../src/game/drive/street-life-motion.ts';

const outside={x:0,z:0,yaw:0};

test('sound follows the listener across the threshold and behind the cabin glass',()=>{
  const open=enclosureMix(outside), home=enclosureMix({...outside,inside:1});
  const midway=enclosureMix({...outside,inside:.5}), van=enclosureMix({...outside,cabin:1});
  for(const field of ['cutoff','outside'] as const) {
    assert.ok(van[field]<home[field] && home[field]<midway[field] && midway[field]<open[field]);
  }
  assert.equal(home.room,1);assert.equal(van.room,0);
  assert.ok(pointMix(outside,4,0,12).pan>0);
  assert.ok(pointMix({...outside,yaw:Math.PI},4,0,12).pan<0);
  assert.equal(pointMix(outside,0,0,12).pan,0);
  assert.ok(pointMix(outside,3,0,12).gain>pointMix(outside,8,0,12).gain);
  assert.equal(pointMix(outside,19,0,12).gain,0);
});

test('footfalls, latch, seat, belt, starter and neighborhood cues have bounded PCM envelopes',()=>{
  const sounds=['front-open','front-close','van-open','van-close','seat','unlock','belt','ignition',
    'tile','grass','concrete','warbler','reply','wings'] as const;
  for(const cue of sounds) {
    const data=renderThresholdCue(cue);
    assert.ok(data.every(n=>Number.isFinite(n)&&Math.abs(n)<.4),cue);
    assert.ok(data.some(n=>Math.abs(n)>.008),cue);
    assert.equal(data[0],0);assert.ok(Math.abs(data[data.length-1])<.001);
  }
  assert.notDeepEqual(renderThresholdCue('tile'),renderThresholdCue('concrete'));
  assert.notDeepEqual(renderThresholdCue('grass',1),renderThresholdCue('grass',2));
});

test('sound is driven by steps, sparse flybys and door actions, with pause and cleanup',()=>{
  const starts:number[]=[], gains:number[]=[];
  let stops=0;
  const param=()=>({value:0,setTargetAtTime(v:number){assert.ok(Number.isFinite(v));this.value=v;}});
  const node=()=>({connect(target:unknown){return target;},disconnect(){}});
  const context={
    currentTime:0,destination:node(),
    createGain(){
      const i=gains.length;gains.push(0);
      return {...node(),gain:{...param(),setTargetAtTime(v:number){gains[i]=v;}}};
    },
    createStereoPanner:()=>({...node(),pan:param()}),
    createBiquadFilter:()=>({...node(),Q:param(),frequency:param()}),
    createBuffer:(_c:number,n:number)=>({getChannelData:()=>new Float32Array(n)}),
    createBufferSource:()=>({...node(),start(t:number){starts.push(t);},stop(){stops++;}}),
  };
  const audio=createThresholdAudio(context as unknown as AudioContext);
  const beds=starts.length;
  for(let i=0;i<60;i++)audio.update(1/60,{...outside,walkSpeed:1.56});
  assert.equal(starts.length,beds+2);
  audio.update(.1,{...outside,paused:true});
  assert.equal(gains[0],0);
  audio.cue('belt');
  assert.equal(starts.length,beds+3);
  audio.update(.05,{...outside,...flocks[0]});
  assert.equal(starts.length,beds+5);
  assert.equal(starts.at(-1),flocks[0].gap);
  audio.update(.01,{...outside,...flocks[0]});
  assert.equal(starts.length,beds+5);
  audio.update(.01,{...outside,...sprinkler});
  assert.ok(gains[4]>0);
  audio.update(.01,{...outside,...sprinkler,reducedMotion:true});
  assert.equal(gains[4],0);
  assert.equal(starts.length,beds+5);
  audio.dispose();audio.dispose();
  assert.equal(stops,starts.length);
});
