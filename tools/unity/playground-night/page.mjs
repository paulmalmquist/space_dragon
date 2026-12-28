// The browser half of draw.mjs. It lights the level with the formulas Unity's pipeline uses: URP/Lit's simple
// specular shine, lamps that fade out at their range, three-colour shade, a mirrored sky, straight-line fog, bloom,
// and the ACES film curve with contrast and saturation before it. Checked against the film of December 28.
// Unity's x and y are kept and its z is flipped, because three.js is right-handed. All light maths uses Unity's own numbers.
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { HDRLoader } from 'three/addons/loaders/HDRLoader.js';

const LAMPS = 16, LEVELS = 6;
const linear = x => x >= 1 ? x ** 2.2 : x <= .04045 ? x / 12.92 : ((x + .055) / 1.055) ** 2.4;
const light = (color, power = 1) => new THREE.Vector3(...color.map(x => linear(x) * power));

const shared = `
uniform vec3 eye, fogColor, shadeAbove, shadeBeside, shadeBelow, moonWay, moonLight, lampAt[${LAMPS}], lampLight[${LAMPS}];
uniform float lampRange[${LAMPS}], fogNear, fogFar, mirror; uniform sampler2D skyMap, nearShadow, farShadow; uniform mat4 nearView, farView;
varying vec3 place, normal_; varying vec2 uv_;`;
const vertex = `${shared}
void main() {
  vec4 at = modelMatrix * vec4(position, 1.); place = vec3(at.xy, -at.z); uv_ = uv;
  vec3 size2 = vec3(dot(modelMatrix[0], modelMatrix[0]), dot(modelMatrix[1], modelMatrix[1]), dot(modelMatrix[2], modelMatrix[2]));
  vec3 n = normalize(mat3(modelMatrix) * (normal / size2)); normal_ = vec3(n.xy, -n.z);
  gl_Position = projectionMatrix * viewMatrix * at;
}`;
const fragment = `${shared}
uniform vec3 baseColor; uniform vec2 repeat_; uniform sampler2D baseMap, bumpMap, shineMap; uniform float smooth_, metal_; uniform bool glow, bumpy, shaded;
float unpack(vec4 v) { return dot(v, vec4(1., 1. / 255., 1. / 65025., 1. / 16581375.)); }
float soft(sampler2D map, vec3 at, float bias) { float all = 0.; for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) all += step(at.z - bias, unpack(texture2D(map, at.xy + vec2(x, y) / 4096.))); return all / 9.; }
bool inside(vec3 at) { return all(greaterThan(at, vec3(.002))) && all(lessThan(at, vec3(.998))); }
float moonlit(vec3 at) {
  if (!shaded) return 1.;
  vec4 from = vec4(at.xy, -at.z, 1.); vec3 one = (nearView * from).xyz * .5 + .5; if (inside(one)) return soft(nearShadow, one, .0006);
  one = (farView * from).xyz * .5 + .5; return inside(one) ? soft(farShadow, one, .0012) : 1.;
}
vec3 lit(vec3 n, vec3 v, vec3 l, vec3 matte, vec3 shine, float rough) {
  vec3 h = normalize(l + v); float nl = max(dot(n, l), 0.), nh = max(dot(n, h), 0.), lh = max(dot(l, h), 0.), r2 = rough * rough, d = nh * nh * (r2 - 1.) + 1.00001;
  return (matte + shine * (r2 / (d * d * max(.1, lh * lh) * (rough * 4. + 2.)))) * nl;
}
void main() {
  vec4 map = texture2D(baseMap, uv_ * repeat_), sheen = texture2D(shineMap, uv_ * repeat_);
  vec3 base = map.rgb * baseColor, c = base; float smoothness = smooth_ * sheen.a, metal = metal_ * sheen.r, far = length(eye - place);
  if (!glow) {
    vec3 n = normalize(normal_), v = normalize(eye - place); if (dot(n, v) < 0. && !gl_FrontFacing) n = -n;
    if (bumpy) {
      vec3 px = dFdx(place), py = dFdy(place); vec2 tx = dFdx(uv_), ty = dFdy(uv_); float area = tx.x * ty.y - ty.x * tx.y;
      if (abs(area) > 1e-12) { vec3 t = normalize(px * ty.y - py * tx.y) * sign(area), b = normalize(py * tx.x - px * ty.x) * sign(area), m = texture2D(bumpMap, uv_ * repeat_).xyz * 2. - 1.; n = normalize(t * m.x * .5 + b * m.y * .5 + n * max(m.z, .1)); }
    }
    float rough = max((1. - smoothness) * (1. - smoothness), .0078), r = 1. - smoothness; vec3 matte = base * .96 * (1. - metal), shine = mix(vec3(.04), base, metal);
    c = matte * mix(shadeBeside, n.y > 0. ? shadeAbove : shadeBelow, abs(n.y)) + lit(n, v, -moonWay, matte, shine, rough) * moonLight * moonlit(place + n * .02);
    for (int i = 0; i < ${LAMPS}; i++) { vec3 to = lampAt[i] - place; float d2 = max(dot(to, to), 1e-4), f = d2 / max(lampRange[i] * lampRange[i], 1e-4), fade = max(1. - f * f, 0.); c += lit(n, v, to / sqrt(d2), matte, shine, rough) * lampLight[i] * fade * fade / d2; }
    vec3 way = reflect(-v, n); way.y = abs(way.y); vec2 on = vec2(.75 - atan(way.z, way.x) / 6.2831853, 1. - acos(clamp(way.y, -1., 1.)) / 3.14159265);
    c += textureLod(skyMap, on, r * (1.7 - .7 * r) * 6. + 1.5).rgb * mirror * mix(shine, vec3(clamp(smoothness + 1. - .96 * (1. - metal), 0., 1.)), pow(1. - max(dot(n, v), 0.), 4.)) / (rough * rough + 1.);
  }
  gl_FragColor = vec4(min(mix(c, fogColor, clamp((far - fogNear) / max(fogFar - fogNear, 1.), 0., 1.)), vec3(60.)), 1.);
}`;

