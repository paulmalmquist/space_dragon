import { Vector3 } from '@babylonjs/core/Maths/math';
import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { VertexData } from '@babylonjs/core/Meshes/mesh.vertexData';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import { DynamicTexture } from '@babylonjs/core/Materials/Textures/dynamicTexture';
import type { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import type { Scene } from '@babylonjs/core/scene';
import type { FenceSpec } from '../traversal/home-block';
import type { Kit } from './kit';

type Paint = (name: string, color: string, emissive?: string, roughness?: number, metallic?: number) => PBRMaterial;
type Surface = (value: PBRMaterial, source: string, repeatU: number, repeatV?: number) => void;

const centerX = 4.21, centerZ = -7.43;
const radiusX = 3.66, radiusZ = 1.52;

/** A shallow sheet of water on the closed cover. Keep the original flat
 * traversal surface. The rim and water share one rounded outline. */
function basin(scene: Scene, kit: Kit, paint: Paint) {
  const water = new ShaderMaterial('home.pool-water', scene, {
    vertexSource: `
      attribute vec3 position;
      attribute vec2 uv;
      uniform mat4 worldViewProjection;
      varying vec3 surface;
      varying float edge;
      void main() {
        surface = position;
        edge = uv.x;
        gl_Position = worldViewProjection * vec4(position, 1.);
      }`,
    fragmentSource: `
      precision highp float;
      varying vec3 surface;
      varying float edge;
      uniform float clock;
      uniform vec3 cameraPosition;
      uniform samplerCube sky;
      uniform float rgbd;
      void main() {
        vec2 p = surface.xz;
        vec2 q = p + .09*sin(p.yx*6.+clock*.65) + .035*cos(p*13.-clock);
        vec2 a = sin(q*vec2(11.,17.)-clock*vec2(.75,1.21));
        vec2 b = cos(vec2(q.x+q.y,q.y-q.x)*vec2(16.,10.)+clock*.91);
        vec2 slope = .037*a + .021*b + .013*sin(q.yx*39.+clock*1.27);
        vec3 N = normalize(vec3(slope.x,1.,slope.y));
        vec3 V = normalize(cameraPosition-surface);
        vec3 R = reflect(-V,N);
        float fresnel = .035 + .82*pow(1.-max(0.,dot(V,N)),5.);
        vec4 sampleSky = textureCube(sky,vec3(-R.z, max(.014,R.y), R.x));
        vec3 radiance = mix(sampleSky.rgb, pow(sampleSky.rgb,vec3(2.2)) / max(.0039,sampleSky.a), rgbd);
        vec3 reflection = radiance/(.64+radiance) * vec3(.48,.57,.78);
        reflection += vec3(.36,.13,.062) * exp(-4.*max(R.y,0.));
        // Uneven wave fronts compress the light into a shifting net, with
        // the sharpest, brightest patches near the two underwater lamps.
        float c = a.x + .92*b.y + .56*a.y + .51*b.x;
        float line = exp(-9.*abs(c)) + .56*exp(-13.*abs(a.y+b.x+.41*a.x));
        vec2 delta = vec2(abs(p.x-${centerX})-2.28, p.y+8.84);
        float lamp = 1./(.42+dot(delta,delta));
        float ripple = .46 + .09*(a.x+b.y) + .45*line;
        vec3 base = mix(vec3(.003,.061,.098),vec3(.018,.215,.231),edge);
        base += vec3(.046,.54,.59) * ripple * (.22+lamp);
        base *= 1.-.47*smoothstep(.93,1.,edge);
        vec3 light = mix(base,reflection,fresnel);
        vec3 moon = normalize(vec3(.82,.4,-.30));
        light += vec3(.7,.83,1.) * pow(max(dot(R,moon),0.),290.);
        gl_FragColor = vec4(light,1.);
      }`,
  }, { attributes: ['position','uv'], uniforms: ['worldViewProjection', 'cameraPosition', 'clock', 'rgbd'], samplers: ['sky'] });
  const sky = scene.environmentTexture!;
  water.setTexture('sky', sky);
  water.setFloat('clock', 0);
  const ripple = (elapsed: number, still: boolean) => {
    water.setFloat('clock', still ? 0 : elapsed);
    water.setFloat('rgbd', sky.isRGBD ? 1 : 0);
  };

  const vertices: number[] = [centerX, .027, centerZ], uvs = [0,0], triangles: number[] = [];
  const stone: number[] = [], colors: number[] = [], indices: number[] = [], tex: number[] = [];
  const profile = [
    // Offset, elevation, linear tint. A recessed teal tile line under the stone lip.
    [0, .02, .056, .31, .43], [0, .059, .04, .19, .22], [-.015, .063, .56, .41, .32],
    [-.015, .085, .91, .68, .55], [0, .096, 1, .84, .7], [.173, .096, .97, .76, .59],
    [.185, .085, .72, .53, .41], [.185, .018, .41, .29, .19],
  ];
  const n = 128;
  let distance = 0, previous: Vector3 | undefined;
  for (let i = 0; i <= n; i++) {
    const angle = i / n * Math.PI * 2, x = Math.cos(angle), z = Math.sin(angle);
    const scale = 1 / Math.cbrt(Math.abs(x ** 3) + Math.abs(z ** 3));
    const point = new Vector3(centerX + x * radiusX * scale, .027, centerZ + z * radiusZ * scale);
    const normal = new Vector3(x * Math.abs(x) / radiusX, 0, z * Math.abs(z) / radiusZ).normalize();
    vertices.push(point.x + normal.x * .005, point.y, point.z + normal.z * .005);
    uvs.push(1,0);
    if (i) triangles.push(0, i, i + 1);
    if (previous) distance += Vector3.Distance(point, previous);
    previous = point;
    for (const [j, [offset, y, r, g, b]] of profile.entries()) {
      const k = stone.length/3, before = k - profile.length;
      stone.push(point.x + offset * normal.x, y, point.z + offset * normal.z);
      colors.push(r, g, b, 1);
      tex.push(distance / 1.46, (offset + y) / 1.46);
      if (i && j) indices.push(before-1, k, k-1, before-1, before, k);
    }
  }
  const surfaceMesh = new Mesh('home.pool-film', scene);
  const sheet = new VertexData();
  sheet.positions = vertices; sheet.indices = triangles; sheet.uvs = uvs;
  sheet.applyToMesh(surfaceMesh);
  water.backFaceCulling = false;
  kit.add(surfaceMesh, water, 'world', false);
  const trim = new Mesh('home.pool-edge', scene);
  const rim = new VertexData(), normals: number[] = [];
  VertexData.ComputeNormals(stone, indices, normals);
  rim.positions = stone; rim.indices = indices; rim.uvs = tex; rim.colors = colors; rim.normals = normals;
  rim.applyToMesh(trim);
  const masonry = paint('home.pool-deck', '#ffffff', undefined, .72);
  kit.add(trim, masonry, 'world', false);
  return { masonry, ripple };
}

/** One small repeating weave. Mipmaps let subpixel threads fade into a soft
 * screen as the viewpoint recedes, avoiding a moiré pattern on the walk. */
function screenMaterial(scene: Scene, paint: Paint, lattice = false) {
  const material = paint(lattice ? 'home.lattice' : 'home.pool-mesh', lattice ? '#fff5dc' : '#151820', undefined, .89);
  const texture = new DynamicTexture(material.name, { width: 128, height: 128 }, scene, true);
  const ctx = texture.getContext();
  ctx.fillStyle = 'white';
  const width = lattice ? 6.5 : 2.25;
  for (let i = 0; i < 8; i++) {
    ctx.fillRect(i * 16, 0, width, 128);
    ctx.fillRect(0, i * 16, 128, width);
  }
  texture.hasAlpha = true;
  texture.update(false);
  texture.anisotropicFilteringLevel = 4;
  material.opacityTexture = texture;
  material.backFaceCulling = false;
  material.twoSidedLighting = true;
  return material;
}

/** The black screen follows the collision line. Only the flexible hem sags
 * between the uprights. The second, white screen sits against the far hedge. */
export function addPoolDeck(scene: Scene, kit: Kit, paint: Paint, fence: FenceSpec, h: number, surface: Surface) {
  const { masonry, ripple } = basin(scene, kit, paint);
  surface(masonry, 'concrete', 1);
  const z = (fence.minZ + fence.maxZ) * .5, length = fence.maxX - fence.minX;
  const black = paint('home.pool-post', '#202029', undefined, .5, .38);
  const stainless = paint('home.pool-rail', '#e6f0f6', '#465361', .22, .73);
  const pale = paint('home.pool-boundary', '#f2ede5', undefined, .69);
  const deck = paint('home.pool-apron', '#e2bca5', '#43383a', .87);
  surface(deck, 'concrete', 1);
  kit.extent(-.53, 9.48, -.02, .019, -9.64, -5.025, deck, 'world', 1.47, false);

  const strips: number[] = [], meshUVs: number[] = [], indices: number[] = [], normals: number[] = [];
  const spans = 8, pitch = length / spans;
  for (let i = 0; i <= spans; i++) {
    const x = fence.minX + i * pitch;
    kit.cylinder(h, .036, .036, [x,h/2,z], black, 'world', 10, false);
    kit.cylinder(.042, .041, .042, [x,h-.022,z], black, 'world', 10, false);
    kit.cylinder(.023, .078, .08, [x,.032,z], black, 'world', 10, false);
    if (i === spans) break;
    const sag = .047 + .027 * Math.sin(i*4.4);
    const hem: Vector3[] = [];
    for (let j = 0; j <= 10; j++) {
      const u = j/10, at = x + pitch*u, y = h-.054-sag*4*u*(1-u), k = strips.length/3;
      hem.push(new Vector3(at, y, z));
      strips.push(at, .046, z, at, y, z);
      meshUVs.push(at*7, 0, at*7, y*7);
      normals.push(0,0,1, 0,0,1);
      if (j) indices.push(k-2,k,k+1,k-2,k+1,k-1);
    }
    kit.add(MeshBuilder.CreateTube('pool.hem', { path: hem, radius: .012, tessellation: 5 },scene), black,'world',false);
  }
  kit.box([length,.025,.021], [(fence.minX+fence.maxX)/2,.046,z],black,'world',2,false);
  const mesh = new Mesh('home.pool-fence',scene);
  const net = new VertexData();
  net.positions = strips; net.indices = indices; net.uvs = meshUVs; net.normals = normals;
  net.applyToMesh(mesh);
  kit.add(mesh, screenMaterial(scene,paint), 'world', false);

  // A welded grab rail on flanged sockets, just inside the far curve.
  const rail = [new Vector3(7.62, .03, centerZ), new Vector3(7.62, .57, centerZ)];
  for (let i=0;i<=12;i++) {
    const angle = Math.PI * (1-i/12);
    rail.push(new Vector3(7.94 + .32 * Math.cos(angle), .66 + .26 * Math.sin(angle), centerZ));
  }
  rail.push(new Vector3(8.26, .03, centerZ));
  kit.add(MeshBuilder.CreateTube('pool.rail', { path:rail, radius:.025, tessellation:12 }, scene), stainless,'world',false);
  for (const x of [7.62,8.26]) kit.cylinder(.046,.136,.16,[x, .048, centerZ],stainless,'world',16,false);

  // A low cream diamond lattice with individual vertical pickets above it.
  const panel = MeshBuilder.CreatePlane('home.pool-lattice', { width:10, height:.83 },scene);
  panel.position.set(4.5,.49,-9.59);
  const lattice = screenMaterial(scene,paint,true);
  // Set the skew in metres so the openings stay square on the long panel.
  panel.setVerticesData('uv', [0,0, 10,10, 9.17,10.83, -.83,.83]);
  kit.add(panel,lattice,'world',false);
  for (let i=0;i<=80;i++) {
    const width = i%16 ? .023 : .067;
    kit.box([width,1.26,width],[-.5+i*.125,.65,-9.564],pale,'world',1,false);
  }
  for (const y of [.072,.91,1.284]) kit.box([10.07,.045,.04],[4.5,y,-9.565],pale,'world',1,false);
  return ripple;
}
