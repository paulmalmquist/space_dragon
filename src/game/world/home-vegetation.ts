import { LoadAssetContainerAsync } from '@babylonjs/core/Loading/sceneLoader.js';
import { registerBuiltInLoaders } from '@babylonjs/loaders/dynamic.js';
import { Mesh } from '@babylonjs/core/Meshes/mesh.js';
import '@babylonjs/core/Meshes/instancedMesh.js';
import { VertexBuffer } from '@babylonjs/core/Buffers/buffer.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { Matrix, Quaternion, Vector3 } from '@babylonjs/core/Maths/math.js';
import type { ShadowGenerator } from '@babylonjs/core/Lights/Shadows/shadowGenerator.js';
import type { AssetContainer } from '@babylonjs/core/assetContainer.js';
import type { InstancedMesh } from '@babylonjs/core/Meshes/instancedMesh.js';
import type { Scene } from '@babylonjs/core/scene.js';
import { PALMS, TREES, type HedgeSpec } from '../traversal/home-block.ts';

// The date palm and two coastal-tree derivatives are already shipped by Town Drive.
// See public/assets/drive/vegetation/PROVENANCE.json for credits and source hashes.
const names = ['palm', 'canopy-distant', 'hedge-distant', 'canopy', 'hedge'] as const;
type Plant = typeof names[number];

function prototypes(container: AssetContainer, kind: Plant, porch = false) {
  if (!porch) container.addAllToScene();
  const parts: Mesh[] = [];
  for (const mesh of container.meshes) {
    if (!(mesh instanceof Mesh) || !mesh.getTotalVertices()) continue;
    mesh.isVisible = mesh.isPickable = false;
    // The intermediate palm retains individual leaflets. Fruit is subpixel here.
    if (kind === 'palm' && (!mesh.name.includes('.far.') || mesh.material?.name === 'Ripe dates')) continue;
    if ((kind === 'canopy' || kind === 'hedge') && !mesh.name.includes(porch ? '.near.' : '.far.')) continue;
    const transform = mesh.computeWorldMatrix(true).clone();
    mesh.bakeTransformIntoVertices(transform);
    mesh.parent = null;
    mesh.position.setAll(0); mesh.scaling.setAll(1); mesh.rotationQuaternion = null; mesh.rotation.setAll(0);
    mesh.refreshBoundingInfo();
    mesh.receiveShadows = false;
    const material = mesh.material;
    if (material instanceof PBRMaterial) {
      material.backFaceCulling = false;
      // Static night planting receives baked light, so there are no per-pixel
      // room, monitor, pod, shadow, environment or specular passes on leaf cards.
      material.bumpTexture = null;
      material.metallicTexture = null;
      material.unlit = true;
      material.disableLighting = true;
      if (material.name.endsWith('_leaves')) {
        // Preserve photographed leaf silhouettes even on the smaller mip levels.
        material.transparencyMode = PBRMaterial.PBRMATERIAL_ALPHATEST;
        material.alphaCutOff = .32;
        if (material.albedoTexture) material.albedoTexture.hasAlpha = true;
      }
    }
    // Baked ambient sky and soft warm backlighting. Leaves transmit a little
    // light through their back faces while the inside of the crown stays dark.
    const normal = mesh.getVerticesData(VertexBuffer.NormalKind)!;
    const vertices = mesh.getVerticesData(VertexBuffer.PositionKind)!;
    const colors = new Float32Array(mesh.getTotalVertices() * 4);
    for (let i = 0, c = 0; i < vertices.length; i += 3, c += 4) {
      const y = vertices[i + 1];
      const open = kind === 'palm' ? y / 12 : kind.startsWith('canopy') ? y / 3.4 : y / .84;
      const facing = normal[i + 1];
      const sky = (.27 + .73 * open) * (.53 + .47 * Math.abs(facing));
      const edge = Math.max(0, normal[i] * .87 + facing * .49) ** 2;
      colors[c] = sky * .18 + edge * .085;
      colors[c + 1] = sky * .25 + edge * .068;
      colors[c + 2] = sky * .35 + edge * .053;
      if (porch) {
        const bounce = .18 + .35 * Math.max(0, open);
        colors[c] += bounce;
        colors[c + 1] += bounce * .87;
        colors[c + 2] += bounce * .58;
      }
      colors[c + 3] = 1;
    }
    mesh.setVerticesData(VertexBuffer.ColorKind, colors);
    parts.push(mesh);
  }
  if (!parts.length) throw new Error('Missing plant geometry in ' + kind);
  return parts;
}

/** Fixed plantings outside the travel lane. Instances share vertex buffers, textures
 * and material state, but have their own bounds for per-camera frustum culling. */
