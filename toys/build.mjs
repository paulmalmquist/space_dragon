// Only these local sources enter the double-click file. No server or asset fetch.
import {readFileSync, writeFileSync, renameSync} from 'node:fs';
const here = name => new URL(name, import.meta.url);
const read = name => readFileSync(here(name), 'utf8');
const code = ['hand','street','quiet','shell'].map(name => read(name+'.js')).join('\n');
new Function(code); // reject a broken inline script before replacing the last build
const result = read('shell.htm').replace('/* bundle */', () => code.replace(/<\/script/gi,'<\\/script'));
writeFileSync(here('Little-Lights.tmp'),result);
renameSync(here('Little-Lights.tmp'),here('Little-Lights.html'));
