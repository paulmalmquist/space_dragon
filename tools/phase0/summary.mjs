// Only aggregate measurements and approved public labels leave the private review.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { exe, summarize } from './measure.mjs';

const editor = '6000.6.7f1', target = 'StandaloneWindows64';
const round = n => Number(n.toFixed(4));
const positive = n => Number.isFinite(n) && n > 0 ? round(n) : null;
const label = (text, pattern) => typeof text === 'string' && pattern.test(text.trim()) ? text.trim() : null;
const resolution = value => label(value, /^\d{3,5}x\d{3,5}$/);

function hardware(h) {
  // Never pass through device IDs, arbitrary model strings or the Windows power plan GUID.
  return {
    cpu:label(h.cpu, /^(?:AMD Ryzen [3579] \d{4}[A-Z]{0,3}(?: with Radeon Graphics)?|Intel\(R\) Core\(TM\) i[3579]-\d{4,5}[A-Z]{0,3})$/),
    gpu:label(h.gpu, /^(?:AMD Radeon (?:\(TM\) Graphics|RX \d{4}[A-Z]{0,2})|NVIDIA GeForce (?:RTX|GTX) \d{4}(?: Ti| Laptop GPU)?|Intel\(R\) (?:UHD|Iris\(R\) Xe) Graphics)$/),
    ramGiB:positive(h.ramGB), driver:label(h.driver, /^\d{1,5}(?:\.\d{1,6}){2,3}$/),
    desktopResolution:resolution(h.resolution),
    power:typeof h.power === 'string' ? h.power.match(/\((Balanced|Power saver|High performance|Ultimate Performance)\)\s*$/)?.[1] ?? null : null,
  };
}

function verified(path, expected) {
  const bytes = readFileSync(path);
  assert(createHash('sha256').update(bytes).digest('hex') === expected, 'Evidence digest missing or changed');
  return JSON.parse(bytes.toString('utf8').replace(/^\uFEFF/, ''));
}

function stats(frames, transition = false) {
  assert(Array.isArray(frames), 'Expected Unity frame intervals');
  if (transition && !frames.length) return null;
  if (transition && frames.length === 1) {
    const [ms] = frames;
    assert(Number.isFinite(ms) && ms > 0, 'Invalid transition interval');
    return { count:1, seconds:round(ms / 1000), worstMs:round(ms), over33:Number(ms > 33), over50:Number(ms > 50) };
  }
  const { count, seconds, fps, median, p95, p99, worst, over33, over50 } = summarize(frames);
  return { count, seconds:round(seconds), fps:round(fps), p50Ms:round(median), p95Ms:round(p95),
    p99Ms:round(p99), worstMs:round(worst), over33, over50 };
}

export function performanceSummary(root, revision) {
  const report = JSON.parse(readFileSync(join(root,'BuildReceipts/windows.json'),'utf8').replace(/^\uFEFF/, ''));
  assert(/^[a-f0-9]{40}$/.test(revision) && report.revision === revision && report.schema === 1 &&
    report.editor === editor && report.preflight === 'PASS' && Array.isArray(report.scenes), 'Check preflight and tested revision');
  const processes = {};
  let launch;
  const scenes = Object.keys(exe).map(id => {
    const rows = report.scenes.filter(row => row?.id === id);
    assert(rows.length <= 1, 'Duplicate scene in Windows report');
    const [row] = rows;
    const result = { id, status:'NOT TESTED' };
    if (row?.build !== 'BUILT') {
      assert(!row?.timingSha256, 'Timing attached to an unverified build');
      return result;
    }
    assert(row.target === target && /^BuildReceipts\/[\w-]+\/[\w-]+\.json$/.test(row.receipt), 'Invalid native receipt');
    const receipt = verified(join(root,row.receipt),row.buildId);
    assert(receipt.target === target && receipt.unityVersion === editor && receipt.result === 'Succeeded' &&
      receipt.output === 'Builds/' + exe[id], 'Wrong Unity player receipt');
    result.buildId = row.buildId;
    if (row.timingSha256 == null) return result;
    const m = verified(join(root,'Performance',id+'.json'),row.timingSha256);
    assert(m.scene === id && m.revision === revision && m.buildId === row.buildId && m.source === 'Unity' &&
      m.fixedStep === false && m.recording === false, 'Mismatched or non-real-time sample for ' + id);
    if (receipt.buildGuid) assert(typeof m.guid === 'string' &&
      m.guid.replaceAll('-','').toLowerCase() === receipt.buildGuid.replaceAll('-','').toLowerCase(), 'Wrong Unity build GUID');
    const process = ['LaunchLab','OrbitLab'].includes(id) ? 'LaunchOrbit' : id;
    if (id === 'OrbitLab') {
      assert(launch && ['buildId','guid','backend','quality','resolution','cpuSeconds','memoryMiB','gpu3DPercent']
        .every(k => launch[k] === m[k]) && m.loadMs == null &&
        JSON.stringify(launch.transitionFrames) === JSON.stringify(m.transitionFrames), 'Launch/Orbit process mismatch');
    } else {
      if (id === 'LaunchLab') launch = m;
      processes[process] = {
        backend:label(m.backend, /^(Direct3D11|Direct3D12|Vulkan|OpenGLCore)$/),
        quality:label(m.quality, /^(Very Low|Low|Medium|High|Very High|Ultra)$/), resolution:resolution(m.resolution),
        loadMs:positive(m.loadMs), cpuSeconds:positive(m.cpuSeconds), memoryMiB:positive(m.memoryMiB),
        gpu3DPercent:Number.isFinite(m.gpu3DPercent) && m.gpu3DPercent >= 0 && m.gpu3DPercent <= 100 ? round(m.gpu3DPercent) : null,
        transition:stats(m.transitionFrames ?? [],true),
      };
    }
    return { ...result, status:'MEASURED', process, play:stats(m.frames) };
  });
  return { schema:1, revision, editor, target, source:'Unity', hardware:hardware(report.hardware ?? {}),
    method:'Real-time gameplay excludes pauses and transitions. CPU seconds are cumulative process time across cores. GPU 3D percent is the process average. Launch and Orbit share one process, startup and transition sample. Null means unavailable.',
    processes, scenes };
}

if (import.meta.main) {
  const { values } = parseArgs({options:{root:{type:'string'},revision:{type:'string'},output:{type:'string'}}});
  const repo = resolve(import.meta.dirname,'../..');
  const revision = values.revision ?? execFileSync('git',['rev-parse','HEAD'],{cwd:repo,encoding:'utf8'}).trim();
  const summary = performanceSummary(values.root ?? join(repo,'artifacts/phase-0-review'),revision);
  const json = JSON.stringify(summary,null,2)+'\n';
  if (values.output) writeFileSync(values.output,json);
  else process.stdout.write(json);
}
