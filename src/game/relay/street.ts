import { Color3 } from '@babylonjs/core/Maths/math.color';
import { FresnelParameters } from '@babylonjs/core/Materials/fresnelParameters';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Texture } from '@babylonjs/core/Materials/Textures/texture';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import '@babylonjs/core/Meshes/instancedMesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode';
import type { Scene } from '@babylonjs/core/scene';

type Point = [number, number, number];
type Ring = [number, number, number, number, number]; // y, x radius, z radius, center x, center z
const TAU = Math.PI * 2;
const wrap = (n: number, span: number) => ((n % span) + span) % span;
function random(seed: number) {
  let state = seed >>> 0;
  return () => { state = (Math.imul(state, 1664525) + 1013904223) >>> 0; return state / 4294967296; };
}
const rgb = (color: number): Point => [(color >> 16) / 255, ((color >> 8) & 255) / 255, (color & 255) / 255];

// One indexed buffer per finish. Repeated rails, drain slots and palm leaves share draw calls.
class Geometry {
  private positions: number[] = [];
  private colors: number[] = [];
  private indices: number[] = [];
  private vertex(p: Point, color: Point, shade = 1) {
    const index = this.positions.length / 3;
    this.positions.push(...p); this.colors.push(color[0] * shade, color[1] * shade, color[2] * shade, 1);
    return index;
  }
  face(points: Point[], color: number) {
    const tint = rgb(color), start = this.positions.length / 3;
    points.forEach(p => this.vertex(p, tint));
    for (let i = 1; i < points.length - 1; i++) this.indices.push(start, start + i + 1, start + i);
  }
  box(x: number, y: number, z: number, w: number, h: number, d: number, color: number) {
    const l = x - w / 2, r = x + w / 2, b = y - h / 2, t = y + h / 2, f = z + d / 2, k = z - d / 2;
    this.face([[l,t,k],[l,t,f],[r,t,f],[r,t,k]], color);
    this.face([[l,b,k],[r,b,k],[r,b,f],[l,b,f]], color);
    this.face([[l,b,k],[l,b,f],[l,t,f],[l,t,k]], color);
    this.face([[r,b,f],[r,b,k],[r,t,k],[r,t,f]], color);
    this.face([[l,b,f],[r,b,f],[r,t,f],[l,t,f]], color);
    this.face([[r,b,k],[l,b,k],[l,t,k],[r,t,k]], color);
  }
  loft(rings: Ring[], n: number, color: number, squareness = 1) {
    const tint = rgb(color), start = this.positions.length / 3;
    for (let j = 0; j < rings.length; j++) {
      const [y, rx, rz, x, z] = rings[j];
      for (let k = 0; k < n; k++) {
        const a = k * TAU / n, c = Math.cos(a), s = Math.sin(a);
        this.vertex([x + rx * Math.sign(c) * Math.pow(Math.abs(c), squareness), y, z + rz * Math.sign(s) * Math.pow(Math.abs(s), squareness)], tint, .95 + .05 * (j / (rings.length - 1)));
      }
    }
    for (let j = 0; j < rings.length - 1; j++) for (let k = 0; k < n; k++) {
      const a = start + j * n + k, b = start + j * n + (k + 1) % n;
      this.indices.push(a, b + n, a + n, a, b, b + n);
    }
    for (let k = 1; k < n - 1; k++) {
      this.indices.push(start, start + k + 1, start + k);
      const top = start + (rings.length - 1) * n;
      this.indices.push(top, top + k, top + k + 1);
    }
  }
  finish(name: string, scene: Scene, material: StandardMaterial, casts = true) {
    const mesh = new Mesh(`relay.street.${name}`, scene), data = new VertexData(), normals: number[] = [];
    data.positions = this.positions; data.indices = this.indices; data.colors = this.colors;
    VertexData.ComputeNormals(this.positions, this.indices, normals); data.normals = normals; data.applyToMesh(mesh);
    mesh.material = material; mesh.receiveShadows = true; mesh.isPickable = false; mesh.metadata = { caster: casts };
    return mesh;
  }
}

