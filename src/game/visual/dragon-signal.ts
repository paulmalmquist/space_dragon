import { Constants } from '@babylonjs/core/Engines/constants.js';
import { Vector3, Vector4 } from '@babylonjs/core/Maths/math.vector.js';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import type { Scene } from '@babylonjs/core/scene.js';
import drawing from './dragon-signal.json' with { type: 'json' };

/** Mirrored pairs share a single pattern. Points and widths are in cm. Each convex
 * panel is a fan. Strokes are ribbons with a view-space normal to the segment, so
 * they stay legible from above and the entire transparent drawing takes one draw. */
interface Pattern {
  p?: number[];
  arc?: number[]; // center xyz, radius, start and end in degrees
  flat?: boolean; // arc in XZ instead of XY
  width?: number;
  mirror?: boolean;
}

function points(pattern: Pattern, side: number) {
  const path: Vector3[] = [];
  if (pattern.arc) {
    const [x, y, z, radius, start, end] = pattern.arc;
    const count = Math.ceil((end - start) / 10);
    for (let i = 0; i <= count; i++) {
      const a = (start + (end - start) * i / count) * Math.PI / 180;
      const r = radius * Math.sin(a);
      path.push(new Vector3(x + radius * Math.cos(a), y + (pattern.flat ? 0 : r), side * (z + (pattern.flat ? r : 0))));
    }
  } else if (pattern.p) {
    const p = pattern.p;
    for (let i = 0; i < p.length; i += 3) path.push(new Vector3(p[i], p[i + 1], side * p[i + 2]));
  }
  return path;
}

export function contactDrawing() {
  const positions: number[] = [], colors: number[] = [], normals: number[] = [], uvs: number[] = [], indices: number[] = [];
  for (const layer of drawing.layers) {
    const { r, g, b, a } = layer.color;
    const vertex = (p: Vector3, direction: Vector3, edge: number, width: number) => {
      positions.push(p.x / 100, p.y / 100, p.z / 100);
      normals.push(direction.x, direction.y, direction.z);
      uvs.push(edge, width / 100);
      colors.push(r, g, b, a);
    };
    for (const pattern of layer.paths as Pattern[]) {
      for (const side of pattern.mirror ? [1, -1] : [1]) {
        const path = points(pattern, side);
        if (pattern.width) {
          for (let i = 1; i < path.length; i++) {
            const base = positions.length / 3;
            const dir = path[i].subtract(path[i - 1]).normalize();
            for (const p of [path[i - 1], path[i]]) {
              vertex(p, dir, -1, pattern.width);
              vertex(p, dir, 1, pattern.width);
            }
            indices.push(base, base + 1, base + 2, base + 2, base + 1, base + 3);
          }
        } else {
          const base = positions.length / 3;
          path.forEach(p => vertex(p, Vector3.UpReadOnly, 0, 0));
          for (let i = 2; i < path.length; i++) indices.push(base, base + i - 1, base + i);
        }
      }
    }
  }
  return { positions, colors, normals, uvs, indices };
}

// Keep the two short programs matched with Unity's Resources/ContactProjection.shader.
const vertexSource = `
  precision highp float;
  attribute vec3 position, normal;
  attribute vec4 color;
  attribute vec2 uv;
  uniform mat4 worldView, projection;
  varying vec4 ink;
  varying vec3 local;
  void main() {
    vec4 viewPosition = worldView * vec4(position, 1.0);
    vec2 dir = (worldView * vec4(normal, 0.0)).xy;
    vec2 side = vec2(-dir.y, dir.x) * inversesqrt(max(dot(dir,dir), 0.0001));
    viewPosition.xy += side * uv.x * uv.y;
    gl_Position = projection * viewPosition;
    ink = color;
    local = vec3(position.xy, uv.x);
  }`;

const fragmentSource = `
  precision highp float;
  uniform vec4 signalState;
  varying vec4 ink;
  varying vec3 local;
  void main() {
    float reveal = smoothstep(0., 0.15, signalState.y - local.y);
    float scan = 1.0 - smoothstep(0., 0.23, abs(local.x - signalState.z));
    float contour = 1.0 - smoothstep(0.14, 1., abs(local.z));
    float raster = 0.92 + 0.08 * sin(167.0 * local.y - 3.0 * signalState.x);
    float gain = raster + 0.85 * scan + 0.65 * (1.0 - reveal);
    vec3 glow = ink.rgb * gain;
    glow += ink.b * vec3(0.1,0.07,0.0) * signalState.w;
    gl_FragColor = vec4(glow, ink.a) * (reveal * contour);
  }`;

/** An incomplete projection of the design in the Core. No collision, inventory or
 * progression hooks. Orient once when it wakes, leaving the player free to orbit. */
export function createDragonSignal(scene: Scene) {
  const mesh = new Mesh('core.stored-dragon-design', scene);
  Object.assign(new VertexData(), contactDrawing()).applyToMesh(mesh);
  const ink = new ShaderMaterial('core.blueprint-light', scene, { vertexSource, fragmentSource }, {
    attributes: ['position', 'normal', 'uv', 'color'],
    uniforms: ['worldView', 'projection', 'signalState'],
    needAlphaBlending: true,
  });
  ink.alphaMode = Constants.ALPHA_PREMULTIPLIED_PORTERDUFF;
  ink.backFaceCulling = false;
  ink.disableDepthWrite = true;
  mesh.material = ink;
  mesh.isPickable = false;
  mesh.position.set(3.5, 2.72, 0);
  mesh.setEnabled(false);
  const signal = new Vector4();
  let age = 0, sweep = 1, heading = 0, previousChoice = 0, answered = false;

  return {
    update(dt: number, active: boolean, scanned: boolean, still: boolean, choice = 0) {
      if (!active) {
        if (mesh.isEnabled()) mesh.setEnabled(false);
        return;
      }
      if (!mesh.isEnabled()) {
        const camera = scene.activeCamera?.position;
        heading = 0.57 + (camera ? Math.atan2(mesh.position.x - camera.x, mesh.position.z - camera.z) : 0);
        mesh.setEnabled(true);
        age = 0;
        sweep = 1;
        previousChoice = choice;
        answered = false;
      }
      if ((scanned && !answered) || previousChoice !== choice) sweep = 0;
      previousChoice = choice;
      answered = scanned;
      // A portrait screen can be narrower than the wings at the default reveal
      // distance. Contract only the diagram, keeping the pod and controls still.
      const aspect = scene.activeCamera ? scene.getEngine().getAspectRatio(scene.activeCamera) : 1;
      // Account for the wider portrait lens when fitting the wings.
      const coverage = aspect * Math.tan((scene.activeCamera?.fov ?? .88) * .5) / Math.tan(.44);
      const scale = Math.min(1, Math.max(0.27, (coverage - 0.15) / 0.65));
      mesh.scaling.setAll(scale);
      mesh.position.y = 2.15 + 0.57 * scale;
      age = still ? 1 : age + dt;
      sweep = still ? 1 : Math.min(1, sweep + dt / 0.86);
      const t = still ? 0 : age;
      mesh.rotation.y = heading + 0.13 * Math.sin(t * 0.58);
      signal.set(t, still ? 1.1 : Math.min(1.1, -1.62 + age * 3.35), still ? 2 : 3.7 * sweep - 1.88, scanned ? 1 : 0);
      ink.setVector4('signalState', signal);
    },
  };
}
