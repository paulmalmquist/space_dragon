// Pack one textured, rigid Tripo GLB for the boarding lab, entirely offline.
// node tools/tripo/pressure-plate.cjs hatch.glb hatch.bytes --front=+Z --to=-Y --turn=0
// Omit the axis flags to retain the authored world axes. Positive turns follow
// the right-hand rule about the output face normal. No implicit mirror.
// SDP1, little-endian: u32 JPEG size + JPEG, u32 vertices, u32 indices,
// 16 bytes/vertex (snorm16 xyz, snorm16 normal, unorm16 u and 1-v), u16
// indices, u32 PNG size + optional linear metallic(R)/smoothness(A) PNG.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const {NodeIO} = require('@gltf-transform/core');
const {ALL_EXTENSIONS} = require('@gltf-transform/extensions');
const {dequantize, transformPrimitive, normals} = require('@gltf-transform/functions');
const {MeshoptDecoder, MeshoptSimplifier} = require('meshoptimizer');
const sharp = require('sharp');

const size = 512;
function u32(x) { const b = Buffer.alloc(4); b.writeUInt32LE(x); return b; }
function axis(s) {
    assert(/^[+-]?[XYZ]$/i.test(s), 'Expected an axis such as +Z or -Y');
    return [...'XYZ'].map(c => c === s.toUpperCase().at(-1) ? (s.startsWith('-') ? -1 : 1) : 0);
}
const cross = (a,b) => a.map((_,i) => a[(i+1)%3]*b[(i+2)%3] - a[(i+2)%3]*b[(i+1)%3]);
const dot = (a,b) => a[0]*b[0] + a[1]*b[1] + a[2]*b[2];
function rotate(axis, angle) {
    const s = Math.sin(angle), c = Math.cos(angle);
    return p => cross(axis,p).map((r,i) => r*s + p[i]*c + axis[i]*dot(axis,p)*(1-c));
}
function orient(front, to, turn) {
    if (!front) return p => p;
    const a = axis(front), b = axis(to);
    const align = dot(a,b) === 1 ? p => p :
        dot(a,b) === -1 ? rotate(a[0] ? axis('Y') : axis('X'), Math.PI) :
        rotate(cross(a,b), Math.PI / 2);
    const roll = rotate(b, turn * Math.PI/180);
    return p => roll(align(p));
}

async function paint(material) {
    async function rgb(tex) {
        return sharp(tex.getImage()).resize(size,size,{fit:'fill'}).toColourspace('srgb')
            .removeAlpha().raw().toBuffer();
    }
    const raw = {width:size, height:size, channels:3};
    const colour = await rgb(material.getBaseColorTexture());
    const factor = material.getBaseColorFactor();
    assert(factor[3] === 1, 'An opaque pressure plate is required');
    // glTF factors are linear and base-colour texels are sRGB.
    for (let k=0; k<3; k++) if (factor[k] !== 1) {
        const lut = Uint8Array.from({length:256}, (_,i) => {
            const c = i/255;
            const v = factor[k] * (c <= .04045 ? c/12.92 : ((c+.055)/1.055)**2.4);
            return Math.round(255 * (v <= .0031308 ? v*12.92 : 1.055*v**(1/2.4)-.055));
        });
        for (let i=k; i<colour.length; i+=3) colour[i] = lut[colour[i]];
    }
    const jpeg = await sharp(colour,{raw}).jpeg({quality:92,chromaSubsampling:'4:4:4'}).toBuffer();
    const mr = material.getMetallicRoughnessTexture();
    if (!mr) return [jpeg,Buffer.alloc(0)];
    const mask = await rgb(mr), pixels = Buffer.alloc(4*size*size);
    for (let i=0; i<size*size; i++) {
        pixels[i*4] = Math.round(mask[i*3+2] * material.getMetallicFactor());
        pixels[i*4+3] = 255 - Math.round(mask[i*3+1] * material.getRoughnessFactor());
    }
    return [jpeg,await sharp(pixels,{raw:{...raw,channels:4}}).png().toBuffer()];
}

