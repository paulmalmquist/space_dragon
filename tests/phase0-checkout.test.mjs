import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { cpSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';

// Exercise the same read-only check used by Run Phase 0.cmd, with local refs only.
function checkout(t) {
  const cwd = mkdtempSync(join(tmpdir(),'sd-phase0-git-'));
  t.after(() => rmSync(cwd,{recursive:true,force:true}));
  cpSync('tools/phase0', join(cwd,'tools/phase0'), {recursive:true});
  const git = (...args) => execFileSync('git',
    ['-c','user.name=Phase 0 test','-c','user.email=test@example.invalid','-c','commit.gpgSign=false',...args],
    {cwd,encoding:'utf8'}).trim();
  git('init','-q','-b','main');
  git('add','tools/phase0');
  git('commit','-qm','initial player');
  const start = git('rev-parse','HEAD');
  git('update-ref','refs/remotes/origin/main',start);
  const verify = () => spawnSync(process.execPath,['tools/phase0/next.mjs','--revision'],{cwd,encoding:'utf8'});
  function advance(file) {
    writeFileSync(join(cwd,file),'new version\n');
    git('add',file);
    git('commit','-qm','advance main');
    git('update-ref','refs/remotes/origin/main','HEAD');
  }
  return {git,start,verify,advance};
}

test('a main-only checkout can report its exact revision for the Story rehearsal', t => {
  const {git,start,verify} = checkout(t);
  const result = verify();
  assert.equal(result.status,0,result.stderr);
  assert.equal(result.stdout.trim(),start);
  assert.equal(git('status','--porcelain'),'');
});

test('a stale main, a different branch and a detached checkout cannot start the rehearsal', t => {
  const {git,verify,advance} = checkout(t);
  git('switch','-q','-c','unrelated');
  advance('Run Phase 0.cmd');
  assert.notEqual(verify().status,0);
  git('switch','-q','--detach');
  assert.notEqual(verify().status,0);
  git('switch','-q','main');
  assert.match(verify().stderr,/behind origin\/main/);
});

test('integration still accepts main documentation but requires new launcher changes', t => {
  const {git,start,verify,advance} = checkout(t);
  const branch = 'integrate/story-to-build';
  git('branch',branch,start);
  git('update-ref','refs/remotes/origin/'+branch,start);
  advance('README.md');
  git('switch','-q',branch);
  assert.equal(verify().stdout.trim(),start);
  git('switch','-q','main');
  advance('Start Space Dragon.cmd');
  git('switch','-q',branch);
  assert.match(verify().stderr,/Reconcile new Unity or runner changes/);
});
