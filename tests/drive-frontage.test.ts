import {test} from 'node:test';
import assert from 'node:assert/strict';
import {plantFrontage,underRoof} from '../src/game/drive/frontage.ts';
import {neighborhoodWaterContains,neighborhoodContextRoadContains} from '../src/game/drive/neighborhood-context.ts';
import {junctionRoadContains} from '../src/game/drive/junctions.ts';
import {ROUTE, nearestRoutePoint} from '../src/game/drive/route.ts';
test('home trees keep the driveable surface, junctions and pond clear',()=>{
  const trees=plantFrontage();
  assert.deepEqual(trees,plantFrontage());
  assert.ok(trees.length>16&&trees.length<175);
  for(const {x,z} of trees) {
    assert.ok(!underRoof(x,z));
    const p=nearestRoutePoint(x,z),s=ROUTE.sections[p.sectionIndex];
    assert.ok(p.distance>s.lanes*s.laneWidth+s.medianWidth/2+4.5);
    assert.ok(!neighborhoodWaterContains(x,z,2)&&!neighborhoodContextRoadContains(x,z,2.2)&&!junctionRoadContains(x,z,2.1));
  }
});
import {apronLength} from '../src/game/drive/frontage.ts';
test('driveways reach the street and court lengths keep their measured ends',()=>{
  for(const depth of [11.5,12.7,13.6])assert.ok(Math.abs(apronLength(depth,7.6)+depth/2-15.1)<1e-8);
  for(const exact of [11.55,13.4,16.5])assert.equal(apronLength(12.2,exact),exact);
});
import {gateFenceX} from '../src/game/drive/frontage.ts';
import {NEIGHBORHOOD} from '../src/game/drive/neighborhood.ts';
test('both gate rails clear the incoming and outgoing approaches, even before the bend',()=>{
  const g=NEIGHBORHOOD.gate;
  for(const s of [-1,1])for(let d=-27;d<=30;d+=.5){
    const offset=gateFenceX(s);
    const x=g.x+Math.sin(g.yaw)*d+Math.cos(g.yaw)*offset,z=g.z+Math.cos(g.yaw)*d-Math.sin(g.yaw)*offset;
    assert.ok(nearestRoutePoint(x,z).distance>=5 && !neighborhoodContextRoadContains(x,z,.7)&&!neighborhoodWaterContains(x,z,.5));
  }
});
