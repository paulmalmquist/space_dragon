import type { Scene } from '@babylonjs/core/scene';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { Color3 } from '@babylonjs/core/Maths/math.color';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import { Texture } from '@babylonjs/core/Materials/Textures/texture';

type Point = [number, number, number];
type Plan = [number, number][];
type Paint = (ctx: CanvasRenderingContext2D, w: number, h: number) => void;
interface Batch {
  positions: number[];
  normals: number[];
  uvs: number[];
  indices: number[];
}
interface Finish {
  material: StandardMaterial;
  repeatX: number;
  repeatY: number;
  casts: boolean;
}

function generator(seed: number) {
  return () => {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    return seed / 4294967296;
  };
}

function canvasTexture(scene: Scene, name: string, w: number, h: number, paint: Paint) {
  const texture = new DynamicTexture('relay-city.' + name, { width: w, height: h }, scene, true,
    Texture.TRILINEAR_SAMPLINGMODE);
  const context = texture.getContext() as unknown as CanvasRenderingContext2D;
  paint(context, w, h);
  texture.wrapU = texture.wrapV = Texture.WRAP_ADDRESSMODE;
  texture.anisotropicFilteringLevel = 4;
  texture.update();
  return texture;
}

function noise(ctx: CanvasRenderingContext2D, width: number, height: number, count: number,
  seed: number, alpha: number, grain: number) {
  const random = generator(seed);
  for (let i = 0; i < count; i++) {
    ctx.fillStyle = random() < 0.5 ? 'rgb(247,241,210)' : 'rgb(3,15,18)';
    ctx.globalAlpha = random() * alpha;
    ctx.fillRect(random() * width, random() * height, 0.7 + random() * grain, 0.5 + random() * grain);
  }
  ctx.globalAlpha = 1;
}

// The glass atlas includes reflected skyline, ceiling strips, half-drawn blinds and the
// deep shadow of each slab. A whole repeat covers four bays and four storeys.
function curtainWall(variant: number): Paint {
  const palettes = [
    ['#8badb7', '#456775', '#b8c4b7', '#485755', '#c1a882'],
    ['#617e89', '#364751', '#8b9ba3', '#39454a', '#d3ae7e'],
    ['#aec7c8', '#667c7b', '#c9cfc1', '#526065', '#c5b798'],
    ['#7799a2', '#476878', '#afbac0', '#505757', '#adbabd'],
  ];
  const colors = palettes[variant];
  return (ctx, width, height) => {
    const random = generator(3027 + 93 * variant);
    const bw = width / 4, bh = height / 4;
    ctx.fillStyle = colors[1];
    ctx.fillRect(0, 0, width, height);
    for (let row = 0; row < 4; row++) for (let col = 0; col < 4; col++) {
      const x = col * bw, y = row * bh;
      const gradient = ctx.createLinearGradient(x, y, x + bw * 0.22, y + bh);
      gradient.addColorStop(0, colors[1]);
      gradient.addColorStop(0.13, colors[0]);
      gradient.addColorStop(0.56, random() > 0.34 ? colors[2] : colors[0]);
      gradient.addColorStop(1, colors[1]);
      ctx.fillStyle = gradient;
      ctx.fillRect(x + 1, y + 1, bw - 2, bh - 2);
      ctx.save();
      ctx.beginPath(); ctx.rect(x + 2, y + 1, bw - 4, bh - 2); ctx.clip();
      ctx.globalAlpha = 0.14;
      for (let k = -1; k < 4; k++) {
        const bx = x + k * bw * 0.42 + row * 7;
        const high = y + bh * (0.27 + 0.18 * random());
        ctx.fillStyle = colors[3];
        ctx.beginPath(); ctx.moveTo(bx, high); ctx.lineTo(bx + bw * 0.27, high - 4);
        ctx.lineTo(bx + bw * 0.22 - 9, y + bh); ctx.lineTo(bx - 9, y + bh); ctx.fill();
      }
      if (random() < 0.48) {
        const drop = bh * (0.15 + random() * 0.5);
        ctx.globalAlpha = 0.27;
        ctx.fillStyle = colors[4]; ctx.fillRect(x + 4, y + 5, bw - 8, drop);
        ctx.fillStyle = colors[1];
        for (let line = y + 7; line < y + drop; line += 4) ctx.fillRect(x + 4, line, bw - 8, 1);
      }
      if (random() < 0.34) {
        ctx.globalAlpha = 0.64; ctx.fillStyle = '#ffe5ad';
        ctx.fillRect(x + bw * 0.18, y + bh * 0.19, bw * 0.29, 1.7);
      }
      ctx.restore();
      ctx.fillStyle = '#32444a'; ctx.fillRect(x, y, 3.5, bh);
      ctx.fillRect(x, y + bh - 14, bw, 14);
      ctx.fillStyle = colors[3]; ctx.fillRect(x, y + bh - 10, bw, 7);
      ctx.fillStyle = colors[2]; ctx.fillRect(x + 3.5, y, 1.3, bh - 13);
      ctx.fillRect(x, y + bh - 2.4, bw, 1.7);
      ctx.fillStyle = '#4b5958'; ctx.fillRect(x + bw * 0.5, y, 2.2, bh - 13);
    }
    noise(ctx, width, height, 3100, 679, 0.075, 1.7);
  };
}

const precast: Paint = (ctx, w, h) => {
  const random = generator(1726);
  ctx.fillStyle = '#d0cbbd'; ctx.fillRect(0, 0, w, h);
  noise(ctx, w, h, 19000, 35, 0.12, 2.2);
  for (let i = 0; i < 150; i++) {
    const x = random() * w, y = random() * h, length = 6 + random() * 75;
    const streak = ctx.createLinearGradient(x, y, x, y + length);
    streak.addColorStop(0, 'rgba(75,68,44,0.075)'); streak.addColorStop(1, 'rgba(75,68,44,0)');
    ctx.fillStyle = streak; ctx.fillRect(x, y, 1 + random() * 7, length);
  }
  for (const x of [0, w * 0.5]) {
    ctx.fillStyle = '#8a8b81'; ctx.fillRect(x, 0, 1.5, h);
    ctx.fillStyle = '#e7e3d6'; ctx.fillRect(x + 1.5, 0, 1, h);
    for (const y of [0, h * 0.5]) {
      ctx.fillStyle = '#8f9187'; ctx.fillRect(0, y, w, 1);
      for (const [dx, dy] of [[8, 9], [w / 2 - 8, h / 2 - 9]]) {
        ctx.fillStyle = '#9c9c90'; ctx.beginPath(); ctx.arc(x + dx, y + dy, 1.8, 0, Math.PI * 2); ctx.fill();
      }
    }
  }
};

