import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import sharp from 'sharp';

const assets = new URL('../unity/SpaceDragon/Assets/SpaceDragon/', import.meta.url);
const read = relative => readFile(new URL(relative, assets));

// First Contact uses a dielectric URP Lit mask. The dragon's glTF ORM texture
// has different channel meanings and must never go through this conversion.
for (const [surface, material] of Object.entries({
  concrete: 'Patio-concrete', grass: 'Yard-grass', plaster: 'Home-plaster', wood: 'Home-wood',
})) {
  test(`First Contact ${surface} binds a linear mask with inverted roughness in alpha`, async () => {
    const prefix = `Imported/Surfaces/${surface}-`;
    const mask = `${prefix}metallic-smoothness.png`;
    const meta = (await read(`${mask}.meta`)).toString();
    const guid = meta.match(/^guid: ([a-f0-9]{32})$/m)?.[1];
    assert.ok(guid, 'missing texture GUID');
    assert.match(meta, /^\s+sRGBTexture: 0$/m);
    assert.match(meta, /^\s+alphaUsage: 1$/m);
    assert.match(meta, /^\s+alphaIsTransparency: 0$/m);
    const mat = (await read(`Generated/${material}.mat`)).toString();
    assert.equal(mat.match(/_MetallicGlossMap:\s+m_Texture: \{[^}]*guid: ([a-f0-9]+)/)?.[1], guid);
    assert.match(mat, /^\s+- _SmoothnessTextureChannel: 0$/m);
    // Green is zero-filled here. Binding it as occlusion would darken the whole surface.
    assert.match(mat, /_OcclusionMap:\s+m_Texture: \{fileID: 0\}/);

    const roughness = await sharp(await read(`${prefix}roughness.png`)).extractChannel('green').raw()
      .toBuffer({ resolveWithObject: true });
    const { data, info } = await sharp(await read(mask)).raw().toBuffer({ resolveWithObject: true });
    assert.equal(info.width, roughness.info.width);
    assert.equal(info.height, roughness.info.height);
    assert.equal(info.channels, 4);
    for (let pixel = 0; pixel < roughness.data.length; pixel++) {
      const i = pixel * 4;
      if (data[i] !== 0 || data[i + 3] !== 255 - roughness.data[pixel]) {
        assert.fail(`Unexpected metallic or smoothness at (${pixel % info.width}, ${Math.floor(pixel / info.width)})`);
      }
    }
  });
}