const screenVertex = 'varying vec2 at; void main() { at = uv; gl_Position = vec4(position.xy, 0., 1.); }';
const screen = (fragmentShader, uniforms) => new THREE.ShaderMaterial({ vertexShader: screenVertex, fragmentShader: 'varying vec2 at;\n' + fragmentShader, depthTest: false, depthWrite: false, uniforms: Object.fromEntries(Object.entries(uniforms).map(([key, value]) => [key, { value }])) });
const skyLook = screen(`uniform mat4 back; uniform sampler2D skyMap; uniform vec3 tint; uniform float level;
void main() { vec4 p = back * vec4(at * 2. - 1., 1., 1.); vec3 d = normalize(p.xyz / p.w); gl_FragColor = vec4(min(textureLod(skyMap, vec2(.5 - atan(-d.z, d.x) / 6.2831853, 1. - acos(clamp(d.y, -1., 1.)) / 3.14159265), 0.).rgb * tint * level * 4.5948, vec3(60.)), 1.); }`, { back: new THREE.Matrix4(), skyMap: null, tint: new THREE.Vector3(), level: 0 });
const bright = screen(`uniform sampler2D from; uniform float edge;
void main() { vec3 c = texture2D(from, at).rgb; float b = max(c.r, max(c.g, c.b)), k = edge * .5, s = clamp(b - edge + k, 0., 2. * k); s = s * s / (4. * k + 1e-4); gl_FragColor = vec4(c * max(b - edge, s) / max(b, 1e-4), 1.); }`, { from: null, edge: 1 });
const blur = screen(`uniform sampler2D from; uniform vec2 by;
void main() { gl_FragColor = vec4(texture2D(from, at).rgb * .227027 + (texture2D(from, at + by * 1.384615).rgb + texture2D(from, at - by * 1.384615).rgb) * .316216 + (texture2D(from, at + by * 3.230769).rgb + texture2D(from, at - by * 3.230769).rgb) * .070270, 1.); }`, { from: null, by: new THREE.Vector2() });
const join = screen('uniform sampler2D high, low; uniform float share; void main() { gl_FragColor = vec4(mix(texture2D(high, at).rgb, texture2D(low, at).rgb, share), 1.); }', { high: null, low: null, share: .6 });
const develop = screen(`uniform sampler2D from, halo; uniform float exposure, contrast, saturation, bloom, vignette;
const vec3 luma = vec3(.272229, .674082, .0536895);
void main() {
  vec3 c = texture2D(from, at).rgb + texture2D(halo, at).rgb * bloom; vec2 d = abs(at - .5) * vignette * 3.; c *= pow(clamp(1. - dot(d, d), 0., 1.), 2.5) * exp2(exposure);
  mat3 toAces = mat3(.4397010, .0897923, .0175440, .3829780, .8134230, .1115440, .1773350, .0967616, .8707040), toCg = mat3(1.4514393, -.0765538, .0083161, -.2365107, 1.1762297, -.0060324, -.2149286, -.0996759, .9977163), toScreen = mat3(1.70505, -.13026, -.02400, -.62179, 1.14080, -.12897, -.08326, -.01055, 1.15297);
  c = toAces * c; c = .18 * exp2(log2(max(c, 1e-7) / .18) * (1. + contrast / 100.)); c = max(toCg * c, 0.); c = max(mix(vec3(dot(c, vec3(.2126, .7152, .0722))), c, 1. + saturation / 100.), 0.);
  c = mix(vec3(dot(c, luma)), c, .96); c = c * (2.785085 * c + .107772) / (c * (2.936045 * c + .887122) + .806889);
  float Y = max(dot(c, luma), 1e-6); c *= pow(Y, .9811) / Y; c = mix(vec3(dot(c, luma)), c, .93); c = clamp(toScreen * c, 0., 1.);
  gl_FragColor = vec4(mix(c * 12.92, 1.055 * pow(max(c, vec3(1e-5)), vec3(1. / 2.4)) - .055, step(.0031308, c)), 1.);
}`, { from: null, halo: null, exposure: 0, contrast: 0, saturation: 0, bloom: 0, vignette: 0 });
const depth = new THREE.ShaderMaterial({
  side: THREE.DoubleSide, vertexShader: 'varying float d; void main() { gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.); d = gl_Position.z * .5 + .5; }',
  fragmentShader: 'varying float d; void main() { vec4 v = fract(d * vec4(1., 255., 65025., 16581375.)); v -= v.yzww * vec4(1. / 255., 1. / 255., 1. / 255., 0.); gl_FragColor = v; }',
});

