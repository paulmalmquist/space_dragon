import { Vector3 } from '@babylonjs/core/Maths/math.vector.js';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData.js';
import type { Scene } from '@babylonjs/core/scene.js';

type Point = [number, number, number];
type Paint = [number, number, number, number];

export const TAU = 2 * Math.PI;
const paint = (hex: number, lit = 0): Paint =>
  [(hex >> 16) / 255, ((hex >> 8) & 255) / 255, (hex & 255) / 255, lit];

const shell = paint(0xffecd3), gold = paint(0xffae39), copper = paint(0xc36025);
const ink = paint(0x132240), trim = paint(0x365577);
const hot = paint(0xffc34d, 1), spark = paint(0xfffdd2, 1), cool = paint(0x68edff, 1);
const gems = [0xf78c63, 0x69cfec, 0xf5c553, 0xc796eb];

/** The overlay's little objects share one light rig so their edges read against
 * both the sunny playground and the Core's blue light. Color.a is emission. */
export function enamel(scene: Scene) {
  const shader = new ShaderMaterial('forge.enamel', scene, {
    vertexSource: `
      precision highp float;
      attribute vec3 position, normal;
      attribute vec4 color;
      uniform mat4 worldView, projection;
      varying vec4 paint;
      varying vec3 viewNormal, viewPosition;
      void main() {
        vec4 p = worldView * vec4(position, 1.);
        viewNormal = mat3(worldView) * normal;
        viewPosition = p.xyz;
        paint = color;
        gl_Position = projection * p;
      }`,
    fragmentSource: `
      precision highp float;
      varying vec4 paint;
      varying vec3 viewNormal, viewPosition;
      void main() {
        vec3 v = normalize(-viewPosition);
        vec3 n = normalize(viewNormal);
        if (dot(n, v) < 0.) n = -n;
        vec3 key = normalize(vec3(-.55, .85, -.55));
        float rim = pow(1. - max(dot(n,v), 0.), 2.);
        float sun = max(0., dot(n, key));
        float polish = pow(max(0., dot(n, normalize(key + v))), 32.);
        vec3 base = paint.rgb * (vec3(.46,.54,.71) + vec3(.74,.67,.53) * sun);
        base += vec3(.42,.73,1.) * (rim * .43 + max(0., n.x) * .14);
        base += vec3(1.,.91,.75) * polish * .72;
        gl_FragColor = vec4(mix(base, paint.rgb, paint.a), 1.);
      }`,
  }, { attributes: ['position', 'normal', 'color'], uniforms: ['worldView', 'projection'] });
  shader.backFaceCulling = false;
  return shader;
}

/** Build once in one batch per moving part. Front faces look down -Z. */
class Part {
  private positions: number[] = [];
  private colors: number[] = [];
  private normals: number[] = [];
  private indices: number[] = [];

  face(tint: Paint, ...loop: Point[]) {
    const index = this.positions.length / 3;
    const [a, b, c] = loop.map(p => Vector3.FromArray(p));
    const n = Vector3.Cross(b.subtract(a), c.subtract(a)).normalize();
    for (const p of loop) {
      this.positions.push(...p);
      this.normals.push(n.x, n.y, n.z);
      this.colors.push(...tint);
    }
    for (let i = 2; i < loop.length; ++i) this.indices.push(index, index + i - 1, index + i);
  }

  // A cut annulus, with the radii and depths of its two edges independent.
  bevel(tint: Paint, r1: number, z1: number, r2: number, z2: number,
        steps = 32, from = 0, span = TAU, x = 0, y = 0) {
    const at = (i: number, r: number, z: number): Point => {
      const a = from + span * i / steps;
      return [x + r * Math.cos(a), y + r * Math.sin(a), z];
    };
    for (let i = 0; i < steps; ++i) {
      const b = at(i, r2, z2), c = at(i + 1, r2, z2);
      if (r1 === 0) this.face(tint, [x, y, z1], b, c);
      else this.face(tint, at(i, r1, z1), b, c, at(i + 1, r1, z1));
    }
  }