const lampSites = [-9, 12, 36, 60, 88, 114];
const treeSites = [-17, 5, 29, 55, 80, 102];
const bollardSites = [-3, 1, 8, 16, 23, 33, 44, 48, 58, 65, 70, 84, 91];
export const STREET_PROPS: readonly {x: number; z: number; radius: number}[] = [-1, 1].flatMap(side => [
  ...lampSites.map(z => ({ x: side * 8.68, z: z + (side > 0 ? 3 : 0), radius: .23 })),
  ...treeSites.map(z => ({ x: side * 12.05, z: z + (side > 0 ? 5 : 0), radius: .47 })),
  ...bollardSites.map(z => ({ x: side * 8.34, z, radius: .15 })),
]);

function paintSurface(scene: Scene, pavement: boolean) {
  const width = 512, height = pavement ? 512 : 1024, name = pavement ? 'stone' : 'asphalt';
  const tex = new DynamicTexture(`relay.${name}.albedo`, {width, height}, scene, true, Texture.TRILINEAR_SAMPLINGMODE);
  const spec = new DynamicTexture(`relay.${name}.wetness`, {width, height}, scene, true, Texture.TRILINEAR_SAMPLINGMODE);
  const ctx = tex.getContext() as unknown as CanvasRenderingContext2D, sc = spec.getContext() as unknown as CanvasRenderingContext2D;
  const pixels = ctx.createImageData(width, height), gloss = sc.createImageData(width, height);
  const rng = random(90210), grain = Array.from({length: 32 * 64}, rng);
  function noise(x: number, y: number, w: number, h: number) {
    const u = x * w / width, v = y * h / height, i = Math.floor(u), j = Math.floor(v);
    const a = u-i, b = v-j, g = (dx: number, dy: number) => grain[((j+dy)%h)*32 + ((i+dx)%w)];
    return (g(0,0)*(1-a)+g(1,0)*a)*(1-b) + (g(0,1)*(1-a)+g(1,1)*a)*b;
  }
  for (let y = 0; y < height; y++) for (let x = 0; x < width; x++) {
    const i = 4 * (y * width + x), sand = rng(), macro = noise(x,y,8,16), fine = noise(x,y,32,32);
    const gutter = Math.pow(Math.abs(2*x/width-1), 5), damp = Math.max(0, Math.min(1,(macro-.6)*3.4 + gutter*.85));
    const tire = Math.pow(Math.max(0, Math.cos((x/width+.015)*TAU*8)), 3);
    let value: number, wet: number;
    if (pavement) {
      const row = Math.floor(y/32), col = Math.floor((x + (row % 2)*32)/64);
      const vx = (x + (row % 2)*32) % 64, vy = y%32;
      const seam = Math.min(vx,64-vx,vy,32-vy);
      value = 155 + (macro-.5)*17 + (fine-.5)*10 + (sand-.5)*14 + Math.sin(row*18.1+col*5.71)*4;
      if (seam < 1) value -= 29; else if (seam < 2) value += 7;
      pixels.data[i]=value+8; pixels.data[i+1]=value+5; pixels.data[i+2]=value-1; wet=20+macro*30;
    } else {
      value = 82 + (macro-.5)*20 + (fine-.5)*15 + (sand-.5)*24 - damp*18 - tire*4 + (sand>.983?20:0);
      pixels.data[i]=value-4; pixels.data[i+1]=value; pixels.data[i+2]=value+3+5*damp; wet=15+74*damp+5*fine;
    }
    pixels.data[i+3]=255; gloss.data[i]=wet; gloss.data[i+1]=wet; gloss.data[i+2]=wet; gloss.data[i+3]=pavement?255:125+wet;
  }
  ctx.putImageData(pixels,0,0); sc.putImageData(gloss,0,0);
  if (!pavement) {
    // Worn thermoplastic paint shares the surface UVs, so it cannot float or flicker at speed.
    for (const sx of [14, width-17]) { ctx.fillStyle='#a8a394'; ctx.fillRect(sx,0,3,height); }
    ctx.fillStyle='#ada375'; ctx.fillRect(width/2-3,0,2,height); ctx.fillRect(width/2+2,0,2,height);
    ctx.fillStyle='#c5c4b8';
    for (const sx of [width*.254, width*.746]) for (let y=20; y<height; y+=256) ctx.fillRect(sx,y,3,84);
    for (let i=0; i<18; i++) ctx.fillRect(25+26*i,699,13,65);
    ctx.fillStyle='#bdb9a8'; ctx.fillRect(21,669,202,5); ctx.fillRect(287,786,204,5);
    for (const [sx, sy, dir] of [[380,588,1],[130,868,-1]]) {
      ctx.save(); ctx.translate(sx,sy); ctx.scale(1,dir); ctx.fillStyle='#a6a494'; ctx.beginPath();
      ctx.moveTo(0,-23); ctx.lineTo(12,0); ctx.lineTo(4,-4); ctx.lineTo(4,23); ctx.lineTo(-4,23); ctx.lineTo(-4,-4); ctx.lineTo(-12,0); ctx.closePath(); ctx.fill(); ctx.restore();
    }
    // Short branching tar repairs and broken edges interrupt the tiled aggregate at human scale.
    for (let i=0; i<23; i++) {
      let x = rng()*width, y = rng()*height;
      ctx.beginPath(); ctx.moveTo(x,y); for (let j=0; j<6; j++) { x += (rng()-.45)*17; y += rng()*9; ctx.lineTo(x,y); }
      ctx.lineWidth=.5+rng(); ctx.strokeStyle='rgba(31,37,40,.53)'; ctx.stroke();
    }
    ctx.fillStyle='rgba(64,67,65,.61)';
    for (let i=0; i<21000; i++) ctx.fillRect(rng()*width,rng()*height,.8+rng()*1.3,.6+rng()*2);
  }
  for (const map of [tex,spec]) { map.update(); map.wrapU = map.wrapV = Texture.WRAP_ADDRESSMODE; map.anisotropicFilteringLevel=8; }
  const mat = new StandardMaterial(`relay.${name}`,scene); mat.diffuseTexture=tex; mat.specularTexture=spec;
  mat.specularColor = pavement ? new Color3(.25,.25,.22) : new Color3(.58,.66,.75); mat.specularPower=pavement?30:64;
  // The skyline probe appears in rainy wheel ruts at grazing angles; dry aggregate stays matte.
  if (!pavement && scene.environmentTexture) {
    mat.reflectionTexture=scene.environmentTexture; mat.roughness=3.4; mat.useGlossinessFromSpecularMapAlpha=true;
    mat.useReflectionFresnelFromSpecular=true; mat.reflectionFresnelParameters=new FresnelParameters({
      leftColor:new Color3(.08,.09,.1),rightColor:new Color3(.003,.004,.005),power:.55,
    });
  }
  return mat;
}