export function plantHome(scene: Scene, hedges: readonly HedgeSpec[], fallback: () => void, shadows?: ShadowGenerator) {
  const canvas = scene.getEngine().getRenderingCanvas();
  const containers: AssetContainer[] = [];
  const plants: InstancedMesh[] = [];
  // Through the east wall, the patio door and both side windows are the only
  // openings. Reject a whole bounding box only if it lies past an aperture
  // plane. Other views (including above-roof cutaways) use ordinary frustum
  // culling. Re-test only on camera movement, with a slight guard band.
  const lastEye = new Vector3(0, -10, 0);
  let clipped = false;
  const visibility = scene.onBeforeActiveMeshesEvaluationObservable.add(() => {
    const eye = scene.activeCamera?.position;
    if (!plants.length || !eye) return;
    const indoors = eye.x > -7.32 && eye.x < -.75 && Math.abs(eye.z) < 2.75 && eye.y < 2.4;
    if (!indoors) {
      if (clipped) for (const plant of plants) plant.isVisible = true;
      clipped = false;
      return;
    }
    if (clipped && Vector3.DistanceSquared(eye, lastEye) < .0001) return;
    clipped = true;
    lastEye.copyFrom(eye);
    const near = -.48 - eye.x;
    for (const plant of plants) {
      const { minimumWorld: min, maximumWorld: max } = plant.getBoundingInfo().boundingBox;
      const far = max.x - eye.x;
      plant.isVisible = max.x > -.6 &&
        (min.y - eye.y) * near < (2.54 - eye.y) * far &&
        (min.z - eye.z) * near < (2.86 - eye.z) * far &&
        (max.z - eye.z) * near > (-2.86 - eye.z) * far;
    }
  });
  let disposed = false;
  function clear() {
    visibility.remove();
    for (const plant of plants) {
      shadows?.removeShadowCaster(plant, false);
      plant.dispose();
    }
    containers.forEach(c => c.dispose());
    containers.length = plants.length = 0;
  }
  async function load(name: Plant) {
    const source = new URL(`${import.meta.env.BASE_URL}assets/drive/vegetation/${name}.glb`, window.location.href).href;
    const container = await LoadAssetContainerAsync(source, scene, { pluginExtension: '.glb' });
    if (disposed || scene.isDisposed) { container.dispose(); return; }
    containers.push(container);
    return container;
  }
  const install = async () => {
    if (canvas) canvas.dataset.planting = 'loading';
    registerBuiltInLoaders();
    const results = await Promise.allSettled(names.map(load));
    if (disposed || scene.isDisposed) return;
    const [palm, canopy, shrub, gardenTree, gardenShrub] = results.map((r, i) => {
      if (r.status === 'rejected') throw r.reason;
      return prototypes(r.value!, names[i]);
    });
    // Reuse the near LOD already in the hedge asset for the three shrubs
    // beside the entrance. Their baked warm bounce comes from the sconces.
    const hedge = results[4];
    const porchShrub = hedge.status === 'fulfilled' ? prototypes(hedge.value!, 'hedge', true) : gardenShrub;
    let seed = 839;
    const rand = () => (seed = (seed * 1664525 + 1013904223) >>> 0) / 4294967296;
    function group(parts: Mesh[], x: number, z: number, height: number, width: number, depth = width,
        yaw = rand() * Math.PI * 2, leanX = 0, leanZ = 0) {
      const spin = Quaternion.RotationYawPitchRoll(yaw, 0, 0);
      const scale = new Vector3(width, height, depth);
      const position = new Vector3(x, 0, z);
      // The scan's tree origin is centred on the canopy, almost a metre
      // from its root. Centre the trunk on the traversal solid instead.
      if (parts === canopy || parts === gardenTree) {
        const base = new Vector3(.07 * width, 0, -.96 * depth);
        base.rotateByQuaternionToRef(spin, base);
        position.subtractInPlace(base);
        position.y = -.04 * height;
      }
      for (const part of parts) {
        const plant = part.createInstance('home.plant.' + plants.length);
        plant.isVisible = true; plant.isPickable = false;
        const matrix = Matrix.Compose(scale, spin, position);
        // Anchor palms lean from their mapped foot to the existing swing point.
        if (parts === palm) matrix.setRowFromFloats(1, leanX / 10.4, height, leanZ / 10.4, 0);
        plant.freezeWorldMatrix(matrix);
        plants.push(plant);
        // Only plants reaching onto the playable lawn cast into the local map.
        if (Math.abs(z) < 5.4 && x > 0 && x < 10.2) shadows?.addShadowCaster(plant, false);
      }
    }
    for (const p of PALMS) group(palm, p.x, p.z, p.height / 11, p.height / 9.6, undefined, undefined, p.leanX, p.leanZ);
    for (const t of TREES) group(gardenTree, t.x, t.z, (t.height + 2) / 3.4, t.crown / 2, undefined, t.limbZ < 0 ? Math.PI : 0);

    // Fence-height plants, a taller middle layer and a broken distant skyline.
    // Keep the east gate and the sightline to the lake between them clear.
    for (const [x, z, h] of [
      [.54, 6.9, 4.8], [1.37, 7.45, 3.8], [10.3, 7.84, 5.9], [11.1, 8.2, 4.1], [10.08, -8.9, 4.8],
    ]) group(palm, x, z, h / 11, h / 8.1, undefined, undefined, rand() - .5, .1);
    for (const [x, z, h] of [
      [2.3, 8.3, 4.4], [4.6, 8.9, 3.2], [10.9, 11, 6.7], [14.7, 6.5, 4.4], [15.4, -6.1, 4],
      [-.7, -11.6, 6.8], [7, -12.1, 5], [14.9, -14.8, 5.6], [13.2, 16.2, 7.4],
    ]) group(gardenTree, x, z, h / 3.4, h / 3.8);
    for (const side of [-1, 1]) {
      for (let x = -31; x < 19; x += 4 + rand() * 3) {
        const h = 4 + rand() * 6;
        group(canopy, x, side * ((side < 0 ? 37 : 34) + rand() * 2), h / 3.4, h / 3.2);
      }
    }

    for (const h of hedges) {
      const across = h.maxX - h.minX > h.maxZ - h.minZ;
      const length = across ? h.maxX - h.minX : h.maxZ - h.minZ;
      const count = Math.ceil(length / 2.4);
      for (let i = 0; i < count; i++) {
        const offset = (i + .5) * length / count;
        const x = across ? h.minX + offset : (h.minX + h.maxX) / 2;
        const z = across ? (h.minZ + h.maxZ) / 2 : h.minZ + offset;
        group(shrub, x, z, h.height * (1.34 + .19 * rand()), 1.21, .36, (across ? 0 : Math.PI / 2) + Math.PI * (i % 2));
      }
    }
    for (const [x, z, h] of [
      [-1.7, -4.1, 1.1], [-4.4, -4, 1.3], [-9.8, -3.9, 1.2], [-13.2, -4, 1], [-18.3, -1.6, 1.1],
      [-18.3, 2.6, .9], [-18.2, 8.2, 1.1], [.33, 4.28, .95], [.68, 4.74, 1.23], [9.2, 4.5, .8],
      [.4, -4.4, .9], [11.2, 5.5, 1.2], [11.4, -7.6, 1.1], [1, 13.4, 1.2], [1, -11.4, 1.2],
      [.44, 6.1, 2.32], [1.4, 6.35, 2.04], [2.6, 6.42, 1.63], [3.9, 6.28, 2.22], [4.8, 6.4, 2.66],
      [10.72, 4.68, 1.82], [10.96, 3.62, 1.28], [10.83, 2.72, 1.33], [11.1, -2.65, 1.73], [11.15, -4.5, 2.2],
    ]) group(x < -17.5 ? porchShrub : Math.abs(z) < 8 && x > -3 ? gardenShrub : shrub, x, z, h / .77, .46 + .12 * (h - 1));
    // The court ends at a pale wall with small, uneven groups of palms.
    // Keep the drive, garage and the front walk clear at ground level.
    for (const [x, z, h] of [
      [-16.6, -36.8, 9.8], [-19.2, -37.1, 7.2], [-32, -36.6, 9.1], [-35, -38, 7.5],
      [-18.67, 14.7, 6.5], [-17.36, -13.9, 5.5], [-34.1, 3.4, 7.7], [-33, -9, 6.2],
    ]) group(palm, x, z, h / 11, h / 8.1, undefined, undefined, rand() - .5, .35);
    for (const [x, z, h] of [
      [-34, -36.4, 8.3], [-12.5, -36.3, 8.4], [-36.1, -18.4, 6.9], [-36.4, 8.1, 7.4],
    ]) group(gardenTree, x, z, h / 3.4, h / 3.8);
    for (const [x, z, h] of [
      [-18.31, -2.78, .66], [-18.53, -.91, .64], [-18.64, 2.09, .59], [-18.61, 3.05, .66],
      [-18.42, 8.75, .72], [-18.32, 9.48, .78], [-33.8, 2.6, .91], [-33.47, 3.4, .56],
    ]) group(gardenShrub, x, z, h / .77, .31 + .15 * h);
    if (canvas) canvas.dataset.planting = 'ready';
  };
  void install().catch(error => {
    if (disposed || scene.isDisposed) return;
    clear();
    console.warn('Home planting unavailable. Using local geometry.', error);
    fallback();
    if (canvas) canvas.dataset.planting = 'fallback';
  });
  return () => { disposed = true; clear(); };
}
