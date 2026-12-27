// Measure base-color texels per centimetre on the exported Hum room and Town Drive strips.
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { NodeIO } from '@gltf-transform/core';
import sharp from 'sharp';
import { Matrix3, Matrix4, Triangle, Vector3 } from 'three';

export function sampleTriangle([a, b, c], [u, v, w], width, height) {
  const area = new Triangle(a, b, c).getArea();
  if (area === 0) return null;
  // Repeats count. Taking each UV modulo one would erase complete tiles.
  const uvArea = Math.abs((v[0] - u[0]) * (w[1] - u[1]) - (v[1] - u[1]) * (w[0] - u[0])) / 2;
  const density = Math.sqrt(uvArea * width * height / area) / 100;
  assert(Number.isFinite(density) && Number.isFinite(area), 'Non-finite triangle');
  return { area, density };
}

export function summarize(samples, target) {
  const sorted = samples.filter(Boolean).sort((a, b) => a.density - b.density);
  const area = sorted.reduce((sum, face) => sum + face.area, 0);
  assert(area > 0, 'No measurable triangles');
  let cumulative = 0, passing = 0, median;
  for (const face of sorted) {
    cumulative += face.area;
    if (cumulative >= area / 2) median ??= face.density;
    if (face.density >= target) passing += face.area;
  }
  const round = x => Number(x.toFixed(3));
  return {
    triangles: sorted.length, degenerate: samples.length - sorted.length,
    squareMetres: round(area), medianPxPerCm: round(median),
    target, percentAtTarget: Number((100 * passing / area).toFixed(6))
  };
}

// Matches StorySet's SDT1 reader. A part such as walls+hall shares the walls atlas.
export function* readRoom(data) {
  assert.equal(data.toString('ascii', 0, 4), 'SDT1');
  let offset = 4;
  function int() { const x = data.readUInt32LE(offset); offset += 4; return x; }
  const parts = int();
  for (let i = 0; i < parts; i++) {
    const length = data.readUInt8(offset++);
    const part = data.toString('utf8', offset, offset + length);
    offset += length;
    const count = int(), submeshes = int();
    const positions = Array.from({ length: count }, () => {
      const v = new Vector3(data.readFloatLE(offset), data.readFloatLE(offset + 4), data.readFloatLE(offset + 8));
      offset += 12;
      return v;
    });
    offset += count * 4; // packed normals
    const uv = Array.from({ length: count }, () => {
      const pair = [data.readUInt16LE(offset) / 65535, data.readUInt16LE(offset + 2) / 65535];
      offset += 4;
      return pair;
    });
    const indices = [];
    for (let s = 0; s < submeshes; s++) {
      const n = int();
      assert.equal(n % 3, 0);
      for (let j = 0; j < n; j++) indices.push(int());
    }
    yield { sheet: part.split('+')[0], positions, uv, indices };
  }
  assert.equal(offset, data.length, 'Trailing SDT1 data');
}

function append(samples, positions, uv, indices, width, height) {
  assert.equal(indices.length % 3, 0);
  for (let i = 0; i < indices.length; i += 3) {
    const a = indices[i], b = indices[i + 1], c = indices[i + 2];
    samples.push(sampleTriangle([positions[a], positions[b], positions[c]], [uv[a], uv[b], uv[c]], width, height));
  }
}

async function room(project) {
  const directory = path.join(project, 'StoryData');
  const samples = {}, web = [];
  const importer = await readFile(path.join(project, 'Assets/Editor/SpaceDragonWebStory.cs'), 'utf8');
  const webCap = Number(importer.match(/texture\.maxTextureSize\s*=\s*(\d+);/)?.[1]);
  assert(webCap > 0, 'Unknown WebGL texture size limit');
  for (const { sheet, positions, uv, indices } of readRoom(await readFile(path.join(directory, 'room.sds')))) {
    const { width, height } = await sharp(path.join(directory, `room_${sheet}_c.jpg`)).metadata();
    const scale = Math.min(1, webCap / Math.max(width, height));
    append(samples[sheet] ??= [], positions, uv, indices, width, height);
    append(web, positions, uv, indices, width * scale, height * scale);
  }
  const all = Object.values(samples).flat();
  return {
    ...Object.fromEntries(Object.entries(samples).map(([name, rows]) => [name, summarize(rows, 5)])),
    room: summarize(all, 5), webCap, roomWebEstimate: summarize(web, 5)
  };
}

