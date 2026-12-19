import { FreeCamera } from '@babylonjs/core/Cameras/freeCamera';
import { Vector3 } from '@babylonjs/core/Maths/math';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { RenderTargetTexture } from '@babylonjs/core/Materials/Textures/renderTargetTexture';
import type { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import type { Scene } from '@babylonjs/core/scene';
import type { DriveCameraPose } from './camera';

/** A small digital mirror. Capture from the back window rather than trying
 * to see through the driver's headrest. Never render the van into itself. */
export function createRearView(scene:Scene,car:TransformNode) {
  const camera=new FreeCamera('drive.rear-camera',Vector3.Zero(),scene);
  camera.inputs.clear();camera.minZ=.24;camera.maxZ=490;camera.fov=.355;
  const feed=new RenderTargetTexture('drive.rear-camera.feed',{width:288,height:80},scene,{
    generateMipMaps:false,doNotChangeAspectRatio:false,
  });
  feed.activeCamera=camera;feed.ignoreCameraViewport=true;feed.refreshRate=0;
  feed.uScale=-1;feed.uOffset=1;
  feed.renderListPredicate=mesh=>{
    if(!mesh.isVisible||!mesh.isEnabled()||mesh.isDescendantOf(car)||mesh.name.startsWith('drive.car.'))return false;
    if(mesh.infiniteDistance)return true;
    // Include long road strips and the surrounding sky, cull small distant fittings.
    const b=mesh.getBoundingInfo().boundingSphere;
    if(b.radiusWorld<.085)return false;
    const limit=b.radiusWorld+(b.radiusWorld<1?40:130);
    return Vector3.DistanceSquared(b.centerWorld,camera.position)<limit*limit;
  };
  const glass=new StandardMaterial('drive.rear-screen',scene);
  glass.emissiveTexture=feed;glass.disableLighting=true;glass.specularColor.setAll(0);
  // The unlit shader adds emissiveColor to the sampled image. A tint here blows out the road.
  glass.emissiveColor.setAll(0);glass.diffuseColor.setAll(0);glass.fogEnabled=false;
  const panel=MeshBuilder.CreatePlane('drive.rear-screen',{width:.251,height:.066},scene);
  panel.position.set(0,1.55,1.017);panel.parent=car;panel.isPickable=false;panel.material=glass;
  panel.setEnabled(false);
  let active=false,budget=0,lastYaw=Infinity,still=true;
  function enable(show:boolean){
    if(active===show)return;
    active=show;panel.setEnabled(show);
    if(show){scene.customRenderTargets.push(feed);budget=1;lastYaw=Infinity;}
    else {
      const index=scene.customRenderTargets.indexOf(feed);
      if(index>=0)scene.customRenderTargets.splice(index,1);
    }
  }
  function update(pose:DriveCameraPose,dt:number,cabin:boolean,paused:boolean) {
    enable(cabin);
    if(!active)return;
    budget+=dt;
    const moved=Math.abs(pose.yaw-lastYaw)>.075;
    if(!moved&&paused&&still)return;
    if(!moved&&!paused&&budget<.1)return;
    const x=-Math.sin(pose.yaw),z=-Math.cos(pose.yaw);
    camera.position.set(pose.x+x*2.39,1.59,pose.z+z*2.39);
    camera.setTarget(camera.position.add(new Vector3(x,-.052,z)));
    feed.resetRefreshCounter();
    lastYaw=pose.yaw;budget=0;still=paused;
  }
  return {update,dispose(){enable(false);panel.dispose();glass.dispose();feed.dispose();camera.dispose();}};
}