function addStreetSurface(scene: Scene, metal: Geometry, masonry: Geometry) {
  const extent=384, center=28, road=paintSurface(scene,false), pavement=paintSurface(scene,true);
  function surface(x: number, w: number, y: number, mat: StandardMaterial, repeat: number) {
    const mesh=MeshBuilder.CreateGround(`relay.street.${mat.name}.${x}`,{width:w,height:extent},scene);
    mesh.position.set(x,y,center); mesh.material=mat; mesh.isPickable=false; mesh.receiveShadows=true;
    for (const map of [mat.diffuseTexture,mat.specularTexture]) if (map instanceof Texture) map.vScale=repeat;
  }
  surface(0,16,-.007,road,12);
  for (const sign of [-1,1]) {
    surface(sign*11.2,6.4,.087,pavement,48);
    masonry.box(sign*8.06,.035,center,.15,.14,extent,0xb9b8a8);
    for (let z=-48; z<146; z+=1.6) masonry.box(sign*8.059,.107,z,.14,.009,.018,0x84857c);
    for (let z=-24; z<=130; z+=14) {
      metal.box(sign*7.73,-.002,z,.35,.023,.67,0x354346);
      for (let i=0;i<7;i++) metal.box(sign*7.73,.013,z-.25+i*.084,.30,.011,.033,0x747c79);
    }
  }
  for (const z of [-3.3,27,59,91]) {
    const x = z<10 ? -2.1 : 2.2;
    metal.loft([[.006,.48,.48,x,z],[.012,.48,.48,x,z]],28,0x4b5457);
    metal.loft([[.014,.435,.435,x,z],[.019,.435,.435,x,z]],28,0x687172);
    for(let i=-4;i<=4;i++) { const w=2*Math.sqrt(.38*.38-(i*.078)**2); metal.box(x,.022,z+i*.078,w,.008,.021,0x4b5353); }
  }
}

