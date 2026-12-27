import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import type { Scene } from '@babylonjs/core/scene';
import { HOME_BLOCK, SHORE_X } from '../traversal/home-block';
import type { Kit } from './kit';

type Triple = [number, number, number];
const bank = 66;
const halfLength = 152;

/**
 * Only the distant silhouette of the opposite street is known. The houses have
 * independent setbacks, hipped roofs, projecting wings and screened lanais.
 * One static buffer with baked dusk colours keeps this out of the shadow pass.
 */
export function addLakeShore(scene: Scene, kit: Kit) {
  let seed = 721;
  const random = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
  const positions: number[] = [], colors: number[] = [], indices: number[] = [], uvs: number[] = [];
  const shade = (c: Triple, k: number): Triple => [c[0] * k, c[1] * k, c[2] * k];
  const iron: Triple = [.013, .018, .029], hedge: Triple = [.008, .017, .021];
  const trim: Triple = [.134, .14, .148];
  const windows: { z: number; power: number }[] = [];

  function panel(c: Triple, a: Triple, b: Triple, d: Triple, e?: Triple, top = c, tree = -1) {
    const start = positions.length / 3;
    const vertex = (p: Triple, color: Triple, u: number, v: number) => {
      positions.push(...p);
      colors.push(...color, 1);
      uvs.push(tree < 0 ? -1 : (tree + u) / 4, v * .8);
    };
    vertex(a, c, 0, 1); vertex(b, c, 1, 1); vertex(d, top, 1, 0);
    indices.push(start, start + 1, start + 2);
    if (e) {
      vertex(e, top, 0, 0);
      indices.push(start, start + 2, start + 3);
    }
  }
  function face(x: number, bottom: number, top: number, z: number, width: number, c: Triple, upper = c, tree = -1) {
    const l = z - width / 2, r = z + width / 2;
    panel(c, [x,bottom,l], [x,bottom,r], [x,top,r], [x,top,l], upper, tree);
  }
  function villa(x: number, z: number, width: number, depth: number, stories: number, wall: Triple, tile: Triple) {
    const y = .59 + stories * 3.04, end = x + depth;
    const left = z - width / 2, right = z + width / 2;
    // Window reveals and eave shade are baked into the facade, including both returns.
    face(x, .42, y, z, width, shade(wall, .65), wall);
    for (const side of [left, right]) {
      panel(shade(wall, .43), [x,.42,side], [end,.42,side], [end,y,side], [x,y,side], shade(wall,.68));
    }
    face(x - .02, y - .35, y, z, width, wall, shade(wall, .18));
    const a: Triple = [x - .48, y, left - .4], b: Triple = [x - .48, y, right + .4];
    const d: Triple = [end + .38, y, right + .4], e: Triple = [end + .38, y, left - .4];
    const peak = y + Math.min(width, depth) * .189;
    const p: Triple = [x + depth / 2, peak, left + width * .31];
    const q: Triple = [p[0], peak, right - width * .31];
    panel(tile, a,b,q,p, shade(tile,1.43));
    panel(tile, d,e,p,q);
    panel(shade(tile,.63), e,a,p);
    panel(shade(tile,1.7), b,d,q);
    face(x - .48, y - .16, y, z, width + .8, iron, trim);
    const n = Math.max(2, Math.floor(width / 2.86));
    for (let floor = 0; floor < stories; floor++) {
      for (let i = 0; i < n; i++) {
        const mid = left + width * (i + .5) / n;
        const w = i === 1 && !floor ? 2.25 : 1.32;
        const sill = (w > 2 ? .68 : 1.49) + floor * 3.04, head = 2.94 + floor * 3.04;
        const light = random() < .38 ? .28 + random() * .67 : 0;
        const glass: Triple = light ? [light, light * (.43 + random() * .23), light * .217] : [.012,.028,.046];
        if (light) windows.push({ z: mid, power: light });
        face(x - .045, sill - .11, head + .1, mid, w + .22, shade(trim,.56));
        face(x - .07, sill, head, mid, w, shade(glass,.58), glass);
        face(x - .09, sill, head, mid, .089, iron);
        face(x - .095, head - .42, head - .35, mid, w, iron);
      }
    }
  }
  function lanai(x: number, z: number, w: number) {
    const height = 3.18, peak = 4.49;
    for (let i = 0; i <= 4; i++) {
      const p = z - w / 2 + w * i / 4;
      const top = height + (peak - height) * (1 - Math.abs(i - 2) / 2);
      face(x, .51, top, p, .094, trim);
    }
    for (const s of [-1, 1]) {
      const edge = z + s * w / 2;
      panel(trim, [x,height,edge], [x,peak,z], [x,peak+.13,z], [x,height+.13,edge]);
      panel(iron, [x,height,edge], [x+4,height,edge], [x+4,peak,z], [x,peak,z]);
      panel(iron, [x,height,edge], [x+4,height,edge], [x+4,height+.14,edge], [x,height+.14,edge]);
    }
    face(x, height - .11, height, z, w, iron);
    face(x, .4, .94, z, w, iron);
  }

  panel(hedge, [bank,-.48,-halfLength], [bank,-.48,halfLength], [bank+8,.61,halfLength], [bank+8,.61,-halfLength], [.032,.054,.044]);
  panel(hedge, [bank+8,.61,-halfLength], [bank+8,.61,halfLength], [115,.61,halfLength], [115,.61,-halfLength]);
  for (let i = -8; i <= 8; i++) {
    const z = i * 17.6 + random() * 2, x = bank + 11 + random() * 4;
    const width = 11.7 + random() * 3.3;
    const stucco: Triple = [.105 + random() * .072, .111 + random() * .058, .122 + random() * .045];
    const clay: Triple = random() < .53 ? [.079,.04,.036] : [.043,.045,.059];
    villa(x, z, width, 8 + random() * 3, i % 3 === 0 || i === -4 ? 2 : 1, stucco, clay);
    if (i % 3) lanai(x - 3.7, z + .95, 7 + random());
    else villa(x - 2.77, z - 3.27, 5.7, 4, 1, shade(stucco, .85), clay);
    for (let k = 0; k < 5; k++) {
      const h = 1.6 + random() * 1.8;
      face(x-4.2-random(), .5, h, z + 6 + random()*4, h*1.37, hedge, [.03,.046,.043], k%3);
    }
    const palm = i % 2 ? 8 + random() * 6 : 5 + random() * 4;
    face(x - 2, .55, palm, z - 7.8, palm * .82, iron, [.012,.018,.024], 3);
  }
  // Overlap several rows for parallax. A pair of close, low hedges masks foundations.
  for (let i = 0; i < 93; i++) {
    const z = -halfLength + random() * 4 + 3.3 * i;
    const h = 7.2 + random() * 9 + Math.sin(z * .15);
    face(91 + random()*13, .43, h, z, h * (1.05 + random() * .47), hedge, [.016,.03,.038], i % 3);
  }
  const atlas = shoreTexture(scene, random, windows);
  const shore = new Mesh('lake.shoreline', scene);
  const vertices = new VertexData();
  Object.assign(vertices, { positions, indices, colors, uvs });
  vertices.applyToMesh(shore);
  const terrain = new ShaderMaterial('lake.houses', scene, {
    vertexSource: `
      attribute vec3 position;
      attribute vec4 color;
      attribute vec2 uv;
      uniform mat4 worldViewProjection;
      uniform vec3 cameraPosition;
      varying vec3 paint;
      varying vec2 coord;
      void main() {
        coord = uv;
        // Low lake mist. Preserve the dark crowns and individual points of light
        // that the much denser near-field fog would entirely obscure.
        float fog = smoothstep(18., 195., length(position - cameraPosition));
        paint = mix(color.rgb, vec3(.033,.045,.074), fog*.64);
        gl_Position = worldViewProjection * vec4(position, 1.);
      }`,
    fragmentSource: `
      precision highp float;
      uniform sampler2D atlas;
      varying vec3 paint;
      varying vec2 coord;
      void main(){
        vec4 leaf = texture2D(atlas,coord);
        if (coord.x >= 0. && leaf.a < .48) discard;
        gl_FragColor = vec4(paint * (coord.x < 0. ? 1. : .53 + leaf.r*.49), 1.);
      }`,
  }, { attributes: ['position','color','uv'], uniforms: ['worldViewProjection','cameraPosition'], samplers: ['atlas'] });
  terrain.backFaceCulling = false;
  terrain.setTexture('atlas', atlas);
  kit.add(shore, terrain, 'world', false);
  reflections(scene, kit, atlas);
}

