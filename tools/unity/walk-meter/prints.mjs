// Draws two files written by Peek's Prints test, seen from above: where each foot stood while it carried weight.
// A foot that stays put leaves one clean print. A foot that slides leaves a smear.
//   PRINTS=/tmp/old.txt OLD=all FIRST=2 FROM=56 TO=62 dotnet test tools/unity/walk-meter -c Release -- "NUnit.Where=method == 'Prints'"
//   PRINTS=/tmp/new.txt         FIRST=2 FROM=56 TO=62 dotnet test tools/unity/walk-meter -c Release -- "NUnit.Where=method == 'Prints'"
//   node tools/unity/walk-meter/prints.mjs /tmp/old.txt /tmp/new.txt out.svg
import { readFileSync, writeFileSync } from 'node:fs';

const [before, after, out] = process.argv.slice(2);
if (!out) throw new Error('Name the old prints, the new prints and the file to write.');
const ink = { Paul: '#8a5a2b', Maria: '#c2453c', Luke: '#2b5fc0', Luna: '#d9a400', Lyla: '#d556a6' };

/** Every time a foot was put down, with the places its sole was on each frame until it was lifted. */
function plants(path) {
  const all = [], open = new Map();
  for (const line of readFileSync(path, 'utf8').trim().split('\n')) {
    const [frame, who, foot, ...at] = line.split(' '), key = who + foot, f = +frame, sole = [0, 2, 4, 6].map(k => [+at[k], +at[k + 1]]);
    let plant = open.get(key);
    if (!plant || f > plant.last + 1) all.push(plant = { who, soles: [] }), open.set(key, plant);
    plant.last = f; plant.soles.push(sole);
  }
  return all.filter(plant => plant.soles.length > 6);                    // a tenth of a second
}
const films = [plants(before), plants(after)], spots = films.flat().flatMap(p => p.soles.flat());
const [left, right] = [Math.min, Math.max].map(f => f(...spots.map(p => p[0]))), [low, high] = [Math.min, Math.max].map(f => f(...spots.map(p => p[1])));
// The longer way across the page, and every picture at the same size.
const flip = high - low > right - left, long = flip ? high - low : right - left, short = flip ? right - left : high - low;
const wide = 1200, edge = 26, scale = (wide - 2 * edge) / long, tall = short * scale + 2 * edge, title = 44;
const place = ([x, z]) => flip ? [edge + (z - low) * scale, edge + (x - left) * scale] : [edge + (x - left) * scale, edge + (high - z) * scale];
const path = soles => soles.map((p, i) => (i ? 'L' : 'M') + place(p).map(v => v.toFixed(1)).join(' ')).join('');
const size = { Paul: .1, Maria: .085, Luke: .075, Luna: .06, Lyla: .06 };

const picture = films.map((film, i) => {
  const top = title + i * (tall + title);
  const prints = film.map(({ who, soles }) => soles.map((sole, k) => k % 3 && k < soles.length - 1 ? '' :
    `<path d="${path([sole[0], sole[1], sole[3]])}" stroke="${ink[who]}" stroke-width="${(size[who] * scale).toFixed(1)}" opacity=".16"/>`).join('')).join('');
  return `<text x="${edge}" y="${top - 14}">${i ? 'After' : 'Before'}</text><g transform="translate(0 ${top})"><rect width="${wide}" height="${tall.toFixed(0)}" fill="#eceae4"/><g fill="none" stroke-linecap="round" stroke-linejoin="round">${prints}</g></g>`;
}).join('\n');
const height = Math.round(2 * (tall + title) + 40), metre = scale;
let x = edge; const names = Object.keys(ink).filter(who => films.flat().some(p => p.who === who)).map(who => { const at = x; x += 34 + who.length * 11; return `<circle cx="${at + 7}" cy="${height - 18}" r="7" fill="${ink[who]}"/><text x="${at + 20}" y="${height - 12}" class="s">${who}</text>`; }).join('');
writeFileSync(out, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${wide} ${height}" width="${wide}" height="${height}"><style>text{font:600 22px sans-serif;fill:#1d232b}.s{font:18px sans-serif}</style><rect width="100%" height="100%" fill="#fff"/>
${picture}
${names}<path d="M${wide - edge - metre} ${height - 18}h${metre.toFixed(1)}" stroke="#1d232b" stroke-width="3"/><text x="${wide - edge - metre - 84}" y="${height - 12}" class="s">1 metre</text></svg>
`);
const moved = film => film.filter(({ soles }) => { let far = 0; for (const s of soles) far = Math.max(far, Math.min(...[0, 1, 2, 3].map(k => Math.hypot(s[k][0] - soles[0][k][0], s[k][1] - soles[0][k][1])))); return far > .02; }).length;
console.log(films.map((film, i) => `${i ? 'After' : 'Before'}: ${film.length} planted feet, ${moved(film)} with no part of the sole still within 2 cm`).join('\n'));