window.open_ = async (folder, wide) => {
  const high = Math.round(wide * 9 / 16), renderer = new THREE.WebGLRenderer({ preserveDrawingBuffer: true });
  renderer.setSize(wide, high, false); renderer.outputColorSpace = THREE.LinearSRGBColorSpace; renderer.autoClear = false;
  const head = await (await fetch(folder + '/scene.json')).json(), bytes = await (await fetch(folder + '/scene.bin')).arrayBuffer();
  const pictures = new Map(), white = new THREE.DataTexture(new Uint8Array([255, 255, 255, 255]), 1, 1); white.needsUpdate = true;
  const picture = (url, color) => {
    if (!pictures.has(url)) pictures.set(url, new THREE.TextureLoader().loadAsync(url).then(map => { map.wrapS = map.wrapT = THREE.RepeatWrapping; map.anisotropy = 8; map.colorSpace = color ? THREE.SRGBColorSpace : THREE.NoColorSpace; return map; }));
    return pictures.get(url);
  };
  const sky = await new HDRLoader().setDataType(THREE.HalfFloatType).loadAsync('/imported/daylight.hdr');
  Object.assign(sky, { generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter, magFilter: THREE.LinearFilter, wrapS: THREE.RepeatWrapping, flipY: true, needsUpdate: true });
  // The picture is a daylight sky. The film shows no trace of its sun on the dock, so the mirror leaves the sun out.
  const mirrored = sky.clone(), most = THREE.DataUtils.toHalfFloat(4); mirrored.image = { ...sky.image, data: sky.image.data.map(x => Math.min(x, most)) }; mirrored.needsUpdate = true;

  // The light, in Unity's numbers. Unity turns lamp colours, shade, fog, the sky's exposure and the mirror's strength from display values into light.
  const shadows = [0, 1].map(() => new THREE.WebGLRenderTarget(4096, 4096, { minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter }));
  const lamps = Array.from({ length: LAMPS }, (_, i) => head.lamps[i] ?? { at: [0, 1e4, 0], color: [0, 0, 0], power: 0, range: 1 });
  if (head.lamps.length >= LAMPS) throw new Error('More lamps than the sketch can hold.');
  const all = {
    eye: new THREE.Vector3(), skyMap: mirrored, nearShadow: shadows[0].texture, farShadow: shadows[1].texture, nearView: new THREE.Matrix4(), farView: new THREE.Matrix4(),
    fogColor: light(head.fog.color), fogNear: head.fog.near, fogFar: head.fog.far, mirror: linear(head.sky.mirror),
    shadeAbove: light(head.ambient.sky), shadeBeside: light(head.ambient.side), shadeBelow: light(head.ambient.floor), moonWay: new THREE.Vector3(...head.moon.way).normalize(), moonLight: light(head.moon.color, head.moon.power),
    lampAt: lamps.map(one => new THREE.Vector3(...one.at)), lampLight: lamps.map(one => light(one.color, one.power)), lampRange: lamps.map(one => one.range),
  };
  for (const key in all) all[key] = { value: all[key] };
  const fill = head.lamps.length; all.lampLight.value[fill] = light(head.fill.color, head.fill.power); all.lampRange.value[fill] = head.fill.range;

  const paint = async look => {
    const file = look.picture && '/surface/' + look.picture, side = kind => file.replace('albedo', kind);
    return new THREE.ShaderMaterial({
      vertexShader: vertex, fragmentShader: fragment, side: look.both ? THREE.DoubleSide : THREE.FrontSide, uniforms: {
        ...all, baseColor: { value: light(look.color) }, repeat_: { value: new THREE.Vector2(...(look.scale ?? [1, 1])) }, glow: { value: !!look.glow }, shaded: { value: look.shaded !== false }, bumpy: { value: !!file },
        baseMap: { value: file ? await picture(file, true) : look.map ?? white }, bumpMap: { value: file ? await picture(side('normal')) : white }, shineMap: { value: file ? await picture(side('metallic-smoothness')) : white }, smooth_: { value: look.smooth }, metal_: { value: file ? 1 : look.metal },
      },
    });
  };
  const looks = await Promise.all(head.looks.map(paint)), unshaded = await Promise.all(head.looks.map(look => paint({ ...look, shaded: false })));
  const scene = new THREE.Scene(), world = new THREE.Group(), casts = [], others = []; world.scale.z = -1; scene.add(world);
  const add = (geometry, look, shadow, name) => { const one = new THREE.Mesh(geometry, look); one.frustumCulled = false; one.name = name; world.add(one); (shadow ? casts : others).push(one); return one; };
  const shapes = head.meshes.map(one => {
    const shape = new THREE.BufferGeometry(), pack = new THREE.InterleavedBuffer(new Float32Array(bytes, one.at, one.points * 8), 8);
    shape.setAttribute('position', new THREE.InterleavedBufferAttribute(pack, 3, 0)); shape.setAttribute('normal', new THREE.InterleavedBufferAttribute(pack, 3, 3)); shape.setAttribute('uv', new THREE.InterleavedBufferAttribute(pack, 2, 6));
    shape.setIndex(new THREE.BufferAttribute(new Uint32Array(bytes, one.faces, one.count), 1)); return shape;
  });

  // The pod is a model. Without its real file (Git LFS left a placeholder) the builder's own block stands in.
  const pod = await new GLTFLoader().loadAsync('/imported/rescue-pod-v002.glb').catch(() => null);
  for (const one of head.things) {
    if (pod && (one.name === 'pod' || one.name === 'pod.seam')) continue;
    const mesh = add(shapes[one.mesh], (one.shaded ? looks : unshaded)[one.look], one.shadow, one.name); mesh.position.fromArray(one.at); mesh.quaternion.fromArray(one.turn); mesh.scale.fromArray(one.size);
  }
  // A glTF model's x runs the other way in Unity.
  const turned = (from, matrix, move) => {
    const shape = new THREE.BufferGeometry(), at = from.attributes.position, to = new Float32Array(at.count * 3), p = new THREE.Vector3(), faces = Array.from(from.index.array);
    for (let i = 0; i < at.count; i++) { p.fromBufferAttribute(at, i).applyMatrix4(matrix); to.set([move[0] - p.x, move[1] + p.y, move[2] + p.z], i * 3); }
    for (let i = 0; i < faces.length; i += 3) [faces[i + 1], faces[i + 2]] = [faces[i + 2], faces[i + 1]];
    shape.setAttribute('position', new THREE.BufferAttribute(to, 3)); shape.setIndex(faces); shape.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(at.count * 2), 2)); shape.computeVertexNormals(); return shape;
  };
  if (pod) {
    pod.scene.updateMatrixWorld(true); const parts = []; pod.scene.traverse(one => { if (one.isMesh) parts.push(one); });
    for (const one of parts) {
      const m = one.material, own = m.emissive ? m.emissive.clone().multiplyScalar(m.emissiveIntensity ?? 1) : new THREE.Color(0), glow = Math.max(own.r, own.g, own.b) > .05;
      const look = await paint({ color: [1, 1, 1], smooth: 1 - (m.roughness ?? .5), metal: m.metalness ?? 0, glow, both: true }); look.uniforms.baseColor.value.setFromColor(glow ? own : m.color); add(turned(one.geometry, one.matrixWorld, [3.5, .01, 0]), look, true, 'pod');
    }
  }

  // The hero: a generic licensed figure, in the pose his speed calls for.
  const hero = await new GLTFLoader().loadAsync('/hero/playground-kid.gltf'), mixer = new THREE.AnimationMixer(hero.scene), skins = []; hero.scene.traverse(one => { if (one.isSkinnedMesh) skins.push(one); });
  const bodies = await Promise.all(skins.map(async skin => {
    const map = await picture(`/hero/playground-kid-${/head/.test(skin.material.name) ? 'head' : 'body'}-color.png`, true), look = await paint({ color: [1, 1, 1], smooth: .3, metal: 0, map, both: true });
    const shape = turned(skin.geometry, new THREE.Matrix4(), [0, 0, 0]), uv = skin.geometry.attributes.uv; for (let i = 0; i < uv.count; i++) shape.attributes.uv.setXY(i, uv.getX(i), 1 - uv.getY(i));
    return add(shape, look, true, 'hero');
  }));
  const stand = moment => {
    const pace = moment.speed < .3 ? 'idle' : moment.speed < 2.6 ? 'walk' : moment.speed < 6.4 ? 'run' : 'sprint', clip = hero.animations.find(one => one.name === pace), p = new THREE.Vector3(), c = Math.cos(moment.turn), s = Math.sin(moment.turn);
    mixer.stopAllAction(); mixer.clipAction(clip).play(); mixer.setTime(moment.t % clip.duration); hero.scene.updateMatrixWorld(true);
    skins.forEach((skin, k) => {
      skin.skeleton.update(); const to = bodies[k].geometry.attributes.position;
      for (let i = 0; i < to.count; i++) { skin.getVertexPosition(i, p); p.applyMatrix4(skin.matrixWorld); to.setXYZ(i, moment.hero[0] - p.x * c + p.z * s, moment.hero[1] + p.y, moment.hero[2] + p.x * s + p.z * c); }
      to.needsUpdate = true; bodies[k].geometry.computeVertexNormals();
    });
  };

  const target = (w, h, samples = 0) => new THREE.WebGLRenderTarget(w, h, { type: THREE.HalfFloatType, samples, minFilter: THREE.LinearFilter, magFilter: THREE.LinearFilter });
  const view = target(wide, high, 4), size = i => [Math.max(2, wide >> i + 1), Math.max(2, high >> i + 1)], down = Array.from({ length: LEVELS }, (_, i) => target(...size(i))), up = down.map((_, i) => target(...size(i))), first = target(...size(0));
  const square = new THREE.Mesh(new THREE.PlaneGeometry(2, 2)), flat = new THREE.Scene(), straight = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); square.frustumCulled = false; flat.add(square);
  const pass = (look, to, values) => { for (const key in values) look.uniforms[key].value = values[key]; square.material = look; renderer.setRenderTarget(to); renderer.render(flat, square.parent && straight); };

  window.draw = time => {
    const moment = head.film.reduce((best, one) => Math.abs(one.t - time) < Math.abs(best.t - time) ? one : best); stand(moment);
    const lens = new THREE.PerspectiveCamera(moment.fov, wide / high, .08, 900); lens.position.set(moment.eye[0], moment.eye[1], -moment.eye[2]); lens.lookAt(moment.aim[0], moment.aim[1], -moment.aim[2]); lens.updateMatrixWorld();
    all.eye.value.fromArray(moment.eye); const beside = new THREE.Vector3(...head.fill.at).setZ(-head.fill.at[2]).applyMatrix4(lens.matrixWorld); all.lampAt.value[fill].set(beside.x, beside.y, -beside.z);
    scene.updateMatrixWorld(true); const things = [...casts, ...others], own = things.map(one => one.material), ahead = lens.getWorldDirection(new THREE.Vector3()), way = all.moonWay.value;
    [[11, 7, all.nearView], [46, 27, all.farView]].forEach(([reach, away, matrix], i) => {
      const middle = lens.position.clone().addScaledVector(ahead, away).setY(0), moon = new THREE.OrthographicCamera(-reach, reach, reach, -reach, .1, 160);
      moon.position.set(middle.x - way.x * 80, middle.y - way.y * 80, middle.z + way.z * 80); moon.lookAt(middle); moon.updateMatrixWorld(); matrix.value.multiplyMatrices(moon.projectionMatrix, moon.matrixWorldInverse);
      for (const one of things) { one.visible = casts.includes(one); one.material = depth; }
      renderer.setRenderTarget(shadows[i]); renderer.setClearColor(0xffffff, 1); renderer.clear(); renderer.render(scene, moon);
    });
    things.forEach((one, i) => { one.visible = !moment.got.includes(one.name); one.material = own[i]; });
    renderer.setRenderTarget(view); renderer.setClearColor(0, 1); renderer.clear();
    pass(skyLook, view, { back: lens.matrixWorld.clone().setPosition(0, 0, 0).multiply(lens.projectionMatrixInverse), skyMap: sky, tint: light(head.sky.tint), level: linear(head.sky.exposure) }); renderer.render(scene, lens);
    pass(bright, first, { from: view.texture, edge: head.grade.bloomAt });
    for (let i = 0, from = first; i < LEVELS; from = down[i++]) { pass(blur, up[i], { from: from.texture, by: new THREE.Vector2(1 / down[i].width, 0) }); pass(blur, down[i], { from: up[i].texture, by: new THREE.Vector2(0, 1 / down[i].height) }); }
    let halo = down[LEVELS - 1]; for (let i = LEVELS - 2; i >= 0; halo = up[i--]) pass(join, up[i], { high: down[i].texture, low: halo.texture, share: .05 + .9 * head.grade.spread });
    const { exposure, contrast, saturation, bloom, vignette } = head.grade; pass(develop, null, { from: view.texture, halo: halo.texture, exposure, contrast, saturation, bloom, vignette });

    const sheet = document.createElement('canvas'); sheet.width = wide; sheet.height = high; const pen = sheet.getContext('2d', { willReadFrequently: true }); pen.drawImage(renderer.domElement, 0, 0);
    const dots = pen.getImageData(0, 0, wide, high).data, counts = new Uint32Array(1001), total = wide * high;
    for (let i = 0; i < dots.length; i += 4) { const Y = .2126 * linear(dots[i] / 255) + .7152 * linear(dots[i + 1] / 255) + .0722 * linear(dots[i + 2] / 255); counts[Math.round(10 * (Y > .008856 ? 116 * Math.cbrt(Y) - 16 : 903.3 * Y))]++; }
    let seen = 0, middle = 0; while (middle < 1000 && (seen += counts[middle]) < total / 2) middle++;
    const share = (from, to) => 100 * counts.slice(from, to).reduce((sum, one) => sum + one, 0) / total;
    return { url: sheet.toDataURL('image/png'), black: share(0, 50), burnt: share(971, 1001), middle: middle / 10 };
  };
};