function beam(g: Geometry, a: Point, b: Point, radius: number, color: number, sides=7) {
  const dx=b[0]-a[0], dy=b[1]-a[1], dz=b[2]-a[2], length=Math.hypot(dx,dy,dz);
  const hx=dx/length, hy=dy/length, hz=dz/length;
  const flat=Math.hypot(hx,hz), u: Point=flat>.001?[hz/flat,0,-hx/flat]:[1,0,0];
  const v: Point=[hy*u[2]-hz*u[1],hz*u[0]-hx*u[2],hx*u[1]-hy*u[0]];
  const ring = (p: Point,k: number): Point => {
    const c=Math.cos(TAU*k/sides)*radius, s=Math.sin(TAU*k/sides)*radius;
    return [p[0]+u[0]*c+v[0]*s,p[1]+u[1]*c+v[1]*s,p[2]+u[2]*c+v[2]*s];
  };
  for(let k=0;k<sides;k++) g.face([ring(a,k),ring(a,k+1),ring(b,k+1),ring(b,k)],color);
}

function addPalm(x: number,z: number,seed: number, masonry: Geometry,wood: Geometry,leaf: Geometry) {
  const rng=random(seed), h=6.4+2*rng(), lean=(rng()-.5)*1.23, drift=(rng()-.5)*.78;
  masonry.box(x,.092,z,1.32,.036,1.32,0x80857a); masonry.box(x,.117,z,1.25,.03,1.25,0x474b42);
  const rings: Ring[]=[];
  for(let i=0;i<=8;i++) { const t=i/8,r=.245-.075*Math.sin(t*Math.PI)-.07*t; rings.push([.12+t*h,r,r,x+lean*t*t,z+drift*t*t]); }
  wood.loft(rings,9,0x93816b);
  for(let i=0;i<32;i++) {
    const t=(i+.45)/33, r=.25-.074*Math.sin(t*Math.PI)-.067*t, px=x+lean*t*t,pz=z+drift*t*t, y=.12+t*h;
    wood.loft([[y,r,r,px,pz],[y+.032,r+.009,r+.008,px,pz],[y+.082,r,r,px,pz]],9,i%3?0x918573:0x9b8e7b);
  }
  const cx=x+lean, cz=z+drift;
  wood.loft([[h-.45,.19,.19,cx,cz],[h+.07,.26,.23,cx,cz],[h+.65,.13,.13,cx,cz]],10,0x717b42);
  for(let j=0;j<19;j++) {
    const a=j*2.39996+.24*rng(),dx=Math.cos(a),dz=Math.sin(a), high=j>12;
    const length=(high?1.72:2.55)+rng()*.76, arch=high?1.28:.58, drop=high?.11:1.05+rng()*.65;
    const axis=(t:number):Point=>[cx+dx*t*length,h+.37+Math.sin(t*Math.PI*.93)*arch-drop*t*t,cz+dz*t*length];
    let last=axis(0);
    for(let k=1;k<=5;k++){const next=axis(k/5);beam(leaf,last,next,.037*(1-(k-1)/6),0x74834d,4);last=next;}
    const palette=[0x4d713c,0x597d42,0x738e4f,0x5d8146,0x456c45,0x668448];
    for(let k=1;k<=16;k++) for(const side of [-1,1]) {
      const t=(k+side*.11)/17, p=axis(t), w=(.14+.70*Math.sin(Math.PI*t)**.7)*(high?.75:1), tip=axis(Math.min(1,t+.075));
      const end:Point=[tip[0]-dz*side*w,tip[1]-w*(.55+.5*t),tip[2]+dx*side*w];
      const base=axis(Math.min(1,t+.059)), col=palette[(k+j)%palette.length];
      const rib:Point=[(p[0]+end[0])/2+.025*dx,(p[1]+end[1])/2+.06,(p[2]+end[2])/2+.025*dz];
      leaf.face([p,rib,end],col); leaf.face([p,base,rib],col); leaf.face([end,rib,base],palette[(k+j+1)%palette.length]);
    }
  }
}