function artwork(kind: number): Paint {
  return (ctx, w, h) => {
    const palette = [
      ['#c44028', '#f99936', '#ffdeb3', '#562d29'],
      ['#083c44', '#178c85', '#c3f5d7', '#edf5d7'],
      ['#d0c2b4', '#efdaae', '#483e56', '#4d4059'],
    ][kind];
    const grad = ctx.createLinearGradient(0, 0, w, h);
    grad.addColorStop(0, palette[0]); grad.addColorStop(0.6, palette[1]); grad.addColorStop(1, palette[0]);
    ctx.fillStyle = grad; ctx.fillRect(0, 0, w, h);
    const line = (x1: number, y1: number, x2: number, y2: number) => {
      ctx.beginPath(); ctx.moveTo(x1, y1); ctx.lineTo(x2, y2); ctx.stroke();
    };
    ctx.fillStyle = palette[2]; ctx.strokeStyle = palette[2];
    ctx.font = 'bold 15px sans-serif'; ctx.fillText(['SUNDIAL  /  COASTAL SERIES', 'TIDELINE  /  COAST LINK', 'BAY ORBITAL  /  VOL. III'][kind], 20, 34);
    ctx.lineWidth = 1.5; line(20, 46, w - 20, 46);
    if (kind === 0) {
      // A sun setting through salt-marsh reeds, drawn as screenprinted parallel ribbons.
      ctx.save(); ctx.translate(w * 0.57, h * 0.39);
      const r = w * 0.47;
      for (let i = -18; i <= 18; i++) {
        const v = i / 19, half = r * Math.sqrt(1 - v * v);
        ctx.fillStyle = i < 4 ? '#ffe5ac' : '#ffb564';
        ctx.fillRect(-half, v * r, half * 2, r / 22);
      }
      ctx.restore();
      for (let j = 0; j < 15; j++) {
        ctx.strokeStyle = j % 2 ? '#7e342a' : '#a8472d'; ctx.lineWidth = 1 + (j % 3);
        ctx.beginPath(); ctx.moveTo(w * (-0.3 + j * 0.09), h * 0.77);
        ctx.bezierCurveTo(w * (0.02 + j * 0.05), h * 0.63, w * (0.05 + j * 0.07), h * 0.38, w * (0.2 + j * 0.07), h * 0.27);
        ctx.stroke();
      }
    } else if (kind === 1) {
      // Isometric transit routes converge at an illuminated transfer station.
      for (let i = 0; i < 15; i++) {
        ctx.lineWidth = i % 5 === 0 ? 6 : 2.2; ctx.strokeStyle = i % 5 === 0 ? '#efb56d' : '#9adcc3';
        ctx.beginPath(); ctx.moveTo(-10, h * (0.23 + i * 0.019));
        ctx.lineTo(w * 0.48, h * (0.42 + i * 0.019)); ctx.lineTo(w * 1.1, h * (0.18 + i * 0.019)); ctx.stroke();
      }
      for (const [cx, cy] of [[0.22, 0.37], [0.48, 0.52], [0.77, 0.37]]) {
        ctx.fillStyle = '#d4f9dc'; ctx.beginPath(); ctx.arc(w * cx, h * cy, 8, 0, 2 * Math.PI); ctx.fill();
      }
    } else {
      for (let j = 0; j < 11; j++) {
        ctx.save(); ctx.translate(w * 0.49, h * 0.38);
        ctx.rotate(-0.66 + j * 0.02); ctx.strokeStyle = j % 3 === 0 ? '#ad5d43' : '#56465a';
        ctx.lineWidth = j % 3 === 0 ? 4 : 1.7;
        ctx.beginPath(); ctx.ellipse(0, 0, w * (0.16 + j * 0.023), h * 0.20, 0, 0, Math.PI * 2); ctx.stroke(); ctx.restore();
      }
    }
    ctx.fillStyle = palette[2]; ctx.font = 'bold 44px sans-serif';
    const lines = [['SOLAR', 'COAST'], ['TIDE', 'LINE'], ['BAY', 'ORBITAL']][kind];
    ctx.fillText(lines[0], 17, h * 0.78); ctx.fillText(lines[1], 17, h * 0.87);
    ctx.fillStyle = palette[3]; ctx.fillRect(0, h * 0.92, w, h * 0.08);
    ctx.fillStyle = kind === 1 ? '#28615e' : '#ffdfa7';
    ctx.font = 'bold 12px monospace';
    ctx.fillText(['SOUTH FLORIDA   /   27° N', 'EASTBOUND   •   SKYTRAM', 'COASTAL RESEARCH   /   03'][kind], 15, h * 0.966);
    noise(ctx, w, h, 5200, 892, 0.12, 1.8);
  };
}

const storefronts = [
  ['T I D E   H O U S E', 'COASTAL FERRY COMPANY', '#947047'],
  ['P A L M   A R C A D E', 'MARKET  •  COURTYARD', '#837b66'],
  ['B A Y   O R B I T A L', 'INSTRUMENTS & OPTICS', '#716263'],
  ['S A L T   &   S U N', 'PRESS  /  BAKERY', '#b17a51'],
  ['G U L F   L I N E', 'PASSENGER SERVICES', '#658b82'],
  ['S E A   G L A S S', 'ATELIER  •  GALLERY', '#887d82'],
];

