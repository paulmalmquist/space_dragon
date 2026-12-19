import {test} from 'node:test';
import assert from 'node:assert/strict';
import {panelUV} from '../src/game/drive/facades.ts';
import {plantFrontage} from '../src/game/drive/frontage.ts';
import {shoreline,turfLight,turfMap,waveNormal} from '../src/game/drive/landscape.ts';
import {NEIGHBORHOOD_CONTEXT,pointInNeighborhoodPolygon} from '../src/game/drive/neighborhood-context.ts';
import {lanePoseAt} from '../src/game/drive/route.ts';

test('windows and garage panels have distinct, upright atlas cells with protected edges',()=>{
  const rects:number[][]=[];
  for(const kind of ['window','garage'] as const)for(let index=0;index<(kind==='garage'?4:8);index++){
    const rect=panelUV(kind,index);
    const [l,t,r,b]=rect;
    assert.ok(l<r&&t>b&&l>0&&b>0&&t<1&&r<1);
    assert.ok(r-l>=(kind==='garage'?.49:.24));
    for(const [left,top,right,bottom] of rects){
      assert.ok(r<left||right<l||t<bottom||top<b);
    }
    rects.push(rect);
  }
});

test('grass shading and wave normals join on both tile edges',()=>{
  function close(a:number[],b:number[]){
    for(let i=0;i<a.length;i++)assert.ok(Math.abs(a[i]-b[i])<=1);
  }
  for(let i=0;i<128;i++){
    const u=i/128;
    for(const sample of [turfLight,waveNormal]){
      close(sample(u,0),sample(u,1));
      close(sample(0,u),sample(1,u));
    }
    const normal=waveNormal(u,.37);
    assert.ok(Math.abs(Math.hypot(normal[0]-128,normal[1]-128,normal[2]-128)-127)<1);
  }
  const texture=turfMap(64);
  assert.deepEqual(texture,turfMap(64));
  assert.equal(texture.length,64*64*4);
  const brightness=texture.filter((_,i)=>i%4===1);
  assert.ok(Math.max(...brightness)-Math.min(...brightness)>50);
});

test('all four pond banks face outward at every source vertex and keep bounded miters',()=>{
  for(const {points} of NEIGHBORHOOD_CONTEXT.waters)for(const ring of [points,[...points].reverse()]){
    const rim=shoreline(ring);
    assert.equal(rim.length,ring.length);
    rim.forEach(({x,z,nx,nz},index)=>{
      assert.deepEqual({x,z},ring[index]);
      assert.ok(Math.hypot(nx,nz)<1.84);
      assert.equal(pointInNeighborhoodPolygon({x:x+nx*.01,z:z+nz*.01},ring),false);
    });
  }
});

test('tree groups beyond the pond and intersection frame their sightlines, clear of the family drive',()=>{
  const trees=plantFrontage();
  for(const s of [104,284]){
    const p=lanePoseAt(s);
    const framed=trees.filter(tree=>{
      const dx=tree.x-p.x,dz=tree.z-p.z;
      const depth=dx*Math.sin(p.yaw)+dz*Math.cos(p.yaw);
      const side=Math.abs(dx*Math.cos(p.yaw)-dz*Math.sin(p.yaw));
      return tree.kind!=='hedge'&&depth>75&&depth<180&&side<.28*depth;
    });
    assert.ok(framed.length>=4,'no background trees at '+s);
  }
  for(const p of trees) assert.ok(p.x<=-5||p.x>=14||p.z<=-29||p.z>=-20.5);
});
