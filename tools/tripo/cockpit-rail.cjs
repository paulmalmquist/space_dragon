// From a checkout with npm ci: node tools/tripo/cockpit-rail.cjs artifacts/canopy/rail.glb
// Original Tripo switchbox 01a2c200-0b2c-774d-a616-d9d2b776cb3a.
// Decode meshopt and normalized attributes in memory. Use the same packed vertex
// layout as enemy-hulls.cjs, with a single fixed-detail mesh at the pilot's seat.
const { NodeIO } = require('@gltf-transform/core');
const { EXTMeshoptCompression, KHRMeshQuantization } = require('@gltf-transform/extensions');
const { MeshoptDecoder } = require('meshoptimizer');
const sharp = require('sharp');
const fs = require('node:fs');
const assert = require('node:assert/strict');
const crypto = require('node:crypto');

async function main() {
    // Pass the original core.glb export from task 01a2c309-5bfd-7412-9d88-8d27d6b3ed42
    // as argument 1 and --core as argument 2 to pack the matching reactor.
    const core = process.argv[3] === '--core';
    // --emitter packs Maria's palm interface, Tripo 01a2c33c-a503-79b9-9e74-648bc65457f6.
    const emitter = process.argv[3] === '--emitter';
    // Tripo scale setter 01a2c479-444e-70e8-af00-292ee378a4ed
    const setter = process.argv[3] === '--setter';
    const bytes = fs.readFileSync(process.argv[2] || 'artifacts/canopy/rail.glb');
    assert.equal(crypto.createHash('sha256').update(bytes).digest('hex'),
        setter ? 'dff7075e2a4ea6c9bbe39ec12e1e71685fc327b9669423a8b3a293ae42c8a7bb' :
        emitter ? 'b9514d9fe225914c3cbb6b0fc8efa8a544a3eba283723cbf1d7e506de2bd7047' :
        core ? 'e5e10bed1edfd9e787e8f0c1fd0ec93fe0083f19e988057b84bd720f9cd38391' :
        '53cffe6604795acdf7ecda89fa4f210b4e51941f8125f67cd50dc401c9191c27');
    await MeshoptDecoder.ready;
    const io = new NodeIO().registerExtensions([EXTMeshoptCompression, KHRMeshQuantization])
        .registerDependencies({'meshopt.decoder': MeshoptDecoder});
    const gltf = await io.readBinary(bytes);
    const prim = gltf.getRoot().listMeshes()[0].listPrimitives()[0];
    const pos = prim.getAttribute('POSITION'), normal = prim.getAttribute('NORMAL');
    const uv = prim.getAttribute('TEXCOORD_0'), indices = prim.getIndices().getArray();
    const tex = prim.getMaterial().getBaseColorTexture().getImage();
    const color = await sharp(tex).resize(1024, 1024).jpeg({quality: 90}).toBuffer();
    const count = pos.getCount();
    assert(count > 0 && count < 65536 && indices.length % 3 === 0);
    const packed = Buffer.alloc(16 * count + 2 * indices.length);
    const v = [];
    for (let i = 0; i < count; ++i) {
        const start = 16 * i;
        // The four orange toggles sit at +Z. Bring the wired +X face toward
        // the eye (-Z in Unity), with the toggles on the left. Flip winding.
        for (const [k, attribute] of [pos, normal].entries()) {
            attribute.getElement(i, v);
            for (let axis = 0; axis < 3; ++axis) {
                const value = v[2 - axis] * (axis === 1 ? 1 : -1);
                packed.writeInt16LE(Math.round(value * 32767), start + 6*k + 2*axis);
            }
        }
        uv.getElement(i, v);
        packed.writeUInt16LE(Math.round(v[0] * 65535), start + 12);
        packed.writeUInt16LE(Math.round((1 - v[1]) * 65535), start + 14);
    }
    for (let i = 0; i < indices.length; i += 3) {
        for (let k = 0; k < 3; ++k) packed.writeUInt16LE(indices[i+2-k], count * 16 + 2*(i+k));
    }
    const hdr = Buffer.alloc(16);
    hdr.write('SDR1');
    hdr.writeUInt32LE(color.length, 4);
    hdr.writeUInt32LE(count, 8);
    hdr.writeUInt32LE(indices.length, 12);
    const rail = Buffer.concat([hdr, color, packed]);
    const name = setter ? 'setter' : emitter ? 'emitter' : core ? 'core' : 'rail';
    fs.writeFileSync(`unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoHull/${name}.bytes`, rail);
    console.log(name, count, 'vertices,', indices.length/3, 'triangles,', rail.length, 'bytes');
}
main().catch(err => {console.error(err); process.exitCode = 1;});