function shopAtlas(context: CanvasRenderingContext2D, w: number, h: number) {
  const cell = h / 8, random = generator(244);
  for (let i = 0; i < storefronts.length; i++) {
    const top = i * cell;
    const [name, subtitle, accent] = storefronts[i];
    context.fillStyle = '#26343a'; context.fillRect(0, top, w, cell);
    const window = context.createLinearGradient(0, top, w * 0.28, top + cell);
    window.addColorStop(0, '#293d43'); window.addColorStop(0.37, accent);
    window.addColorStop(0.54, '#2f4146'); window.addColorStop(0.85, '#596766'); window.addColorStop(1, '#253840');
    for (let j = 0; j < 7; j++) {
      const x = j * w / 7 + 4, pane = w / 7 - 8;
      context.fillStyle = window; context.fillRect(x, top + cell * 0.34, pane, cell * 0.61);
      // Distant interior is painted at display-window scale. Floors, return walls
      // and valances use a shared vanishing point before merchandise is added.
      const nearY=top+cell*0.37, rearY=top+cell*0.45, backX=x+pane*0.20;
      context.fillStyle=['#596966','#626f62','#6c6c76','#83674d','#517772','#77736d'][i];
      context.fillRect(backX,rearY,pane*0.69,cell*0.32);
      context.fillStyle=['#918777','#7d846f','#83848a','#a88763','#778879','#92897e'][i];
      context.beginPath();context.moveTo(x,nearY);context.lineTo(x+pane,nearY);
      context.lineTo(x+pane*0.89,rearY);context.lineTo(backX,rearY);context.fill();
      context.fillStyle='#454e4e';context.beginPath();context.moveTo(x,nearY);
      context.lineTo(backX,rearY);context.lineTo(backX,top+cell*0.76);
      context.lineTo(x,top+cell*0.91);context.fill();
      context.fillStyle='#8a8576';context.beginPath();context.moveTo(x,top+cell*0.91);
      context.lineTo(backX,top+cell*0.76);context.lineTo(x+pane*0.89,top+cell*0.76);
      context.lineTo(x+pane,top+cell*0.91);context.fill();
      for(let lamp=0;lamp<2;lamp++){
        context.fillStyle='#f0d6a8';
        context.fillRect(x+pane*(0.25+lamp*0.34),nearY+cell*0.038,pane*0.13,1.7);
      }
      if (i===0 || i===1 || i===3) {
        // Counters and two stocked shelves, with shadows under the shelves.
        for(let shelf=0;shelf<2;shelf++){
          const yy=top+cell*(0.59+shelf*0.12);
          for(let product=0;product<10;product++){
            const sx=backX+6+product*pane*0.060, hh=2+random()*6.3;
            context.fillStyle=['#ad9c75','#c3a880','#dbb18a','#86978a','#c9b69b'][Math.floor(random()*5)];
            context.fillRect(sx,yy-hh,2+random()*3,hh);
          }
          context.fillStyle='#393f3e';context.fillRect(backX+2,yy,pane*0.66,2);
          context.fillStyle='#cbb494';context.fillRect(backX+2,yy,pane*0.66,0.8);
        }
        context.fillStyle='#4d5350';context.fillRect(x+pane*0.26,top+cell*0.74,pane*0.58,cell*0.10);
        context.fillStyle=accent;context.fillRect(x+pane*0.24,top+cell*0.73,pane*0.64,3);
      } else {
        // Gallery vitrines with a botanical/ceramic object, backlit from above.
        const px=x+pane*0.54,py=top+cell*0.66;
        context.fillStyle='#c8c6aa';context.beginPath();context.ellipse(px,py,pane*0.085,cell*0.066,-0.32,0,Math.PI*2);context.fill();
        context.fillStyle=accent;context.fillRect(px-9,top+cell*0.72,18,cell*0.09);
        context.fillStyle='#d1c3a4';context.fillRect(px-10,top+cell*0.71,20,2);
      }
      // Subtle reflection, allowing the fitout behind the pane to stay legible.
      context.globalAlpha=0.18;
      context.fillStyle='#98b6bb';context.beginPath();context.moveTo(x,top+cell*0.49);
      context.lineTo(x+pane,top+cell*0.34);context.lineTo(x+pane,top+cell*0.58);
      context.lineTo(x,top+cell*0.76);context.fill();
      context.globalAlpha = 1; context.fillStyle = '#929b8e';
      context.fillRect(x, top + cell * 0.34, 2, cell * 0.61);
      context.fillStyle = '#293c41'; context.fillRect(x, top + cell * 0.56, pane, 2);
    }
    context.fillStyle = '#242e32'; context.fillRect(0, top, w, cell * 0.31);
    context.fillStyle = accent; context.fillRect(0, top + cell * 0.3, w, 2);
    context.fillStyle = '#eddab0'; context.textAlign = 'center'; context.font = 'bold 22px sans-serif';
    context.fillText(name, w * 0.5, top + cell * 0.22);
    context.font = '7px monospace'; context.fillText(subtitle, w * 0.84, top + cell * 0.2);
    context.textAlign = 'left';
  }
}

// Static geometry is written directly into a vertex batch per material. This keeps hundreds
// of sill, glazing, transit and parapet details out of the scene's node and draw lists.
class Architecture {
  private batches = new Map<Finish, Batch>();
  constructor(private scene: Scene) {}

  finish(name: string, color: string, specular = 0.1, texture?: DynamicTexture,
    repeatX = 4, repeatY = 4, casts = false, emission = 0): Finish {
    const material = new StandardMaterial('relay-city.' + name, this.scene);
    material.diffuseColor = Color3.FromHexString(color);
    material.specularColor = new Color3(specular, specular, specular);
    material.specularPower = 42;
    if (texture) material.diffuseTexture = texture;
    if (emission) {
      material.emissiveColor = material.diffuseColor.scale(emission);
      material.linkEmissiveWithDiffuse = Boolean(texture);
    }
    return { material, repeatX, repeatY, casts };
  }

  quad(surface: Finish, a: Point, b: Point, c: Point, d: Point,
    u = 1, v = 1, u0 = 0, v0 = 0) {
    let batch = this.batches.get(surface);
    if (!batch) { batch = { positions: [], normals: [], uvs: [], indices: [] }; this.batches.set(surface, batch); }
    const index = batch.positions.length / 3;
    const ex = b[0] - a[0], ey = b[1] - a[1], ez = b[2] - a[2];
    const fx = c[0] - a[0], fy = c[1] - a[1], fz = c[2] - a[2];
    let nx = fy * ez - fz * ey, ny = fz * ex - fx * ez, nz = fx * ey - fy * ex;
    const length = Math.hypot(nx, ny, nz) || 1;
    nx /= length; ny /= length; nz /= length;
    for (const point of [a, b, c, d]) {
      batch.positions.push(...point); batch.normals.push(nx, ny, nz);
    }
    batch.uvs.push(u0, v0, u0 + u, v0, u0 + u, v0 + v, u0, v0 + v);
    batch.indices.push(index, index + 1, index + 2, index, index + 2, index + 3);
  }

  prism(surface: Finish, shape: Plan, y: number, height: number) {
    const top = y + height;
    let u0 = 0;
    for (let i = 0; i < shape.length; i++) {
      const [x, z] = shape[i], [nx, nz] = shape[(i + 1) % shape.length];
      const repeat = Math.hypot(nx-x,nz-z)/surface.repeatX;
      this.quad(surface, [x, y, z], [nx, y, nz], [nx, top, nz], [x, top, z],
        repeat, height / surface.repeatY, u0, y / surface.repeatY);
      u0 += repeat;
    }
    const [x0, z0] = shape[0];
    for (let i = 1; i < shape.length - 1; i++) {
      const [x, z] = shape[i], [nx, nz] = shape[i + 1];
      this.quad(surface, [x0, top, z0], [x, top, z], [nx, top, nz], [nx, top, nz]);
    }
  }

