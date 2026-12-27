// Node 24. Run from the repository root. No Editor, no save writes and no network.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { parseArgs } from 'node:util';
import { join } from 'node:path';
import { routes, roots, reviews, menuNames, route } from './routes.mjs';
import { exe } from '../phase0/measure.mjs';

const read=p=>readFileSync(p,'utf8');
const local=p=>read(join(import.meta.dirname,p));
const hash=s=>createHash('sha256').update(s).digest('hex');
const commit=/^[a-f0-9]{40}$/;
const git=(...args)=>execFileSync('git',args,{encoding:'utf8',maxBuffer:32*1024*1024});
const ids=Object.keys(routes);
const split=s=>s.split('|').slice(1,-1).map(x=>x.trim());
const lines=path=>read(path).split(/\r?\n/);
const doc='docs/reports/2026-12-21-phase-0/';
const project=roots[0]+'SpaceDragon/';
export function snapshot(tree) {
  assert(tree.truncated===false && commit.test(tree.sha),'Use a complete recursive Git tree');
  const files=new Map();
  for(const row of tree.tree) if(row.type==='blob') {
    assert(commit.test(row.sha) && !files.has(row.path),'Invalid or duplicate blob');
    files.set(row.path,row.sha);
  }
  assert(files.size>0,'Empty snapshot');
  return {revision:tree.sha,files};
}
export function checkout() {
  const revision=git('rev-parse','HEAD').trim();
  const tree=git('ls-tree','-rz',revision).split('\0').filter(Boolean).map(line=>{
    const tab=line.indexOf('\t'),[,type,sha]=line.slice(0,tab).split(' ');
    return {path:line.slice(tab+1),type,sha};
  });
  return snapshot({sha:revision,truncated:false,tree});
}
export function inventory(files) {
  const rows=[];
  for(const [path,sha] of files) {
    if(path.startsWith(roots[0]) && path.endsWith('.meta')) {
      const stem=path.slice(0,-5);
      assert(files.has(stem)||[...files.keys()].some(k=>k.startsWith(stem+'/')),'Orphan metadata '+path);
    }
    const group=route(path);
    if(!group) continue;
    if(path.startsWith(roots[0])) {
      assert(files.has(path+'.meta'),'Missing Unity metadata '+path);
      if(path.endsWith('.unity')) assert(ids.some(id=>path===project+routes[id][2]),'Unregistered scene '+path);
    }
    const layer=roots.findIndex(r=>path.startsWith(r));
    assert(group.ids.length>0 && group.ids.every(s=>ids.includes(s)),'Unknown scene assignment');
    const kind=/\.(cs|asmdef|js|wasm|jslib|xml)$/.test(path)?'Code':
      /\.(md|json|txt|csv)$/.test(path)?'Data':
      /\.(wav|ogg|mp3)$/.test(path)?'Sound':
      /\.(glb|gltf|bin|blend|prefab|fbx|bytes)$/.test(path)?'Models':
      /\.(anim|playable|mp4)$/.test(path)?'Motion':path.endsWith('.unity')?'Scene':'Art & settings';
    rows.push({path,sha,layer,kind,...group});
  }
  return rows.sort((a,b)=>a.path.localeCompare(b.path,'en'));
}
export function validateCampaign(campaign,files) {
  const seen=new Set();
  for(const x of campaign) {
    assert(x.id && x.lab && x.name && x.stage && x.check && !seen.has(x.id),'Duplicate or incomplete campaign check '+x.id);
    assert(['confirmed','mixed','open','proposed'].includes(x.authority) && files.has(x.source),'Check source or authority '+x.id);
    seen.add(x.id);
  }
  for(const world of ['P1','P2','P3','P4','V1']) for(let slot=1;slot<=5;slot++)
    assert(seen.has(world+'-M'+slot),'Missing mission '+world+'-M'+slot);
  assert.equal([...seen].filter(s=>/^(P|V)\d-M/.test(s)).length,25,'Expected five worlds of five');
}
export function assemble({revision,files}) {
  assert.deepEqual(ids,Object.keys(exe),'Reconcile the native runner and environment list');
  assert.equal(new Set(Object.values(exe)).size,7);
  assert.equal(exe.OrbitLab,exe.LaunchLab);
  const rows=inventory(files);
  const globalInputs=[...files].filter(([p])=>p.startsWith('unity/SpaceDragon/Packages/') ||
    ['Run Phase 0.cmd','Record Space Dragon.cmd','Play Space Dragon.cmd'].includes(p) || p.startsWith('tools/play/') ||
    p.startsWith('unity/SpaceDragon/ProjectSettings/') || p.startsWith('tools/phase0/') ||
    p.startsWith('tools/unity/') || p.startsWith(roots[0]) && p.endsWith('.meta') && !files.has(p.slice(0,-5)))
    .sort(([a],[b])=>a.localeCompare(b,'en'));
  const scenes=ids.map((id,i)=>{
    const [name,area,path,checks]=routes[id];
    const generated=path.startsWith('Playground/');
    const scene=project+path;
    const generator=project+'Playground/Editor/'+id+'Scene.cs';
    if(generated) assert(files.has(generator),'Missing setup code '+generator);
    else assert(files.has(scene),'Missing scene '+scene);
    assert(files.has(doc+id+'.md'),'Missing route receipt '+id);
    const subset=rows.filter(x=>x.ids.includes(id));
    assert(subset.length,'Empty route '+id);
    const key=hash(JSON.stringify([checks,globalInputs,subset.map(x=>[x.path,x.sha,files.get(x.path+'.meta')])]));
    return {id,name,area,number:i+1,player:exe[id],target:generated?generator:scene,
      receipt:doc+id+'.md',checks,count:subset.length,signature:key};
  });
  const register=lines('ASSET_CHECKLIST.md').filter(s=>/^\| [HN]\d+ \|/.test(s)).map(s=>{
    const [id,title,,check]=split(s);
    return {id,name:title.split(' · ')[0],check,ids:id==='N07'?[]:id[0]==='N'?['TownDrive']:
      ['H07','H08','H09'].includes(id)?['FirstContact','TownDrive']:['FirstContact']};
  });
  assert.equal(new Set(register.map(x=>x.id)).size,register.length);
  for(const c of ['H','N']) for(let i=1;i<=(c==='H'?10:9);i++)
    assert(register.some(x=>x.id===c+String(i).padStart(2,'0')),'House or neighborhood asset missing');
  const menu=lines('REVIEW_ENVIRONMENTS.md').filter(s=>/^\| [^|]+ \| (Playable|Partial|Planned) \|/.test(s)).map((s,i)=>{
    const [name,availability,when,,start,brief]=split(s);
    assert.equal(name,menuNames[i],'Check review menu mapping');
    const check=name==='Mission rehearsal'?'Start before pickup, carrying, installed and next day. Play The Passenger first. Keep prototype recovery presets separate and verify one reward per installation.':
      name==='First Contact'?'Follow the signal to the pod, return with the scan and find the next destination with sound off. Track the five suit introductions separately in the browser prototype.':
      name==='Suit powers'?'Test rocket flight, shield, tether, goo and scan against the same obstacle. Confirm aim, feedback and recovery.':brief;
    return {id:'R'+String(i+1).padStart(2,'0'),name,availability,when,start,check,ids:reviews[i]};
  });
  assert.equal(menu.length,24);
  const campaign=JSON.parse(local('campaign.json'));
  validateCampaign(campaign,files);
  const groups=Array.from(new Set(rows.map(r=>r.label))).sort().map(name=>{
    const members=rows.filter(r=>r.label===name);
    return {name,count:members.length,ids:[...new Set(members.flatMap(x=>x.ids))]};
  });
  const data={revision,scenes,rows,register,menu,campaign,groups};
  data.checks=checklist(data,JSON.parse(local('evidence.json')),files);
  return data;
}
// A check reopens when its text or any assigned route changes. Use all
// eight signatures for a future or cross-campaign check without a narrow scope.
export function checklist(data,ledger,files) {
  const checks={};
  function add(id,check,targets) {
    const related=targets?.length?targets:ids;
    const fingerprint=hash(JSON.stringify([id,check,...data.scenes.filter(s=>related.includes(s.id)).map(s=>s.signature)]));
    const proof=ledger[id];
    if(proof) {
      assert(commit.test(proof.revision) && /^[0-9a-f]{64}$/.test(proof.fingerprint),'Invalid evidence '+id);
      assert(/^docs\/reports\/[A-Za-z0-9_/-]+\.md$/.test(proof.receipt) && files.has(proof.receipt),'Missing receipt '+id);
    }
    assert(!Object.hasOwn(checks,id),'Duplicate check '+id);
    const state=!proof?'open':proof.fingerprint!==fingerprint?'retest':'verified';
    checks[id]={state,fingerprint,proof};
  }
  for(const s of data.scenes)s.checks.forEach((x,i)=>add(s.id+'-'+(i+1),x,[s.id]));
  for (const item of [...data.register,...data.menu,...data.campaign])add(item.id,item,item.ids);
  for(const g of data.groups)add('Group-'+g.name,g,g.ids);
  gates.forEach((x,i)=>add('Gate-'+(i+1),x));
  for (const k of Object.keys(ledger)) assert(Object.hasOwn(checks,k),'Reconcile removed check '+k);
  return checks;
}
export function impact(paths) {
  const changed=new Set();
  for(const raw of paths) {
    const path=raw.replace(/\.meta$/,'');
    if(!roots.some(r=>path.startsWith(r))) { ids.forEach(id=>changed.add(id));continue; }
    // A directory sidecar may affect an entire hierarchy.
    if(raw.endsWith('.meta')&&!path.split('/').at(-1).includes('.')) {ids.forEach(id=>changed.add(id));continue;}
    for(const id of route(path).ids) changed.add(id);
  }
  return ids.filter(id=>changed.has(id));
}
export function markdown(d) {
  const out=['# Space Dragon · Test environments','',
    '**December 27 · The [master list](docs/plans/MASTER_LIST.md) is the one list of play and review environments, with their standards and gaps.** Paul retired the overlapping registers (D10): this page keeps only its commands and hand checks.','',
    '**Identify the player** · [Unity video gallery by scene](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) · [Build and save guide](REVIEW_ENVIRONMENTS.md). Match scene, platform, code word and revision. Three.js and Babylon.js are references. Use Unity WebGL for web media and Unity Windows on hardware for lighting, materials and frame timing.','',
    '**First run** · Launch Space Dragon Story with Play Space Dragon.cmd. The -All menu is for diagnostics. Start from the picture, follow the signal and return home. Close and reopen the game. Continue after sunrise and check the saved map. Quit mid-scene and resume without a second reward. [Runbook](tools/phase0/README.md) · [How to update this list](tools/environments/README.md)','',
    'The combined Story player has a generated title and all eight scenes. Seven standalone Windows programs keep their own checks. Setup generates the three traversal scenes. Every box below is a test to perform. The [evidence log](docs/reports/2026-12-25-environments/README.md) keeps source checks separate from live play.','',
    '[Native routes](#native-routes) · [Asset groups](#asset-groups) · [Home and town](#home-and-town) · [Campaign](#campaign) · [Practice](#practice) · [Cross-scene checks](#cross-scene-checks) · [Completion](#completion)','',
    '## Native routes','',
    'Use disposable saves. Run a clean build and check the actual Unity test count, the timed route and a separate private capture for every scene. Check controls, camera, collision and sound at player height. Keep practice rewards isolated.',''];
  const lines=(s='')=>out.push(s);
  const task=(id,body)=>{
    const {state,proof}=d.checks[id];
    const record=proof?' · ['+(state==='retest'?'Retest':'Evidence')+' '+proof.revision.slice(0,7)+']('+proof.receipt+')':'';
    lines('- ['+(state==='verified'?'x':' ')+'] '+body+record);
  };
  for(const s of d.scenes) {
    lines('### '+s.number+' · '+s.name);lines();
    lines('['+s.area+']('+s.target+') · [Route receipt]('+s.receipt+') · '+s.count+' assigned files');
    lines();lines('Player target under `unity/SpaceDragon/Builds/` · `'+s.player+'`');lines();
    s.checks.forEach((check,i)=>task(s.id+'-'+(i+1),check));
    lines();
  }
  lines('## Asset groups');lines();
  lines(d.rows.length+' unique tracked files in '+d.groups.length+' groups. Counts include scripts, settings, source records and comparison assets. Shared files appear once here. Scene assignments identify where to retest a change. They do not establish runtime use. The [offline index](tools/environments/README.md) lists individual files.');lines();
  lines('For each affected group, check rights and source, scale, pivots, collisions, material and sound at player distance, reverse travel, performance and rollback. Preserve metadata. Respect [protected items](docs/decisions/2026-12-24-assets-without-review.md).');lines();
  for(const g of d.groups) task('Group-'+g.name,'**'+g.name+'** · '+g.count+' · '+g.ids.join(', '));
  lines();lines('## Home and town');lines();
  for(const r of d.register)task(r.id,'**'+r.id+' · '+r.name+'** · '+(r.ids.join(' / ')||'Future arrival rehearsal')+' — '+r.check);
  lines();lines('## Campaign');lines();
  lines('The Passenger comes first. The garden center remains extra. Five off-Earth worlds have five slots each. Mission names, parties, later sequence and secret outcomes are test scenarios wherever the source is still open. A test slot does not authorize a story change.');lines();
  let last;
  for(const r of d.campaign){
    if(last!==r.stage){lines((r.stage==='Practice'?'## ':'### ')+r.stage);lines();last=r.stage;}
    task(r.id,'**['+r.id+']('+r.source+') · '+r.name+'** · '+r.authority+' · '+r.lab+' — '+r.check);
  }
  lines();lines('## Cross-scene checks');lines();
  lines('These are the 24 review questions, linked to current test targets or comparison routes. The [original menu](REVIEW_ENVIRONMENTS.md) includes older prototypes. The current campaign order above takes precedence.');lines();
  for(const r of d.menu)task(r.id,'**'+r.id+' · '+r.name+'** · '+r.start+' — '+r.check);
  lines();lines('## Completion');lines();
  gates.forEach((r,i)=>task('Gate-'+(i+1),'**'+r.name+'** — '+r.check));
  return out.join('\n')+'\n';
}
export const gates=[
  {name:'Native evidence',check:'Run the three-launch Story rehearsal, build and boot the seven standalone players serially, time all eight routes, inspect all eight separate captures and finish both Dogfight browser paths.'},
  {name:'First family play',check:'Open journey, Arena with Dad and Dogfight from a closed desktop. Keep actual observations private. Fix first-run problems before adding presentation.'},
  {name:'Continue',check:'Resume the correct mission after restart, interrupted save and upgrade. Repeat pickup, installation and assistance without duplicate progress, practice leakage or false mastery.'},
  {name:'Campaign',check:'Exercise the approved route from the opening through Viera. Play Market Moon M1 before M2. Revisit rescued machines and confirm persistent changes. Resolve draft content before treating it as required.'},
  {name:'Quality',check:'Check no forced reading, no fail state, safe assistance, controls, accessibility, sound parity, stable frame times, collision, camera and licensed content in the candidate.'},
  {name:'Release readiness',check:'Rehearse clean install, upgrade, recovery and rollback privately. Resolve blocking defects and record evidence for the exact build. Release authority stays separate.'}
];
if(import.meta.main){
  const {values:v}=parseArgs({options:{list:{type:'boolean'},tree:{type:'string'},check:{type:'boolean'},write:{type:'boolean'},html:{type:'boolean'},since:{type:'string'}}});
  const src=v.tree?snapshot(JSON.parse(read(v.tree))):checkout();
  const data=assemble(src),md=markdown(data);
  console.log(src.revision, data.scenes.length+' scenes, '+data.rows.length+' files, '+data.groups.length+' groups, '+data.campaign.length+' rehearsals');
  if(v.list)for(const [id,row] of Object.entries(data.checks)) console.log(row.state,id,row.fingerprint);
  if(v.since){
    assert(!v.tree && commit.test(v.since),'Use a local checkout and a full commit ID');
    const paths=git('diff','--no-renames','--name-only','-z',v.since,src.revision,'--',...roots,'unity/SpaceDragon/Packages','unity/SpaceDragon/ProjectSettings','tools/phase0','tools/unity','tools/play','Run Phase 0.cmd','Record Space Dragon.cmd','Play Space Dragon.cmd').split('\0').filter(Boolean);
    console.log('Retest',impact(paths).join(', ')||'no tracked input changes');
  }
  assert(!(v.write&&v.check),'Use --check or --write');
  if(v.check) assert(read('TEST_ENVIRONMENTS.md').replaceAll('\r\n','\n')===md,'Checklist drift. Inspect the changes and regenerate.');
  if(v.write)writeFileSync('TEST_ENVIRONMENTS.md',md);
  if(v.html){
    const json=JSON.stringify({...data,gates}).replaceAll('<','\\u003c');
    mkdirSync('artifacts/environments',{recursive:true});
    writeFileSync('artifacts/environments/Space-Dragon-Tests.html',local('viewer.html').replace('@@BOARD@@',()=>json));
  }
}
