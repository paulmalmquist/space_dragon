// Feature costs in the actual player's normal chase/cabin cameras, at real-driven poses.
import assert from 'node:assert/strict';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { argumentsOf, openReviewClient, delay } from './town-drive-review-client.mjs';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const options=argumentsOf(process.argv.slice(2));
assert(options.output&&options.stage,'Provide --output <directory> and --stage <label>.');
const positions=String(options['route-s']||'110').split(',').map(Number);
assert(positions.every((s,i)=>Number.isFinite(s)&&s>=0&&s<=175&&(!i||s>positions[i-1])),'Route positions must increase within S0–175.');
const available={
  baseline:null,
  'weather-off':{weather:false,ambientOcclusion:false,wetRoad:false},
  weather:{weather:true,ambientOcclusion:false,wetRoad:false},
  'weather-ao':{weather:true,ambientOcclusion:true,wetRoad:false},
  'weather-wet':{weather:true,ambientOcclusion:false,wetRoad:true},
  full:{weather:true,ambientOcclusion:true,wetRoad:true}
};
const enclosureVariants={
  'enclosure-off':{canopy:false,backdrops:false,referencePlants:false,islands:false},
  'enclosure-canopy':{canopy:true,backdrops:false,referencePlants:false,islands:false},
  'enclosure-backdrops':{canopy:false,backdrops:true,referencePlants:false,islands:false},
  'enclosure-plants':{canopy:false,backdrops:false,referencePlants:true,islands:false},
  'enclosure-island':{canopy:false,backdrops:false,referencePlants:false,islands:true},
  'enclosure-full':{canopy:true,backdrops:true,referencePlants:true,islands:true}
};
for(const name of Object.keys(enclosureVariants))available[name]=available.full;
const variants=String(options.variants||'baseline').split(',');assert(variants.every(name=>Object.hasOwn(available,name)),'Unknown feature variant.');
const captureVariants=new Set(String(options['capture-variants']||'').split(',').filter(Boolean));
assert([...captureVariants].every(name=>variants.includes(name)),'Capture variants must be included in measured variants.');
const client=await openReviewClient({output:path.resolve(root,options.output),buildRoot:path.resolve(root,options['build-root']||'unity/SpaceDragon/Builds/TownDriveWeb'),
  url:options.url||'http://127.0.0.1:5208/space-dragon-town-drive/',webgl2:Boolean(options.webgl2),stage:options.stage,requireReviewCamera:false,
  scope:'Installed Chrome, actual normal chase/cabin views at real-driven slice positions. Each sample follows240 warmup frames and then240 observed Unity Update intervals. No review-camera view or player-pose setter is used. Feature flags change only owned weather/AO/wet presentation.'});