  box(surface: Finish, x: number, y: number, z: number, w: number, h: number, d: number) {
    const x0 = x - w / 2, x1 = x + w / 2, z0 = z - d / 2, z1 = z + d / 2;
    const y0 = y - h / 2, y1 = y + h / 2;
    this.quad(surface, [x0,y0,z0],[x1,y0,z0],[x1,y1,z0],[x0,y1,z0],w/surface.repeatX,h/surface.repeatY);
    this.quad(surface, [x1,y0,z1],[x0,y0,z1],[x0,y1,z1],[x1,y1,z1],w/surface.repeatX,h/surface.repeatY);
    this.quad(surface, [x1,y0,z0],[x1,y0,z1],[x1,y1,z1],[x1,y1,z0],d/surface.repeatX,h/surface.repeatY);
    this.quad(surface, [x0,y0,z1],[x0,y0,z0],[x0,y1,z0],[x0,y1,z1],d/surface.repeatX,h/surface.repeatY);
    this.quad(surface, [x0,y1,z0],[x1,y1,z0],[x1,y1,z1],[x0,y1,z1],w/surface.repeatX,d/surface.repeatY);
    this.quad(surface, [x0,y0,z1],[x1,y0,z1],[x1,y0,z0],[x0,y0,z0],w/surface.repeatX,d/surface.repeatY);
  }

  beam(surface: Finish, start: Point, end: Point, width: number, height: number) {
    const dx = end[0] - start[0], dz = end[2] - start[2], length = Math.hypot(dx, dz) || 1;
    const sx = -dz / length * width / 2, sz = dx / length * width / 2;
    const outline = [[start[0]-sx,start[1],start[2]-sz],[end[0]-sx,end[1],end[2]-sz],
      [end[0]+sx,end[1],end[2]+sz],[start[0]+sx,start[1],start[2]+sz]] as Point[];
    const lower = outline.map(([x,y,z]): Point => [x,y-height/2,z]);
    const upper = outline.map(([x,y,z]): Point => [x,y+height/2,z]);
    for (let i = 0; i < 4; i++) {
      const j = (i+1)%4;
      this.quad(surface, lower[i],lower[j],upper[j],upper[i],
        Math.hypot(lower[i][0]-lower[j][0],lower[i][2]-lower[j][2])/surface.repeatX,height/surface.repeatY);
    }
    this.quad(surface, upper[0],upper[1],upper[2],upper[3],length/surface.repeatX,width/surface.repeatY);
    this.quad(surface, lower[3],lower[2],lower[1],lower[0],length/surface.repeatX,width/surface.repeatY);
  }

  commit() {
    for (const [surface, batch] of this.batches) {
      const mesh = new Mesh(surface.material.name + '.mesh', this.scene);
      const data = new VertexData();
      data.positions = batch.positions; data.indices = batch.indices; data.normals = batch.normals; data.uvs = batch.uvs;
      data.applyToMesh(mesh);
      mesh.material = surface.material; mesh.receiveShadows = true; mesh.isPickable = false;
      mesh.metadata = { caster: surface.casts }; mesh.freezeWorldMatrix();
    }
  }
}

function chamfer(x: number, z: number, w: number, d: number, r: number): Plan {
  const l=x-w/2, e=x+w/2, s=z-d/2, n=z+d/2;
  return [[l+r,s],[e-r,s],[e,s+r],[e,n-r],[e-r,n],[l+r,n],[l,n-r],[l,s+r]];
}

function ellipse(x: number, z: number, w: number, d: number, steps = 32): Plan {
  return Array.from({length:steps}, (_, i) => {
    const angle = i * Math.PI * 2 / steps;
    return [x + Math.cos(angle)*w/2,z + Math.sin(angle)*d/2] as [number,number];
  });
}