function addFixtures(scene: Scene, standard: StandardMaterial, metallic: StandardMaterial, lamp: StandardMaterial) {
  const masonry=new Geometry(), hardware=new Geometry(), wood=new Geometry(), foliage=new Geometry(), light=new Geometry();
  const floorDetail=new Geometry(); addStreetSurface(scene,floorDetail,masonry);
  floorDetail.finish('road-ironwork',scene,metallic,false).freezeWorldMatrix();
  for(const side of [-1,1]) {
    for(const site of lampSites) {
      const x=side*8.68, z=site+(side>0?3:0);
      hardware.loft([[.1,.26,.26,x,z],[.18,.26,.26,x,z],[.24,.16,.16,x,z],[.78,.14,.13,x,z],[6.2,.081,.084,x,z],[6.72,.064,.067,x-side*.12,z]],8,0x596564);
      beam(hardware,[x-side*.12,6.72,z],[x-side*.63,7.06,z],.069,0x75807e);
      beam(hardware,[x-side*.63,7.06,z],[x-side*1.75,7.19,z],.061,0x747e78);
      hardware.box(x-side*1.85,7.16,z,.86,.105,.25,0x525e61);
      light.box(x-side*1.87,7.097,z,.65,.026,.147,0xffdc96);
      hardware.box(x,.9,z-.142,.13,.37,.029,0x929c95);
      light.box(x,1.08,z-.159,.11,.025,.018,0x7bdeb1);
    }
    treeSites.forEach((site,index)=>addPalm(side*12.05,site+(side>0?5:0),311+index*39+side*201,masonry,wood,foliage));
    for(const z of bollardSites) {
      const x=8.34*side;
      hardware.loft([[.095,.13,.13,x,z],[.15,.13,.13,x,z],[.20,.097,.097,x,z],[.79,.087,.087,x,z],[.84,.068,.068,x,z]],9,0x49575a);
      light.loft([[.68,.093,.093,x,z],[.708,.093,.093,x,z]],9,0xd8dbc5);
    }
  }
  const leafMaterial=new StandardMaterial('relay.palm.blades',scene); leafMaterial.backFaceCulling=false; leafMaterial.twoSidedLighting=true;
  leafMaterial.specularColor=new Color3(.095,.12,.075); leafMaterial.specularPower=24;
  masonry.finish('curbs-and-tree-beds',scene,standard,false).freezeWorldMatrix(); hardware.finish('lamps-and-bollards',scene,metallic).freezeWorldMatrix();
  light.finish('fixture-lenses',scene,lamp,false).freezeWorldMatrix(); wood.finish('palm-trunks',scene,standard).freezeWorldMatrix();
  foliage.finish('palm-canopies',scene,leafMaterial).freezeWorldMatrix();
}