async function main() {
    const [input,output,...flags] = process.argv.slice(2);
    assert(input && output && /\.bytes$/i.test(output),
        'Pass input.glb output.bytes [--front=+Z --to=-Y --turn=0] [--faces=12000]');
    const options = {};
    for (const flag of flags) {
        const m = /^--(front|to|turn|faces)=(.+)$/.exec(flag);
        assert(m && !(m[1] in options), 'Unexpected option: '+flag);
        options[m[1]] = m[2];
    }
    const limit = Number(options.faces ?? 12000), turn = Number(options.turn ?? 0);
    assert(Number.isInteger(limit) && limit>0 && limit<=20000 && Number.isFinite(turn));
    assert(options.front || (!options.to && !options.turn), 'Specify --front when using --to or --turn');
    const map = orient(options.front, options.to || '-Y', turn);
    await Promise.all([MeshoptDecoder.ready,MeshoptSimplifier.ready]);
    const io = new NodeIO().registerExtensions(ALL_EXTENSIONS)
        .registerDependencies({'meshopt.decoder':MeshoptDecoder,
            'draco3d.decoder':await require('draco3dgltf').createDecoderModule()});
    const doc = await io.readBinary(fs.readFileSync(input));
    await doc.transform(dequantize());
    const root = doc.getRoot(), scene = root.getDefaultScene() || root.listScenes()[0];
    if (root.listMeshes().some(m => m.listPrimitives().some(p => !p.getAttribute('NORMAL'))))
        await doc.transform(normals({overwrite:false}));
    const xyz=[], normal=[], tex=[], faces=[];
    const min = [Infinity,Infinity,Infinity], max = [-Infinity,-Infinity,-Infinity];
    let material;
    scene.traverse(node => {
        if (!node.getMesh()) return;
        assert(!node.getSkin(), 'Use a rigid model');
        for (const source of node.getMesh().listPrimitives()) {
            assert(source.getMode()===4 && !source.listTargets().length, 'Expected static triangles');
            material ??= source.getMaterial();
            assert(material && source.getMaterial()===material && material.getBaseColorTexture(),
                'Use one shared textured material');
            // Work on copies so instancing or shared accessors cannot compound transforms.
            const p = source.clone();
            for (const attr of p.listSemantics()) p.setAttribute(attr,p.getAttribute(attr).clone());
            if (p.getIndices()) p.setIndices(p.getIndices().clone());
            transformPrimitive(p,node.getWorldMatrix());
            const pos=p.getAttribute('POSITION'), n=p.getAttribute('NORMAL'), uv=p.getAttribute('TEXCOORD_0');
            const first = xyz.length/3, idx = p.getIndices()?.getArray();
            assert(uv && n && pos.getCount()===uv.getCount() && n.getCount()===uv.getCount());
            for (let i=0; i<pos.getCount(); i++) {
                const v=pos.getElement(i,[]);
                for (let k=0; k<3; k++) {
                    min[k]=Math.min(min[k],v[k]); max[k]=Math.max(max[k],v[k]);
                }
                xyz.push(...v); normal.push(...n.getElement(i,[])); tex.push(...uv.getElement(i,[]));
            }
            for (let j=0; j<(idx ? idx.length : pos.getCount()); j++) faces.push(first+(idx ? idx[j] : j));
        }
    });
    assert(material && faces.length && faces.length%3 === 0);
    for (const info of [material.getBaseColorTextureInfo(),material.getMetallicRoughnessTextureInfo()])
        if (info) assert(info.getTexCoord()===0 && !info.getExtension('KHR_texture_transform'),
            'Bake textures onto UV0 before packing');
    const centre=min.map((x,i)=>(x+max[i])/2), span=min.map((x,i)=>max[i]-x);
    let indices = Uint32Array.from(faces);
    if (indices.length > 3*limit) [indices]=MeshoptSimplifier.simplifyWithAttributes(
        indices,Float32Array.from(xyz),3,Float32Array.from(tex),2,[.1,.1],null,3*limit,1,['Permissive']);
    assert(indices.length && indices.length <= 3*limit, 'Unable to meet requested triangle budget');
    const [remap,count]=MeshoptSimplifier.compactMesh(indices);
    assert(count>0 && count<65536);
    const kept=[];
    for (let i=0; i<remap.length; i++) if (remap[i]!==0xffffffff) {
        const pos=map(xyz.slice(i*3,i*3+3).map((x,k)=>x-centre[k]));
        kept[remap[i]] = {i,pos};
    }
    // Measure after orienting and simplifying so a discarded outlier cannot
    // leave the surviving part off-centre or oversize its fitting.
    const bounds = [0,1,2].map(k => {
        let lo=Infinity,hi=-Infinity;
        for (const {pos} of kept) {lo=Math.min(lo,pos[k]);hi=Math.max(hi,pos[k]);}
        return {mid:(lo+hi)/2, half:(hi-lo)/2};
    });
    const radius=Math.max(...bounds.map(b=>b.half));
    assert(Number.isFinite(radius) && radius>0);
    const vertices=Buffer.alloc(16*count), triangles=Buffer.alloc(2*indices.length);
    kept.forEach(({i,pos},offset)=>{
        const n=map(normal.slice(3*i,3*i+3)), len=Math.hypot(...n);
        assert(Number.isFinite(len) && len>0,'Invalid normal');
        for(let k=0;k<3;k++){
            vertices.writeInt16LE(Math.round((pos[k]-bounds[k].mid)/radius*32767),16*offset+2*k);
            vertices.writeInt16LE(Math.round(n[k]/len*32767),16*offset+6+2*k);
        }
        for(let k=0;k<2;k++){
            const v=k ? 1-tex[2*i+1] : tex[2*i];
            assert(v>=-.001 && v<=1.001,'Bake tiled UVs before packing');
            vertices.writeUInt16LE(Math.round(Math.max(0,Math.min(1,v))*65535),16*offset+12+2*k);
        }
    });
    indices.forEach((x,i)=>triangles.writeUInt16LE(x,i*2));
    const [jpeg,mask]=await paint(material);
    const bytes=Buffer.concat([Buffer.from('SDP1'),u32(jpeg.length),jpeg,u32(count),u32(indices.length),
        vertices,triangles,u32(mask.length),mask]);
    fs.writeFileSync(output,bytes,{flag:'wx'});
    console.log(JSON.stringify({input,output,centre,span,thinAxis:'XYZ'[span.indexOf(Math.min(...span))],
        halfExtents:bounds.map(b=>b.half/radius),vertices:count,faces:indices.length/3,
        jpeg:jpeg.length,metallicGloss:mask.length,bytes:bytes.length}));
}
main().catch(e=>{console.error(e.message);process.exitCode=1;});
