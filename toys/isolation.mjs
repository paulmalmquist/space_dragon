// Run after npm run build. Fail closed on absent or empty output.
import {readFileSync,readdirSync,statSync} from 'node:fs';
import {join,relative,resolve} from 'node:path';
import assert from 'node:assert/strict';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../',import.meta.url));
const config=readFileSync(join(root,'vite.config.ts'),'utf8');
assert.match(config,/publicDir:\s*'public'/);
assert.doesNotMatch(config,/['"`][^'"`]*toys\//i);
const forbidden=/little[-_ ]lights|play toys\.cmd|(?:^|[/\\])toys[/\\]|Hold My Hand|Loud, Then Quiet|streetToy\(|handToy\(|quietToy\(/i;
function inspect(dir,top=dir) {
  let files=0;
  for(const name of readdirSync(dir)) {
    const path=join(dir,name);
    assert.doesNotMatch(relative(top,path),forbidden);
    if(statSync(path).isDirectory()) files+=inspect(path,top);
    else {
      files++;
      if(/\.(?:html?|[mc]?js|css|json|map|txt)$/i.test(path)) {
        if(forbidden.test(readFileSync(path,'utf8'))) throw Error('Toy leak in '+path);
      }
    }
  }
  assert.ok(files>0);
  return files;
}
if(process.argv.includes('--self-test')) {
  const {mkdtempSync,writeFileSync,rmSync}=await import('node:fs');
  const {tmpdir}=await import('node:os');
  const dir=mkdtempSync(join(tmpdir(),'isolation-'));
  try {
    assert.throws(()=>inspect(dir));
    writeFileSync(join(dir,'game.js'),'game.start()');
    assert.equal(inspect(dir),1);
    writeFileSync(join(dir,'game.js'),readFileSync(join(root,'toys/Little-Lights.html')));
    assert.throws(()=>inspect(dir),/Toy leak/);
  } finally { rmSync(dir,{recursive:true}); }
  console.log('PASS config and clean/leaky/empty fixtures');
} else {
  const dist=resolve(root,'dist');
  assert.ok(statSync(join(dist,'index.html')).isFile());
  console.log('PASS',inspect(dist),'production files scanned');
}