function makeShuttle(scene:Scene, bodyMaterial:StandardMaterial, glass:StandardMaterial, lamps:StandardMaterial) {
  const root=new TransformNode('relay.street.aeroliner',scene), body=new Geometry(), glazing=new Geometry(), lights=new Geometry();
  for(const center of [-4.24,4.24]) {
    const rings:Ring[]=[[-.88,.97,3.42,0,center],[-.61,1.25,3.83,0,center],[-.25,1.27,3.99,0,center],[.67,1.19,3.69,0,center],[.89,1.02,3.32,0,center]];
    body.loft(rings,20,0xd0c9ac,.46);
    glazing.loft([[-.09,1.289,3.89,0,center],[.47,1.262,3.79,0,center],[.62,1.204,3.68,0,center]],20,0x26434c,.45);
    body.loft([[-.59,1.259,3.83,0,center],[-.43,1.283,3.96,0,center]],20,0xc17440,.43);
    for(const side of [-1,1]) {
      for(let k=-3;k<=3;k++) body.box(side*1.275,.23,center+k*.85,.065,.72,.095,0x889392);
      lights.box(side*1.278,-.34,center,.035,.035,6.15,0xcde6db);
      body.box(side*.86,-.83,center,.28,.22,5.45,0x414f51);
    }
    body.box(0,.88,center,1.15,.16,4.15,0x909997);
    for(let i=0;i<8;i++) body.box(0,.979,center-1.5+i*.4,1.03,.053,.09,0x596a69);
  }
  for(let k=0;k<5;k++) body.box(0,0,-.43+k*.216,1.95,1.45,.17,0x526264);
  for(const dir of [-1,1]) {
    lights.box(0,-.24,dir*8.19,1.48,.086,.092,dir<0?0xfd9c75:0xffe5a8);
  }
  for(const [g,m,name] of [[body,bodyMaterial,'aeroliner-shell'],[glazing,glass,'aeroliner-windows'],[lights,lamps,'aeroliner-lights']] as const) g.finish(name,scene,m).parent=root;
  root.position.set(0,13.02,19); root.rotation.y=Math.PI*.5; return root;
}
export const shuttleX = (seconds:number) => 56*Math.sin(seconds*.165-.30);

function makeSkimmer(scene:Scene,index:number,standard:StandardMaterial,glass:StandardMaterial,lamps:StandardMaterial) {
  const root=new TransformNode(`relay.street.aircab-${index}`,scene), body=new Geometry(), windows=new Geometry(), bulbs=new Geometry();
  const paint=[0x8fa9a4,0xbf815a,0xc6bcaa,0x677b86][index];
  body.loft([[-.38,.59,1.65,0,0],[-.20,.89,2.05,0,.03],[.08,.96,2.12,0,0],[.23,.82,1.94,0,0]],16,paint,.64);
  windows.loft([[.20,.71,1.23,0,-.15],[.56,.59,.89,0,-.23],[.62,.45,.64,0,-.29]],14,0x2e4955,.74);
  body.loft([[.57,.53,.71,0,-.26],[.64,.40,.57,0,-.28]],14,paint,.72);
  for(const side of [-1,1]) {
    body.loft([[-.36,.15,.65,side*.84,-.77],[-.11,.22,.82,side*.84,-.77],[.11,.13,.63,side*.84,-.77]],10,0x485859,.74);
    bulbs.box(side*.63,.025,1.88,.29,.064,.10,0xffebba); bulbs.box(side*.75,-.03,-1.78,.27,.066,.10,0xff8264);
    bulbs.box(side*.864,-.246,-.7,.059,.054,.87,0x82d1cf);
  }
  for(const [g,m,n] of [[body,standard,'hull'],[windows,glass,'canopy'],[bulbs,lamps,'navigation']] as const) g.finish(`aircab-${index}-${n}`,scene,m).parent=root;
  return root;
}

