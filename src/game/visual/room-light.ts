import { Constants } from '@babylonjs/core/Engines/constants';
import { VertexBuffer } from '@babylonjs/core/Buffers/buffer';
import { RawTexture3D } from '@babylonjs/core/Materials/Textures/rawTexture3D';
import { Texture } from '@babylonjs/core/Materials/Textures/texture';
import { MaterialPluginBase } from '@babylonjs/core/Materials/materialPluginBase';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { MaterialDefines } from '@babylonjs/core/Materials/materialDefines';
import type { UniformBuffer } from '@babylonjs/core/Materials/uniformBuffer';
import type { Scene } from '@babylonjs/core/scene';
import type { AbstractMesh } from '@babylonjs/core/Meshes/abstractMesh';
import { Vector3 } from '@babylonjs/core/Maths/math';

// 5 cm cells, in the same space as the home kit. Rebuild once at room assembly,
// including the individually drawn walls even if the practice camera hides one.
const X = 360, Y = 60, Z = 248;
const origin = new Vector3(-17.7, -.15, -3.2);
const cellsPerMetre = 20;

/** Sample triangle strips densely enough to retain gaps in rails and shelving.
 * Only the static room participates, never the moving actors or animated screen. */
function rasterize(mesh: AbstractMesh, field: Uint8Array) {
  const positions = mesh.getVerticesData(VertexBuffer.PositionKind), indices = mesh.getIndices();
  if (!positions || !indices) return;
  const world = mesh.computeWorldMatrix(true);
  const points = new Float32Array(positions.length);
  const p = new Vector3();
  for (let i = 0; i < positions.length; i += 3) {
    Vector3.TransformCoordinatesFromFloatsToRef(positions[i], positions[i + 1], positions[i + 2], world, p);
    p.subtractInPlace(origin).scaleInPlace(cellsPerMetre).toArray(points, i);
  }
  for (let i = 0; i < indices.length; i += 3) {
    const a = indices[i] * 3, b = indices[i + 1] * 3, c = indices[i + 2] * 3;
    const ax = points[a], ay = points[a + 1], az = points[a + 2];
    const bx = points[b] - ax, by = points[b + 1] - ay, bz = points[b + 2] - az;
    const cx = points[c] - ax, cy = points[c + 1] - ay, cz = points[c + 2] - az;
    const n = Math.ceil(1.4 * Math.max(1, Math.abs(bx), Math.abs(by), Math.abs(bz), Math.abs(cx), Math.abs(cy), Math.abs(cz)));
    for (let row = 0; row <= n; row++) {
      const u = row / n;
      for (let col = 0; col <= n - row; col++) {
        const v = col / n;
        const x = Math.floor(ax + u * bx + v * cx);
        const y = Math.floor(ay + u * by + v * cy);
        const z = Math.floor(az + u * bz + v * cz);
        if (x >= 0 && y >= 0 && z >= 0 && x < X && y < Y && z < Z) field[x + X * (y + Y * z)] = 255;
      }
    }
  }
}

// Sliding box filters accumulate nearby coverage at constant work per cell.
function blur(source: Uint8Array, dest: Uint8Array, stride: number, length: number, radius: number) {
  const span = stride * length;
  for (let slab = 0; slab < source.length; slab += span) {
    for (let base = slab; base < slab + stride; base++) {
      let sum = 0;
      for (let i = 0; i < radius; i++) sum += source[base + i * stride];
      for (let i = 0; i < length; i++) {
        if (i + radius < length) sum += source[base + (i + radius) * stride];
        if (i > radius) sum -= source[base + (i - radius - 1) * stride];
        dest[base + i * stride] = Math.round(sum / (radius * 2 + 1));
      }
    }
  }
}