  // Capped wire along an arbitrary axis, also used for legs and antennae.
  pin(tint: Paint, a: Point, b: Point, r: number) {
    const v = new Vector3(...b).subtract(new Vector3(...a)).normalize();
    const u = Vector3.Cross(v, Math.abs(v.y) > .9 ? Vector3.Right() : Vector3.Up()).normalize();
    const w = Vector3.Cross(v, u);
    const end = (center: Point) => Array.from({ length: 6 }, (_, i): Point => {
      const d = u.scale(r * Math.cos(TAU * i / 6)).add(w.scale(r * Math.sin(TAU * i / 6)));
      return [center[0] + d.x, center[1] + d.y, center[2] + d.z];
    });
    const start = end(a), stop = end(b);
    for (let i = 0; i < 6; i++) {
      const j = (i + 1) % 6;
      this.face(tint, start[i], start[j], stop[j], stop[i]);
    }
    this.face(tint, ...start);
    this.face(tint, ...stop);
  }

  finish(material: ShaderMaterial, name: string) {
    const mesh = new Mesh(name, material.getScene());
    Object.assign(new VertexData(), {
      positions: this.positions, colors: this.colors, normals: this.normals, indices: this.indices,
    }).applyToMesh(mesh);
    mesh.material = material;
    mesh.isPickable = false;
    return mesh;
  }
}

// The four little enamel seals echo the children's blocks. Don't rely on
// color for matching. A different silhouette is inset into each bezel.
function seal(part: Part, gem: number, x: number, y: number) {
  const stone = paint(gems[gem], .9);
  part.bevel(ink, 0, -.162, .108, -.162, 12, 0, TAU, x, y);
  part.bevel(gold, .108, -.162, .122, -.142, 12, 0, TAU, x, y);
  const count = [20, 4, 3, 10][gem];
  const vertex = (i: number): Point => {
    const a = i * TAU / count + (gem === 1 ? Math.PI / 4 : Math.PI / 2);
    const r = [ .072, .085, .092, i % 2 ? .045 : .096 ][gem];
    return [x + Math.cos(a) * r, y + Math.sin(a) * r, -.166];
  };
  for (let i = 0; i < count; ++i) {
    part.face(stone, [x, y, -.185], vertex(i), vertex(i + 1));
  }
}

export function assembly(material: ShaderMaterial) {
  const part = new Part();
  part.bevel(ink, 0, .146, .4, .146, 12);
  part.bevel(copper, .4, .146, .475, .07, 12);
  part.bevel(trim, .475, .07, .475, -.065, 12);
  part.bevel(gold, .475, -.065, .43, -.098, 12);
  part.bevel(ink, .43, -.098, .25, -.098, 12);
  part.bevel(cool, .418, -.101, .4, -.101, 32);
  part.bevel(gold, .25, -.095, .218, -.16);
  part.bevel(ink, 0, -.16, .218, -.16);
  for (let i = 0; i < 4; ++i) {
    const a = TAU * (.375 - i / 4);
    part.bevel(shell, .286, -.137, .444, -.137, 6, a - .59, 1.18);
    part.bevel(trim, .286, -.137, .25, -.098, 6, a - .59, 1.18);
    part.bevel(gold, .444, -.137, .475, -.066, 6, a - .59, 1.18);
    part.bevel(hot, .31, -.141, .41, -.141, 3, a + .744, .083);
    seal(part, i, .35 * Math.cos(a), .35 * Math.sin(a));
  }
  // The fifth socket is a warm diamond with a white light at its heart.
  part.bevel(gold, .204, -.167, .166, -.202, 4);
  part.bevel(hot, .166, -.202, .13, -.202, 4);
  part.bevel(trim, .13, -.202, .098, -.182, 4);
  part.bevel(spark, 0, -.246, .098, -.182, 4);
  return part.finish(material, 'component_assembly');
}

