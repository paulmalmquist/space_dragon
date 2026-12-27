import { Constants } from '@babylonjs/core/Engines/constants.js';
import { Vector3, Vector4 } from '@babylonjs/core/Maths/math.vector.js';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import type { Scene } from '@babylonjs/core/scene.js';
import { contactDrawing } from '../visual/dragon-signal.ts';
import { TAU } from './forge-parts.ts';

function light(scene: Scene, name: string, vertexSource: string, fragmentSource: string) {
  const mesh = new Mesh('forge.' + name, scene);
  const ink = new ShaderMaterial('forge.' + name, scene, { vertexSource, fragmentSource }, {
    attributes: ['position', 'normal', 'uv', 'color'],
    uniforms: ['worldView', 'projection', 'cue', 'origin', 'target', 'socket'],
    needAlphaBlending: true,
  });
  ink.alphaMode = Constants.ALPHA_PREMULTIPLIED_PORTERDUFF;
  ink.backFaceCulling = false;
  ink.disableDepthWrite = true;
  mesh.material = ink;
  mesh.isPickable = false;
  return { mesh, ink };
}

/** Reuse the Core's exact drawing. Only the wing hinge moves. Stroke ribbons
 * derive their normal from the deformed segment in camera space. */
export function projection(scene: Scene) {
  const { mesh, ink } = light(scene, 'unfold', `
    precision highp float;
    attribute vec3 position, normal;
    attribute vec4 color;
    attribute vec2 uv;
    uniform mat4 worldView, projection;
    uniform vec4 cue;
    varying vec4 pigment;
    varying vec4 local;
    vec3 pose(vec3 p) {
      if (position.y < -.68) {
        p.y = -.69 + (p.y + .69) * .47;
      } else if (abs(position.z) > .25 && position.y > .0) {
        float s = sign(p.z);
        float hinge = abs(p.z) - .18;
        float a = -.26 * (1. - cue.y) - .051 * s + .024 * sin(1.6 * cue.x);
        p.yz = vec2(p.y * cos(a) + hinge * sin(a),
          s * (.18 + (hinge * cos(a) - p.y * sin(a)) * (.49 + .49 * cue.y)));
      }
      return p;
    }
    void main() {
      vec3 p = pose(position);
      vec4 v = worldView * vec4(p, 1.);
      vec2 d = (worldView * vec4((pose(position + normal * .01) - p) * 100., 0.)).xy;
      v.xy += vec2(-d.y, d.x) * inversesqrt(max(dot(d,d), .00001)) * uv.x * uv.y * 2.52;
      gl_Position = projection * v;
      pigment = color;
      local = vec4(p, uv.x);
    }`, `
    precision highp float;
    uniform vec4 cue;
    varying vec4 pigment, local;
    void main() {
      float edge = (.78 * (1. - smoothstep(.11, .5, abs(local.w)))) + (.22 * (1. - smoothstep(.0, 1., abs(local.w))));
      float scan = 1. - smoothstep(0., .17, abs(local.x - (mod(cue.x * .6, 4.) - 2.)));
      float wave = 1. - smoothstep(.02, .25, abs(length(local.xyz - vec3(.26, -.06, -.21)) - cue.z));
      float grain = .95 + .05 * sin(local.y * 218. - cue.x * 4.);
      float gain = (grain + scan * .5 + cue.w * .22) * 1.12;
      vec3 base = pigment.rgb * gain;
      float hull = step(.4, pigment.a) * (1. - step(.25, pigment.b));
      base += vec3(.015,.145,.259) * hull * grain * (.75 + .25 * sin(12. * local.y + local.x));
      base += vec3(1.,.52,.14) * wave * pigment.a;
      gl_FragColor = vec4(base, pigment.a) * edge;
    }`);
  Object.assign(new VertexData(), contactDrawing()).applyToMesh(mesh);
  mesh.alphaIndex = 1;
  const cue = new Vector4();
  return {
    mesh,
    update(clock: number, stretch: number, age: number) {
      ink.setVector4('cue', cue.set(clock, stretch, Math.min(4, age * 2.3), age >= 0 ? 1 : 0));
    },
  };
}

/** The two halves of each filament originate at opposite ends. When they
 * meet their centerlines and tangents agree, avoiding a seam at contact. */
