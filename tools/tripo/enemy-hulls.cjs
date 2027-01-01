// Run from the repo after npm ci and the tools/tripo/README.md copy + dequantize steps.
// node tools/tripo/enemy-hulls.cjs artifacts/quicksilver/craft/dec
// Inputs e01–e04 from claude/tripo-inbox cafd7274, sd185enemies-af392653.
// The CLI dependency supplies @gltf-transform/core and meshoptimizer via package-lock.json.
const {NodeIO} = require('@gltf-transform/core');
const {MeshoptSimplifier} = require('meshoptimizer');
const sharp = require('sharp');
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');

const output = 'unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoHull';
function uint(value) {
    const b = Buffer.alloc(4);
    b.writeUInt32LE(value);
    return b;
}

function encodeLevel(primitive, target) {
    const pos = primitive.getAttribute('POSITION').getArray();
    const norm = primitive.getAttribute('NORMAL').getArray();
    const uv = primitive.getAttribute('TEXCOORD_0').getArray();
    const indices = Uint32Array.from(primitive.getIndices().getArray());
    const [triangles] = MeshoptSimplifier.simplifyWithAttributes(
        indices, pos, 3, uv, 2, [0.1, 0.1], null, 3 * target, 1, ['Permissive']);
    const [remap, count] = MeshoptSimplifier.compactMesh(triangles);
    assert(count > 0 && count < 65536);
    const vertices = Buffer.alloc(16 * count);
    const faces = Buffer.alloc(2 * triangles.length);
    // Convert GLB +X to the existing drone's -Z. Mirror X like glTFast, then yaw -90.
    // The encounter rotates all enemy visuals another 180 degrees to fly toward +Z.
    for (let i = 0; i < remap.length; ++i) {
        if (remap[i] === 0xffffffff) continue;
        const start = 16 * remap[i];
        for (const [k, source] of [pos, norm].entries()) {
            for (let axis = 0; axis < 3; ++axis) {
                const v = source[3*i + 2-axis] * (axis === 1 ? 1 : -1);
                vertices.writeInt16LE(Math.round(v * 32767), start + 6*k + 2*axis);
            }
        }
        vertices.writeUInt16LE(Math.round(65535 * uv[2*i]), start + 12);
        vertices.writeUInt16LE(Math.round(65535 * (1-uv[2*i+1])), start + 14);
    }
    for (let i = 0; i < triangles.length; i += 3) {
        for (let k = 0; k < 3; k++) faces.writeUInt16LE(triangles[i+2-k], 2*(i+k));
    }
    return Buffer.concat([uint(count), uint(triangles.length), vertices, faces]);
}

// Copy the stock deck in the drone's existing 3x root coordinates. Keep its
// actual contact triangles under Luke. Tuck the outer flanks into the new hull.
function deckPart(node) {
    const part = node.getMesh().listPrimitives()[0];
    const positions = part.getAttribute('POSITION').getArray();
    const indices = part.getIndices().getArray();
    const shift = node.getTranslation();
    const data = Buffer.alloc(12 * positions.length/3 + 2 * indices.length);
    function taper(v, lo, hi) {
        const edge = Math.max(lo, Math.min(v, hi));
        return edge + (v-edge)*0.12;
    }
    for (let i=0; i<positions.length; i+=3) {
        let x = -positions[i], y = shift[1]+positions[i+1], z = shift[2]+positions[i+2];
        if (node.getName() === 'Drone armored hull') {
            x = taper(x,-.24,.24);
            z = taper(z,.04,.67);
            if (y < .32) y = .32+(y-.32)*.28;
        }
        data.writeFloatLE(x,i*4);
        data.writeFloatLE(y,i*4+4);
        data.writeFloatLE(z,i*4+8);
    }
    for (let i=0; i<indices.length; i+=3)
        for (let k=0; k<3; k++) data.writeUInt16LE(indices[i+2-k], positions.length*4+2*(i+k));
    return Buffer.concat([uint(positions.length/3),uint(indices.length),data]);
}

async function main() {
    assert(process.argv[2], 'Pass the folder with decoded e01.glb through e04.glb');
    await MeshoptSimplifier.ready;
    fs.mkdirSync(output, {recursive:true});
    const io = new NodeIO();
    const source = process.argv[3] || 'unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/drone.glb';
    const stock = (await io.read(source)).getRoot().listNodes();
    const deck = ['Drone armored hull','Top armor inlay'].map(s => deckPart(stock.find(n => n.getName() === s)));
    fs.writeFileSync(path.join(output,'deck.bytes'), Buffer.concat(deck));
    for (const name of ['e01','e02','e03','e04']) {
        const doc = await io.read(path.join(process.argv[2], name+'.glb'));
        const meshes = doc.getRoot().listMeshes();
        assert.equal(meshes.length,1);
        const parts = meshes[0].listPrimitives();
        assert.equal(parts.length,1);
        const tex = parts[0].getMaterial().getBaseColorTexture().getImage();
        const color = await sharp(tex).resize(1024,1024).jpeg({quality:88}).toBuffer();
        const levels = [12000,3000,540].map(n => encodeLevel(parts[0], n));
        const data = Buffer.concat([Buffer.from('SDH1'),uint(color.length),color,...levels]);
        fs.writeFileSync(path.join(output, name+'.bytes'), data);
        console.log(name, data.length, 'bytes, triangles', levels.map(l => l.readUInt32LE(4)/3));
    }
}
main().catch(err => {console.error(err);process.exitCode=1;});