// TownDriveSurfaceArt.SurfaceTileMetres and the horizontal branch of ProjectSurfaceUv.
// Unity replaces the original UVs and clears KHR_texture_transform for these materials.
export function tileMetres(source) {
  const metres = new Map();
  for (const [, cases, size] of source.matchAll(/((?:case\s+"[^"]+":\s*)+)return\s+([\d.]+)f;/g)) {
    for (const [, name] of cases.matchAll(/"([^"]+)"/g)) metres.set(name, Number(size));
  }
  return metres;
}

async function street(project) {
  const directory = path.join(project, 'Assets/SpaceDragon/TownDrive/Imported');
  const metres = tileMetres(await readFile(path.join(directory, '../Editor/TownDriveSurfaceArt.cs'), 'utf8'));
  const manifest = JSON.parse(await readFile(path.join(directory, 'town-drive-scene-v001.json'), 'utf8'));
  assert.equal(manifest.units, 'metres');
  const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
  const samples = {};
  let strips = 0;
  const chunks = manifest.assets.filter(a => a.kind === 'roadChunk');
  for (const chunk of chunks) {
    const doc = await io.read(path.join(directory, chunk.path));
    const expected = new Map(chunk.nodeState.filter(n => n.visible && n.enabled &&
      /^drive\.chunk\.\d+\.(road|verge|sidewalk|gutter|curb)\./.test(n.name)).map(n => [n.name, n.materialName]));
    doc.getRoot().getDefaultScene().traverse(node => {
      const name = node.getName();
      if (!expected.has(name)) return;
      const world = new Matrix4().fromArray(node.getWorldMatrix());
      const normalMatrix = new Matrix3().getNormalMatrix(world);
      for (const primitive of node.getMesh().listPrimitives()) {
        assert.equal(primitive.getMode(), 4);
        const material = primitive.getMaterial();
        assert.equal(material.getName(), expected.get(name));
        const tile = metres.get(material.getName());
        assert(tile > 0, 'Unknown tile size for ' + name);
        const [width, height] = material.getBaseColorTexture().getSize();
        assert(Math.max(width, height) <= 2048, 'Town Drive import cap requires rescaling');
        const vertices = primitive.getAttribute('POSITION'), normals = primitive.getAttribute('NORMAL');
        const positions = Array.from({ length: vertices.getCount() }, (_, i) => {
          const normal = new Vector3().fromArray(normals.getElement(i, [])).applyNormalMatrix(normalMatrix);
          assert(Math.abs(normal.y) > .7071067, 'Non-horizontal projection on ' + name);
          return new Vector3().fromArray(vertices.getElement(i, [])).applyMatrix4(world);
        });
        const uv = positions.map(p => [p.x / tile, p.z / tile]);
        append(samples[name.split('.')[3]] ??= [], positions, uv, primitive.getIndices().getArray(), width, height);
      }
      strips++;
      expected.delete(name);
    });
    assert.equal(expected.size, 0, 'Missing exported strip in ' + chunk.path);
  }
  return {
    chunks: chunks.length, strips,
    ...Object.fromEntries(Object.entries(samples).map(([name, rows]) => [name, summarize(rows, 2.5)])),
    street: summarize(Object.values(samples).flat(), 2.5)
  };
}

if (import.meta.main) {
  const project = path.resolve('unity/SpaceDragon');
  console.log(JSON.stringify({ hum: await room(project), townDrive: await street(project) }, null, 2));
}
