// node tools/unity/sync-contact-views.mjs [--verify]
// Keep the pause tour on the browser's camera marks without shipping a second
// scene, review screenshots, or a camera parser in the player.
import { readFile, writeFile } from 'node:fs/promises';
import { registerHooks } from 'node:module';
import { BREAKUP, CUT_TO_YARD, TOUCHDOWN, HANDOFF } from '../../src/game/launch-timing.ts';

const verify = process.argv.includes('--verify');
const runtime = new URL('../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/', import.meta.url);
const destination = new URL('ContactHouseTour.cs', runtime);

// Vite resolves this extensionless Babylon import, Node's ESM loader requires .js.
const hook = registerHooks({
  resolve(name, context, next) {
    return next(name === '@babylonjs/core/Maths/math' ? name + '.js' : name, context);
  },
});
const { HOUSE_VIEWS } = await import('../../src/game/visual/home-tour.ts');
hook.deregister();

function scalar(n) {
  if (!Number.isFinite(n)) throw new Error('Invalid camera coordinate');
  return Number(n.toFixed(6)) + 'f';
}
const point = (x, y, z) => '(' + [x, y, z].map(scalar).join(', ') + ')';
const rows = Object.entries(HOUSE_VIEWS).map(([id, { title, target, alpha, beta, radius, fov }]) => {
  const horizontal = radius * Math.sin(beta);
  const eye = point(target.x + horizontal * Math.cos(alpha), target.y + radius * Math.cos(beta),
    target.z + horizontal * Math.sin(alpha));
  const aim = point(target.x, target.y, target.z);
  return '            new View(' + [JSON.stringify(id), JSON.stringify(title), eye, aim, scalar(fov)].join(', ') + '),';
});
if (!rows.length) throw new Error('Expected a nonempty browser tour');

const progress = await readFile(new URL('FirstContactProgress.cs', runtime), 'utf8');
for (const [name, time] of Object.entries({ SignalAt: BREAKUP, CutToYardAt: CUT_TO_YARD, ImpactAt: TOUCHDOWN, RevealDurationSeconds: HANDOFF })) {
  const value = progress.match(new RegExp('const float ' + name + ' = ([.0-9]+)f;'))?.[1];
  if (Number(value) !== time) throw new Error('Review FirstContactProgress.' + name + ' against launch-timing.ts');
}

const current = await readFile(destination, 'utf8');
const region = /(^ *\/\/ BEGIN synced house views\r?\n)[\s\S]*?(^ *\/\/ END synced house views)/m;
if (!region.test(current)) throw new Error('Missing sync markers in ContactHouseTour.cs');
const eol = current.includes('\r\n') ? '\r\n' : '\n';
const next = current.replace(region, (_, start, end) => start + rows.join(eol) + eol + end);
if (current !== next) {
  if (verify) throw new Error('Run node tools/unity/sync-contact-views.mjs to refresh the First Contact tour');
  await writeFile(destination, next);
}
console.log(`First Contact camera marks ${rows.length}, launch timings 4, ${current === next ? 'verified' : 'updated'}`);