const {report,send,snapshot,waitState,tap,save,capture,close}=client;
report.metrics=[];report.driveSegments=[];report.thresholdP95Ms=33;report.thresholdScope='Every recorded240-frame window must have p95 strictly below33ms. Short windows do not establish sustained/endurance performance.';
report.enclosureAblationScope='Enclosure variants keep full weather/AO/wet road and change only the four new art groups. enclosure-off is a stripped slice base, NOT v004: archived original plants and removed fences remain absent. Each single-group variant is compared against enclosure-off, not against the preceding group.';
async function driveTo(targetS){
 let state=await snapshot(),previous=state;const started=Date.now();let contacts=0,maxStep=0;
 if(targetS>1){
  while(Date.now()-started<180000){
   assert(!state.paused,'Measurement drive remains unpaused.');
   const remaining=targetS-state.routeS;
   const heading=Math.atan2(state.targetAhead.x-state.x,state.targetAhead.z-state.z),error=Math.atan2(Math.sin(heading-state.yaw),Math.cos(heading-state.yaw));
   let targetSpeed=Math.min(state.recommendedSpeed,Math.sqrt(2*3*Math.max(0,remaining-1)));
   for(const car of state.traffic||[]){const dx=car.x-state.x,dz=car.z-state.z,forward=dx*Math.sin(state.yaw)+dz*Math.cos(state.yaw),side=dx*Math.cos(state.yaw)-dz*Math.sin(state.yaw);
    if(forward>0&&forward<85&&Math.abs(side)<2.1&&Math.cos(car.yaw-state.yaw)>.2)targetSpeed=Math.min(targetSpeed,Math.max(0,car.speed+(forward-8)/1.3),Math.sqrt(car.speed*car.speed+2*6*Math.max(0,forward-8)));}
   await send('SetReviewInput',JSON.stringify({throttle:state.speed<targetSpeed-.15?1:0,brake:state.speed>targetSpeed+.1?.7:0,steer:Math.max(-1,Math.min(1,error*3)),handbrake:remaining<1.4}));
   await delay(40);state=await snapshot();const displacement=Math.hypot(state.x-previous.x,state.z-previous.z),elapsed=state.elapsed-previous.elapsed;
   assert(displacement<=Math.max(2,elapsed*40+1),'No pose teleport during drive.');maxStep=Math.max(maxStep,displacement);if(state.bonkSeconds>0)contacts++;previous=state;
   if(remaining<1.4&&Math.abs(state.speed)<.01)break;
  }
  assert(state.routeS>targetS-3&&state.routeS<targetS+5,`Reached S${targetS} by real driving`);
 }
 await send('SetReviewInput',JSON.stringify({throttle:0,brake:0,steer:0,handbrake:true}));
 state=await waitState(s=>Math.abs(s.speed)<.01&&!s.paused,'stationary unpaused measurement hold');
 report.driveSegments.push({targetS,wallSeconds:(Date.now()-started)/1000,contactSnapshots:contacts,maximumObservedStep:maxStep,arrived:state});await save();return state;
}
async function features(name){
 const requested=available[name];if(requested===null)return null;
 await send('ApplyReviewFeatures',JSON.stringify(requested),'TownDrive.Weather');
 const actual=await waitState(s=>{
  if(!s.reviewWeatherState)return false;
  const value=JSON.parse(s.reviewWeatherState);return Object.entries(requested).every(([key,wanted])=>value[key]===wanted);
 },`actual applied feature state ${name}`);
 const applied=JSON.parse(actual.reviewWeatherState);
 assert.equal(applied.actualAoActive,requested.ambientOcclusion,`Owned AO feature actually toggled for ${name}`);
 assert.equal(applied.actualWetActive,requested.wetRoad,`Wet-road root actually toggled for ${name}`);
 assert(requested.wetRoad?applied.wetRenderers>0:applied.wetRenderers===0,`Actual wet renderer workload agrees for ${name}`);
 return applied;
}
async function artFeatures(name){
 let requested=enclosureVariants[name];
 if(!requested){
  if(!(await snapshot()).reviewArtState)return null;
  requested=enclosureVariants['enclosure-full'];
 }
 await send('ApplyReviewArtFeatures',JSON.stringify(requested),'TownDrive.SliceArt.Enclosure');
 const actual=await waitState(s=>{
  if(!s.reviewArtState)return false;
  const value=JSON.parse(s.reviewArtState);return Object.entries(requested).every(([key,wanted])=>value[key]===wanted);
 },`actual applied enclosure feature state ${name}`);
 const applied=JSON.parse(actual.reviewArtState);
 for(const [group,active] of Object.entries(requested)){
  assert(applied[`${group}Count`]>0,`${name} must contain the measured ${group} art group`);
  assert.equal(applied[`${group}ActiveCount`],active?applied[`${group}Count`]:0,`${group} actual active hierarchy count`);
  assert.equal(applied[`${group}ActiveRoots`].length,applied[`${group}ActiveCount`],`${group} actual active identities recorded`);
  assert.equal(new Set(applied[`${group}ActiveRoots`]).size,applied[`${group}ActiveCount`],`${group} roots have distinct identities`);
 }
 return applied;
}
let failure;
try{
 for(const targetS of positions){
  const location=await driveTo(targetS);
  for(const variant of variants){
   const actualFeatures=await features(variant);
   const actualArtFeatures=await artFeatures(variant);
   for(const cameraMode of ['chase','cabin']){
    if((await snapshot()).cameraMode!==cameraMode)await tap('c');
    let state=await waitState(s=>s.cameraMode===cameraMode&&!s.paused,`${cameraMode} camera`);
    if(cameraMode==='cabin')await waitState(s=>s.rearViewActive&&s.rearViewCaptures>0,'active cabin rear view');
    assert(!state.reviewCameraActive,'Normal player camera supplies performance evidence.');
    const startFrames=state.frames;
    await waitState(s=>s.frames>=startFrames+240,`${variant}/${cameraMode} warmup`,120000);
    const before=await snapshot(),started=Date.now();
    const after=await waitState(s=>s.frames>=before.frames+240,`${variant}/${cameraMode} measured window`,120000);
    assert.equal(after.frameSampleCount,240);assert(Math.abs(after.speed)<.01);assert(!after.paused);assert.equal(after.cameraMode,cameraMode);
    assert(Math.hypot(after.x-location.x,after.z-location.z)<.08,'Vehicle remains at the same measured road position.');
    if(cameraMode==='cabin')assert(after.rearViewCaptures>before.rearViewCaptures,'Live rear view contributes its actual workload.');
    const metric={targetS,actualRouteS:after.routeS,cameraMode,variant,actualFeatures,actualArtFeatures,meanFrameMs:after.meanFrameMs,p95FrameMs:after.p95FrameMs,frameSampleCount:after.frameSampleCount,
     warmupFrames:240,measuredFrames:after.frames-before.frames,wallSeconds:(Date.now()-started)/1000,underBudget:after.p95FrameMs<33,before,after};
    report.metrics.push(metric);await save();console.log(`${options.stage} S${targetS} ${variant} ${cameraMode}: ${after.meanFrameMs.toFixed(2)}ms mean / ${after.p95FrameMs.toFixed(1)}ms p95`);
    if(captureVariants.has(variant))await capture(`s${targetS}-${variant}-${cameraMode}`,{variant,cameraMode,targetS,actualFeatures,actualArtFeatures,
     scope:'Captured after its timing window, at the same held player pose. Traffic/pedestrian time continues; this is a feature visibility comparison, not a frozen-time pixel diff.'});
   }
  }
 }
 report.result=report.metrics.every(item=>item.underBudget)?'PASS':'OVER_BUDGET';
 if(report.result!=='PASS')process.exitCode=2;
}catch(error){failure=error;process.exitCode=1;console.error(error);}
finally{
 if(variants.some(name=>Object.hasOwn(enclosureVariants,name)))await send('RestoreReviewArtFeatures',undefined,'TownDrive.SliceArt.Enclosure').catch(()=>{});
 if(variants.some(name=>available[name]!==null))await send('RestoreReviewFeatures',undefined,'TownDrive.Weather').catch(()=>{});
 await send('StopReviewInput').catch(()=>{});await close(failure);
}
