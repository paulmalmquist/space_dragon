import assert from 'node:assert/strict';
import test from 'node:test';
import { Ray } from '@babylonjs/core/Culling/ray.js';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { Vector3 } from '@babylonjs/core/Maths/math.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import { Scene } from '@babylonjs/core/scene.js';
import { arrivalEntry } from '../src/game/drive/departure-house.ts';
import { clearEntryPlant, drivewaySections } from '../src/game/drive/departure-house-path.ts';
import { walkPosition, threshold } from '../src/game/drive/departure.ts';
import { drivewayLine } from '../src/game/drive/driveway.ts';
import { nearestRoutePoint, ROUTE } from '../src/game/drive/route.ts';

test('the hinged door and glass block the closed entry and clear the full walk to the porch', t=>{
  const engine=new NullEngine();
  t.after(()=>engine.dispose());
  const scene=new Scene(engine),root=new TransformNode('home',scene);
  const m=new PBRMaterial('neutral',scene);
  const entry=arrivalEntry(scene,root,{plaster:m,wood:m,cloth:m,stone:m,metal:m,glass:m});
  const set=(fraction:number,near=true)=>{
    entry.setOpen(fraction,near);
    for(const mesh of scene.meshes)mesh.computeWorldMatrix(true);
  };
  const through=(side:number,height:number)=>{
    const p=walkPosition(0,side);
    return scene.pickWithRay(new Ray(new Vector3(p.x,height,p.z),Vector3.Left(),threshold+2.65),
      mesh=>mesh.isEnabled())?.pickedMesh?.name;
  };
  set(0);
  assert.equal(through(0,.8),'drive.home.door-panels');
  assert.equal(through(1,1.85),'drive.home.door-panes');
  set(.5);
  assert.ok(through(0,.8));
  assert.equal(through(-1,.8),undefined);
  for(const open of [.88,1]){
    set(open);
    for(const side of [-1,0,1])for(const height of [.42,1.19,1.61,2.10]){
      assert.equal(through(side,height),undefined,`side ${side} at ${height} m`);
    }
  }
  set(0,false);
  assert.equal(scene.getMeshByName('drive.home.gallery-tiles')?.isEnabled(),false);
  assert.equal(through(0,.8),'drive.home.door-panels');
  entry.setVisible(false);
  assert.ok(root.getChildMeshes().every(mesh=>!mesh.isEnabled()));
  entry.dispose();
  assert.equal(root.getChildMeshes().length,0);
});

type Point={x:number;z:number};
const turn=(a:Point,b:Point,c:Point)=>(b.x-a.x)*(c.z-a.z)-(b.z-a.z)*(c.x-a.x);

test('the driveway joins the street without twisted slabs, turf gaps or tree positions under either tire',()=>{
  const sections=drivewaySections();
  const slabs=sections.slice(1).map(([c,d],i)=>{
    const [a,b]=sections[i];
    const slab=[a,b,d,c];
    slab.forEach((p,j)=>assert.ok(turn(p,slab[(j+1)%4],slab[(j+2)%4])<0,'continuous clockwise edges'));
    return slab;
  });
  const half=ROUTE.sections[0].laneWidth*ROUTE.sections[0].lanes;
  for(const p of sections.at(-1)!){
    assert.ok(Math.abs(nearestRoutePoint(p.x,p.z).distance-half)<.04);
    assert.ok(Math.abs(p.y-.018)<.008,'flush with gutter');
  }
  for(let i=0;i<drivewayLine.length-1;i++){
    const a=drivewayLine[i],b=drivewayLine[i+1],yaw=Math.atan2(b.x-a.x,b.z-a.z);
    for(const side of [-.95,0,.95]){
      const p={x:a.x+Math.cos(yaw)*side,z:a.z-Math.sin(yaw)*side};
      if(nearestRoutePoint(p.x,p.z).distance<=half)continue;
      assert.ok(slabs.some(s=>s.every((q,j)=>turn(q,s[(j+1)%4],p)<=0)),`track ${side} at step ${i}`);
      assert.equal(clearEntryPlant(p.x,p.z),false);
    }
  }
});
