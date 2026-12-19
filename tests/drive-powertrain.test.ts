import assert from 'node:assert/strict';
import { test } from 'node:test';
import { driveMix } from '../src/game/drive/powertrain.ts';
test('motor shifts separately from continuous tire sound, with quiet stop, cabin and park',()=>{
  const idle=driveMix(0,0,0,false,false);
  assert.equal(idle.tire+idle.wind,0);
  const before=driveMix(11.9,1,0,false,false), after=driveMix(12.1,1,0,false,false);
  assert.ok(before.firing>after.firing && before.tire<after.tire);
  assert.ok(after.engine>idle.engine && after.firing>idle.firing);
  assert.ok(driveMix(-4,0,0,false,false).tire>0);
  const cabin=driveMix(12.1,1,0,true,false);
  assert.ok(cabin.tire<after.tire && cabin.wind<after.wind && cabin.cutoff<after.cutoff);
  const parked=driveMix(12.1,1,1,false,true);
  assert.equal(parked.engine+parked.tire+parked.wind,0);
});