export function buildCity(scene: Scene): void {
  const city = new Architecture(scene), random = generator(48772);
  const formTexture = canvasTexture(scene, 'board-formed-concrete', 256, 256, precast);
  const stone = city.finish('ivory-precast','#f8f5e8',0.07,formTexture,7,4,true);
  const shell = city.finish('pearl-aluminum','#bcbdb1',0.29,undefined,4,4,true);
  const dark = city.finish('deep-bronze-structure','#3d4648',0.21,undefined,4,4,true);
  const trim = city.finish('brushed-silver','#c4ccca',0.39);
  const brass = city.finish('anodised-bronze','#ad8055',0.36);
  const recess = city.finish('shadow-gasket','#263438',0.13);
  const accent = city.finish('terracotta-enamel','#c86a44',0.24);
  const enamel = city.finish('glazed-verde','#5f9089',0.27);
  const ceramic = city.finish('sandstone-terrace','#c6a987',0.15,formTexture,6,3);
  const warm = city.finish('amber-marker','#ffca81',0.16,undefined,1,1,false,0.38);
  const mint = city.finish('jade-marker','#9fe3d6',0.18,undefined,1,1,false,0.40);
  const glasses = [0,1,2,3].map(i=>city.finish('curtain-wall-'+i,'#ffffff',0.35,
    canvasTexture(scene,'window-bays-'+i,512,512,curtainWall(i)),12,12,i<2));
  const signs = [0,1,2].map(i=>city.finish('print-'+i,'#ffffff',0.05,
    canvasTexture(scene,'screenprint-'+i,256,512,artwork(i)),1,1,false,0.20));
  const stores = city.finish('arcade-windows','#ffffff',0.25,
    canvasTexture(scene,'storefront-atlas',1024,1024,shopAtlas));

  function tower(x: number, z: number, w: number, d: number, base: number, h: number, variant: number,
    detailed: boolean) {
    const glazing = glasses[variant%4], type = variant%5;
    const shape = (width: number, depth: number): Plan => type===1
      ? ellipse(x,z,width,depth,24) : chamfer(x,z,width,depth,Math.min(width,depth)*(type===2 ? 0.22 : 0.09));
    let low = base, width = w, depth = d;
    const tiers = type===1 ? [0.77,0.23] : type===3 ? [0.51,0.29,0.2] : [0.70,0.30];
    for (let t=0;t<tiers.length;t++) {
      const height = h*tiers[t], outline = shape(width,depth);
      city.prism(glazing,outline,low,height);
      const floor = detailed ? 3.1 : 6.3;
      for (let y=low+floor;y<low+height-0.8;y+=floor) {
        if (type===0 || type===1 || type===3)
          city.prism(type===0 ? stone : trim,shape(width+0.38,depth+0.38),y, type===0 ? 0.41 : 0.19);
      }
      if (detailed && type!==1) {
        for (const [px,pz] of outline)
          city.box(type===4 ? brass : trim,px,low+height/2,pz,0.21,height,0.22);
        if (type===2 || type===4) {
          const spacing = width/(type===2 ? 6 : 4);
          for (let dx=-width/2+spacing;dx<width/2-0.1;dx+=spacing)
            for (const side of [-1,1])
              city.box(type===2 ? shell : brass,x+dx,low+height/2,z+side*depth/2,
                type===2 ? 0.43 : 0.20,height,type===2 ? 0.72 : 0.42);
        }
      }
      city.prism(shell,shape(width+0.34,depth+0.34),low+height-0.26,0.38);
      low+=height; width*=type===1 ? 0.84 : 0.76; depth*=0.78;
    }
    city.prism(recess,shape(width*0.92,depth*0.88),low,1.3);
    city.prism(shell,shape(width*0.95,depth*0.91),low+1.3,0.26);
    if (detailed && variant%3===0) {
      city.box(brass,x-width*0.19,low+3.7,z,0.19,7,0.19);
      city.box(warm,x-width*0.19,low+7.3,z,0.19,0.3,0.19);
    }
  }

  // Sidewalk frontage follows a shallow sawtooth. Every corner has an actual reveal,
  // deep shop glass, a cantilevered lip, a dark soffit and a continuous shadow line.
  for (const side of [-1,1]) {
    for (let i=0;i<7;i++) {
      const z=-10+i*17.1+(side===1 ? 3 : 0), x=side*(20.3+(i%3)*0.38), d=16.8;
      const podiumH = [9.1,12.2,15.5,8.6,11,13.4,9.8][(i+(side===1?2:0))%7];
      const face=x-side*6, mat=glasses[(i+(side===1 ? 1:0))%4];
      const shape=chamfer(x,z,12,d,1.25);
      city.prism(stone,shape,0,podiumH);
      city.prism(mat,chamfer(x,z,12.30,d-0.30,1.25),4.8,podiumH-5.25);
      city.prism(recess,chamfer(x,z,12.63,d+0.1,1.25),podiumH-0.48,0.28);
      city.prism(shell,chamfer(x,z,12.80,d+0.25,1.25),podiumH-0.2,0.41);
      for (let y=7.5; y<podiumH-0.45; y+=2.85) {
        city.prism(i%2 ? shell : brass,chamfer(x,z,12.6,d,1.25),y,0.20);
      }
      const panelX=face-side*0.08, zA=z-side*(d/2-1.25), zB=z+side*(d/2-1.25);
      const shop=(i+(side===1?3:0))%storefronts.length;
      // The front of the quad faces inward toward the sidewalk.
      city.quad(stores,[panelX,0.28,zB],[panelX,0.28,zA],[panelX,4.3,zA],[panelX,4.3,zB],
        1,0.122,0,1-(shop+1)/8+0.001);
      city.box(recess,face-side*0.28,4.46,z,1.35,0.36,d-1);
      city.box(brass,face-side*0.85,4.60,z,0.29,0.29,d-0.8);
      city.box(warm,face-side*0.96,4.41,z,0.07,0.05,d-1.10);
      for (let j=-2;j<=2;j++) {
        const zz=z+j*2.89;
        city.box(trim,face-side*0.13,1.60,zz,0.19,2.85,0.08);
      }
      for (const end of [-1,1]) {
        city.box(stone,face-side*0.21,2.15,z+end*(d/2-1.0),0.76,4.3,0.54);
        city.box(recess,face-side*0.59,0.51,z+end*(d/2-1.0),0.05,0.8,0.56);
      }
      if (i%3===1) {
        for (let j=0;j<5;j++) {
          const zz=z-6.3+j*0.6;
          city.box(brass, face-side*0.38,podiumH*0.5+1.7,zz,0.51,podiumH-4.5,0.13);
        }
      }

      const h=[38,57,30,43,65,32,48][(i+(side===1?3:0))%7];
      tower(x+side*(3.85+i%2),z+1,11.4+(i%2)*2,13.7,podiumH+0.13,h,(i+(side===1 ? 2:0))%5,true);
      if (i%2!==0) {
        tower(x+side*19,z-3.5,13.7,12.2,0,33+random()*38,(i+2)%5,false);
      }
    }
  }

  // The upper city is only visible in slices between the first row of buildings.
  // A broad stretch remains open above the relay objective.
  for (const side of [-1,1]) {
    for (let i=0;i<11;i++) {
      const z=-22+i*15.5+random()*7;
      tower(side*(46+random()*32),z,10+random()*12,10+random()*10,0,
        34+random()*62,Math.floor(random()*5),false);
    }
  }
  const background: [number,number,number,number,number,number][] = [
    [-29,109,19,19,72,2],[25,112,17,24,59,1],[-56,135,24,22,84,0],
    [48,141,18,17,78,3],[-11,145,13,15,60,4],[9,157,21,22,43,2],[70,165,20,22,93,0],
  ];
  for (const [x,z,w,d,h,v] of background) tower(x,z,w,d,0,h,v,false);

  function poster(x: number, y: number, z: number, width: number, height: number, yaw: number, kind: number) {
    const co=Math.cos(yaw), si=Math.sin(yaw), front: Point=[-si,0,-co];
    // Luminous screen behind an inset gasket, extruded side fins and bronze retaining rails.
    const point=(u:number,v:number,lift:number): Point=>[x+u*co+front[0]*lift,y+v,z-u*si+front[2]*lift];
    city.beam(dark, point(-width/2-0.24,0,0),point(width/2+0.24,0,0),0.46,height+0.52);
    city.quad(signs[kind],point(-width/2,-height/2,0.25),point(width/2,-height/2,0.25),
      point(width/2,height/2,0.25),point(-width/2,height/2,0.25));
    for (const lateral of [-1,1]) {
      const p=point(lateral*(width/2+0.21),0,0);
      city.box(brass,p[0],p[1],p[2],0.18,height+0.75,0.24);
    }
    const top=height/2+0.33;
    city.beam(trim,point(-width/2-0.35,top,0),point(width/2+0.35,top,0),0.55,0.16);
  }
  poster(-13.45,10.2,27.0,4.8,9.6,-0.74,0);
  poster(13.70,8.9,37,4.0,7.4,0.84,1);
  poster(-13.65,9.1,67,3.9,6.6,-0.81,2);
  poster(13.75,7.2,8,2.3,4.2,0.74,2);

  // Local businesses have different massing: the glazed concourse has curved corner
  // balconies and the market has deep bronze verandas facing the avenue. Both open
  // above the walking surface and preserve the full player corridor.
  function terrace(side: number, z: number, width: number, depth: number, y: number) {
    const x = side * (14.7 + width / 2);
    const ledge = chamfer(x-side*1.20,z,width+1.9,depth,Math.min(2.0,depth*0.18));
    city.prism(recess,ledge,y-0.3,0.28);
    city.prism(ceramic,ledge,y,0.45);
    const edge = x-side*(width/2+2.15);
    const length = depth-4;
    city.box(trim,edge,y+1.35,z,0.09,0.08,length);
    city.box(brass,edge,y+0.86,z,0.08,0.065,length);
    for (let bar=-length/2;bar<length/2+0.12;bar+=1.25)
      city.box(recess,edge,y+0.9,z+bar,0.075,0.94,0.077);
    for (const end of [-1,1]) {
      city.beam(brass,[edge,y+1.35,z+end*length/2],
        [edge+side*1.9,y+1.35,z+end*(length/2+1.86)],0.09,0.09);
    }
    for (let bar=-length/2+0.65; bar<length/2; bar+=3.1) {
      city.box(dark,edge+side*0.75,y-0.43,z+bar,1.9,0.37,0.22);
      city.box(warm,edge+side*0.55,y-0.42,z+bar+0.30,0.54,0.05,0.19);
    }
  }
  terrace(1,20.9,5.0,15,5.1); terrace(1,20.9,4.4,12.8,8.1);
  terrace(-1,48.1,5.2,15.1,6.3); terrace(-1,48.1,4.0,12.8,9.6);
  terrace(1,73,5.2,12.5,6.7);
  // Tall enamel fluting, open bronze fins, shaded roof louvres and glazed roof housings
  // of the two terminal pavilions, articulated at the same scale as the foot traffic.
  for (const [side,z,y] of [[1,18.2,9.4],[-1,52.8,11.3]]) {
    const xx=side*14.55;
    city.box(enamel,xx,y,z,0.82,9.4,2.25);
    for (let j=-3;j<=3;j++)
      city.box(j%2 ? brass : trim,xx-side*0.48,y,z+j*0.31,0.34,9.6,0.075);
    for (const end of [-1,1])
      city.box(brass,xx-side*0.25,y+end*4.84,z,1.09,0.19,2.6);
    for (let j=0;j<12;j++)
      city.box(brass,side*16.1,y+4.46,z+3+j*0.35,3.6,0.28,0.12);
    for (const edge of [-1,1])
      city.box(recess,side*(16.10+edge*1.45),y+4.24,z+4.92,0.16,0.25,4.25);
  }

  // Each sign is a separately laid out physical panel. The wall lettering, wayfinding
  // and pavilion marquees share a single atlas and draw, independent of viewing angle.
  const board = city.finish('concourse-lettering','#ffffff',0.09,
    canvasTexture(scene,'concourse-letterpress',1024,512,(ctx,w,h)=>{
      const entries=[
        ['03','AEROLINK','COASTAL TRANSIT AUTHORITY','#f6bd63','#24343c'],
        ['A','PALM ARCADE','FOOD HALL   /   TERRACE','#f2d3a6','#433e39'],
        ['04','COAST LINE','EASTBOUND   /   CONCOURSE','#b1ece2','#2c504e'],
        ['T','TIDE HOUSE','PIER MARKET   /   EST. 2041','#e9b28a','#34474a'],
      ];
      const band=h/4;
      entries.forEach(([number,title,minor,ink,paper],n)=>{
        const y=n*band;
        ctx.fillStyle=paper; ctx.fillRect(0,y,w,band);
        ctx.strokeStyle=ink;ctx.lineWidth=2;ctx.strokeRect(9,y+8,w-18,band-16);
        ctx.fillStyle=ink; ctx.fillRect(18,y+17,77,band-34);
        ctx.fillStyle=paper;ctx.font='bold 44px sans-serif';ctx.textAlign='center';ctx.fillText(number,56,y+81);
        ctx.textAlign='left';ctx.fillStyle=ink;ctx.font='bold 60px sans-serif';ctx.fillText(title,131,y+87);
        ctx.font='bold 14px monospace';ctx.fillText(minor,660,y+70);
        ctx.lineWidth=6;ctx.beginPath();ctx.moveTo(935,y+64);ctx.lineTo(972,y+64);
        ctx.moveTo(957,y+49);ctx.lineTo(972,y+64);ctx.lineTo(957,y+79);ctx.stroke();
      });
    }),1,1,false,0.13);
  function marquee(x:number,y:number,z:number,w:number,h:number,yaw:number,variant:number) {
    const co=Math.cos(yaw),si=Math.sin(yaw);
    const p=(u:number,v:number,lift:number):Point=>[x+co*u-si*lift,y+v,z-si*u-co*lift];
    city.beam(dark,p(-w/2-0.09,0,0),p(w/2+0.09,0,0),0.36,h+0.15);
    city.quad(board,p(-w/2,-h/2,0.19),p(w/2,-h/2,0.19),p(w/2,h/2,0.19),p(-w/2,h/2,0.19),
      1,0.244,0,1-(variant+1)/4+0.003);
  }
  marquee(13.25,6.65,13.5,5.7,1.05,0.96,1);
  marquee(-13.18,7.64,42.0,5.8,1.10,-0.95,3);
  marquee(5.1,11.16,17.02,5.55,0.75,0,0);
  marquee(-4.8,11.15,49.02,5.7,0.75,0,2);

  for (const z of [19,51]) {
    const deck=54;
    city.box(dark,0,11.12,z,deck,1.21,2.58);
    city.box(shell,0,11.80,z,deck,0.28,3.68);
    city.box(recess,0,10.54,z,deck,0.13,2.4);
    for (const edge of [-1,1]) {
      city.box(shell,0,11.49,z+edge*1.77,deck,0.17,0.18);
      city.box(recess,0,10.87,z+edge*1.77,deck,0.19,0.18);
      for (let section=-25.2;section<26;section+=4.2) {
        if (Math.abs(section)>14 || Math.abs(section)<1) {
          city.box(stone,section,11.17,z+edge*1.77,3.97,0.59,0.14);
          city.box(trim,section+1.34,11.16,z+edge*1.85,0.06,0.53,0.05);
        } else {
          city.beam(brass,[section-1.92,10.94,z+edge*1.78],[section-0.05,11.44,z+edge*1.78],0.20,0.14);
          city.beam(shell,[section-0.05,11.44,z+edge*1.78],[section+1.93,10.94,z+edge*1.78],0.20,0.15);
          city.box(trim,section,11.15,z+edge*1.79,0.11,0.57,0.21);
        }
      }
      city.box(brass,0,10.81,z+edge*1.87,deck,0.18,0.08);
      city.box(trim,0,11.76,z+edge*1.89,deck,0.10,0.07);
      city.box(recess,0,11.97,z+edge*0.98,deck,0.12,0.10);
      for (let xx=-26;xx<27;xx+=2.45) {
        city.box(dark,xx,11.08,z+edge*1.86,0.075,0.77,0.055);
        if (Math.abs(xx)%5<2.5)
          city.box(warm,xx+0.64,10.81,z+edge*1.93,0.72,0.07,0.05);
      }
    }
    for (let xx=-26;xx<=26;xx+=1.60)
      city.box(trim,xx,10.56,z,0.10,0.16,3.28);
    for (const side of [-1,1]) {
      const px=side*15.1;
      city.prism(stone,chamfer(px,z,1.85,2.25,0.35),0,8.0);
      city.beam(stone,[px,7.35,z],[px+side*2.7,10.68,z],1.65,0.9);
      city.beam(stone,[px,7.35,z],[px-side*0.92,10.68,z],1.60,0.9);
      city.box(brass,px-side*0.89,4.65,z,0.12,6.5,0.52);
      city.box(dark,px,0.57,z,1.96,0.38,2.33);
    }
  }

  // A faceted guideway follows a sweeping elevated alignment. It makes the skyline
  // change with motion, and fills the upper corners even when looking along the avenue.
  const path: Point[] = [
    [-25,26,-31],[-15,25,-15],[-10.5,24,-2],[-8.8,23.6,9],[-8.0,23.5,20],[-6.5,24.3,32],
    [-3.0,25.1,44],[2.5,26.3,55],[10,27.5,64],[21,28.1,71],[34,28.4,77],[48,28.8,81],
  ];
  function offsetPath(offset:number): Point[] {
    return path.map((p,i)=>{
      const a=path[Math.max(0,i-1)], b=path[Math.min(path.length-1,i+1)];
      const dx=b[0]-a[0], dz=b[2]-a[2], len=Math.hypot(dx,dz);
      return [p[0]-dz/len*offset,p[1],p[2]+dx/len*offset];
    });
  }
  const rimA=offsetPath(-1.75), rimB=offsetPath(1.75);
  for (let i=1;i<path.length;i++) {
    const a=path[i-1], b=path[i];
    city.beam(dark,a,b,3.55,1.25);
    for (const rim of [rimA,rimB]) {
      const p=rim[i-1], q=rim[i];
      city.beam(brass,[p[0],p[1]-0.28,p[2]],[q[0],q[1]-0.28,q[2]],0.24,0.52);
      city.beam(shell,[p[0],p[1]+0.4,p[2]],[q[0],q[1]+0.4,q[2]],0.27,0.24);
    }
  }
  // Offset V-shaped brackets attach the upper guideway to the building structure.
  for (const [at,side] of [[3,-1],[8,1]]) {
    const p=path[at];
    city.beam(shell,[side*17,p[1]-7,p[2]-8], [p[0],p[1]-0.68,p[2]],1.1,1.2);
    city.beam(shell,[side*17,p[1]-7,p[2]+6], [p[0],p[1]-0.68,p[2]],1.1,1.2);
  }

  // A lift lantern and a sculptural observation ring break the orthogonal roofline.
  const lx=18.0, lz=29.5;
  city.prism(recess,ellipse(lx,lz,5.0,5.0),14.3,6.7);
  city.prism(glasses[2],ellipse(lx,lz,4.84,4.84),14.7,5.85);
  for (const y of [14.5,15,19.8,20.6,21.2])
    city.prism(y===21.2 ? brass : shell,ellipse(lx,lz,5.7,5.7),y,0.19);
  for (let i=0;i<10;i++) {
    const a = i/10*Math.PI*2;
    city.box(trim,lx+Math.sin(a)*2.51,17.6,lz+Math.cos(a)*2.51,0.13,5.7,0.13);
  }
  city.box(accent,-18.6,15.2,28.9,0.36,12.2,5);
  city.box(mint,lx,21.9,lz,0.14,1.2,0.14);

  // The asphalt, curbs and pavers sit slightly above this district-wide slab. It is
  // continuous under every street front and runs well beyond the visible blocks.
  const paving = city.finish('district-foundation','#c9c7b6',0.07,formTexture,8,8);
  city.quad(paving,[-290,-0.095,-248],[290,-0.095,-248],[290,-0.095,281],[-290,-0.095,281],72,66);

  // Additional city blocks close the avenue in both directions, including views
  // from the rooftop and the elevated homeward camera.
  for (const side of [-1,1]) {
    const entries: [number,number,number,number,number][] = [
      [-29,14,19,25,2],[-48,17,17,32,3],[-68,19,20,45,0],
      [107,16,23,27,1],[129,20,19,38,3],
    ];
    for (const [zz,w,d,h,t] of entries) {
      const xx=side*(14.5+w*0.5);
      city.prism(stone,chamfer(xx,zz,w,d,1.75),-0.08,4.93);
      city.prism(recess,chamfer(xx,zz,w+0.24,d+0.25,1.8),4.7,0.32);
      city.prism(glasses[side===1 ? 2 : 0],chamfer(xx,zz,w+0.10,d,1.75),5,4.4);
      city.prism(shell,chamfer(xx,zz,w+0.60,d+0.45,1.9),9.4,0.45);
      const streetEdge=xx-side*(w/2+0.13), first=zz-side*(d/2-1.8), last=zz+side*(d/2-1.8);
      const shop=(t+(side===1?2:0))%storefronts.length;
      city.quad(stores,[streetEdge,0.25,last],[streetEdge,0.25,first],[streetEdge,4.45,first],[streetEdge,4.45,last],
        1,0.122,0,1-(shop+1)/8+0.001);
      for (const offset of [-0.36,0,0.36]) {
        city.box(shell,streetEdge,2.4,zz+d*offset,0.48,4.8,0.26);
      }
      tower(xx+side*2,zz-1,w-2,d-2,9.7,h+side*2.2,(t+(side===1?1:0))%5,true);
    }
    tower(side*34,-88,19,20,0,55+(side===1?8:0),side<0?4:1,false);
    tower(side*57,-59,19,21,0,62+(side===1?12:0),side<0?1:2,false);
  }
  tower(-6,-99,18,22,0,57,4,true);
  tower(10,-119,22,18,0,70,2,false);
  tower(-28,-134,23,24,0,82,3,false);
  tower(28,-145,26,22,0,90,0,false);
  tower(-2,160,19,24,0,92,4,false);
  tower(7,194,26,24,0,99,2,false);

  // Bayport terminal is a circular transfer hall at the end of the return flight.
  // The heavier double-shell arch rests on a pair of service cores. Its opening
  // frames a shaded arrival hall and the stepped spire of the waterfront behind it.
  function terminalHoop(surface: Finish,cx:number,cy:number,cz:number,
    rx:number,ry:number,radial:number,depth:number,start:number,end:number,segments:number) {
    const around=10;
    const at=(theta:number,phi:number):Point=>[
      cx+Math.cos(theta)*(rx+radial*Math.cos(phi)),
      cy+Math.sin(theta)*(ry+radial*Math.cos(phi)),
      cz+depth*Math.sin(phi),
    ];
    for(let i=0;i<segments;i++){
      const a=start+(end-start)*i/segments, b=start+(end-start)*(i+1)/segments;
      for(let j=0;j<around;j++){
        const q0=j*2*Math.PI/around,q1=(j+1)*2*Math.PI/around;
        city.quad(surface,at(a,q0),at(a,q1),at(b,q1),at(b,q0));
      }
    }
  }
  const gateZ=-43;
  terminalHoop(dark,0,10.7,gateZ,11.1,10.0,1.30,1.28,-Math.PI*0.18,Math.PI*1.18,65);
  terminalHoop(brass,0,10.7,gateZ+1.12,11.45,10.23,0.38,0.33,-Math.PI*0.18,Math.PI*1.18,65);
  terminalHoop(shell,0,10.7,gateZ+1.0,10.12,9.06,0.27,0.38,-Math.PI*0.18,Math.PI*1.18,65);
  terminalHoop(enamel,0,10.7,gateZ-2.32,11.44,10.46,0.58,0.52,-Math.PI*0.16,Math.PI*1.16,64);
  for(let rib=0;rib<=22;rib++){
    const a=-0.14*Math.PI+rib/22*Math.PI*1.28;
    const xx=Math.cos(a)*11.18,yy=10.7+Math.sin(a)*10.15;
    city.beam(trim,[xx,yy,gateZ-2.50],[xx,yy,gateZ+1.22],0.14,0.22);
    if(rib>2 && rib<20 && rib%2===0)
      terminalHoop(warm,0,10.7,gateZ+1.53,11.23,10.08,0.055,0.05,a-0.035,a+0.035,3);
  }
  for(const side of [-1,1]) {
    const xx=side*10.15;
    city.prism(stone,chamfer(xx,gateZ-0.8,3.9,6.2,0.72),0,6.75);
    city.prism(recess,chamfer(xx,gateZ-0.8,4.3,6.55,0.8),0.37,0.57);
    city.prism(brass,chamfer(xx,gateZ-0.8,4.05,6.38,0.72),6.38,0.37);
    for(const zz of [gateZ-1.9,gateZ+0.4]) {
      city.box(enamel,xx-side*1.88,3.7,zz,0.29,5.50,0.68);
    }
    city.beam(shell,[side*10.7,8.15,gateZ-1],[side*16.8,4.3,gateZ-13],0.82,0.65);
  }
  // The backing hall is shaped like a wide, low passenger pavilion. Its projecting
  // roof and lit entrances remain visible through the arch at the end of the run.
  const concourse=chamfer(0,-65,39,15,3.2);
  city.prism(stone,concourse,0,1.20);
  city.prism(glasses[1],chamfer(0,-65,37.8,14.4,2.8),1.18,8.8);
  city.prism(recess,chamfer(0,-65,42.4,17.2,3.5),9.65,0.55);
  city.prism(ceramic,chamfer(0,-65,43.2,17.8,3.7),10.20,0.94);
  city.prism(brass,chamfer(0,-65,43.55,17.9,3.8),10.94,0.19);
  for(let col=-4;col<=4;col++){
    city.box(stone,col*3.86,5.35,-57.52,0.37,8.43,1.13);
    city.box(warm,col*3.86,8.90,-57.02,0.12,1.11,0.14);
    city.box(brass,col*3.86,1.50,-57.33,0.69,1.2,1.26);
  }
  for(let step=0;step<5;step++)
    city.box(ceramic,0,0.12+step*0.15,-54.22-step*0.56,30.6-step*0.17,0.25+step*0.15,0.70);

  const terminalName=city.finish('terminal-name','#ffffff',0.04,canvasTexture(scene,'terminal-name',1024,160,(ctx,w,h)=>{
    const plate=ctx.createLinearGradient(0,0,0,h);plate.addColorStop(0,'#314a49');plate.addColorStop(1,'#182f32');
    ctx.fillStyle=plate;ctx.fillRect(0,0,w,h);ctx.strokeStyle='#a8a17c';ctx.lineWidth=3;ctx.strokeRect(10,10,w-20,h-20);
    ctx.fillStyle='#eff0cc';ctx.textAlign='center';ctx.font='bold 65px sans-serif';ctx.fillText('B A Y P O R T',w/2,84);
    ctx.fillStyle='#dcb782';ctx.font='bold 19px monospace';ctx.fillText('A R R I V A L S    /    C O A S T A L   T E R M I N A L',w/2,123);
    ctx.fillStyle='#e3ad62';for(const x of [46,w-72])for(let j=0;j<3;j++)ctx.fillRect(x+j*7,48+j*8,4,46-j*13);
  }),1,1,false,0.24);
  city.box(dark,0,9.60,-55.85,13.0,2.0,0.45);
  city.quad(terminalName,[6.32,8.68,-55.59],[-6.32,8.68,-55.59],[-6.32,10.52,-55.59],[6.32,10.52,-55.59]);

  // The northern end overlooks an occupied terraced station square. A split canopy,
  // lit stone ribs and different tower heights give the rooftop a grounded horizon.
  const north=chamfer(0,116.5,54,13.2,3.2);
  city.prism(stone,north,0,2.20);
  city.prism(glasses[0],chamfer(0,116.5,52.6,12.3,3.1),2.20,6.8);
  city.prism(shell,chamfer(0,116.5,55.4,14.1,3.3),8.65,0.85);
  city.prism(brass,chamfer(0,116.5,55.6,14.2,3.4),9.45,0.16);
  for(let i=-5;i<=5;i++) {
    city.box(ceramic,i*4.51,5.78,110.19,0.48,7.45,0.94);
    city.box(mint,i*4.51,7.22,109.69,0.12,1.47,0.08);
  }
  for(let i=0;i<4;i++)
    city.box(stone,0,0.14+i*0.26,106.0+i*1.02,43.6-i*0.38,0.34+i*0.45,1.15);
  for(const side of [-1,1]){
    const xx=side*12.5;
    city.prism(recess,ellipse(xx,114.8,15.0,10.2,20),9.6,0.75);
    city.prism(glasses[side<0 ? 1 : 2],ellipse(xx,114.8,13.9,9.2,24),10.35,3.7);
    for (const y of [10.52,11.56,12.62,13.84])
      city.prism(y===10.52 ? brass : trim,ellipse(xx,114.8,14.15,9.42,24),y,0.13);
    for (let bay=0;bay<13;bay++) {
      const a=bay*Math.PI*2/13;
      city.box(enamel,xx+Math.cos(a)*6.97,12.11,114.8+Math.sin(a)*4.62,0.23,3.55,0.26);
    }
    city.prism(shell,ellipse(xx,114.8,14.7,9.8,24),13.85,0.36);
  }

  city.commit();
}
