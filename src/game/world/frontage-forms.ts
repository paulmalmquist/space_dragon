import { Color3, Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { MaterialPluginBase } from '@babylonjs/core/Materials/materialPluginBase';
import type { Material } from '@babylonjs/core/Materials/material';
import type { MaterialDefines } from '@babylonjs/core/Materials/materialDefines';
import type { Scene } from '@babylonjs/core/scene';
import type { Kit, Group } from './kit';

export type Point = [number, number, number];

/** A static, flat-shaded batch. All repeated courses, mouldings, blinds and
 * wheel spokes share one vertex buffer per finish and cutaway group. */
export class FrontageForms {
  private xyz: number[] = [];
  private rgba: number[] = [];
  private triangles: number[] = [];
  private tones = new Map<string, Color3>();

  face(color: string, corners: Point[], tint = 1) {
    const index = this.xyz.length / 3;
    let c = this.tones.get(color);
    if (!c) {
      c = Color3.FromHexString(color).toLinearSpace();
      this.tones.set(color, c);
    }
    for (const p of corners) {
      this.xyz.push(...p);
      this.rgba.push(c.r * tint, c.g * tint, c.b * tint, 1);
    }
    for (let i = 1; i < corners.length - 1; i++) this.triangles.push(index, index + i + 1, index + i);
  }

  /** Join two equal sections. Wind both loops counterclockwise looking back from end b. */
  extrusion(a: Point[], b: Point[], color: string, caps = true, tint = 1) {
    if (caps) {
      this.face(color, a.slice().reverse(), tint);
      this.face(color, b, tint);
    }
    for (let i = 0; i < a.length; i++) {
      const j = (i + 1) % a.length;
      this.face(color, [a[i], a[j], b[j], b[i]], tint);
    }
  }

  box(p: Point, span: Point, color: string, tint = 1) {
    const [x, y, z] = p;
    const a = span[0] / 2, b = span[1] / 2, c = span[2] / 2;
    const loop = (X: number): Point[] => [[X, y - b, z - c], [X, y + b, z - c], [X, y + b, z + c], [X, y - b, z + c]];
    this.extrusion(loop(x - a), loop(x + a), color, true, tint);
  }

  /** A section along an arbitrary axis. Octagons work well for conduit
   * and continuous rainwater pipes, four sides for diagonal joinery. */
  bar(start: Point, end: Point, radius: number, color: string, count = 8, far = radius) {
    const a = Vector3.FromArray(start), b = Vector3.FromArray(end);
    const axis = b.subtract(a).normalize();
    const u = Vector3.Cross(axis, Math.abs(axis.y) > .96 ? Vector3.Right() : Vector3.Up()).normalize();
    const v = Vector3.Cross(axis, u);
    const loop = (p: Vector3, r: number): Point[] => Array.from({ length: count }, (_, i) => {
      const t = i * 2 * Math.PI / count;
      const q = p.add(u.scale(Math.cos(t) * r)).add(v.scale(Math.sin(t) * r));
      return [q.x, q.y, q.z];
    });
    this.extrusion(loop(a, radius), loop(b, far), color);
  }

  submit(scene: Scene, kit: Kit, material: Material, group: Group, cast = false) {
    const normals: number[] = [];
    VertexData.ComputeNormals(this.xyz, this.triangles, normals);
    const data = new VertexData();
    data.positions = this.xyz;
    data.normals = normals;
    data.colors = this.rgba;
    data.indices = this.triangles;
    const mesh = new Mesh('home.street.' + material.name, scene);
    data.applyToMesh(mesh);
    kit.add(mesh, material, group, cast);
  }
}

/** Local sconces, ceiling bounce and driveway contact in the same space as
 * the architectural details. Avoid adding direct lights to the whole scene. */
class EntrySpill extends MaterialPluginBase {
  constructor(material: PBRMaterial) { super(material, 'EntrySpill', 190, { ENTRY_SPILL: 0 }, true, true); }
  getClassName() { return 'EntrySpill'; }
  prepareDefines(defines: MaterialDefines) {
    // Different code paths need different effect cache keys.
    const finish = this._material.name;
    Object.assign(defines, { ENTRY_SPILL: finish === 'street.tint' ? 3 : finish === 'street.clearcoat' ? 2 : 1 });
  }
  getCustomCode(stage: string) {
    if (stage !== 'fragment') return null;
    // A coarse sky/roof reflection follows the viewer across the windscreen.
    // Keep this branch off masonry, landscape and rubber shaders.
    const glass = this._material.name === 'street.tint';
    const paint = this._material.name === 'street.clearcoat';
    if (glass || paint) return {
      CUSTOM_FRAGMENT_BEFORE_FINALCOLORCOMPOSITION: `
        vec3 reflectionDir = reflect(-viewDirectionW,normalW);
        float fresnel = pow(1. - clamp(dot(viewDirectionW,normalW),.0,1.),3.);
        float roof = .15+.11*abs(sin(6.*reflectionDir.z+3.*reflectionDir.x));
        float skyView = smoothstep(roof-.028,roof+.025,reflectionDir.y);
        float gleam = smoothstep(.91,1.,sin(9.*reflectionDir.z+4.*reflectionDir.x+6.*reflectionDir.y));
        vec3 reflected = mix(vec3(.007,.011,.019),vec3(.108,.18,.29),skyView);
        reflected += vec3(.19,.15,.10) * gleam * (1. - smoothstep(.15,.5,abs(reflectionDir.y-.27)));
        float signalRed = smoothstep(.29,.5,surfaceAlbedo.r-surfaceAlbedo.b);
        finalDiffuse += reflected * (${glass ? '.39' : '.21'} + .48*fresnel);
        finalDiffuse += surfaceAlbedo * (vec3(.13,.15,.19) + signalRed * vec3(.46,.16,.12));
      `,
    };
    return {
      CUSTOM_FRAGMENT_BEFORE_FINALCOLORCOMPOSITION: `
        vec3 streetP = vPositionW;
        vec3 frontLight = vec3(.074,.09,.118);
        if (abs(streetP.x+17.6) < 5.2 && abs(streetP.z-3.) < 7.) {
          float nearestZ = streetP.z < .7 ? -.48 : (streetP.z < 2.615 ? 1.88 : (streetP.z < 5.825 ? 3.35 : 8.3));
          vec3 toLamp = vec3(-17.79,1.87,nearestZ) - streetP;
          float reach = dot(toLamp,toLamp);
          float facing = max(.16, dot(normalW,normalize(toLamp)));
          float wash = (.22+.68*facing)/(.18+reach) * (1.-smoothstep(4.,8.,reach));
          vec3 toPorch = vec3(-18.01,2.56,.70) - streetP;
          float down = max(.0,toPorch.y) * inversesqrt(.06+dot(toPorch,toPorch));
          wash += (1.45 * down * down + .32)/(.63+dot(toPorch,toPorch));
          vec3 toBay = vec3(-17.,2.25,5.8) - streetP;
          wash += .88 * max(.0,dot(normalW,normalize(toBay)))/(.5+dot(toBay,toBay));
          frontLight += vec3(1.,.58,.295)*wash;
          if (streetP.y < .10) {
            vec2 underVan = max(abs(streetP.xz-vec2(-20.4,5.45))-vec2(1.83,.69),vec2(0.));
            float carContact = .15 + .85 * smoothstep(.01,.69,dot(underVan,underVan));
            frontLight *= carContact;
            finalDiffuse *= carContact;
          }
          // Occlusion just below the roof edge and along the low planting beds.
          float eaves = max(.0, 4.94 - .36*abs(streetP.z-3.) - streetP.y);
          float shelter = (1. - smoothstep(.0,.65,eaves)) * (1. - smoothstep(.05,.38,abs(streetP.x+17.5)));
          frontLight *= 1. - .72*shelter;
          finalDiffuse *= 1. - .68*shelter;
          // Restrict transmitted light to the glass behind the two sets of blinds.
          if (abs(streetP.x+17.67) < .006 && abs(streetP.y-1.53) < .605 &&
              (abs(streetP.z+1.79) < .652 || abs(streetP.z-2.62) < .312)) {
            frontLight += vec3(.89,.52,.31);
          }
        }
        if (streetP.z < -24.) {
          float pier = abs(mod(streetP.x+29.6,7.2)-3.6);
          float height = streetP.y-1.84;
          float reach = pier*pier + height*height + pow(abs(streetP.z+35.46),2.);
          frontLight += vec3(.74,.46,.25)/(.22+reach);
          float marker = max(.0,1. - .14 * length(streetP.xz-vec2(-20.1,-25.8)));
          frontLight += vec3(.45,.31,.20)*marker;
          if (abs(streetP.y-4.34) < .745 && abs(streetP.z+38.2745) < .003) {
            frontLight += vec3(4.,1.41,.45);
          }
        }
        finalDiffuse += surfaceAlbedo * frontLight;
      `,
    };
  }
}

export function streetFinish(scene: Scene, name: string, roughness: number, metallic = 0) {
  const m = new PBRMaterial('street.' + name, scene);
  m.metallic = metallic;
  m.roughness = roughness;
  m.twoSidedLighting = true; m.backFaceCulling = false;
  new EntrySpill(m);
  return m;
}