type Limb = ReturnType<Mesh['createInstance']>;
function pedestrianKit(scene: Scene, material: StandardMaterial, index:number) {
  const coats=[0x607b78,0xbb9373,0x747c90,0xa57b6f], skins=[0xb18b70,0xc6a189,0x93715f,0xc19b82];
  const pants=[0x3c4851,0x565754,0x535a64,0x414e50], coat=coats[index], skin=skins[index];
  const body=new Geometry(), upperLeg=new Geometry(), lowerLeg=new Geometry(), arm=new Geometry();
  body.loft([[.82,.123,.091,0,0],[.91,.155,.105,0,0],[1.06,.143,.098,0,0],[1.29,.195,.127,0,.012],[1.37,.193,.105,0,0],[1.405,.085,.076,0,0]],10,coat);
  body.loft([[1.35,.062,.066,0,.009],[1.46,.065,.075,0,.012]],10,skin);
  body.loft([[1.423,.048,.059,0,.044],[1.458,.084,.087,0,.028],[1.535,.105,.104,0,.017],[1.628,.10,.100,0,.006],[1.681,.074,.072,0,-.002]],12,skin);
  body.loft([[1.563,.099,.094,0,-.021],[1.634,.106,.106,0,-.013],[1.687,.089,.095,0,-.016],[1.707,.041,.061,0,-.014]],12,index%2?0x574b45:0x3d3734);
  // Structured shoulder yoke and collar read in profile even at cross-street distance.
  body.loft([[1.342,.181,.107,0,-.006],[1.374,.16,.097,0,-.007],[1.409,.075,.081,0,-.003]],10,0x58666a);
  if (index%2===0) {
    body.loft([[.99,.098,.048,0,-.102],[1.07,.118,.072,0,-.141],[1.27,.112,.068,0,-.139],[1.32,.074,.047,0,-.118]],10,0x565c53);
    body.box(.089,1.225,.107,.037,.158,.015,0x4a5352);
  }
  upperLeg.loft([[-.43,.06,.063,0,.008],[-.35,.066,.077,0,.012],[-.12,.084,.093,0,0],[.012,.082,.09,0,0]],10,pants[index]);
  lowerLeg.loft([[-.38,.045,.047,0,0],[-.20,.051,.066,0,-.018],[-.08,.062,.074,0,-.008],[.012,.063,.063,0,.009]],10,pants[index]);
  lowerLeg.loft([[-.438,.062,.143,0,.061],[-.409,.068,.145,0,.062],[-.37,.056,.124,0,.053],[-.344,.045,.055,0,-.004]],10,0x393d3e,.72);
  arm.loft([[-.30,.044,.048,0,.006],[-.18,.054,.056,0,.002],[-.058,.061,.062,0,0],[.011,.058,.061,0,0]],10,coat);
  arm.loft([[-.505,.034,.033,0,.104],[-.44,.042,.041,0,.098],[-.30,.044,.05,0,.015]],9,index%2?skin:coat);
  arm.loft([[-.569,.026,.031,0,.12],[-.513,.04,.043,0,.118],[-.476,.027,.03,0,.10]],8,skin);
  return [body,upperLeg,lowerLeg,arm].map((part,i)=>{
    const mesh=part.finish(`walker-pattern-${index}-${i}`,scene,material,false); mesh.isVisible=false; return mesh;
  });
}
function addWalkers(scene: Scene, material: StandardMaterial) {
  const kits=Array.from({length:4},(_,i)=>pedestrianKit(scene,material,i));
  const spawn=(mesh:Mesh,name:string,parent:TransformNode)=>{
    const instance=mesh.createInstance(`relay.street.${name}`); instance.parent=parent; instance.isPickable=false; instance.receiveShadows=true;
    instance.metadata={caster:false}; return instance;
  };
  const pedestrians=Array.from({length:14},(_,i)=>{
    const root=new TransformNode(`relay.street.walker-${i}`,scene), [torso, thigh, shin, sleeve]=kits[i%4];
    const body=spawn(torso,'coat',root), legs:Limb[]=[], arms:Limb[]=[];
    for(const sign of [-1,1]) {
      const hip=spawn(thigh,'trousers',root); hip.position.set(sign*.087,.89,0); legs.push(hip);
      const knee=spawn(shin,'boot',hip); knee.position.set(0,-.425,.008); legs.push(knee);
      const shoulder=spawn(sleeve,'sleeve',root); shoulder.position.set(sign*.184,1.338,.002); shoulder.rotation.z=sign*.055; arms.push(shoulder);
    }
    const s=.94+((i*7)%11)*.012; root.scaling.setAll(s);
    return {root,body,legs,arms,side:i%2?1:-1,start:wrap(i*33.1+39,166),speed:.85+((i*5)%13)*.04};
  });
  return (seconds:number,hero:{x:number;y:number;z:number})=>{
    pedestrians.forEach(({root,body,legs,arms,side,start,speed},i)=>{
      const path=wrap(start+seconds*speed,332), dir=path<166?1:-1, z=(dir>0?path:332-path)-41;
      const lane=side*((i%3===0?13.22:10.22)+(dir>0?.20:-.20));
      const clear=Math.max(0,1-Math.hypot(hero.x-lane,hero.z-z)/2.7)*Math.max(0,1-hero.y/3);
      const phase=seconds*speed*4.9+i*1.36, gait=Math.sin(phase);
      root.position.set(lane+side*clear*.54+.045*Math.sin(phase),.094+.032*Math.abs(gait),z);
      root.rotation.y=dir>0?0:Math.PI; body.rotation.y=.035*gait;
      for(let j=0;j<2;j++) {
        const stride=j ? -gait : gait, swing=j ? -Math.cos(phase):Math.cos(phase);
        legs[2*j].rotation.x=stride*.52; legs[2*j+1].rotation.x=Math.max(0,-swing)*.65-.045;
        arms[j].rotation.x=-stride*.34-.083;
      }
    });
  };
}