class BouncedLight extends MaterialPluginBase {
  private readonly cells: RawTexture3D;
  constructor(material: PBRMaterial, cells: RawTexture3D) {
    super(material, 'HomeIrradiance', 180, { HOME_IRRADIANCE: false }, true, true);
    this.cells = cells;
  }
  // Keep the effect cache separate from plain plaster, metal and stone
  // elsewhere on the block, even when both materials use the same textures.
  getClassName() { return 'HomeIrradiance'; }
  prepareDefines(defines: MaterialDefines) { Object.assign(defines, { HOME_IRRADIANCE: true }); }
  getSamplers(names: string[]) { names.push('roomCells'); }
  bindForSubMesh(buffer: UniformBuffer) { buffer.setTexture('roomCells', this.cells); }
  getCustomCode(stage: string) {
    if (stage !== 'fragment') return null;
    return {
      CUSTOM_FRAGMENT_DEFINITIONS: 'uniform highp sampler3D roomCells;',
      CUSTOM_FRAGMENT_BEFORE_FINALCOLORCOMPOSITION: `
        // Two samples along the outward normal avoid darkening the surface itself.
        vec3 roomP = vPositionW;
        vec3 roomUV = (roomP - vec3(${origin.x}, ${origin.y}, ${origin.z})) * ${cellsPerMetre}. / vec3(${X}.,${Y}.,${Z}.);
        vec3 roomN = geometricNormalW / vec3(${X}.,${Y}.,${Z}.);
        float nearCoverage = texture(roomCells, roomUV + 2.25 * roomN).r;
        float broadCoverage = texture(roomCells, roomUV + 4.6 * roomN).r;
        float cavity = clamp(nearCoverage * 1.68 + broadCoverage * 2.06 - .145, 0., .69);
        float inside = (1.-smoothstep(-.56,.08,roomP.x))*(1.-smoothstep(2.91,3.08,abs(roomP.z)));
        float shop = smoothstep(2.92,3.07,roomP.z)*(1.-smoothstep(-10.61,-10.29,roomP.x));
        float hall = (1.-smoothstep(-13.59,-13.21,roomP.x))*(1.-shop);
        inside=max(inside,shop);
        float ceiling = smoothstep(2.12,2.49,roomP.y);
        vec3 fixture = roomP - vec3(-3.6,2.30,-1.1);
        float scatter = .51 / (.51 + dot(fixture,fixture));
        vec3 lantern = roomP - vec3(-.055,2.056,sign(roomP.z)*2.456);
        float porch = (1.-inside) * .22 / (.076 + dot(lantern,lantern));
        finalDiffuse += surfaceAlbedo * (vec3(1.,.54,.24) * (porch + scatter * (.45 + .64 * ceiling))
                       + inside * vec3(.093,.053,.023));
        // Three recessed sources in the extension. Use local surface light
        // instead of expanding the light list for every object on the block.
        if (roomP.x < -6.) {
          vec3 l1 = vec3(-12.12,2.54,1.18) - roomP;
          vec3 l2 = vec3(-9.15,2.54,1.18) - roomP;
          vec3 l3 = vec3(-10.44,2.54,-1.41) - roomP;
          float beam = max(0.,dot(normalW,normalize(l1)))/(dot(l1,l1)+.72)
                     + max(0.,dot(normalW,normalize(l2)))/(dot(l2,l2)+.72)
                     + max(0.,dot(normalW,normalize(l3)))/(dot(l3,l3)+.72);
          float under = max(0.,1.-abs(roomP.z-2.66)*2.)*max(0.,1.-abs(roomP.y-1.41)*2.05);
          float wing = smoothstep(6.65,7.98,-roomP.x)*(1.-shop)*(1.-hall);
          finalDiffuse += surfaceAlbedo * wing * (vec3(.155,.122,.092)
            + vec3(1.,.745,.506)*(1.32*beam + under*.91 + .31*ceiling/(.4+min(dot(l1,l1),min(dot(l2,l2),dot(l3,l3))))));
        }
        if (hall > 0.) {
          vec3 foyer = vec3(-15.33,2.54,0.) - roomP;
          float radius2 = dot(foyer,foyer);
          float key = max(0.,dot(normalW,normalize(foyer)))/(1.28+radius2);
          float bounce = .64*ceiling/(.51+radius2);
          finalDiffuse += surfaceAlbedo * hall*(vec3(.165,.127,.092) +
            vec3(1.,.72,.46)*(2.04*key + bounce));
        }
        if (shop > 0.) {
          // Nearest point on each fluorescent strip, with a soft wall wash.
          vec3 a=vec3(clamp(roomP.x,-13.03,-11.55),2.45,4.39)-roomP;
          vec3 b=a+vec3(0.,0.,2.86);
          float lane=max(0.,dot(normalW,normalize(a)))/(.91+dot(a,a))
                    +max(0.,dot(normalW,normalize(b)))/(.91+dot(b,b));
          float wash=.25*ceiling/(.4+min(dot(a,a),dot(b,b)));
          float driveway=smoothstep(14.2,17.32,-roomP.x);
          finalDiffuse+=surfaceAlbedo*shop*(vec3(.134,.143,.157) + vec3(1.,.94,.81)*(1.61*lane + wash)
               + vec3(.062,.102,.168)*driveway);
        }
        finalDiffuse *= 1.-cavity*inside;
        #ifdef REFLECTION
          finalIrradiance *= (1. - inside*.49) * (1.-cavity*inside);
          finalRadianceScaled *= 1. - inside*.74;
        #endif
      `,
    };
  }
}

const interior = /^(home\.(details|hardware|tile|worktop|runner)|block\.sofa|family\..+)$/;
export function addRoomLight(scene: Scene) {
  const field = new Uint8Array(X * Y * Z);
  const scratch = new Uint8Array(field.length);
  const surfaces = new Set<PBRMaterial>();
  for (const mesh of scene.meshes) {
    const mat = mesh.material;
    if (!(mat instanceof PBRMaterial) || !interior.test(mat.name)) continue;
    surfaces.add(mat);
    rasterize(mesh, field);
  }
  for (const radius of [1, 2]) {
    blur(field, scratch, 1, X, radius);
    blur(scratch, field, X, Y, radius);
    blur(field, scratch, X * Y, Z, radius);
    field.set(scratch);
  }
  const volume = new RawTexture3D(field, X, Y, Z, Constants.TEXTUREFORMAT_RED, scene, false, false, Texture.BILINEAR_SAMPLINGMODE);
  volume.name = 'home.ambient-coverage';
  volume.wrapU = volume.wrapV = volume.wrapR = Texture.CLAMP_ADDRESSMODE;
  for (const material of surfaces) new BouncedLight(material, volume);
}
