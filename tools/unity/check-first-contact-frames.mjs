// Pixel checks for the fixed 16:9 First Contact review cameras. A valid save
// and a changing canvas alone did not detect the invisible shell in COMET.
import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import sharp from 'sharp';

async function rgb(folder, file) {
  const { data, info } = await sharp(resolve(folder, file)).removeAlpha().toColourspace('srgb')
    .raw().toBuffer({ resolveWithObject: true });
  if (info.width * 9 !== info.height * 16 || info.channels !== 3)
    throw new Error('Expected a 16:9 RGB review frame.');
  return { data, width: info.width, height: info.height };
}

export function checkPod({ data, width, height }) {
  // The cyan emissive strip is inside the projected shell, far from the
  // horizon, porch lighting and build label. A bare shadow has no cyan.
  let cyan = 0;
  for (let y = Math.floor(height * .50); y < height * .815; ++y) {
    for (let x = Math.floor(width * .383); x < width * .61; ++x) {
      const i = 3 * (y * width + x);
      const r = data[i], g = data[i + 1], b = data[i + 2];
      if (g > 90 && b > 110 && g > r + 30 && b > r + 30) cyan++;
    }
  }
  if (cyan < width * height * .00005)
    throw new Error('No visible cyan pod strip in the fixed reveal view. Check the WebGL shell material.');
  return cyan;
}

function bounds(brief, view, aspect, slot) {
  const { eye, angles } = view;
  const yaw = angles.y * Math.PI / 180, pitch = angles.x * Math.PI / 180;
  const sx = Math.sin(pitch), cx = Math.cos(pitch), sy = Math.sin(yaw), cy = Math.cos(yaw);
  const [w, d, h] = brief.size;
  const [width, depth] = brief.forward.endsWith('X') ? [d, w] : [w, d];
  const [x0, y0, z0] = brief.anchor;
  const boxes = [];
  for (const anchor of slot === 'shelves' ? [x0, -1.95] : [x0]) {
    const us = [], vs = [];
    for (const dx of [-width/2, width/2]) for (const dy of [0, h]) for (const dz of [-depth/2, depth/2]) {
      const x = anchor + dx - eye.x, y = y0 + dy - eye.y, z = z0 + dz - eye.z;
      const ahead = sy*x + cy*z;
      const scale = 2 * Math.tan(.4) * (cx*ahead - sx*y);
      if (!(scale > 0)) throw new Error('Camera is behind a review anchor.');
      us.push(.5 + (cy*x - sy*z) / (scale * aspect));
      vs.push(.5 - (sx*ahead + cx*y) / scale);
    }
    boxes.push([Math.min(...us), Math.min(...vs), Math.max(...us), Math.max(...vs)]);
  }
  return boxes;
}

export function compareSlot(original, candidate, boxes) {
  const { data, width, height } = original;
  if (width !== candidate.width || height !== candidate.height) throw new Error('Mismatched view dimensions.');
  // Use the workshop's existing >8/255 channel difference (rebuild.py).
  // A small dark fitting occupies much less of the canvas than a full sofa.
  const inside = boxes.map(() => 0);
  let outside = 0;
  for (let i = 0, p = 0; i < data.length; i += 3, p++) {
    if (Math.max(Math.abs(data[i]-candidate.data[i]), Math.abs(data[i+1]-candidate.data[i+1]),
      Math.abs(data[i+2]-candidate.data[i+2])) <= 8) continue;
    const u = p % width / width, v = Math.floor(p / width) / height;
    const index = boxes.findIndex(([l,t,r,b]) => u >= l-.01 && u <= r+.01 && v >= t-.01 && v <= b+.01);
    if (index === -1) outside++;
    else inside[index]++;
  }
  // Require a patch on each object. Do not mistake a moving highlight
  // elsewhere in the frame for a swapped object. Allow for small shadows.
  if (inside.some((count, index) => {
    const [l,t,r,b] = boxes[index];
    return count < Math.max(16, .001 * (r-l) * (b-t) * width * height);
  }))
    throw new Error('No substantial change at one or more furniture anchors.');
  if (outside > .001 * width * height)
    throw new Error('The room changed outside the projected furniture area.');
  return { inside, outside, total: width * height };
}

export async function checkFrames(folder) {
  const report = JSON.parse(await readFile(resolve(folder, 'report.json'), 'utf8'));
  if (report.result !== 'PASS') throw new Error('Gameplay did not finish.');
  const cyan = checkPod(await rgb(folder, 'reveal.png'));
  const result = { cyan, slots: {} };
  if (!report.comparisons) return result;
  const briefs = JSON.parse(await readFile(new URL('../night_shift/briefs.json', import.meta.url)));
  for (const slot of ['sofa','tv','desk','shelves']) {
    const pair = report.comparisons.find(item => item.slot === slot);
    if (!pair?.view) throw new Error('Missing camera measurement for ' + slot);
    const a = await rgb(folder, 'home.' + slot + '.v0.png');
    const b = await rgb(folder, 'home.' + slot + '.v1.png');
    const boxes = bounds(briefs['home.' + slot], pair.view, a.width/a.height, slot);
    result.slots[slot] = compareSlot(a, b, boxes);
  }
  return result;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  checkFrames(process.argv[2]).then(result => console.log(JSON.stringify(result))).catch(error => {
    console.error(error.message);
    process.exitCode = 1;
  });
}
