import assert from 'node:assert/strict';
import test from 'node:test';
import { createHash } from 'node:crypto';
import { existsSync, lstatSync, mkdirSync, mkdtempSync, readFileSync, renameSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { outcomes, requirePassed } from '../tools/phase0/player.mjs';
import { exe } from '../tools/phase0/measure.mjs';
import { review } from '../tools/phase0/review.mjs';
import { player, rehearse } from '../tools/phase0/front-door.mjs';
import { plan, setAside, townCases, watchDogfightFilm, watchFilm } from '../tools/phase0/next.mjs';

const revision = 'a'.repeat(40);
const first = 'FirstContact';
const target = 'StandaloneWindows64';
const editor = '6000.6.7f1';
function fixture(t) {
  // Its own parent folder, because players that are set aside land beside the checkout.
  const parent = mkdtempSync(join(tmpdir(),'sd-resume-')), repo = join(parent,'game');
  mkdirSync(repo);
  t.after(()=>rmSync(parent,{recursive:true,force:true}));
  const root = join(repo,'artifacts/phase-0-review');
  function put(path,value,dir=root) {
    const file = join(dir,path);
    mkdirSync(dirname(file),{recursive:true});
    const bytes = typeof value === 'string' ? value : JSON.stringify(value);
    writeFileSync(file,bytes);
    return createHash('sha256').update(bytes).digest('hex');
  }
  const scenes = Object.keys(exe).map(id=>({id,build:'NOT TESTED',target}));
  const row = id=>scenes.find(s=>s.id===id);
  const report = {schema:1,editor,revision,runId:'test',scenes,preflight:'PASS'};
  function build(id=first,buildGuid='abc') {
    const base = join(repo,'unity/SpaceDragon/Builds');
    const info = {target,unityVersion:editor,result:'Succeeded',output:'Builds/'+exe[id],buildGuid,bytes:100};
    const receipt = 'BuildReceipts/test/'+id+'.json';
    // Three EditMode cases and one scene case. The expected total is read from these files.
    if (id==='TownDrive') {
      const tests = '../Assets/SpaceDragon/TownDrive/Tests/';
      put(tests+'Runtime/RideTests.cs','[Test] void A(){} [TestCase(1)] [TestCase(2)] void B(int n){}',base);
      put(tests+'Scene/SceneTests.cs','[Test] void C(){} // [Tested elsewhere]',base);
    }
    const total = id==='TownDrive' ? 4 : 1;
    Object.assign(row(id),{receipt,buildId:put(receipt,info),build:'BUILT',passed:total,total});
    put(exe[id],'test',base);
    put(exe[id].replace('.exe','_Data/globalgamemanagers'),'test',base);
    put(join(dirname(exe[id]),'UnityPlayer.dll'),'test',base);
    put(join(dirname(exe[id]),id==='TownDrive'?'town-drive-build-receipt.json':'build-receipt.json'),info,base);
  }
  function run(id,mode,events,log='',options={}) {
    const folder = 'Logs/test/'+(id==='OrbitLab'?'LaunchLab':id)+'-'+mode+'-12345/';
    const path = folder+'run.json';
    put(path,{complete:true,recording:false,fixedStep:false,guid:'abc',
      events:stamp(events),...options});
    put(folder+'player.log',log);
    const proof = {scene:id,buildId:row(id).buildId,guid:'abc',revision,source:'Unity',fixedStep:false,
      recording:false,frames:[12,18],checks:[{name:'route',passed:true}],logs:[path]};
    if (mode==='time') row(id).timingSha256=put('Performance/'+id+'.json',proof);
    else Object.assign(row(id),{logs:[path],checks:proof.checks});
  }
  function next() { put('BuildReceipts/windows.json',report); return plan(repo,revision); }
  return {repo,report,row,put,build,run,next};
}
const map='[Phase0Contact] PASS restored Map pod=1 installed=0 notes=0';
const cubby='[Phase0Contact] PASS restored Cubby pod=1 installed=0 notes=0';
const done='[Phase0Contact] PASS restored Complete pod=1 installed=1 notes=1';
const finish='[Phase0Contact] PASS journey';
const segment=name=>'[P0] SEGMENT '+name;
const tour='lounge dining kitchen hall garage workshop porch front street workstation threshold lanai pool lakeside lawn'
  .split(' ').map(id=>'[Phase0Contact] VIEW '+id);
const transition=segment('transition');
const approach=['transition','launch','patio','scan','computer'].map(segment);
const mission=[transition,segment('classroom'),segment('blocks'),cubby,
  ...['cubby','transition','Ramp','Scan','Slip','Catch','Piece','Carry','transition','house','upstairs','install'].map(segment),
  done,segment('pause'),...tour,segment('resumed')];
const journey=[...approach,map,...mission,finish];
const reload=[...approach,map,transition,map,...mission,transition,done,finish];
const stamp=events=>['[P0] READY',...events,'[P0] DONE'].map((e,i)=>i.toFixed(5)+' '+e);

test('cold start plans Story followed by seven standalone players without writing a report',t=>{
  const {repo}=fixture(t);
  assert.deepEqual(plan(repo,revision).build,['FrontDoor',first,'TownDrive','LukePlayground','LukeArena','RelayRun','Dogfight','LaunchLab']);
  assert.deepEqual(plan(repo,revision).play,[]);
});
test('wrong revision, failed preflight and ambiguous reports stop before a build',t=>{
  const {report,next}=fixture(t);
  report.revision='b'.repeat(40);
  assert.throws(next,/preflight/);
  report.revision=revision;
  report.preflight='FAILED';
  assert.throws(next,/preflight/);
  report.preflight='PASS';
  report.scenes[0]=report.scenes[1];
  assert.throws(next,/duplicate/);
});
test('resume uses timing then both save reloads, preserves an existing take',t=>{
  const {next,build,run,put}=fixture(t);
  build();
  assert.deepEqual(next().play,[[first,'time']]);
  assert(!next().build.includes(first));
  run(first,'time',journey);
  assert.deepEqual(next().play,[[first,'reload']]);
  run(first,'reload',journey);
  assert.match(next().blocked.join(),/both checkpoint/);
  run(first,'reload',reload);
  assert.deepEqual(next().film,[[first,'film']]);
  put('Videos/01-First-Contact.mp4','existing');
  assert.deepEqual(next().film,[]);
});
test('wrong test counts, a different receipt and unlinked or modified timing are held',t=>{
  const {next,build,row,put,run}=fixture(t);
  build();
  row(first).passed=0;
  assert.match(next().blocked.join(),/Unity tests/);
  build();
  put(row(first).receipt,'changed');
  assert.match(next().blocked.join(),/receipts/);
  build();
  run(first,'time',journey);
  put('Performance/FirstContact.json','changed');
  assert.match(next().blocked.join(),/changed timing/);
  delete row(first).timingSha256;
  assert.match(next().blocked.join(),/unlinked timing/);
  assert.deepEqual(next().play,[]);
});
test('a complete measurement with a failed route or engine error never clears a scene',t=>{
  const {build,next,run}=fixture(t);
  build();
  run(first,'time',journey,'Shader error in wing');
  assert.match(next().blocked.join(),/player error/);
  run(first,'time',['[Phase0Contact] FAIL journey']);
  assert.match(next().blocked.join(),/route checks/);
  assert.deepEqual(next().measured,[]);
});
test('a Dogfight with missing actions stays open even if the driver returned success',t=>{
  const {build,next,run}=fixture(t);
  build('Dogfight');
  run('Dogfight','time',['[P0] DOGFIGHT t=5 lasers=1 hits=0']);
  assert.match(next().blocked.join(),/Dogfight: .*route checks/);
  assert.match(next().blocked.join(),/Dogfight Web/);
  assert.deepEqual(next().film,[]);
  assert(next().build.includes(first));
});
test('one Launch player covers both scenes and protects partial captures',t=>{
  const {build,next,run,put}=fixture(t);
  build('LaunchLab');
  build('OrbitLab');
  assert.deepEqual(next().play,[['LaunchLab','time']]);
  const checks=['[P0] PASS launch.blenderPlayback','[P0] PASS orbit.steering',
    '[P0] PASS orbit.replayRestored','[P0] PASS orbit.singleHandoff.fallback',
    '[P0] PASS orbit.continuity.fallback','[P0] PASS launch.missingMediaLiveRecovery'];
  run('LaunchLab','time',checks);
  assert.match(next().blocked.join(),/partial launch/);
  run('OrbitLab','time',checks);
  assert.deepEqual(next().film,[['LaunchLab','film']]);
  put('Videos/08-OrbitLab.mp4','preserve');
  assert.match(next().blocked.join(),/partial takes/);
});

test('a passing journey belongs to its own player and must include the final check',t=>{
  const {next,build,run}=fixture(t);
  build();
  build('TownDrive');
  const town=['[Phase0Town] PASS journey'];
  run(first,'time',town);
  run('TownDrive','time',journey);
  assert.deepEqual(next().measured,[]);
  run(first,'time',journey.slice(0,-1));
  run('TownDrive','time',town);
  assert.deepEqual(next().measured,['TownDrive']);
  run(first,'time',journey);
  assert.deepEqual(next().measured,[first,'TownDrive']);
});

test('a second READY or premature DONE cannot splice two journeys',t=>{
  const {next,build,run}=fixture(t);
  build();
  for (const marker of ['[P0] READY','[P0] DONE']) {
    run(first,'time',[map,cubby,marker,done,finish]);
    assert.match(next().blocked.join(),/route start and finish/);
    assert.deepEqual(next().measured,[]);
  }
});

test('a repeated reward or reversed save sequence cannot qualify a reload',t=>{
  const {next,build,run}=fixture(t);
  build();
  run(first,'time',journey);
  for (const invalid of [
    reload.map((e,i)=>i===reload.indexOf(map)?done:e),
    reload.map((e,i)=>i===reload.lastIndexOf(done)?done.replace('notes=1','notes=2'):e),
    reload.slice(0,-1),
    reload.filter((e,i)=>i!==reload.indexOf(map)+1),
    reload.filter((e,i)=>i!==reload.lastIndexOf(done)-1),
    reload.filter(e=>e!==tour[6]),reload.filter(e=>!tour.includes(e)),
    reload.map(e=>e===tour[3]?tour[4]:e),
    reload.filter(e=>e!==segment('upstairs'))
  ]) {
    run(first,'reload',invalid);
    assert.match(next().blocked.join(),/checkpoint/);
    assert.deepEqual(next().film,[]);
  }
});

test('the shared pad needs the correct route for each of its three scenes',t=>{
  const {next,build,run}=fixture(t);
  const pad=(...names)=>['stand-in bound',...names,'speed-dependent camera response']
    .map(name=>'[Phase0Luke] PASS '+name+' t=9.23 at=1,2,3');
  const paths={
    LukePlayground:pad('landed on the house roof','home with 4 sparks'),
    LukeArena:pad('quiet takedown','existing yard pickup'),
    RelayRun:pad('summit scene reload with all signals','separate relay practice save status=Restored world=relay signals=4 bestSaved=True playgroundTouched=False arenaTouched=False')
  };
  const ids=Object.keys(paths);
  for (const [i,id] of ids.entries()) {
    build(id);
    run(id,'time',paths[ids[(i+1)%3]]);
  }
  assert.deepEqual(next().measured,[]);
  for (const id of ids) run(id,'time',paths[id]);
  assert.deepEqual(next().measured,ids);
});

test('a shared player cannot clear launch and orbit with only an early handoff',t=>{
  const {next,build,run}=fixture(t);
  for (const id of ['LaunchLab','OrbitLab']) {
    build(id);
    run(id,'time',['[P0] PASS launch.soundCue','[P0] PASS orbit.singleHandoff.live']);
  }
  assert.deepEqual(next().measured,[]);
  assert.deepEqual(next().film,[]);
});

test('observed Dogfight counters need the end of the encounter before DONE',t=>{
  const {next,build,run}=fixture(t);
  build('Dogfight');
  const actions='[P0] DOGFIGHT t=5 lasers=4 hits=2 rolls=1 breath=1 damage=1 repaired=1 camera=1 kills=1';
  run('Dogfight','time',[actions]);
  assert.deepEqual(next().measured,[]);
  run('Dogfight','time',[actions,'[P0] DOGFIGHT final {}']);
  assert.deepEqual(next().measured,['Dogfight']);
});

test('the portable helper checks a fresh Dogfight film independently of timing or older takes',t=>{
  const {repo,build,run,put,next}=fixture(t);
  const id='Dogfight', action='[P0] DOGFIGHT t=5 lasers=4 hits=2 rolls=1 breath=1 damage=1 repaired=1 camera=1 kills=1';
  const end='[P0] DOGFIGHT final {}';
  build(id);
  run(id,'time',[action,end]);
  assert.deepEqual(next().film,[[id,'film']]);
  function take(name,messages,options={}) {
    const folder='Logs/test/Dogfight-film-'+name+'/';
    put(folder+'player.log','');
    put(folder+'run.json',{complete:true,recording:true,fixedStep:true,guid:'abc',
      events:['0.00000 [P0] READY',...messages.map(e=>'1.00000 '+e),'2.00000 [P0] DONE'],...options});
  }
  take('old',[action,end]);
  const inspect=watchDogfightFilm(repo);
  assert.throws(inspect,/one new/);
  take('new',[action.replace('hits=2','hits=0'),end]);
  assert.throws(inspect,/route checks/);
  take('new',[action,end],{recording:false,fixedStep:false});
  assert.throws(inspect,/incomplete player run/);
  take('new',[action,end],{guid:'other'});
  assert.throws(inspect,/incomplete player run/);
  take('new',[action]);
  assert.throws(inspect,/route marker/);
  take('new',[action,end]);
  assert.doesNotThrow(inspect);
  take('extra',[action,end]);
  assert.throws(inspect,/one new/);
});

test('the direct launcher checks the full Contact route before accepting or encoding it',()=>{
  const accept=(mode,events,id='abc')=>{
    const run={complete:true,recording:mode==='film',fixedStep:mode==='film',guid:id,events:stamp(events)};
    requirePassed([outcomes(run,first,mode,'abc')],[],'synthetic');
  };
  for (const mode of ['time','film','reload']) {
    const good=mode==='reload'?reload:journey;
    assert.doesNotThrow(()=>accept(mode,good));
    for (const bad of [[map],good.filter(e=>e!==tour[7]),good.slice(0,-1),
      [...good,'[Phase0Contact] FAIL journey'],mode==='reload'?journey:reload])
      assert.throws(()=>accept(mode,bad),/driver failure/);
    if (mode!=='time') assert.throws(()=>accept(mode,good,'other'),/driver failure/);
  }
});

test('one clock can share a frame, but must advance through both reloads and the tour',t=>{
  const {build,next,run}=fixture(t);
  build();
  run(first,'time',journey);
  const raw=stamp(reload);
  const same=(i,start=i-1)=>raw.map((e,j)=>j>=start && j<=i?e.replace(/^\S+/,raw[start].split(' ')[0]):e);
  for(const events of [same(reload.lastIndexOf(map)+1),same(reload.lastIndexOf(done)+1),
    same(reload.indexOf(tour[4])+1),same(raw.length-1,0),raw.map((e,i)=>i===13?'0.50000 '+e.split(' ').slice(1).join(' '):e)]) {
    run(first,'reload',reload,'',{events});
    assert.match(next().blocked.join(),/clock|interval/);
    assert.deepEqual(next().film,[]);
  }
  for (const i of [1,reload.indexOf(cubby)+2,raw.length-1]) {
    run(first,'reload',reload,'',{events:same(i)});
    assert.deepEqual(next().film,[[first,'film']]);
  }
});

test('match reload and new recording against the timed player even without a receipt GUID',t=>{
  const {repo,build,next,run,put}=fixture(t);
  build(first,null);
  run(first,'time',journey);
  run(first,'reload',reload,'',{guid:'other'});
  assert.match(next().blocked.join(),/different players/);
  run(first,'reload',reload,'',{guid:'A-BC'});
  assert.deepEqual(next().film,[[first,'film']]);
  const take=(name,events,guid='abc')=>{
    const folder='Logs/test/FirstContact-film-'+name+'/';
    put(folder+'player.log','');
    put(folder+'run.json',{complete:true,recording:true,fixedStep:true,guid,events:stamp(events)});
  };
  take('older',journey);
  const inspect=watchFilm(repo,first);
  assert.throws(inspect,/one new/);
  take('new',journey,'other');
  assert.throws(inspect,/different players/);
  take('new',journey.filter(e=>e!==tour[2]));
  assert.throws(inspect,/tour order/);
  take('new',journey);
  assert.doesNotThrow(inspect);
  take('another',journey);
  assert.throws(inspect,/one new/);
});

test('the offline report rechecks the reload logs before displaying a cached pass',t=>{
  const {repo,build,next,run,row}=fixture(t);
  const root=join(repo,'artifacts/phase-0-review');
  const replay=events=>{
    run(first,'reload',events);
    row(first).checks=[{name:'Reload · journey',passed:true}];
    next();
    return review(root,revision).scenes[0].verification[0].passed;
  };
  build(first,null);
  run(first,'time',journey);
  assert.equal(replay(reload),true);
  assert.equal(replay(reload.filter(e=>e!==tour[0])),false);
  assert.equal(replay([map,map,cubby,done,done,finish]),false);
  assert.equal(replay(reload),true);
  row(first).logs=['Logs/test/FirstContact-reload-missing/run.json'];
  next();
  assert.equal(review(root,revision).scenes[0].verification[0].passed,false);
});

test('Town Drive expects every case in its own sources, however many there are',t=>{
  const {repo,build,next,row,put}=fixture(t);
  const base=join(repo,'unity/SpaceDragon/Builds');
  build('TownDrive');
  assert.equal(townCases(base),4);
  assert.deepEqual(next().play,[['TownDrive','time']]);
  // A new test makes yesterday's player incomplete. It must be named, never skipped.
  put('../Assets/SpaceDragon/TownDrive/Tests/Runtime/MoreTests.cs','[Test] void D(){}',base);
  assert.match(next().blocked.join(),/TownDrive: check the Town Drive cases\. 4 ran and the sources hold 5/);
  Object.assign(row('TownDrive'),{total:5,passed:5});
  assert.deepEqual(next().play,[['TownDrive','time']]);
});

test('a fresh start keeps the last players and evidence, then plans every build',t=>{
  const {repo,report,build,next,put}=fixture(t);
  const day=new Date('2026-12-25T15:00:00Z'), shelf=join(repo,'../Space Dragon players');
  assert.equal(setAside(join(repo,'empty'),day),null);
  build();
  next();
  assert.throws(()=>plan(repo,'b'.repeat(40)),/archive mismatched/);
  const first=setAside(repo,day);
  assert.equal(first,join(repo,'../Space Dragon players/2026-12-25-aaaaaaa'));
  assert(existsSync(join(first,'Builds/Windows/SpaceDragon.exe')));
  assert.equal(JSON.parse(readFileSync(join(first,'evidence/BuildReceipts/windows.json'),'utf8')).revision,report.revision);
  assert.equal(plan(repo,'b'.repeat(40)).build.length,8);
  build();
  next();
  assert.equal(setAside(repo,day),first+'-2');
  assert.equal(setAside(repo,day),null);
  put('../../unity/SpaceDragon/Builds/loose.txt','an unfinished build');
  assert.equal(setAside(repo,day),join(shelf,'2026-12-25-unknown'));
});

test('a fresh start moves a linked evidence folder, not what it holds, and undoes a blocked move',t=>{
  const {repo,build}=fixture(t);
  const shelf=join(repo,'../Space Dragon players'), day=new Date('2026-12-26T15:00:00Z');
  build();
  const evidence=join(repo,'artifacts/phase-0-review'), home=join(repo,'private');
  renameSync(evidence,home);
  symlinkSync(home,evidence,'junction');
  const blocked=(from,to)=>{
    if (from===evidence) throw Error('EBUSY');
    renameSync(from,to);
  };
  assert.throws(()=>setAside(repo,day,blocked),/Nothing was moved\. Close any File Explorer window/);
  assert(existsSync(join(repo,'unity/SpaceDragon/Builds/Windows/SpaceDragon.exe')));
  assert(!existsSync(join(shelf,'2026-12-26-unknown')));
  const target=setAside(repo,day);
  assert(lstatSync(join(target,'evidence')).isSymbolicLink());
  assert(existsSync(join(home,'BuildReceipts/test/FirstContact.json')));
});

function storyFixture(t) {
  const {repo,put,report,next} = fixture(t);
  const builds = join(repo,'unity/SpaceDragon/Builds');
  const root = join(repo,'artifacts/phase-0-review');
  const folder = join(root,'Logs/test');
  mkdirSync(folder,{recursive:true});
  const receipt = 'BuildReceipts/test/FrontDoor-StandaloneWindows64.json';
  const info = {target,unityVersion:editor,result:'Succeeded',output:'Builds/'+player,bytes:100,
    buildGuid:'0123456789abcdef0123456789abcdef',
    scenes:['FrontDoor','FirstContact','TownDrive','LukePlayground','LukeArena',
      'RelayRun','Dogfight','LaunchLab','OrbitLab'].map(id=>'Assets/'+id+'.unity')};
  const install = () => {
    put(player,'test',builds);
    put(player.replace('.exe','_Data/globalgamemanagers'),'test',builds);
    put(join(dirname(player),'UnityPlayer.dll'),'test',builds);
    put(join(dirname(player),'build-receipt.json'),info,builds);
    report.frontDoor = {id:'FrontDoor',runId:'test',build:'BUILT',target,receipt,buildId:put(receipt,info)};
  };
  const proof = step=>'[FrontDoor] BUILD '+info.buildGuid+'\r\n[FrontDoor] PASS '+step+'\r\n';
  return {repo,report,root,folder,info,install,proof,next};
}

test('Story reopens the same disposable save in three distinct processes and rechecks every log',t=>{
  const {repo,report,root,folder,install,proof,next} = storyFixture(t);
  install();
  const calls = [];
  const launch = (file,args,options) => {
    const step = args[args.indexOf('-frontDoorRehearsal')+1];
    assert.equal(file,join(repo,'unity/SpaceDragon/Builds',player));
    assert.equal(options.cwd,dirname(file));
    assert(!args.includes('-phase0Probe'));
    const save = options.env.SD_FRONT_DOOR_OUTPUT;
    assert.equal(save,join(folder,'FrontDoor/saves'));
    const marker = join(save,'mock-save');
    if (step==='1') assert(!existsSync(marker));
    else assert.equal(readFileSync(marker,'utf8'),String(Number(step)-1));
    writeFileSync(marker,step);
    writeFileSync(args[args.indexOf('-logFile')+1],proof(step));
    calls.push(step);
    return {status:0};
  };
  rehearse(repo,'test',launch);
  assert.deepEqual(calls,['1','2','3']);
  assert.throws(()=>rehearse(repo,'test',launch),/EEXIST/);
  assert.match(next().blocked.join(),/missing story rehearsal/);
  report.frontDoor.rehearsal='PASS';
  assert.equal(next().frontDoor,'PASS');
  assert(!next().build.includes('FrontDoor'));
  assert.equal(review(root,revision).checks[0].passed,true);
  const second = join(folder,'FrontDoor/2.log');
  for (const invalid of ['', proof(1), proof(2)+proof(2), proof(2).replace('0123','4321'), proof(2)+'[FrontDoor] FAIL',
    'NullReferenceException: component\n'+proof(2),'Shader error in URP\n'+proof(2)]) {
    writeFileSync(second,invalid);
    assert.match(next().blocked.join(),/FrontDoor/);
    assert.equal(review(root,revision).checks[0].passed,false);
  }
});

test('The timed story checks all three logs before reporting live cadence', t => {
  const {repo, folder, proof, install, info} = storyFixture(t);
  install();
  let launches = 0;
  const launch = (_,args,options) => {
    const step = ++launches;
    assert.equal(args.includes('-humTiming'),step === 1);
    assert.equal(args[args.indexOf('-screen-width')+1],'1366');
    assert.equal(args[args.indexOf('-screen-height')+1],'768');
    assert.equal(args.includes('-offlineFilm'),false);
    assert.equal(existsSync(join(folder,'FrontDoor/hum-timing.json')),false);
    if (step === 1) writeFileSync(join(options.env.SD_FRONT_DOOR_OUTPUT,'hum-frames.json'),JSON.stringify({
      build:info.buildGuid, platform:'WindowsPlayer', graphics:'Direct3D11', renderer:'Test GPU',
      width:1366, height:768, cap:-1, vsync:0, invalid:false,
      frames:Array.from({length:4400},(_,i)=>({beat:Math.floor(i/400),frame:i+20,ms:16,scale:1}))
    }));
    writeFileSync(args[args.indexOf('-logFile')+1],proof(step));
    return {status:0};
  };
  const live = rehearse(repo,'test',launch,true);
  assert.equal(launches,3);
  assert.equal(live.minute.p95,16);
  assert.equal(live.route.count,4400);
});

test('Story halts on an early close, nonzero exit, or a player missing Orbit',t=>{
  for (const issue of ['early-close','exit-code','missing-scene']) {
    const {repo,info,install,proof} = storyFixture(t);
    if (issue==='missing-scene') info.scenes.pop();
    install();
    let attempts = 0;
    const launch = (_,args) => {
      attempts++;
      writeFileSync(args[args.indexOf('-logFile')+1],issue==='early-close' ? '' : proof(1));
      return {status:issue==='exit-code' ? 1 : 0};
    };
    assert.throws(()=>rehearse(repo,'test',launch),/story/);
    assert.equal(attempts,issue==='missing-scene'?0:1);
  }
});

test('Story preserves an existing player even when the archive is missing its receipt',t=>{
  const {report,install,next} = storyFixture(t);
  install();
  delete report.frontDoor;
  assert.match(next().blocked.join(),/preserve existing story build/);
  assert(!next().build.includes('FrontDoor'));
});
