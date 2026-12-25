import type { Engine } from '@babylonjs/core/Engines/engine';
import { Scene } from '@babylonjs/core/scene';
import { FreeCamera } from '@babylonjs/core/Cameras/freeCamera';
import { Viewport } from '@babylonjs/core/Maths/math.viewport';
import { Color3, Color4, Vector3, Matrix } from '@babylonjs/core/Maths/math';
import { DirectionalLight } from '@babylonjs/core/Lights/directionalLight';
import { HemisphericLight } from '@babylonjs/core/Lights/hemisphericLight';
import { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import { createHomePlan, type Part } from './model';
import type { Level, Point } from './blueprint';
import { goal } from './blueprint';

// Batch the built-in primitives into one vertex-coloured static mesh per floor.
// Using the same local feet and yaw in both engines keeps the doors aligned.
function bake(scene:Scene,parts:Part[]) {
  const shapes = {
    box:VertexData.CreateBox({size:1}),
    ball:VertexData.CreateSphere({diameter:1,segments:6}),
    cylinder:VertexData.CreateCylinder({diameter:1,height:1,tessellation:20}),
  };
  const positions:number[]=[], normals:number[]=[], colors:number[]=[], indices:number[]=[];
  for (const p of parts) {
    const shape=shapes[p.kind], off=positions.length/3;
    const c=Color3.FromHexString(p.color);
    const rot=Math.PI*p.yaw/180, co=Math.cos(rot),si=Math.sin(rot);
    for(let i=0;i<shape.positions!.length;i+=3) {
      const v=shape.positions!,n=shape.normals!;
      const x=v[i]*p.w,z=v[i+2]*p.l;
      positions.push(p.x+x*co+z*si,p.y+v[i+1]*p.h,-p.d+z*co-x*si);
      const nx=n[i]/p.w, ny=n[i+1]/p.h, nz=n[i+2]/p.l;
      const len=Math.hypot(nx,ny,nz)||1;
      normals.push((nx*co+nz*si)/len,ny/len,(nz*co-nx*si)/len);
      // Soft contact at skirtings and around the base of the cabinetry.
      const shade=p.h>.25 && v[i+1]<-.36 ? .8 : 1;
      colors.push(c.r*shade,c.g*shade,c.b*shade,1);
    }
    for(const i of shape.indices!)indices.push(i+off);
  }
  const shape=new VertexData();
  Object.assign(shape,{positions,normals,colors,indices});
  const mesh=new Mesh('Furnished level',scene);
  shape.applyToMesh(mesh);
  const mat=new StandardMaterial('Limestone and oak',scene);
  mat.specularColor=Color3.Black();
  mesh.material=mat;mesh.receiveShadows=true;mesh.freezeWorldMatrix();
  return mesh;
}

export function createDollhouse(engine:Engine) {
  const scene=new Scene(engine);
  scene.clearColor=new Color4(.043,.089,.145,1);
  const camera=new FreeCamera('Home section',new Vector3(0,80,-45),scene);
  camera.mode=FreeCamera.ORTHOGRAPHIC_CAMERA;
  camera.minZ=.1;camera.maxZ=260;
  const sky=new HemisphericLight('Sky fill',new Vector3(.2,1,-.4),scene);
  sky.groundColor=Color3.FromHexString('#999bb2');sky.intensity=.73;
  const sun=new DirectionalLight('Afternoon',new Vector3(.55,-1,-.32).normalize(),scene);
  sun.position.set(-27,84,-4);sun.diffuse=Color3.FromHexString('#fff0da');sun.intensity=.54;
  const shadows=new ShadowGenerator(engine.getCaps().maxTextureSize>=2048?2048:1024,sun);
  shadows.bias=.0005;shadows.normalBias=.023;shadows.setDarkness(.06);
  if(engine.webGLVersion>1)shadows.usePercentageCloserFiltering=true;
  else shadows.usePoissonSampling=true;
  const atlas=shadows.getShadowMap()!;
  atlas.refreshRate=0;
  const levels=createHomePlan().floors.map(f=>bake(scene,f.parts));
  const pad=MeshBuilder.CreateGround('Drafting table',{width:220,height:220},scene);
  const background=new StandardMaterial('Slate',scene);
  background.diffuseColor=Color3.FromHexString('#0d2130');background.specularColor=Color3.Black();
  pad.material=background;pad.position.set(16,-1.12,-28);pad.receiveShadows=true;
  const lines:Vector3[][]=[];
  for(let x=-80;x<130;x+=4){
    lines.push([new Vector3(x,-1.11,80),new Vector3(x,-1.11,-140)],
      [new Vector3(-80,-1.11,-x),new Vector3(130,-1.11,-x)]);
  }
  const grid=MeshBuilder.CreateLineSystem('Four foot grid',{lines},scene);
  grid.color=Color3.FromHexString('#1b4054');grid.alpha=.42;

  const actor=new TransformNode('Pilot',scene), legs:Mesh[]=[];
  const make=(name:string,color:string,x:number,y:number,z:number,w:number,h:number,l:number)=>{
    const m=MeshBuilder.CreateSphere(name,{diameterX:w,diameterY:h,diameterZ:l,segments:10},scene);
    const mat=new StandardMaterial(name,scene);
    mat.diffuseColor=Color3.FromHexString(color);mat.specularColor.setAll(.16);
    m.material=mat;m.position.set(x,y,z);m.parent=actor;
    return m;
  };
  const dark='#29253c', shell='#de477d';
  for(const side of [-1,1]){
    legs.push(make('Boot',dark,side*.32,.59,.07,.56,1.28,.77));
    make('Shoulder',shell,side*.68,1.92,.04,.48,1.19,.66);
  }
  make('Suit',dark,0,1.7,0,1.24,1.54,.88);
  make('Collar','#f4ca8e',0,2.25,0,1.37,.34,1);
  make('Helmet',shell,0,2.99,0,1.54,1.45,1.56);
  make('Visor',dark,0,3,.55,1.41,.81,.69);
  make('Signal','#abfaff',0,3.09,.85,.88,.14,.18);
  const carry=make('Assembly','#ffd359',0,2,.75,.91,.92,.89);
  const halo=(name:string,d:number,color:string)=>{
    const m=MeshBuilder.CreateTorus(name,{diameter:d,thickness:.14,tessellation:52},scene);
    const mat=new StandardMaterial(name,scene);
    mat.disableLighting=true;mat.emissiveColor=Color3.FromHexString(color);
    m.material=mat;return m;
  };
  const ring=halo('Family',2.83,'#14ede1'), beacon=halo('Builder Core',4,'#ffc54f');
  beacon.position.set(goal[0],.32,-goal[1]);
  const marker=halo('Arrive',1.8,'#fc9b44');
  const path=Array.from({length:40},()=> {
    const m=MeshBuilder.CreateSphere('Route',{diameter:.25,segments:3},scene);
    m.material=ring.material;return m;
  });
  let last:Level|undefined,time=0,angle=0;
  function frame(level:Level,point:Point,following:boolean,moving:boolean,still:boolean,mission:boolean,waypoints:Point[],dt:number,heading:number) {
    if(level!==last) {
      levels.forEach((m,i)=>m.setEnabled(level===i));
      atlas.renderList=[levels[level]];
      atlas.resetRefreshCounter();last=level;
    }
    if(!still)time+=dt;
    const [x,d]=point, aspect=engine.getAspectRatio(camera);
    const landscape=aspect>1.21;
    const focusX=following?x:level?14:18.1, focusD=following?d:level?25.1:29.3;
    const center=new Vector3(focusX,.64,-focusD);
    const width=level?35:44, height=level?49:57;
    const span=following?Math.max(25,22/aspect):Math.max(height/(landscape?.96:.72),width/(aspect*.94));
    const shift=landscape && !following ? span*aspect*.057:0;
    const lift=landscape ? 0:span*.018;
    camera.orthoTop=span*.5+lift;camera.orthoBottom=-span*.5+lift;
    camera.orthoLeft=-span*aspect*.5-shift;camera.orthoRight=span*aspect*.5-shift;
    camera.position.copyFrom(center).addInPlaceFromFloats(following?13:7,84,following?-75:-50);
    camera.setTarget(center);
    const stair=(x>=14&&x<=17&&d>34&&d<40.5)?(level?40.5-d:d-34)*.28:0;
    actor.position.set(x,stair,-d);
    actor.rotation.y=heading;carry.setEnabled(mission);
    actor.scaling.setAll(following?1:1.1);
    if(!still&&moving)angle+=dt*14;
    legs.forEach((leg,i)=>leg.position.z=.07+(moving&&!still?Math.sin(angle+i*Math.PI)*.38:0));
    ring.position.set(x,stair+.23,-d);
    ring.scaling.setAll(1+Math.sin(time*3)*.045);
    beacon.setEnabled(mission&&!level);beacon.scaling.setAll(1+Math.sin(time*4)*.11);
    marker.setEnabled(!!waypoints.length);
    let used=0, prev=point;
    for(const p of waypoints){
      const dist=Math.hypot(p[0]-prev[0],p[1]-prev[1]);
      for(let a=.68;a<dist&&used<path.length;a+=1.04) {
        const m=path[used++];m.setEnabled(true);
        m.position.set(prev[0]+(p[0]-prev[0])*a/dist,.32,-prev[1]-(p[1]-prev[1])*a/dist);
      }
      prev=p;
    }
    marker.position.set(prev[0],.34,-prev[1]);
    for(;used<path.length;used++)path[used].setEnabled(false);
    scene.render();
  }
  function project(p:Point,width:number,height:number,y=0) {
    return Vector3.Project(new Vector3(p[0],y,-p[1]),Matrix.IdentityReadOnly,scene.getTransformMatrix(),new Viewport(0,0,width,height));
  }
  // Invert the orthographic ground plane in CSS pixels, including high-DPI scaling.
  function unproject(x:number,y:number,w:number,h:number):Point {
    const o=project([0,0],w,h),a=project([1,0],w,h).subtract(o),b=project([0,1],w,h).subtract(o);
    const det=a.x*b.y-a.y*b.x;
    return [((x-o.x)*b.y-(y-o.y)*b.x)/det,((y-o.y)*a.x-(x-o.x)*a.y)/det];
  }
  return {frame,project,unproject,dispose:()=>scene.dispose()};
}