/** Four cutouts share the upper part of the atlas. Its bottom strip records
 * radiance by lakeside position so a reflection stays under its own window. */
function shoreTexture(scene: Scene, random: () => number, windows: { z: number; power: number }[]) {
  const texture = new DynamicTexture('lake.crowns', { width: 2048, height: 512 }, scene, true);
  texture.wrapU = texture.wrapV = DynamicTexture.CLAMP_ADDRESSMODE;
  const ctx = texture.getContext() as unknown as CanvasRenderingContext2D;
  ctx.scale(2, 2);
  ctx.fillStyle = '#666';
  for (let k = 0; k < 3; k++) {
    const x = k * 256 + 128;
    ctx.fillRect(x - 11, 97, 22, 108);
    for (let i = 0; i < 37; i++) {
      const a = i * 2.4;
      const radius = Math.sqrt(i / 37);
      const u = x + 84 * radius * Math.cos(a), v = 101 + (59 + k * 5) * radius * Math.sin(a);
      const size = 19 + random() * 14;
      ctx.fillStyle = random() < .5 ? '#666' : '#aaa';
      ctx.beginPath();
      ctx.arc(u,v,size,0,Math.PI*2);
      ctx.fill();
      for (let j = 0; j < 55; j++) {
        const b = j * 2.4, r = size * (.84 + random() * .49);
        ctx.fillRect(u + r * Math.cos(b) - 2, v + r * Math.sin(b) - 2, random() * 6 + 1, random() * 6 + 1);
      }
    }
  }
  ctx.strokeStyle = '#888';
  ctx.lineWidth = 5;
  ctx.beginPath();
  ctx.moveTo(887,205);
  ctx.quadraticCurveTo(897,120,893,74);
  ctx.stroke();
  for (let i = 0; i < 18; i++) {
    const a = i * 2.4, length = 58 + random() * 42;
    const dx = Math.cos(a) * length, dy = Math.sin(a) * 54 - 17;
    const droop = 25 + random() * 35;
    ctx.beginPath();
    for (let j = 0; j < 39; j++) {
      const t = j / 38;
      const x = 893 + dx * t, y = 74 + dy * t + droop * t * t;
      const width = 13 * Math.sin(t * 3.14) * (.5 + random() * .6);
      ctx.moveTo(x, y);
      ctx.lineTo(x + dx * .08 + width * Math.sin(a), y + width);
    }
    ctx.lineWidth = 1.65;
    ctx.stroke();
  }
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = 'black';
  ctx.fillRect(0,420,2048,92);
  ctx.globalCompositeOperation = 'lighter';
  for (const { z, power } of windows) {
    const u = (z / halfLength + 1) * 1024;
    const glow = ctx.createLinearGradient(u - 22,0,u + 22,0);
    for (const [stop,k] of [[0,0],[.28,.15],[.5,1],[.72,.15],[1,0]]) {
      glow.addColorStop(stop, 'rgba(255,159,81,' + power * k + ')');
    }
    ctx.fillStyle = glow;
    ctx.fillRect(u - 22,420,44,92);
  }
  texture.update(false);
  return texture;
}

