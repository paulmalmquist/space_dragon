import { test } from 'node:test';
import assert from 'node:assert/strict';
import { NullEngine } from '@babylonjs/core/Engines/nullEngine.js';
import { Scene } from '@babylonjs/core/scene.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { createStreetLife } from '../src/game/drive/street-life.ts';
import { carts, dogWalk, flocks, ibisPose, sprinkler } from '../src/game/drive/street-life-motion.ts';
import { junctionRoadContains } from '../src/game/drive/junctions.ts';
import { neighborhoodContextRoadContains, neighborhoodWaterContains } from '../src/game/drive/neighborhood-context.ts';
import { plantFrontage } from '../src/game/drive/frontage.ts';
import { nearestRoutePoint, ROUTE } from '../src/game/drive/route.ts';
import { pedestrianPosesAt } from '../src/game/drive/pedestrians.ts';

test('curb props and feeding sites are on dry land clear of roadways and drive lanes', () => {
  for (const site of [...flocks, ...carts, sprinkler]) {
    const p = nearestRoutePoint(site.x, site.z);
    const section = ROUTE.sections[p.sectionIndex];
    const lateral = p.distance - section.lanes * section.laneWidth - section.medianWidth/2;
    assert.ok(lateral>.55);
    assert.ok(lateral<2.65 || lateral>5.75);
    assert.ok(!junctionRoadContains(site.x,site.z,.55));
    assert.ok(!neighborhoodContextRoadContains(site.x,site.z,.55));
    assert.ok(!neighborhoodWaterContains(site.x,site.z,.55));
  }
});

test('white ibises lift independently and clear nearby plantings without snapping back', () => {
  const trees = plantFrontage();
  for (const [i,site] of flocks.entries()) {
    const a = ibisPose(2*i,13,site.gap+.1), b = ibisPose(2*i+1,13,site.gap+.1);
    assert.ok(a.y > site.y + .6);
    assert.equal(b.y,site.y);
    for (const bird of [2*i,2*i+1]) {
      let previous = ibisPose(bird,0,0);
      for (let t=.05; t<=6; t+=.05) {
        const p = ibisPose(bird,t,t);
        assert.ok(p.y>=site.y);
        assert.ok(Math.hypot(p.x-previous.x,p.y-previous.y,p.z-previous.z)<.6);
        for (const tree of trees) {
          assert.ok(Math.hypot(p.x-tree.x,p.z-tree.z,Math.max(0,p.y-tree.height))>1.5);
        }
        previous = p;
      }
      const far = ibisPose(bird,60,60);
      assert.ok(Math.hypot(far.x-site.x,far.z-site.z)>500);
    }
  }
});

test('the dog rounds the same sidewalk bends as its resident and the tether follows the waist', () => {
  for (let t=0; t<65; t+=.1) {
    const {walker,dog,waist} = dogWalk(t);
    assert.equal(walker.id,'walker.connector.1.right');
    assert.deepEqual(walker,pedestrianPosesAt(t).find(p=>p.id===walker.id));
    const s = Math.sin(dog.yaw), c = Math.cos(dog.yaw);
    assert.ok(Math.abs(dog.x + waist[0]*c + waist[2]*s - walker.x)<1e-6);
    assert.ok(Math.abs(dog.z - waist[0]*s + waist[2]*c - walker.z)<1e-6);
    const d = Math.hypot(dog.x-walker.x,dog.z-walker.z);
    assert.ok(d>.65 && d<1.25);
    const road = nearestRoutePoint(dog.x,dog.z), section = ROUTE.sections[road.sectionIndex];
    const offset = Math.abs(road.signedOffset) - section.lanes * section.laneWidth - section.medianWidth/2;
    assert.ok(offset>3.45 && offset<4.95);
  }
});

test('bounded Babylon meshes hold their poses when paused and release private resources', () => {
  const engine = new NullEngine(), scene = new Scene(engine);
  const white = new PBRMaterial('test white',scene);
  const life = createStreetLife(scene,{white});
  const get = (name: string) => scene.getMeshByName('drive.street-life.'+name)!;
  const read = (name: string) => Float32Array.from(get(name).getVerticesData('position')!);
  try {
    life.update(.016,0,0,false);
    assert.equal(life.obstacles.length,carts.length);
    assert.equal(scene.meshes.length,10);
    const spray = read('spray'), ibis = read('ibis.0');
    assert.ok(spray.every(Number.isFinite) && ibis.every(Number.isFinite));
    life.update(0,0,0,false);
    assert.deepEqual(spray,read('spray'));
    assert.deepEqual(ibis,read('ibis.0'));
    life.update(.2,0,0,false);
    assert.notDeepEqual(spray,read('spray'));
    life.update(.02,0,0,true);
    assert.ok(!get('spray').isEnabled());
    const lawn = flocks[0];
    life.update(.01,lawn.x,lawn.z,false);
    life.update(.42,lawn.x,lawn.z,false);
    assert.ok(get('ibis.0').position.y>.6 && get('ibis.1').position.y===lawn.y);
    const {dog} = dogWalk(71);
    life.update(.02,dog.x,dog.z,false,71);
    assert.ok(get('terrier').isEnabled());
    assert.equal(get('terrier').position.x,dog.x);
    assert.ok(read('terrier').every(Number.isFinite));
    life.update(90,400,400,false);
    assert.ok(!get('terrier').isEnabled() && !get('ibis.0').isEnabled());
    assert.equal(scene.meshes.length,10);
    life.dispose();
    assert.equal(scene.meshes.length,0);
    assert.deepEqual(scene.materials,[white]);
  } finally { scene.dispose(); engine.dispose(); }
});

test('connector residents have clearance for the full canopy of the roadside hedge', () => {
  const hedges = plantFrontage().filter(p=>p.kind==='hedge');
  for (let t=0; t<65; t+=.2) {
    for (const person of pedestrianPosesAt(t).filter(p=>p.sectionIndex===0)) {
      for (const hedge of hedges) {
        // The near hedge spans 3.28 m across at a source height of .857 m.
        const radius = 1.64 * hedge.height / .857 * 1.1;
        assert.ok(Math.hypot(hedge.x-person.x,hedge.z-person.z) > radius+.29, person.id);
      }
    }
  }
});
