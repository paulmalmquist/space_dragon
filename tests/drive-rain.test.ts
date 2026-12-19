import test from 'node:test';
import assert from 'node:assert/strict';
import { clearCoatMap, rainEdge, striping } from '../src/game/drive/rain.ts';
import { NEIGHBORHOOD_ROUTE } from '../src/game/drive/route.ts';

test('paint follows the court, gate, arterial and shared return context',()=>{
  for(const s of [5,80,130,NEIGHBORHOOD_ROUTE.gateS,4380,4420])assert.deepEqual(striping(s),{edge:false,center:false});
  assert.deepEqual(striping(246),{edge:false,center:true});
  assert.equal(striping(483).edge,true);
});
test('wetness is stable after streaming and strongest patches reflect most sharply',()=>{
  const a=clearCoatMap(64);
  assert.deepEqual(a,clearCoatMap(64));
  const red=a.filter((_,i)=>i%4===0);
  assert.ok(Math.max(...red)>235 && Math.min(...red)<40);
  assert.ok(red.every((r,i)=>r<220||a[4*i+1]<83));
  for(let s=0;s<4456;s+=.5)for(const side of [-1,1]){
    const w=rainEdge(s,side);
    assert.ok(w>0 && w<.51);
    assert.ok(Math.abs(rainEdge(s+.01,side)-w)<.003);
  }
});
