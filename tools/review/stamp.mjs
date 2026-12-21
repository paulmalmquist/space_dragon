/** Local build provenance. Never embedded in the distributed game. */
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { lstatSync, readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

export const sha256 = bytes => createHash('sha256').update(bytes).digest('hex');

export function checkout(root) {
  function git(...args) {
    try {
      return execFileSync('git', ['--no-optional-locks', ...args], {
        cwd: root, timeout: 8000, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'],
      }).trim();
    } catch { return null; }
  }
  const revision = git('rev-parse', '--verify', 'HEAD');
  if (!revision) return { revision: null, branch: null, dirty: null };
  const status = git('status', '--porcelain', '--untracked-files=normal');
  return {
    revision, branch: git('branch', '--show-current') || null,
    dirty: status === null ? null : Boolean(status),
  };
}

// Only called with fixed project paths. Never follow a symlink into a private
// reference folder or use paths from a receipt to choose what to read.
export function visit(root, relative, accept) {
  const path = join(root, relative);
  const stat = lstatSync(path);
  if (stat.isFile()) accept(path, relative, stat);
  else if (stat.isDirectory()) {
    for (const name of readdirSync(path).sort()) visit(root, relative + '/' + name, accept);
  } else throw new Error('Expected a plain file or directory in review inputs');
}

export function fingerprint(root, paths) {
  const hash = createHash('sha256');
  for (const path of paths) visit(root, path, (file, relative) => {
    hash.update(relative).update('\0').update(sha256(readFileSync(file))).update('\n');
  });
  return hash.digest('hex');
}

export const pages = ['index.html', 'arena/index.html', 'relay/index.html', 'drive/index.html', 'dogfight/index.html'];
export const productionReceipt = 'artifacts/review/browser.json';
export const portable = 'artifacts/first-contact-offline';
export const html = 'First-Contact.html';

// Intentionally conservative. A change to a shared runtime tree, including
// promoted assets, invalidates both versions even if one bundler tree-shakes it.
export function inputs(root, kind) {
  const common = ['package.json', 'package-lock.json', 'tsconfig.json', 'src', 'public', 'tools/review/stamp.mjs'];
  const extra = kind === 'offline'
    ? ['tools/first-contact/build.mjs']
    : [...pages, 'vite.config.ts', 'tools/dev-idea-inbox.ts', 'tools/review/production.mjs'];
  return fingerprint(root, [...common, ...extra]);
}

/** Capture inputs BEFORE running a build so edits made while it runs cannot
 * stamp older output with the new source identity. */
export function startBuild(root, kind) {
  const sourceSha256 = inputs(root, kind);
  const git = checkout(root);
  return () => {
    const stable = sourceSha256 === inputs(root, kind);
    if (!stable) console.warn('Browser inputs changed during the build. Rebuild for a current review receipt.');
    return { version: 1, kind, ...git, createdUtc: new Date().toISOString(), sourceSha256, stable };
  };
}
