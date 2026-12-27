import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { inventory, impact, validateCampaign, snapshot, checklist } from '../tools/environments/board.mjs';
import { routes, roots, route } from '../tools/environments/routes.mjs';
import { exe } from '../tools/phase0/measure.mjs';

const root=roots[0]+'SpaceDragon/', revision='a'.repeat(40);
const tree=(path)=>({type:'blob',path,sha:revision});
const mock=(...paths)=>snapshot({sha:revision,truncated:false,tree:paths.map(tree)}).files;

test('explicit targets cover the runner with one shared launch player',()=>{
  assert.deepEqual(Object.keys(routes),Object.keys(exe));
  assert.equal(new Set(Object.values(exe)).size,7);
  assert.equal(exe.OrbitLab,exe.LaunchLab);
  assert.equal(Object.values(routes).filter(r=>r[2].startsWith('Playground/')).length,3);
});
test('reject incomplete inventories, unpaired metadata, unregistered scenes and unknown asset roots',()=>{
  const p=root+'Generated/FirstContact.unity',newScene=root+'Generated/Bonus.unity';
  assert.throws(()=>snapshot({sha:revision,truncated:true,tree:[tree(p)]}),/complete/);
  assert.throws(()=>mock(p,p),/duplicate/);
  assert.throws(()=>inventory(mock(p)),/Missing Unity/);
  assert.throws(()=>inventory(mock(p+'.meta')),/Orphan/);
  assert.throws(()=>inventory(mock(newScene,newScene+'.meta')),/Unregistered/);
  assert.throws(()=>route(root+'NewLab/panel.mat'),/Assign/);
  assert.equal(inventory(mock(p,p+'.meta',root+'Generated.meta')).length,1);
});
test('keep reference inputs and gallery output out of the game index',()=>{
  assert.equal(route('assets/reference/example.jpg'),undefined);
  assert.equal(route('ship/flight-after.jpg'),undefined);
  assert.equal(route('artifacts/phase-0-review/Logs/log.txt'),undefined);
});
test('Story title art, builds and menu changes cover every hosted route',()=>{
  for (const path of ['Editor/FrontDoor/FrontDoorProject.cs','Runtime/FrontDoor/FrontDoorHost.cs',
    'Runtime/FrontDoor/Resources/DoorOscar.png','Runtime/FrontDoor/Resources/DoorMorning.jpg',
    'Campaign/Core/FrontDoorCampaign.cs','Campaign/Core/DoorMenu.cs']) {
    const asset = root+path;
    assert.match(route(asset).label,/^Story title/);
    assert.deepEqual(impact([asset,asset+'.meta']),Object.keys(exe));
  }
  for (const tool of ['tools/unity/run-front-door.ps1','tools/phase0/front-door.mjs',
    'tools/play/menu.ps1','Play Space Dragon.cmd']) assert.deepEqual(impact([tool]),Object.keys(exe));
});
test('send an edited shared avatar to all three movement scenes only',()=>{
  const hero=root+'Playground/Imported/Characters/playground-kid.gltf';
  assert.deepEqual(impact([hero,hero+'.meta']),['LukePlayground','LukeArena','RelayRun']);
  assert.deepEqual(impact([root+'Traversal/Core/ArenaSession.cs']),['LukeArena']);
  assert.deepEqual(impact([root+'LaunchLab/Generated/OrbitStars.asset']),['LaunchLab','OrbitLab']);
  assert.deepEqual(impact(['unity/SpaceDragon/ProjectSettings/ProjectSettings.asset']),Object.keys(exe));
});
test('reopen every practice route that shares an edited save path',()=>{
  for (const path of ['Playground/Runtime/PlaygroundGame.cs','Traversal/Core/PlaygroundSession.cs'])
    assert.deepEqual(impact([root+path]),['LukePlayground','RelayRun']);
  assert.deepEqual(impact([root+'Traversal/Core/PracticeSavePair.cs.meta']),['LukePlayground','LukeArena','RelayRun']);
  assert.deepEqual(impact([root+'Playground/Runtime/ArenaGame.cs']),['LukeArena']);
  assert.deepEqual(impact([root+'Traversal/Core/RelayRunProgress.cs']),['RelayRun']);
});
test('send shared practice HUD changes to all three movement scenes',()=>{
  assert.deepEqual(impact([root+'Traversal/Core/PracticeHudLayout.cs']),['LukePlayground','LukeArena','RelayRun']);
});
test('rehearse both sides of the launch handoff after a steering or panel change',()=>{
  for (const path of ['Runtime/LaunchLab/LaunchLabExperience.cs','Runtime/LaunchLab/LaunchPanel.cs',
    'Runtime/LaunchLab/LaunchPanel.cs.meta','Runtime/LaunchLab/LaunchSession.cs',
    'Tests/EditMode/LaunchLab/LaunchSessionTests.cs'])
    assert.deepEqual(impact([root+path]),['LaunchLab','OrbitLab']);
});
test('keep the scanner, release controls and scanner rehearsal together',()=>{
  for (const file of ['FirstContactExperience.cs','FirstContactExperience.Journey.cs',
    'ContactMotion.cs','ContactScanLayout.cs','ContactScanLayout.cs.meta'])
    assert.deepEqual(impact([root+'Runtime/'+file]),['FirstContact']);
});
test('keep Space Blocks feedback on the First Contact route',()=>{
  for (const path of ['Runtime/ContactBlocks.cs','Runtime/ContactBlockPanel.cs',
    'Runtime/FirstContactExperience.Blocks.cs','Tests/EditMode/ContactBlocksTests.cs'])
    assert.deepEqual(impact([root+path]),['FirstContact']);
});
test('route model, script, audio and shader changes to the right retest',()=>{
  assert.deepEqual(impact([root+'Dogfight/Imported/dragon-oscar-v001.glb'] ),['Dogfight']);
  assert.equal(route(root+'TownDrive/Imported/Meshes/minivan-detailed.glb').label,'Van & cockpit');
  assert.deepEqual(impact([root+'TownDrive/Runtime/TownDriveRoadSound.cs']),['TownDrive']);
  assert.deepEqual(impact([root+'Runtime/Resources/ContactShade.shader']),['FirstContact']);
  assert.deepEqual(impact(['assets/game/audio/starter/dragon_thruster.wav']),['Dogfight','LaunchLab']);
});
test('protect all 25 mission slots and keep the garden stop outside the count',()=>{
  const rows=JSON.parse(readFileSync(new URL('../tools/environments/campaign.json',import.meta.url)));
  const files=new Set(rows.map(x=>x.source));
  validateCampaign(rows,files);
  assert.throws(()=>validateCampaign(rows.filter(r=>r.id!=='P4-M4'),files),/Missing mission/);
  assert.throws(()=>validateCampaign([...rows,rows[1]],files),/Duplicate/);
  assert.throws(()=>validateCampaign([...rows,{...rows[1],id:'V1-M6'}],files),/five worlds/);
  assert(rows.some(r=>r.id==='EARTH-GC'&&r.stage==='Earth'));
  assert.equal(rows.find(r=>r.id==='CH02').name,'The Passenger');
});
test('a receipt needs a revision and file, and an affected change reopens the check',()=>{
  const scenes=Object.entries(routes).map(([id,r])=>({id,checks:r[3],signature:id}));
  const d={scenes,menu:[],register:[],campaign:[],groups:[]},id='FirstContact-1';
  const receipt='docs/reports/sample/README.md',files=new Set([receipt]);
  const pending=checklist(d,{},files);
  assert.equal(pending[id].state,'open');
  const ledger={[id]:{revision,receipt,fingerprint:pending[id].fingerprint}};
  assert.throws(()=>checklist(d,ledger,new Set()),/Missing receipt/);
  assert.equal(checklist(d,ledger,files)[id].state,'verified');
  scenes[1].signature='other';
  assert.equal(checklist(d,ledger,files)[id].state,'verified');
  scenes[0].signature='changed';
  assert.equal(checklist(d,ledger,files)[id].state,'retest');
});

test('route capture and player identity checks to the scenes they actually cover', () => {
  assert.deepEqual(impact([roots[0]+'Editor/SpaceDragonWebStory.cs']), ['FirstContact']);
  assert.deepEqual(impact([roots[0]+'Editor/SpaceDragonCloud.cs']), ['FirstContact','TownDrive','Dogfight']);
  for (const path of ['Runtime/OfflineFilm/OfflineFilm.cs','Editor/NightShiftImport.cs','Runtime/NightShift/NightShiftReview.cs'])
    assert.deepEqual(impact([root+path]), ['FirstContact','TownDrive','Dogfight']);
  assert.deepEqual(impact([root+'Runtime/BuildStamp/BuildStampOverlay.cs']), Object.keys(routes));
});
