/** Keep Vite arguments and its normal exit code. Only stamp the standard preview. */
import { spawnSync } from 'node:child_process';
import { mkdirSync, renameSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { fingerprint, productionReceipt, startBuild } from './stamp.mjs';

const root = join(import.meta.dirname, '../..');
const args = process.argv.slice(2);
const finish = args.length ? null : startBuild(root, 'production');
const vite = fileURLToPath(new URL('bin/vite.js', import.meta.resolve('vite/package.json')));
const build = spawnSync(process.execPath, [vite, 'build', ...args], { cwd: root, stdio: 'inherit' });
if (build.error) throw build.error;
if (build.status !== 0) process.exitCode = build.status ?? 1;
else if (finish) {
  const path = join(root, productionReceipt);
  const stamp = { sha256: fingerprint(root, ['dist']), review: finish() };
  mkdirSync(dirname(path), { recursive: true });
  const temp = path + '.' + process.pid + '.tmp';
  writeFileSync(temp, JSON.stringify(stamp, null, 2) + '\n', { flag: 'wx' });
  renameSync(temp, path);
}
