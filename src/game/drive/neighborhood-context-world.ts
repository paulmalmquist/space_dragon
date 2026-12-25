import { shoreline, waveNormal } from './landscape';
import { plantFrontage } from './frontage';
import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import type { Material } from '@babylonjs/core/Materials/material';
import type { Scene } from '@babylonjs/core/scene';
import type { createDriveMaterials } from './materials';
import type { createRoadsideDevelopment } from './development';
import type { DriveVegetationPlacement } from './vegetation';
import { NEIGHBORHOOD_CONTEXT, neighborhoodContextOwnsLand, neighborhoodContextRoadContains, neighborhoodWaterContains, triangulateNeighborhoodPolygon } from './neighborhood-context';
import { nearestRoutePoint } from './route';
import { junctionInteriorContains } from './junctions';

interface Batch { material:Material; positions:number[];normals:number[];uvs:number[];indices:number[] }
/** Public-map context stays scenery: exact shore/street shapes, estimated original houses. */
export function createNeighborhoodContextWorld(scene:Scene,palette:ReturnType<typeof createDriveMaterials>,development:ReturnType<typeof createRoadsideDevelopment>){
  const root=new TransformNode('drive.home.mapped-context',scene),batches=new Map<string,Batch>(),meshes:Mesh[]=[];
  const plants:DriveVegetationPlacement[]=[],obstacles:{id:string;x:number;z:number;radius:number}[]=[],parkedCars:ReturnType<typeof development.buildLots>['parkedCars']=[];
  const water=new PBRMaterial('drive.neighborhood.lake-water',scene);water.albedoColor=Color3.FromHexString('#527c77').toLinearSpace();water.metallic=.12;water.roughness=.19;water.environmentIntensity=1.0;water.indexOfRefraction=1.333;water.backFaceCulling=false;
  water.clearCoat.isEnabled=true;water.clearCoat.intensity=.55;water.clearCoat.roughness=.12;
  const wave=new DynamicTexture('drive.neighborhood.water-normal',{width:128,height:128},scene,true),ctx=wave.getContext() as unknown as CanvasRenderingContext2D,pixels=ctx.createImageData(128,128);
  for(let y=0;y<128;y++)for(let x=0;x<128;x++){
    const i=(y*128+x)*4,[r,g,b]=waveNormal(x/128,y/128);
    pixels.data[i]=r;pixels.data[i+1]=g;pixels.data[i+2]=b;pixels.data[i+3]=255;
  }
  ctx.putImageData(pixels,0,0);wave.update(false);wave.gammaSpace=false;wave.wrapU=wave.wrapV=1;wave.level=.72;water.bumpTexture=wave;
  const bank=palette.grass.clone('drive.neighborhood.damp-bank')!;
  bank.albedoColor=Color3.FromHexString('#b4cd97').toLinearSpace();
  bank.roughness=1;bank.backFaceCulling=false;bank.twoSidedLighting=true;
  // Soft banks and reed clumps share the existing grass scan. Only the
  // shoreline uses these vertices, leaving the measured water polygons intact.
  const planting = { positions:[] as number[], colors:[] as number[], normals:[] as number[], uvs:[] as number[], indices:[] as number[] };
  function soil(x:number,y:number,z:number,r:number,g:number,b:number) {
    planting.positions.push(x,y,z);
    planting.colors.push(r,g,b,1);
    planting.normals.push(0,1,0);
    planting.uvs.push(x/4,z/4);
    return planting.positions.length/3-1;
  }
  const random=(seed:number)=>{const n=Math.sin(seed*173.1+321.32)*5499.82;return n-Math.floor(n);};
  function rushes(x:number,z:number,seed:number){
    // Sparse, asymmetrical clumps. A wider, darker base anchors bright tips.
    for(let blade=0;blade<15;blade++){
      const k=seed+blade;
      const a=random(k)*Math.PI*2,dx=Math.cos(a),dz=Math.sin(a);
      const size=.35+random(k+31)*.46,reach=.24+random(k+32)*.35;
      const px=x+dx*reach,pz=z+dz*reach;
      const left=soil(px-dz*.047,.031,pz+dx*.047,.39,.32,.12);
      const right=soil(px+dz*.047,.031,pz-dx*.047,.42,.45,.18);
      const tip=soil(px+dx*.24,size,pz+dz*.24,1.12+random(k+35)*.29,1.16,.75);
      planting.indices.push(left,tip,right);
    }
  }
  function bromeliad(x:number,z:number,seed:number){
    const base=soil(x,.14,z,.29,.27,.08);
    const scale=.76+.23*random(seed+8);
    for(let i=0;i<15;i++){
      const bract=i>=10;
      const angle=seed+i*2.4,dx=Math.cos(angle)*scale,dz=Math.sin(angle)*scale;
      const reach=bract?.14:.42;
      const top=bract?.72:.3+random(i+seed)*.24;
      const mid=bract?.53:.36;
      const pigment=bract?[4.9,.31,.17]:[.72,1.36,.52];
      const l=soil(x+dx*reach*.46-dz*.06,mid,z+dz*reach*.46+dx*.06,pigment[0],pigment[1],pigment[2]);
      const r=soil(x+dx*reach*.46+dz*.06,mid,z+dz*reach*.46-dx*.06,pigment[0]*.7,pigment[1]*.9,pigment[2]);
      const tip=soil(x+dx*reach,top,z+dz*reach,pigment[0]*1.42,pigment[1]*1.4,pigment[2]);
      planting.indices.push(base,l,r,l,tip,r);
    }
  }
  function gradeShore(points:readonly {x:number;z:number}[],lake:number){
    const rim=shoreline(points);
    for(let i=0;i<rim.length;i++){
      const a=rim[i],b=rim[(i+1)%rim.length];
      const length=Math.hypot(b.x-a.x,b.z-a.z);
      const count=Math.ceil(length/3);
      for(let j=0;j<=count;j++){
        const t=j/count,seed=lake*10000+i*100+j;
        const x=a.x+t*(b.x-a.x),z=a.z+t*(b.z-a.z);
        const nx=a.nx+t*(b.nx-a.nx),nz=a.nz+t*(b.nz-a.nz);
        const width=.41+.16*Math.sin(z*.55+x*.27);
        const first=soil(x,.034,z,.29,.23,.15);
        soil(x+nx*width,.069,z+nz*width,.71,.55,.4);
        soil(x+nx*1.16,.15,z+nz*1.16,.88,.98,.78);
        soil(x+nx*2.12,-.074,z+nz*2.12,1,1,1);
        if(j>0)for(let n=first;n<first+3;n++)planting.indices.push(n-4,n,n+1,n-4,n+1,n-3);
        if(j>0&&x>-210&&x<82&&z>-246&&z<69&&random(seed)<.28&&
          !neighborhoodContextRoadContains(x,z,4)&&nearestRoutePoint(x,z).distance>10){
          rushes(x+nx*width,z+nz*width,seed);
        }
      }
    }
  }
  function batch(material:Material,x:number,z:number){
    const key=`${Math.floor(x/90)}.${Math.floor(z/90)}.${material.uniqueId}`;let value=batches.get(key);
    if(!value){value={material,positions:[],normals:[],uvs:[],indices:[]};batches.set(key,value);}return value;
  }
  function quad(material:Material,points:Vector3[],keyPoint:Vector3){
    const b=batch(material,keyPoint.x,keyPoint.z),base=b.positions.length/3;
    for(const point of points){b.positions.push(point.x,point.y,point.z);b.normals.push(0,1,0);b.uvs.push(point.x/4,point.z/4);}
    b.indices.push(base,base+2,base+1,base,base+3,base+2);
  }
  function strip(a:{x:number;z:number},b:{x:number;z:number},width:number,material:Material,y:number,offset=0){
    const length=Math.hypot(b.x-a.x,b.z-a.z);if(length<.01)return;
    const nx=(b.z-a.z)/length,nz=-(b.x-a.x)/length;
    const p=(at:{x:number;z:number},side:number)=>new Vector3(at.x+nx*(offset+side*width/2),y,at.z+nz*(offset+side*width/2));
    quad(material,[p(a,-1),p(b,-1),p(b,1),p(a,1)],new Vector3((a.x+b.x)/2,0,(a.z+b.z)/2));
  }
  let roadMetres=0;
  for(const road of NEIGHBORHOOD_CONTEXT.roads){
    for(let i=1;i<road.points.length;i++){
      const a=road.points[i-1],b=road.points[i],length=Math.hypot(b.x-a.x,b.z-a.z),steps=Math.ceil(length/4);
      for(let j=0;j<steps;j++){
        const p={x:a.x+(b.x-a.x)*j/steps,z:a.z+(b.z-a.z)*j/steps},q={x:a.x+(b.x-a.x)*(j+1)/steps,z:a.z+(b.z-a.z)*(j+1)/steps},mid={x:(p.x+q.x)/2,z:(p.z+q.z)/2};
        if(!neighborhoodContextOwnsLand(mid.x,mid.z)||neighborhoodWaterContains(mid.x,mid.z))continue;
        const nearest=nearestRoutePoint(mid.x,mid.z);
        // Reuse road ribbons where the actual source and playable lane already coincide.
        if(nearest.distance<1.0)continue;
        strip(p,q,road.width,palette.asphalt,.023);roadMetres+=length/steps;
        if(junctionInteriorContains(mid.x,mid.z)||nearest.distance<road.width/2+3)continue;
        for(const side of [-1,1]){
          const nx=(b.z-a.z)/length,nz=-(b.x-a.x)/length,offset=side*(road.width/2+.2),edge={x:mid.x+nx*offset,z:mid.z+nz*offset};
          // A cross street never gets a continuous curb/sidewalk drawn through its mouth.
          if(neighborhoodContextRoadContains(edge.x,edge.z,.08))continue;
          strip(p,q,.3,palette.curb,.11,offset);
          const walk=side*(road.width/2+1.65),at={x:mid.x+nx*walk,z:mid.z+nz*walk};
          if(!neighborhoodWaterContains(at.x,at.z,1)&&!neighborhoodContextRoadContains(at.x,at.z,.8))strip(p,q,1.45,palette.concrete,.065,walk);
        }
        if(road.role==='route-context')for(const side of [-1,1])strip(p,q,.10,palette.yellow,.032,side*.11);
      }
    }
  }
  for(const court of NEIGHBORHOOD_CONTEXT.courts){
    const centre=new Vector3(court.x,.024,court.z),steps=40;
    for(let i=0;i<steps;i++){
      const a=i*Math.PI*2/steps,b=(i+1)*Math.PI*2/steps;
      const rim=(angle:number,radius:number,y:number)=>new Vector3(court.x+Math.sin(angle)*radius,y,court.z+Math.cos(angle)*radius);
      quad(palette.asphalt,[centre,rim(a,court.radius,.024),rim(b,court.radius,.024),centre],centre);
      const delta=Math.atan2(Math.sin((a+b)/2-court.entryYaw),Math.cos((a+b)/2-court.entryYaw));
      if(Math.abs(delta)>.52)quad(palette.curb,[rim(a,court.radius,.11),rim(a,court.radius+.3,.11),rim(b,court.radius+.3,.11),rim(b,court.radius,.11)],centre);
    }
  }
  for(const lake of NEIGHBORHOOD_CONTEXT.waters){
    const data=new VertexData(),positions:number[]=[],normals:number[]=[],uvs:number[]=[];
    for(const p of lake.points){positions.push(p.x,.034,p.z);normals.push(0,1,0);uvs.push(p.x/6,p.z/6);}
    data.positions=positions;data.normals=normals;data.uvs=uvs;data.indices=triangulateNeighborhoodPolygon(lake.points);
    const mesh=new Mesh(`drive.home.water.${lake.id}`,scene);data.applyToMesh(mesh);mesh.material=water;mesh.parent=root;mesh.isPickable=false;mesh.receiveShadows=false;mesh.metadata={neighborhood:true,castShadow:false,sourceWaterId:lake.id};mesh.freezeWorldMatrix();meshes.push(mesh);
    gradeShore(lake.points,lake.id);
  }
  // One shared normal field slides across all four shorelines. Only UV
  // offsets change and the texture is never redrawn or uploaded per frame.
  function breeze(time:number){
    wave.uOffset=(time*.009)%1;
    wave.vOffset=(time*.015)%1;
  }
  const lotGroups=new Map<string,typeof NEIGHBORHOOD_CONTEXT.lots>();
  for(const site of NEIGHBORHOOD_CONTEXT.lots){const key=`${Math.floor(site.x/72)}.${Math.floor(site.z/72)}`,group=lotGroups.get(key)??[];group.push(site);lotGroups.set(key,group);}
  for(const [key,sites]of lotGroups){
    const group=new TransformNode(`drive.home.mapped-lots.${key}`,scene);group.parent=root;
    const built=development.buildLots(group,sites);plants.push(...built.plants);obstacles.push(...built.obstacles);parkedCars.push(...built.parkedCars);
    for(const bed of built.gardenBeds)bromeliad(bed.x,bed.z,bed.seed);
  }
  const frontage=plantFrontage();
  // A slightly raised soil collar hides daylight below palms and live oaks.
  // No rings on paving, porch paths, the water, or the home entry corridor.
  for(const tree of frontage){
    const {x,z,seed}=tree;
    if(tree.kind==='hedge'||(x>-5&&x<33&&z>-32&&z<-6))continue;
    const radius=tree.kind==='palm'?.78:1.22;
    const centre=soil(x,.092,z,.14,.07,.036);
    for(let i=0;i<=12;i++){
      const angle=i*Math.PI/6+tree.yaw;
      const u=Math.cos(angle)*radius,v=Math.sin(angle)*radius;
      const inner=soil(x+u*.89,.049,z+v*.89,.60,.32,.18);
      const edge=1.05+random(seed+i%12)*.16;
      soil(x+u*edge,-.075,z+v*edge,.91,.78,.49);
      if(i)planting.indices.push(centre,inner,inner-2,inner-2,inner,inner+1,inner-2,inner+1,inner-1);
    }
  }
  const landscaping=new Mesh('drive.home.shoreline',scene);
  const details=new VertexData();
  Object.assign(details,planting);details.applyToMesh(landscaping);
  landscaping.material=bank;landscaping.parent=root;landscaping.isPickable=false;
  landscaping.receiveShadows=true;landscaping.metadata={neighborhood:true,castShadow:false};
  landscaping.freezeWorldMatrix();meshes.push(landscaping);
  plants.push(...frontage);
  for(const tree of frontage)if(tree.kind!=='hedge')obstacles.push({id:'garden.'+tree.seed,x:tree.x,z:tree.z,radius:.34});
  // Sparse mature shade/palms reinforce the road edges while preserving the broad lake views.
  for(const [i,site]of NEIGHBORHOOD_CONTEXT.lots.entries())if(i%6===0){
    const x=site.x+Math.cos(site.yaw)*10.5-Math.sin(site.yaw)*7,z=site.z-Math.sin(site.yaw)*10.5-Math.cos(site.yaw)*7;
    const near=nearestRoutePoint(x,z);
    if(near.distance>9&&!neighborhoodWaterContains(x,z,4)&&!neighborhoodContextRoadContains(x,z,2))plants.push({kind:i%12?'canopy':'palm',x,z,height:i%12?9:7.5,seed:site.seed+9000});
  }
  for(const [key,b]of batches){
    const mesh=new Mesh(`drive.home.context.${key}`,scene),data=new VertexData();data.positions=b.positions;data.normals=b.normals;data.uvs=b.uvs;data.indices=b.indices;data.applyToMesh(mesh);
    mesh.material=b.material;mesh.parent=root;mesh.isPickable=false;mesh.receiveShadows=true;mesh.metadata={neighborhood:true,castShadow:false};mesh.addLODLevel(410,null);mesh.freezeWorldMatrix();meshes.push(mesh);
  }
  const triangles=meshes.reduce((count,mesh)=>count+mesh.getTotalIndices()/3,0);
  return{root,plants,obstacles,parkedCars,breeze,
    metrics(){return{sourceRoads:NEIGHBORHOOD_CONTEXT.roads.length,lakes:NEIGHBORHOOD_CONTEXT.waters.length,contextCourts:NEIGHBORHOOD_CONTEXT.courts.length,estimatedLots:NEIGHBORHOOD_CONTEXT.lots.length,lotGroups:lotGroups.size,roadMetres,staticMeshes:meshes.length,staticTriangles:triangles,waterSourceIds:NEIGHBORHOOD_CONTEXT.waters.map(lake=>lake.id),estimatedBuildings:true};},
    dispose(){root.dispose();water.dispose(false,false);wave.dispose();bank.dispose(false,false);},
  };
}
