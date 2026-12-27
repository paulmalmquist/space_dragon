import { gateFenceX } from './frontage';
import { Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import type { Material } from '@babylonjs/core/Materials/material';
import type { Scene } from '@babylonjs/core/scene';
import { buildHouse } from './house';
import { arrivalEntry } from './departure-house';
import { clearEntryPlant, drivewaySections } from './departure-house-path';
import { homeRoof, type RoofSpan } from './home-roof';
import { shells } from '../home/blueprint';
import type { HouseLayout } from './house';
import { NEIGHBORHOOD } from './neighborhood';
import { ROUTE } from './route';
import { createNeighborhoodContextWorld } from './neighborhood-context-world';
import { neighborhoodWaterContains, neighborhoodContextRoadContains } from './neighborhood-context';
import type { createDriveMaterials } from './materials';
import type { createRoadsideDevelopment } from './development';
import type { DriveVegetationPlacement } from './vegetation';

type Obstacle = { id:string;x:number;z:number;radius:number };
type Pose = {x:number;z:number;yaw:number};

/** A single reflective octagon facing the outgoing lane. Its perimeter is
 * geometry, so the lettering needs no alpha-blended rectangular billboard. */
function stopPlate(scene:Scene){
  const texture=new DynamicTexture('drive.home.stop-face',256,scene,true);
  const ctx=texture.getContext() as unknown as CanvasRenderingContext2D;
  const positions:number[]=[],normals:number[]=[],uvs:number[]=[],indices:number[]=[];
  ctx.fillStyle='#b61d22';ctx.fillRect(0,0,256,256);ctx.beginPath();
  for(let i=0;i<8;i++){
    const angle=(i+.5)*Math.PI/4,x=Math.cos(angle),y=Math.sin(angle);
    positions.push(x*.48,y*.48,0);normals.push(0,0,-1);uvs.push(.5+.5*x,.5+.5*y);
    if(i>1)indices.push(0,i-1,i);
    ctx.lineTo(128+x*119,128+y*119);
  }
  ctx.closePath();ctx.strokeStyle='#fffbee';ctx.lineWidth=7;ctx.stroke();
  ctx.font='bold 67px Arial';ctx.textAlign='center';ctx.fillStyle='#fffbee';
  ctx.fillText('STOP',128,152,205);texture.update();
  const material=new StandardMaterial('drive.home.stop-paint',scene);
  material.diffuseTexture=texture;material.specularColor.setAll(.04);material.emissiveColor.setAll(.22);
  const mesh=new Mesh('drive.home.stop',scene);
  Object.assign(new VertexData(),{positions,normals,indices,uvs}).applyToMesh(mesh);
  mesh.material=material;mesh.isPickable=false;mesh.metadata={neighborhood:true,castShadow:false,trafficControl:'stop'};
  mesh.onDisposeObservable.addOnce(()=>{material.dispose(false,false);texture.dispose();});
  return mesh;
}

/** Original surroundings placed against mapped streets; building anchors remain estimates. */
export function createNeighborhoodScenery(scene:Scene,palette:ReturnType<typeof createDriveMaterials>,layout:HouseLayout,
  development:ReturnType<typeof createRoadsideDevelopment>,streetMaterial:(name:string)=>Material) {
  const root=new TransformNode('drive.home.neighborhood',scene);
  const meshes:Mesh[]=[];const exteriorMeshes:Mesh[]=[];let collection=meshes;let cutaway=false;
  const obstacles:Obstacle[]=[];const plants:DriveVegetationPlacement[]=[];
  const point=(pose:Pose,x:number,y:number,z:number)=>new Vector3(pose.x+Math.cos(pose.yaw)*x+Math.sin(pose.yaw)*z,y,pose.z-Math.sin(pose.yaw)*x+Math.cos(pose.yaw)*z);
  function box(name:string,pose:Pose,x:number,y:number,z:number,w:number,h:number,d:number,material:Material){
    const mesh=MeshBuilder.CreateBox(`drive.home.${name}`,{width:w,height:h,depth:d},scene);
    mesh.position.copyFrom(point(pose,x,y,z));mesh.rotation.y=pose.yaw;mesh.material=material;mesh.parent=root;
    mesh.isPickable=false;mesh.receiveShadows=true;collection.push(mesh);return mesh;
  }
  function footprint(name:string,pose:Pose,w:number,d:number){
    for(let x=-w/2;x<=w/2+.01;x+=Math.min(1.5,w))for(const side of [-1,1]){const p=point(pose,x,0,side*d/2);obstacles.push({id:`${name}.${x}.${side}`,x:p.x,z:p.z,radius:.55});}
    for(let z=-d/2;z<=d/2+.01;z+=Math.min(1.5,d))for(const side of [-1,1]){const p=point(pose,side*w/2,0,z);obstacles.push({id:`${name}.${side}.${z}`,x:p.x,z:p.z,radius:.55});}
  }
  function pavement(name:string,points:readonly {x:number;z:number}[],width:number,material:Material,y=.045){
    for(let i=1;i<points.length;i++){
      const a=points[i-1],b=points[i],yaw=Math.atan2(b.x-a.x,b.z-a.z);
      box(name,{x:(a.x+b.x)/2,z:(a.z+b.z)/2,yaw},0,y,0,width,.065,Math.hypot(b.x-a.x,b.z-a.z)+.15,material);
    }
  }
  // One mapped context renderer owns nearby streets, lakes and estimated frontage.
  const context=createNeighborhoodContextWorld(scene,palette,development);context.root.parent=root;
  obstacles.push(...context.obstacles);plants.push(...context.plants);
  pavement('green-island-through-bridge',ROUTE.trafficBridge.points,7,palette.asphalt,.002);
  // The driving spline rounds the right turn before the mapped carriageway node.
  // Fill that actual approach throat so no grass wedge remains between the two gate lanes.
  pavement('gate-carriageway-throat',[...NEIGHBORHOOD.centerlines.exitLanes.slice(-3),NEIGHBORHOOD.hypoluxo.center],7,palette.asphalt,.002);
  // Show the public arterial continuing east of the visitors' exit, so this reads
  // as a right turn at a T-junction rather than a residential road bending away.
  const arterial=NEIGHBORHOOD.junctions[2],arterialPose={x:arterial.x+109,z:arterial.z,yaw:Math.PI/2};
  box('hypoluxo-east-context',arterialPose,0,.003,0,26,.045,262,palette.asphalt);
  box('hypoluxo-east-median',{...arterialPose,x:arterial.x+130},0,.07,0,5,.14,220,palette.medianGrass);
  for(const side of [-1,1]){
    for(const [from,to]of side===-1?[[-131,-127],[-91,131]]:[[-131,131]]){
      box('hypoluxo-east-edge',arterialPose,side*12.45,.032,(from+to)/2,.13,.012,to-from,palette.white);
      box('hypoluxo-east-curb',arterialPose,side*13.1,.09,(from+to)/2,.25,.18,to-from,palette.curb);
      box('hypoluxo-east-sidewalk',arterialPose,side*17.2,.065,(from+to)/2,2,.13,to-from,palette.concrete);
    }
    for(let along=-105;along<130;along+=12)for(const lane of [6,9.5])box('hypoluxo-east-lane',arterialPose,side*lane,.033,along,.13,.012,4.5,palette.white);
  }
  const court=NEIGHBORHOOD.culdesac;
  const courtSurface=MeshBuilder.CreateCylinder('drive.home.culdesac',{diameter:court.radius*2,height:.055,tessellation:100},scene);
  courtSurface.position.set(court.x,.001,court.z);courtSurface.material=palette.asphalt;courtSurface.parent=root;courtSurface.receiveShadows=true;courtSurface.isPickable=false;
  courtSurface.metadata={neighborhood:true,castShadow:false};
  const courtPositions=courtSurface.getVerticesData(VertexBuffer.PositionKind)!;const courtUV:number[]=[];
  for(let i=0;i<courtPositions.length;i+=3)courtUV.push(courtPositions[i]/4,courtPositions[i+2]/4);
  courtSurface.setVerticesData(VertexBuffer.UVKind,courtUV);
  // Junction-world owns the connected T aprons; long mapped context streets
  // and the NPC through-bridge remain shared here rather than being duplicated.
  // Leave a true opening where the stem meets the bulb; sidewalks never cross its mouth.
  const mouthYaw=Math.atan2(NEIGHBORHOOD.start.x-court.x,NEIGHBORHOOD.start.z-court.z);
  const paths=[[],[]] as Vector3[][];
  for(let i=0;i<=100;i++){
    const a=mouthYaw+.57+i*(Math.PI*2-1.14)/100;
    for(let edge=0;edge<2;edge++)paths[edge].push(new Vector3(court.x+Math.sin(a)*(court.radius+edge*.35),.13,court.z+Math.cos(a)*(court.radius+edge*.35)));
  }
  // The mapped stem starts beyond the circle. Flare this short apron to the
  // actual curb ends and tuck both edges just under the adjoining asphalt.
  const start=NEIGHBORHOOD.start;
  const half=ROUTE.sections[0].lanes*ROUTE.sections[0].laneWidth;
  const apronPaths:Vector3[][]=[[],[]];
  for(let i=0;i<=20;i++){
    const t=i/10-1,a=mouthYaw+.57*t,r=court.radius-.08;
    apronPaths[0].push(new Vector3(court.x+Math.sin(a)*r,.023, court.z+Math.cos(a)*r));
    apronPaths[1].push(point(start,t*half,.011,.13));
  }
  const apron=MeshBuilder.CreateRibbon('drive.home.court-apron',{pathArray:apronPaths,sideOrientation:Mesh.DOUBLESIDE},scene);
  const apronPoints=apron.getVerticesData(VertexBuffer.PositionKind)!,apronUV:number[]=[];
  for(let i=0;i<apronPoints.length;i+=3)apronUV.push((apronPoints[i]-court.x)/4,(apronPoints[i+2]-court.z)/4);
  apron.setVerticesData(VertexBuffer.UVKind,apronUV);apron.material=palette.asphalt;apron.parent=root;
  apron.isPickable=false;apron.receiveShadows=true;apron.metadata={neighborhood:true,castShadow:false};
  for(const [edge,path] of paths.entries()){
    path.unshift(point(start,half+edge*.26,.13,0));
    path.push(point(start,-half-edge*.26,.13,0));
  }
  const rim=MeshBuilder.CreateRibbon('drive.home.court-curb',{pathArray:paths,sideOrientation:Mesh.DOUBLESIDE},scene);rim.material=palette.curb;rim.parent=root;rim.isPickable=false;rim.receiveShadows=true;rim.metadata={neighborhood:true,castShadow:false};
  const house=buildHouse(scene,layout);house.root.parent=root;house.root.position.set(NEIGHBORHOOD.home.x,0,NEIGHBORHOOD.home.z);house.root.rotation.y=NEIGHBORHOOD.home.yaw;
  const detailed=layout.rooms.some(r=>r.id==='entry-hall' && r.x===-4 && r.z===-1);
  house.root.setEnabled(detailed);
  house.framing.setEnabled(false);
  const entry=detailed ? arrivalEntry(scene,root,house.finishes) : null;
  let nearEntry=detailed;
  // The walkthrough supplies an estimated ground floor, not a surveyed exterior.
  // A separately switchable original envelope makes ordinary driving views complete.
  collection=exteriorMeshes;
  const indoorRooms=layout.rooms.filter(room=>!/patio|terrace|garden/.test(room.id));
  const left=Math.min(...indoorRooms.map(room=>room.x-room.width/2))-.16,right=Math.max(...indoorRooms.map(room=>room.x+room.width/2))+.16;
  const front=Math.min(...indoorRooms.map(room=>room.z-room.depth/2))-.16,back=Math.max(...indoorRooms.map(room=>room.z+room.depth/2))+.16;
  const width=right-left,depth=back-front,cx=(left+right)/2,cz=(front+back)/2,housePose=NEIGHBORHOOD.home;
  const exterior=development.exteriorMaterials;
  const doorX=detailed?-4:left+1.55;
  const frontLights=[cx+.2,right-1.65];
  // Form the aperture in the shell, not just a painted door on a wall.
  // The level and width of each reveal match the daylight glazing below.
  type Reveal=[number,number,number,number]; // centre, span, sill, lintel
  function pier(side:boolean,at:number,holes:Reveal[]){
    const low=side?front:left,high=side?back:right;
    const panel=(a:number,b:number,bottom:number,top:number)=>{
      if(b<=a||top<=bottom)return;
      const mid=(a+b)*.5,span=b-a;
      box('exterior-wall',housePose,side?at:mid,(top+bottom)*.5,side?mid:at,
          side ? .22 : span,top-bottom,side ? span : .22,exterior.wall);
    };
    let cursor=low;
    if(detailed)for(const [center,span,sill,lintel] of holes){
      const a=center-span/2,b=center+span/2;
      panel(cursor,a,0,3.46);panel(a,b,0,sill);panel(a,b,lintel,3.46);cursor=b;
    }
    panel(cursor,high,0,3.46);
  }
  pier(false,front,[[doorX,1.36,.204,2.507],...frontLights.map((x):Reveal=>[x,1.7,1.17,2.67])]);
  pier(false,back,[[cx,3.2,1.17,2.67]]);
  for(const x of [left,right])pier(true,x,[-depth*.25,depth*.25].map(z=>[z+cz,1.55,1.17,2.67]));
  box('exterior-plinth',housePose,cx,.131,cz,width+.15,.228,depth+.15,palette.concrete);
  function window(pose:Pose,x:number,z:number,w=1.8,y=1.92,shutters=false){
    if(detailed&&y<3){
      for(const sign of [-1,1]){
        box('exterior-window-jamb',pose,x+sign*(w/2-.014),y,z+.099,.082,1.62,.39,palette.white);
        box('exterior-window-casing',pose,x,y+.753*sign,z+.099,w+.14,.094,.39,palette.white);
      }
      box('exterior-window-glazing',pose,x,y,z+.035,w,1.5,.014,house.finishes.glass);
    }else{
      box('exterior-window-frame',pose,x,y,z,w+.20,1.73,.14,palette.white);
      box('exterior-window-glass',pose,x,y,z-.08,w,1.5,.025,palette.glass);
    }
    box('exterior-window-mullion',pose,x,y,z-.11,.055,1.5,.025,palette.white);
    box('exterior-window-transom',pose,x,y+.08,z-.11,w,.055,.025,palette.white);
    box('exterior-window-sill',pose,x,y-.91,z-.08,w+.35,.12,.30,palette.curb);
    box('exterior-window-drip',pose,x,y+.89,z-.06,w+.31,.095,.26,palette.white);
    if(shutters)for(const side of [-1,1]){
      const at=x+side*(w/2+.285);
      box('exterior-shutter',pose,at,y,z,.296,1.6,.115,palette.teal);
      for(let i=0;i<8;i++)box('exterior-shutter-slat',pose,at,y-.66+i*.19,z-.074,.245,.072,.04,palette.teal);
    }
  }
  if(!detailed){
    box('exterior-front-door-trim',housePose,doorX,1.43,front-.14,1.36,2.66,.16,palette.curb);
    box('exterior-front-door',housePose,doorX,1.40,front-.24,1.13,2.43,.12,palette.teal);
    box('exterior-front-door-glazing',housePose,doorX,1.82,front-.31,.63,.88,.02,palette.glass);
    box('exterior-entry-handle',housePose,doorX+.39,1.30,front-.32,.045,.21,.04,palette.metal);
  }
  for(const x of frontLights)window(housePose,x,front-.14,1.7);
  const backAt=point(housePose,0,0,back+.14),backPose={x:backAt.x,z:backAt.z,yaw:housePose.yaw+Math.PI};
  window(backPose,-cx,0,3.2);
  for(const side of [-1,1]){
    const at=point(housePose,side===1?right+.14:left-.14,0,cz),sidePose={x:at.x,z:at.z,yaw:housePose.yaw-side*Math.PI/2};
    for(const x of [-depth*.25,depth*.25])window(sidePose,x,0,1.55);
  }
  box('exterior-entry-porch',housePose,doorX,.125,front-1.25,3.5,.25,2.6,palette.concrete);
  for(const x of [doorX-1.52,doorX+1.52]){
    box('exterior-porch-column',housePose,x,1.55,front-2.25,.24,2.84,.24,palette.white);
    box('exterior-porch-base',housePose,x,.51,front-2.25,.39,.53,.39,palette.curb);
    box('exterior-porch-cap',housePose,x,2.79,front-2.25,.4,.18,.4,palette.white);
  }

  // Fit the shared upper outline to Drive's existing shell. The garage is a
  // separate roadside volume here. Neither its position nor collision moves.
  const upper=shells[1],planWidth=Math.max(...upper.map(p=>p[0])),planDepth=Math.max(...upper.map(p=>p[1]));
  const across=(w:number)=>left+w*width/planWidth,along=(d:number)=>back-d*depth/planDepth;
  const eave=6.52,lower=3.49;
  for(const [i,[w,d]] of upper.entries()){
    const [u,v]=upper[(i+1)%upper.length];
    const x=(across(w)+across(u))/2,z=(along(d)+along(v))/2;
    const dx=Math.abs(across(w)-across(u)),dz=Math.abs(along(d)-along(v));
    box('exterior-upper-wall',housePose,x,(eave+lower)/2,z,dx+.13,eave-lower,dz+.13,exterior.wall);
    box('exterior-upper-cornice',housePose,x,eave-.24,z,dx+.225,.11,dz+.225,palette.white);
    box('exterior-upper-corner',housePose,across(w),(eave+lower)/2,along(d),.19,eave-lower,.19,palette.white);
  }
  for(const w of [4,12,18,24])window(housePose,across(w),along(w===4?41:51)-.11,1.32,5.14,true);
  for(const w of [4.5,11.5,22])window(backPose,-across(w),back-along(w<16?0:21),1.38,5.14);
  for(const side of [-1,1]){
    const at=point(housePose,side===1?right+.11:left-.11,0,0);
    const pose={x:at.x,z:at.z,yaw:housePose.yaw-side*Math.PI/2};
    for(const d of side===1?[27,45]:[10,30])window(pose,side*along(d),0,1.17,5.14);
  }
  const spans:RoofSpan[]=[
    {left:left-.55,right:right+.55,front:front-.6,back:back+.6,eave:3.55,pitch:.146},
    {left:doorX-1.85,right:doorX+1.85,front:front-2.52,back:front+.28,eave:3.06,pitch:.25},
    {left:left-.4,right:across(16)+.4,front:along(41)-.4,back:back+.4,eave,pitch:.334},
    {left:across(8)-.4,right:right+.4,front:front-.4,back:along(21)+.4,eave:eave+.03,pitch:.334},
  ];
  for(const span of spans){
    const x=(span.left+span.right)/2,z=(span.front+span.back)/2,w=span.right-span.left,d=span.back-span.front;
    box('exterior-fascia',housePose,x,span.eave-.084,z,w,.17,d,palette.white);
    box('exterior-soffit',housePose,x,span.eave-.185,z,w-.08,.05,d-.08,palette.curb);
  }
  const roof=homeRoof(scene,spans);
  roof.position.set(housePose.x,0,housePose.z);roof.rotation.y=housePose.yaw;roof.parent=root;
  roof.material=exterior.roof;roof.receiveShadows=true;roof.isPickable=false;exteriorMeshes.push(roof);
  for(const patio of layout.rooms.filter(room=>/patio|terrace/.test(room.id))){
    box('exterior-patio-floor',housePose,patio.x,.113,patio.z,patio.width+.24,.274,patio.depth+.27,palette.concrete);
    box('exterior-covered-patio',housePose,patio.x,2.96,patio.z,patio.width+.35,.18,patio.depth+.3,exterior.roof);
    for(const side of [-1,1])box('exterior-patio-column',housePose,patio.x+side*(patio.width/2-.12),1.59,patio.z+patio.depth/2-.12,.18,2.74,.18,palette.curb);
  }
  collection=meshes;
  const shellCenter=point(housePose,cx,0,cz);footprint('home-exterior',{x:shellCenter.x,z:shellCenter.z,yaw:housePose.yaw},width,depth);
  const entryPath=point(housePose,doorX,0,front-2.6);
  if(detailed){
    // Small ramp and a continuous path of slabs. The first landing reaches
    // beyond the porch columns so the turn does not clip their bases.
    const ramp=box('porch-slope',{x:10.545,z:-11,yaw:0},0,.131,0,.526,.062,1.57,palette.concrete);
    ramp.rotation.z=Math.atan2(.17,.49);
    box('walk-landing',{x:9.672,z:-11,yaw:0},0,.045,0,1.29,.07,1.58,palette.concrete);
    const count=7,step=10.54/count;
    for(let i=0;i<count;i++){
      // Widen into a landing for the turn around the parked van.
      const flare=Math.max(0,i-(count-3))*.397;
      const slab={x:9.8+flare*.5,z:-11.79-(i+.5)*step,yaw:0};
      box('walk-slab',slab,0,.045,0,1.55+flare,.07,step-.009,palette.concrete);
      box('walk-grout',slab,0,.042,0,1.54+flare,.061,step,palette.pole);
    }
  }else pavement('entry-walk',[entryPath,{x:NEIGHBORHOOD.home.driveway.points[0].x-3.4,z:NEIGHBORHOOD.home.driveway.points[0].z+2.0}],1.35,palette.concrete,.052);
  for(const [index,wall]of layout.walls.entries()){
    const count=Math.max(1,Math.ceil(Math.max(wall.width,wall.depth)/1.5));
    for(let i=0;i<=count;i++){
      const p=point(NEIGHBORHOOD.home,wall.x+(wall.width>=wall.depth?(i/count-.5)*wall.width:0),0,wall.z+(wall.depth>wall.width?(i/count-.5)*wall.depth:0));
      obstacles.push({id:`house-wall.${index}.${i}`,x:p.x,z:p.z,radius:.22});
    }
  }
  const garage=NEIGHBORHOOD.home.garage;
  box('garage',garage,0,1.7,0,garage.width,3.4,garage.depth,exterior.wall);
  box('garage-door',garage,0,1.5,-garage.depth/2-.08,5.5,2.7,.12,palette.white);
  box('garage-roof',garage,0,3.55,0,garage.width+.6,.3,garage.depth+.6,exterior.roof);
  box('garage-eaves',garage,0,3.36,0,garage.width+.7,.15,garage.depth+.7,palette.curb);
  if(!detailed)for(let panel=0;panel<6;panel++)box(`garage-panel.${panel}`,garage,0,.36+panel*.46,-garage.depth/2-.15,5.45,.025,.035,palette.pole);
  if(!detailed)for(const side of [-1,1]){
    box(`garage-trim.${side}`,garage,side*2.85,1.6,-garage.depth/2-.17,.18,3,.2,palette.curb);
    box(`garage-lamp.${side}`,garage,side*3.12,2.2,-garage.depth/2-.17,.17,.36,.15,palette.dark);
    box(`garage-lens.${side}`,garage,side*3.12,2.2,-garage.depth/2-.25,.12,.25,.05,palette.white);
  }
  footprint('garage',garage,garage.width,garage.depth);
  const driveway=drivewaySections();
  // Return each edge down to grade. The turf sits seven centimetres below zero.
  const pathArray=[0,0,1,1].map((side,i)=>driveway.map(pair=>{
    const {x,y,z}=pair[side];return new Vector3(x,i===0||i===3?-.072:y,z);
  }));
  const concrete=MeshBuilder.CreateRibbon('drive.home.driveway',{sideOrientation:Mesh.DOUBLESIDE,pathArray},scene);
  const uv=pathArray.flatMap(path=>path.flatMap(p=>[p.x/7,(p.z+p.y)/7]));
  concrete.setVerticesData(VertexBuffer.UVKind,uv.concat(uv));
  concrete.material=palette.concrete;concrete.parent=root;concrete.isPickable=false;meshes.push(concrete);
  for(const [a,b] of driveway.slice(1,-1)){
    box('driveway-joint',{x:(a.x+b.x)/2,z:(a.z+b.z)/2,yaw:Math.atan2(a.z-b.z,b.x-a.x)},0,.079,0,
        Math.hypot(b.x-a.x,b.z-a.z)-.06,.003,.018,palette.pole);
  }
  if(detailed){
    for(const [i,[x,z,height]] of [[6.224,-14.422,.977],[7.18,-12.931,.674],
      [7.824,-29.798,1.229],[10.103,-29.934,1.406],[12.432,-29.866,1.118]].entries())
      plants.push({kind:'hedge',x,z,height,seed:7130+i});
    const tree={x:10.91,z:-33.657};
    plants.push({...tree,kind:'canopy',height:8.72,seed:7140});
    obstacles.push({...tree,id:'garden.side-yard',radius:.41});
  }
  plants.push({kind:'palm',x:7,z:-14,height:8,seed:7104},{kind:'palm',x:33,z:-26,height:9,seed:7105},
    {kind:'canopy',x:34,z:5,height:11,seed:7106},{kind:'canopy',x:-34,z:26,height:12,seed:7107},
    {kind:'hedge',x:9,z:-9,height:1,seed:7108});
  const gate=NEIGHBORHOOD.gate;
  // The filmed visitors' gate is a modest booth beside a yellow island and white rail fence.
  box('gate-island',gate,-5.25,.12,0,2.9,.24,10,palette.yellow);
  box('gate-island-inset',gate,-5.25,.245,0,2.5,.025,9.6,palette.concrete);
  box('gate-booth-base',gate,-5.25,.77,0,2.25,1.05,3.4,palette.storefront);
  box('gate-booth-back',gate,-6.31,1.8,0,.16,1.25,3.4,palette.storefront);
  box('gate-booth-front-window',gate,-4.1,1.83,0,.035,1.12,2.95,palette.glass);
  for(const z of [-1.5,1.5]){
    box('gate-booth-end-window',gate,-5.25,1.83,z,2.1,1.12,.035,palette.glass);
    for(const x of [-6.35,-4.15])box('gate-booth-pillar',gate,x,1.81,z,.12,1.26,.12,palette.curb);
  }
  box('gate-booth-eaves',gate,-5.25,2.52,0,2.9,.2,4.0,palette.white);
  box('gate-booth-roof',gate,-5.25,2.69,0,2.75,.18,3.85,palette.terracotta);
  // Give the gatehouse a recessed window, transom, badge reader, safety
  // bollards and a light over the threshold instead of a floating glass box.
  for(const z of [-.98,0,.98])box('gate-mullion',gate,-4.07,1.83,z,.08,1.12,.065,palette.metal);
  for(const z of [-1.56,1.56]){
    box('gate-window-joint',gate,-5.25,1.85,z,.06,1.15,.065,palette.metal);
    box('gate-window-ledge',gate,-5.25,1.28,z,2.33,.09,.37,palette.curb);
  }
  box('gate-panel',gate,-4.04,1.53,-1.18,.24,.56,.38,palette.dark);
  box('gate-reader',gate,-3.91,1.61,-1.18,.03,.08,.25,palette.signalGreen);
  for(const z of [-4.26,4.27])for(const x of [-6.18,-4.37]){
    box('island-guard',gate,x,.71,z,.18,.92,.18,palette.yellow);
    box('guard-band',gate,x,1.04,z,.19,.08,.19,palette.white);
  }
  const boothAt=point(gate,-5.25,0,0);
  footprint('gate-booth',{x:boothAt.x,z:boothAt.z,yaw:gate.yaw},2.25,3.4);
  for(const side of [-1,1]){
    for(let z=-27;z<=27;z+=3){
      if(Math.abs(z)<6)continue;
      box('gate-fence-post',gate,gateFenceX(side),.72,z,.16,1.44,.16,palette.white);
      for(const y of [.48,1.04])box('gate-fence-rail',gate,gateFenceX(side),y,z+1.5,.10,.13,3.15,palette.white);
    }
    // Narrow beds follow the fence, leaving broad views of the lake.
    const verge=gateFenceX(side)+side*1.32;
    for(const z of [-23,-20,-17,-14,-11,9,12,15,18]) {
      const t=point(gate,verge,0,z);
      plants.push({kind:'hedge',x:t.x,z:t.z,height:1.05+.11*Math.sin(z*3),yaw:gate.yaw+Math.PI/2,seed:z+9500+side*50});
    }
    for(const z of [-20,-10,12,23]){
      const t=point(gate,verge+side*1.1,0,z);
      plants.push({kind:'palm',x:t.x,z:t.z,height:8.7+Math.sin(z+side),yaw:z*.41,seed:z+9900+side*100});
    }
    const armX=side*4.25;
    box('gate-arm-motor',gate,armX,.78,-3,.45,1.56,.45,palette.pole);
    // Raised barriers are scenery and leave both lane envelopes open at every game time.
    const pivot=new TransformNode(`drive.home.gate-raised-arm.${side}`,scene);pivot.position.copyFrom(point(gate,armX,1.42,-3));pivot.rotation.y=gate.yaw;pivot.rotation.z=side*.20;pivot.parent=root;
    const arm=MeshBuilder.CreateBox(`drive.home.gate-arm.${side}`,{width:.13,height:4.2,depth:.14},scene);arm.position.y=2.1;arm.material=palette.white;arm.parent=pivot;arm.isPickable=false;arm.receiveShadows=true;
    for(let stripe=0;stripe<7;stripe++){
      const band=MeshBuilder.CreateBox(`drive.home.gate-arm-stripe.${side}.${stripe}`,{width:.14,height:.18,depth:.15},scene);band.position.y=.4+stripe*.55;band.material=palette.terracotta;band.parent=pivot;band.isPickable=false;
    }
    const p=point(gate,side*9,0,13);plants.push({kind:'palm',x:p.x,z:p.z,height:8.2,seed:7200+side});
  }
  for(const [index,junction]of NEIGHBORHOOD.junctions.entries()){
    const approach=index===0?NEIGHBORHOOD.start.yaw:index===1?Math.atan2(junction.x-NEIGHBORHOOD.junctions[0].x,junction.z-NEIGHBORHOOD.junctions[0].z):gate.yaw;
    const corner={...junction,yaw:approach};
    const p=point(corner,index===0?5.25:6.7,0,-7);
    const post={x:p.x,z:p.z,yaw:approach};
    box('street-post',post,0,1.71,0,.088,3.42,.088,palette.metal);
    if(index===0){
      const stop=stopPlate(scene);stop.parent=root;stop.rotation.y=approach;
      stop.position.copyFrom(point(post,0,2.04,-.072));
      const back=MeshBuilder.CreateDisc('drive.home.stop-back',{radius:.48,tessellation:8,sideOrientation:Mesh.BACKSIDE},scene);
      back.position.copyFrom(point(post,0,2.04,-.062));back.rotation.set(0,approach,Math.PI/8);
      back.material=palette.metal;back.isPickable=false;back.parent=root;
      box('court-stop-line',corner,half/2,.034,-7.18,half-.27,.012,.30,palette.white);
    }
    for(const [row,label]of [junction.to,junction.from].entries()){
      const width=label.length>16?2.62:2.24;
      const y=2.91+row*.54;
      box('street-blade',post,0,y,0,width,.48,.105,palette.metal);
      for(const side of [-1,1]){
        const sign=MeshBuilder.CreatePlane(`drive.home.street.${label}.${side}`,{width,height:.48,sideOrientation:Mesh.FRONTSIDE},scene);
        sign.position.copyFrom(point(post,0,y,side*.064));sign.rotation.y=approach+(side===1?Math.PI:0);
        sign.material=streetMaterial(label);sign.parent=root;sign.isPickable=false;sign.metadata={streetName:label};
      }
    }
  }
  // Merge the authored static detail into shared-material draws. House batches remain separate.
  const exteriorBatches:Mesh[]=[];
  for(const [label,source]of [['authored',meshes],['exterior',exteriorMeshes]] as const){
    const groups=new Map<Material,Mesh[]>();for(const mesh of source){const group=groups.get(mesh.material!)??[];group.push(mesh);groups.set(mesh.material!,group);}
    for(const [material,group]of groups){
      const merged=Mesh.MergeMeshes(group,true,true)!;
      merged.name=`drive.home.${label}.${material.name}`;merged.material=material;merged.parent=root;
      merged.isPickable=false;merged.receiveShadows=true;
      const opaqueShell=label==='exterior'&&material!==house.finishes.glass;
      merged.metadata={neighborhood:true,castShadow:opaqueShell||material===palette.storefront||material===palette.terracotta||material===exterior.roof};
      if(label==='exterior')exteriorBatches.push(merged);
    }
  }
  // Keep estimated garden plants out of the now-visible mapped water/street shapes.
  const dryPlants=plants.filter(plant=>clearEntryPlant(plant.x,plant.z)&&!neighborhoodWaterContains(plant.x,plant.z,.5)&&!neighborhoodContextRoadContains(plant.x,plant.z,1.6));
  return {root,obstacles,plants:dryPlants,parkedCars:context.parkedCars,
    breeze:context.breeze,
    setDepartureDoor(fraction:number,near=true){
      if(!entry)return;
      entry.setOpen(fraction,near);
      if(nearEntry!==near){nearEntry=near;house.root.setEnabled(cutaway||near);}
    },
    setCutaway(enabled:boolean){
      cutaway=enabled;house.root.setEnabled(enabled||nearEntry);house.framing.setEnabled(enabled);
      entry?.setVisible(!enabled);for(const mesh of exteriorBatches)mesh.setEnabled(!enabled);
    },
    metrics(){return {culdesac:{x:court.x,z:court.z,radius:court.radius},home:{x:NEIGHBORHOOD.home.x,z:NEIGHBORHOOD.home.z,yaw:NEIGHBORHOOD.home.yaw},gate:{x:gate.x,z:gate.z},garage:NEIGHBORHOOD.home.garage,driveway:NEIGHBORHOOD.home.driveway,approximateBuildingPlacement:true,estimatedExterior:true,cutaway,context:context.metrics()};},
    dispose(){entry?.dispose();house.dispose();context.dispose();root.dispose();},
  };
}
