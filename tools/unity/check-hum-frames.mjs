// Integrity check for the eight canvas files from verify-hum.mjs.
import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import sharp from 'sharp';
import { sha256 } from '../clip/web-capture.mjs';

export async function checkHumFrames(folder) {
  const report = JSON.parse(await readFile(resolve(folder, 'report.json'), 'utf8'));
  if (report.route !== 'The Hum' || report.result !== 'PASS' || report.blocks?.atMap !== true ||
      report.blocks.day !== 2 || report.blocks.notes !== 1 || report.samples?.length !== 11 ||
      report.samples.some(({measurement}, index) => measurement.beat !== index))
    throw new Error('Missing The Hum, ordered chapter beats or the saved Day 2 map.');
  const files = ['title', 'living-room', 'pod', 'map', 'flight', 'goodnight', 'day-two', 'blocks-map'];
  const seen = new Set();
  for (const name of files) {
    const file = name + '.png';
    const bytes = await readFile(resolve(folder, file));
    const hash = sha256(bytes);
    if (!report.screenshots?.includes(file) || report.sha256?.[file] !== hash || seen.has(hash))
      throw new Error('Unverified or duplicate frame: '+file);
    seen.add(hash);
    const { data, info } = await sharp(bytes).greyscale().resize(64, 36).raw()
      .toBuffer({ resolveWithObject:true });
    if (info.channels !== 1 || Math.max(...data) - Math.min(...data) <= 12)
      throw new Error('Blank canvas: '+file);
  }
  return { route:report.route, beats:report.samples.length, frames:seen.size, day:report.blocks.day };
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href)
  console.log(JSON.stringify(await checkHumFrames(process.argv[2])));
