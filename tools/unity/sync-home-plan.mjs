// Export only the derived game geometry and navigation data, never source media.
import { readFile,writeFile } from 'node:fs/promises';
import { createHomePlan } from '../../src/game/home/model.ts';
const plan = createHomePlan();
const path = new URL('../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Resources/ContactPlan.json',import.meta.url);
const output = JSON.stringify(plan).replaceAll('},{','},\n{')+'\n';
if (process.argv.includes('--verify')) {
  if ((await readFile(path,'utf8')) !== output) throw new Error('Run node tools/unity/sync-home-plan.mjs to refresh ContactPlan.json');
} else await writeFile(path,output);
console.log('Home geometry · two levels ·',plan.floors.map(f=>f.parts.length).join(' + '),'elements');
