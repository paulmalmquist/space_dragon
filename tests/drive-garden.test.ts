import {test} from 'node:test';
import assert from 'node:assert/strict';
import {GardenSearch, gardenNearby,gardenStop} from '../src/game/drive/garden-search.ts';
import {EMPTY_DRIVE_INPUT as idle} from '../src/game/drive/simulation.ts';

test('Home Depot is a visit near the Jog to Lantana turn, separate from loop checkpoints',()=>{
  assert.equal(gardenStop.id,'leg-3');
  assert.equal(gardenNearby(0),false);
  assert.equal(gardenNearby(gardenStop.s-107),true);
  assert.equal(gardenNearby(gardenStop.s+96),false);
});

test('the garden signal can only be collected once, at the stock bay',()=>{
  const s=new GardenSearch();
  s.interact();
  assert(!s.close&&!s.collected&&s.automatic);
  for(let i=0;i<1100;i++)s.step(idle,1/60);
  assert(s.close&&!s.automatic&&!s.collected);
  assert.match(s.hint,/Pick up/);
  s.interact();const at=s.foundAt;
  for(let i=0;i<380;i++)s.step({...idle,throttle:1},1/60);
  s.interact();assert.equal(s.foundAt,at);
  assert(s.collected&&s.z<=37.4);
  assert.match(s.hint,/recovered/);
});

test('both edges of the aisle permit reaching the piece at native and low tick rates',()=>{
  for(const steer of [-1,1])for(const hz of [10,60,144]){
    const s=new GardenSearch();
    const walk={...idle,steer,throttle:1};
    for(let i=0;i<29*hz;i++)s.step(walk,1/hz);
    assert(s.close);
    assert(Math.abs(s.x)<=1.36);
    assert(!s.collected);
    const z=s.z;
    s.step({...walk,paused:true},1/hz);assert.equal(s.z,z);
    for(let i=0;i<6*hz;i++)s.step({...idle,brake:1},1/hz);
    assert(!s.close&&s.z<z);
    s.interact();assert(!s.collected);
  }
});

import { readGardenFind, saveGardenFind } from '../src/game/drive/garden-search.ts';
test('an independent find survives a new visit without overwriting unknown or blocked storage',()=>{
  const data=new Map<string,string>();let writes=0;
  const store={getItem:(k:string)=>data.get(k)??null,setItem:(k:string,v:string)=>{writes++;data.set(k,v)}};
  assert(!readGardenFind(store));
  assert(saveGardenFind(store)&&readGardenFind(store));
  assert(saveGardenFind(store)&&writes===1);
  const key=[...data.keys()][0];data.set(key,'newer');
  assert(!saveGardenFind(store));
  assert.equal(data.get(key),'newer');
  const denied={...store,getItem(){throw Error('denied')}};
  assert(!saveGardenFind(denied)&&!readGardenFind(denied));
  assert.equal(writes,1);
});