/** Scenic animation samples the chapter clock so pausing, replay and chapter reset stay coherent. */
export function buildStreet(scene: Scene): (seconds:number,hero:{x:number;y:number;z:number})=>void {
  const stone=new StandardMaterial('relay.street.opaque',scene); stone.specularColor=new Color3(.11,.12,.12); stone.specularPower=30;
  const metal=new StandardMaterial('relay.street.enamel',scene); metal.specularColor=new Color3(.28,.31,.32); metal.specularPower=62;
  const glass=new StandardMaterial('relay.street.glass',scene); glass.specularColor=new Color3(.62,.75,.8); glass.specularPower=86;
  const light=new StandardMaterial('relay.street.lenses',scene); light.emissiveColor=new Color3(.39,.42,.37); light.specularColor=new Color3(.18,.18,.17);
  addFixtures(scene,stone,metal,light);
  const shuttle=makeShuttle(scene,metal,glass,light), cars=Array.from({length:4},(_,i)=>makeSkimmer(scene,i,metal,glass,light));
  const walk=addWalkers(scene,stone);
  function update(seconds:number,hero:{x:number;y:number;z:number}) {
    shuttle.position.x=shuttleX(seconds);
    for(let i=0;i<cars.length;i++) {
      const dir=i%2===0?1:-1, z=wrap((i*43+86)+dir*seconds*(6.3+i*.74),214)-60, x=dir*(5.28+(i>>1)*.88);
      const height=6.74+(i%2)*1.0+.1*Math.sin(seconds*1.1+i), near=Math.max(0,1-Math.hypot(hero.x-x,hero.y-height,hero.z-z)/5);
      cars[i].position.set(x,height+.8*near,z); cars[i].rotation.y=dir>0?0:Math.PI; cars[i].rotation.z=.021*Math.sin(seconds*.65+i);
    }
    walk(seconds,hero);
  }
  update(0,{x:0,y:0,z:0}); return update;
}