/** A thin additive layer leaves the original lake, moon and traversal intact.
 * Project the sight line back to the window strip and vary it across wavelets. */
function reflections(scene: Scene, kit: Kit, atlas: DynamicTexture) {
  const ground = MeshBuilder.CreateGround('lake.reflections', { width: bank - SHORE_X, height: 226 }, scene);
  ground.position.set((bank + SHORE_X) / 2, HOME_BLOCK.water[0].surface + .024, 0);
  const material = new ShaderMaterial('lake.glints', scene, {
    vertexSource: `
      attribute vec3 position;
      uniform mat4 world, worldViewProjection;
      varying vec3 lake;
      void main() {
        lake = (world * vec4(position,1.)).xyz;
        gl_Position = worldViewProjection * vec4(position,1.);
      }`,
    fragmentSource: `
      precision highp float;
      varying vec3 lake;
      uniform sampler2D atlas;
      uniform vec3 cameraPosition;
      void main() {
        vec3 ray = lake - cameraPosition;
        if (ray.x < .1 || ray.y >= 0.) discard;
        float ripple = sin(lake.x*8.6 + 3.4*sin(lake.z*2.3 + lake.x*1.2)) *
                       sin(lake.x*4.1 + 1.3*cos(lake.z*3.7 - lake.x*.22));
        float z = cameraPosition.z + ray.z * (78.-cameraPosition.x) / ray.x;
        float projected = (z + ripple * 2.8) / ${(2*halfLength).toFixed(1)} + .5;
        vec3 light = texture2D(atlas,vec2(projected,.91)).rgb;
        float falloff = smoothstep(.0,.24,ray.x/(78.-cameraPosition.x));
        float glitter = .09 + .76 * smoothstep(.03,.82,ripple);
        vec3 sky = vec3(.064,.068,.106) * (.79 + .14*ripple);
        gl_FragColor = vec4((sky + light * glitter * .88) * falloff, 1.);
      }`,
  }, { attributes: ['position'], uniforms: ['world','worldViewProjection','cameraPosition'], samplers: ['atlas'], needAlphaBlending: true });
  material.setTexture('atlas', atlas);
  material.alphaMode = 1; // Engine.ALPHA_ADD
  material.disableDepthWrite = true;
  kit.add(ground, material, 'world', false);
}