export function threads(scene: Scene) {
  const { mesh, ink } = light(scene, 'threads', `
    precision highp float;
    attribute vec3 position;
    attribute vec2 uv;
    uniform mat4 worldView, projection;
    uniform vec4 cue;
    uniform vec3 origin, target;
    varying vec3 strand;
    void main() {
      float f = mix(position.z, .5, position.x * cue.y);
      float a = f * 7. + cue.x * 6. + position.y;
      vec3 d = target - origin;
      vec3 side = normalize(vec3(-d.y, d.x, .001));
      vec3 p = origin + d * f + (.09 + .1 * sin(f * 3.14159))
        * (cos(a) * side + sin(a) * vec3(0.,0.,1.));
      p.y += sin(f * 3.14159) * .21;
      vec4 v = worldView * vec4(p, 1.);
      v.xy += uv.x * normalize((worldView * vec4(side,0.)).xy) * .038;
      gl_Position = projection * v;
      strand = vec3(uv.x, f, position.x);
    }`, `
    precision highp float;
    uniform vec4 cue;
    varying vec3 strand;
    void main() {
      float edge = 1. - abs(strand.x);
      vec3 tint = mix(vec3(1.,.51,.09), vec3(.16,.82,1.), smoothstep(.43,.57,strand.y));
      float tip = smoothstep(.89,1.,strand.z);
      gl_FragColor = vec4(tint + vec3(.5) * (edge * edge + tip), .95) * edge * cue.z;
    }`);
  const positions: number[] = [], uvs: number[] = [], indices: number[] = [];
  for (let k = 0; k < 3; ++k) {
    for (let end = 0; end < 2; ++end) {
      for (let i = 0; i <= 32; ++i) {
        const n = positions.length / 3;
        for (const side of [-1, 1]) {
          positions.push(i / 32, k * TAU / 3, end);
          uvs.push(side, 0);
        }
        if (i) indices.push(n - 2, n - 1, n, n, n - 1, n + 1);
      }
    }
  }
  Object.assign(new VertexData(), { positions, uvs, indices }).applyToMesh(mesh);
  mesh.alwaysSelectAsActiveMesh = true;
  mesh.alphaIndex = 2;
  const cue = new Vector4();
  return {
    mesh,
    update(clock: number, reach: number, power: number, start: Vector3, end: Vector3) {
      mesh.setEnabled(power > 0);
      ink.setVector4('cue', cue.set(clock, reach, power, 0));
      ink.setVector3('origin', start);
      ink.setVector3('target', end);
    },
  };
}

/** Local soft bloom, motes and a single expanding sound wave in one draw.
 * Premultiplied ink also works on a canvas composited over an HTML backdrop. */
export function radiance(scene: Scene) {
  const { mesh, ink } = light(scene, 'resonance', `
    precision highp float;
    attribute vec3 position;
    attribute vec2 uv;
    uniform mat4 worldView, projection;
    uniform vec3 origin, target, socket;
    uniform vec4 cue;
    varying vec2 coord;
    varying vec4 tint;
    varying float kind;
    void main() {
      float t = cue.x;
      float scale = cue.y;
      float hit = cue.z;
      kind = position.x;
      vec3 p = origin;
      float radius = scale * 1.09;
      tint = vec4(1.,.52,.102,.63);
      if (kind == 1.) {
        p = target;
        radius = .86;
        tint = vec4(.19,.67,1.,cue.w * .72);
      } else if (kind == 2.) {
        radius = (.44 + hit * 2.45) * (1. - step(1.,hit));
        tint = vec4(1.,.76,.36,1. - hit);
      } else if (kind == 3.) {
        p = socket;
        float pulse = .5 + .5 * sin(t * 3.);
        radius = .44 + .11 * pulse;
        tint = vec4(1.,.52,.12,cue.w * (.73 + .22 * pulse) * smoothstep(.04,.49,length(origin - socket)));
      } else if (kind == 4.) {
        // Soft contact under the projection lens, anchored to the ground.
        p = target + vec3(uv.x, -.29, uv.y);
        tint = vec4(.01,.02,.04,cue.w);
        radius = 0.;
      } else if (kind == 5.) {
        float phase = position.y + t * .4;
        float cycle = fract(position.z + t * .216);
        float spread = .44 + .6 * position.z;
        p += scale * vec3(sin(phase) * spread, cycle * 1.82 - .85, cos(phase) * spread);
        radius = (.023 + .043 * position.z) * min(scale + .65, 1.3);
        tint = mix(vec4(1.,.68,.23,1.),vec4(.32,.85,1.,1.),step(.65, position.z));
        tint.a *= sin(cycle * 3.14159);
      }
      vec4 v = worldView * vec4(p,1.);
      v.xy += uv * radius;
      v.z -= kind == 0. ? .26 * scale : kind == 4. ? 0. : .11;
      gl_Position = projection * v;
      coord = uv;
    }`, `
    precision highp float;
    varying vec2 coord;
    varying vec4 tint;
    varying float kind;
    void main() {
      float r = length(coord);
      float glow = pow(max(0.,1. - r), 3.);
      if (kind == 2.) glow = (1. - smoothstep(.0,.027,abs(r - .91))) * .78;
      if (kind == 4.) glow = 1. - smoothstep(.24,.98,r);
      if (kind == 5.) {
        vec2 d = abs(coord);
        glow += .94 * max(0.,1. - 2.9 * sqrt(d.x * d.y) - r);
      }
      gl_FragColor = vec4(tint.rgb, .48) * tint.a * glow;
    }`);
  const positions: number[] = [], uvs: number[] = [], indices: number[] = [];
  for (let i = 0; i < 37; ++i) {
    const n = i * 4;
    for (let j = 0; j < 4; ++j) positions.push(Math.min(i, 5), i * 2.397, (i * .1627) % 1);
    uvs.push(-1, -1, -1, 1, 1, -1, 1, 1);
    indices.push(n, n + 1, n + 2, n + 2, n + 1, n + 3);
  }
  Object.assign(new VertexData(), { positions, uvs, indices }).applyToMesh(mesh);
  mesh.alphaIndex = 3;
  mesh.alwaysSelectAsActiveMesh = true;
  const cue = new Vector4();
  return {
    mesh,
    update(clock: number, module: Vector3, scale: number, lamp: Vector3, socket: Vector3, hit: number, lampOn: boolean) {
      ink.setVector3('origin', module);
      ink.setVector3('target', lamp);
      ink.setVector3('socket', socket);
      ink.setVector4('cue', cue.set(clock, scale, hit, lampOn ? 1 : 0));
    },
  };
}