export function collar(material: ShaderMaterial) {
  const part = new Part();
  for (let i = 0; i < 3; ++i) {
    const start = i * TAU / 3;
    part.bevel(trim, .54, .04, .565, .0, 10, start, 1.76);
    part.bevel(gold, .565, .0, .55, -.042, 10, start, 1.76);
    part.bevel(cool, .515, -.035, .534, -.035, 10, start, 1.76);
    part.bevel(spark, .532, -.04, .594, -.042, 2, start + 1.85, .096);
  }
  return part.finish(material, 'assembly.gimbal');
}

/** One solid section along the original projection's curved rib cage. */
export function rib(material: ShaderMaterial) {
  const part = new Part();
  for (const s of [-1, 1]) {
    const profile: [number, number][] = [[.136, 0], [.074, .17], [-.006, .225],
      [-.176, .22], [-.257, .14], [-.283, 0]];
    for (let i = 1; i < profile.length; i++) {
      const [y0, z0] = profile[i - 1], [y1, z1] = profile[i];
      const x = y0 < -.1 ? .035 : -.012;
      const x1 = y1 < -.1 ? .035 : -.012;
      part.face(i === 2 ? gold : shell, [x - .05, y0, s * z0], [x + .045, y0, s * z0],
        [x1 + .045, y1, s * z1], [x1 - .05, y1, s * z1]);
      part.pin(gold, [x - .05, y0, s * z0], [x1 - .05, y1, s * z1], .013);
      part.pin(trim, [x + .046, y0, s * z0], [x1 + .046, y1, s * z1], .011);
    }
    part.pin(hot, [-.01, -.033, s * .231], [.016, -.12, s * .23], .013);
  }
  return part.finish(material, 'assembly.rib');
}

/** A low emitter with a faceted lens and a broken ring of tick marks. */
export function projector(material: ShaderMaterial) {
  const part = new Part();
  part.bevel(ink, .56, .0, .59, -.055, 12);
  part.bevel(gold, .59, -.055, .56, -.085, 12);
  part.bevel(trim, .56, -.085, .44, -.135, 12);
  part.bevel(cool, .44, -.135, .43, -.16);
  part.bevel(ink, .43, -.16, .27, -.18);
  part.bevel(shell, .27, -.18, .21, -.237, 12);
  part.bevel(cool, .21, -.237, .15, -.277, 12);
  part.bevel(spark, 0, -.296, .15, -.277, 12);
  for (let i = 0; i < 12; ++i) {
    part.bevel(i % 3 === 0 ? hot : cool, .49, -.123, .556, -.096, 3, TAU * i / 12 + .1, .13);
  }
  const base = part.finish(material, 'core.projector');
  base.rotation.x = Math.PI / 2;
  return base;
}

export function bug(material: ShaderMaterial, index: number) {
  const part = new Part();
  const tint = paint(gems[index]);
  // A domed beetle shell, dark faceplate and two luminous eyes.
  part.bevel(tint, 0, .102, .078, .078, 10);
  part.bevel(tint, .078, .078, .11, .006, 10);
  part.bevel(tint, .11, .006, .093, -.056, 10);
  part.bevel(shell, .093, -.056, .083, -.078, 10);
  part.bevel(ink, 0, -.092, .083, -.078, 10);
  for (const s of [-1, 1]) {
    part.pin(cool, [s * .034, .025, -.096], [s * .034, -.01, -.096], .014);
    part.pin(trim, [s * .043, .054, -.01], [s * .082, .13, -.014], .009);
    part.pin(hot, [s * .082, .128, -.014], [s * .084, .151, -.014], .018);
    for (let i = 0; i < 3; ++i) {
      const z = (i - 1) * .068, knee: Point = [s * .128, -.047, z];
      part.pin(gold, [s * .05, -.022, z], knee, .012);
      part.pin(trim, knee, [s * .151, -.105, z], .012);
    }
  }
  return part.finish(material, 'builder-bug.' + index);
}

export function foreleg(material: ShaderMaterial) {
  const part = new Part();
  part.pin(trim, [0, 0, 0], [-.106, 0, 0], .017);
  part.pin(gold, [-.106, 0, 0], [-.109, .079, -.03], .016);
  part.pin(hot, [-.109, .079, -.03], [-.088, .092, -.036], .021);
  return part.finish(material, 'builder-bug.foreleg');
}
