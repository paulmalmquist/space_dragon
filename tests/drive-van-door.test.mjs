import assert from 'node:assert/strict';
import { mkdtemp, rm } from 'node:fs/promises';
import { join } from 'node:path';
import { tmpdir } from 'node:os';
import test from 'node:test';
import { createServer } from 'vite';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Vector3 } from '@babylonjs/core/Maths/math.js';
import { Scene } from '@babylonjs/core/scene.js';
import { Ray } from '@babylonjs/core/Culling/ray.js';
import { Departure, walkLength } from '../src/game/drive/departure.ts';
import { apronLift, PARKED } from '../src/game/drive/driveway.ts';
import { EMPTY_DRIVE_INPUT } from '../src/game/drive/simulation.ts';

// Load the Vite module without opening a port. Stub only the two instrument
// canvases. Babylon constructs, merges and moves the real van geometry.
test('the door, glass, mirror and interior move together and clear the boarding camera', async t => {
  const cacheDir=await mkdtemp(join(tmpdir(),'sd-van-'));
  t.after(()=>rm(cacheDir,{recursive:true,force:true}));
  const vite=await createServer({configFile:false,server:{hmr:false,middlewareMode:true,watch:null},
    cacheDir,logLevel:'error',optimizeDeps:{noDiscovery:true}});
  t.after(()=>vite.close());
  const { createDriveCar }=await vite.ssrLoadModule('/src/game/drive/car.ts');
  const engine=new NullEngine();
  t.after(()=>engine.dispose());
  const scene=new Scene(engine);
  const original={OffscreenCanvas:globalThis.OffscreenCanvas,Path2D:globalThis.Path2D};
  t.after(()=>Object.assign(globalThis,original));
  globalThis.Path2D=class {};
  globalThis.OffscreenCanvas=class {
    constructor(width,height){this.width=width;this.height=height;}
    getContext(){
      return {canvas:this,fillRect(){},beginPath(){},arc(){},stroke(){},moveTo(){},lineTo(){},fillText(){}};
    }
  };
  const car=createDriveCar(scene);
  const moving=scene.getTransformNodeByName('drive.car.driver-door');
  const meshes=car.root.getChildMeshes();
  const pose=fraction=>{
    car.setDriverDoor(fraction);
    for(const mesh of meshes)mesh.computeWorldMatrix(true);
  };
  const hits=(p,dir,len)=>scene.multiPickWithRay(new Ray(p,dir,len),m=>m.isEnabled(),false);
  const across=(z,y)=>hits(new Vector3(-2.3,y,z),Vector3.Right(),1.5);
  pose(0);
  assert.ok(across(.47,.83).length>0);
  assert.ok(across(.47,1.42).length>0);
  const mirror=moving.getChildMeshes().find(m=>m.material.name==='drive.car.mirror-glass');
  const glass=scene.getMeshByName('drive.car.front-window.-1');
  const center=m=>m.getBoundingInfo().boundingSphere.centerWorld.clone();
  const closed=[center(mirror),center(glass)];
  pose(.5);
  const half=center(glass);
  pose(1);
  assert.ok(center(mirror).x<closed[0].x-.10);
  assert.ok(center(glass).x<half.x && half.x<closed[1].x);
  for(const [z,y] of [[.30,.71],[.47,.92],[.36,1.12],[.38,1.37],[.45,1.49],[.71,.98],[.71,1.34]]) {
    assert.equal(across(z,y).length,0,`clear opening at z=${z}, y=${y}`);
  }
  car.root.position.set(PARKED.x,apronLift(PARKED.x,PARKED.z),PARKED.z);
  car.root.rotation.y=PARKED.yaw;
  const walk=new Departure();
  walk.distance=walkLength;walk.interact();
  for(let i=0;i<96;i++){
    walk.step(EMPTY_DRIVE_INPUT,1/30);
    const f=walk.frame();
    pose(f.vanDoor);
    const eye=new Vector3(f.x,f.y,f.z);
    const gaze=new Vector3(Math.sin(f.yaw),-Math.tan(f.pitch),Math.cos(f.yaw)).normalize();
    assert.equal(hits(eye,gaze,.08).length,0,`clear sightline at tick ${i}`);
  }
  car.root.position.setAll(0);car.root.rotation.y=0;pose(0);
  assert.ok(Vector3.Distance(center(mirror),closed[0])<.00001);
  assert.ok(Vector3.Distance(center(glass),closed[1])<.00001);
  car.dispose();
});
