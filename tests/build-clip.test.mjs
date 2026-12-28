// Before-and-after build clip: the pure parts everywhere, the ffmpeg parts where ffmpeg is installed.
import test from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, existsSync, readFileSync, readdirSync, rmSync, statSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { publish, publishWeb, clipIndex, repoSlug, readStamp, trimWindow, dogfightIdentity, verifyLoggedBuild, labelLines, filterPath, sideBySideArgs, encodeArgs, listClips, previousClip, compare } from '../tools/clip/clip.mjs';
import { sha256, webCapture, webStamp } from '../tools/clip/web-capture.mjs';

const events = [
  '0.00000 [P0] READY',
  '0.00000 [P0] SEGMENT clip',
  '0.00000 [P0] CLIP path=1a2b3c4d frames=900 fps=30 step=0.03333',
  '12.40000 [P0] CLIP restart frame=372 {}',
  '30.03333 [P0] SEGMENT transition',
  '30.03333 [P0] CLIP final restarts=1 {}',
  '30.06667 [P0] DONE',
];

test('trims to the clip flight and reads its path and restarts', () => {
  const w = trimWindow(events);
  assert.equal(w.start, 0);
  assert.equal(w.seconds, 30);
  assert.equal(w.path, '1a2b3c4d');
  assert.equal(w.restarts, 1);
});

test('refuses a run that never flew the clip', () => {
  assert.throws(() => trimWindow(['0.0 [P0] READY', '1.0 [P0] DONE']), /never flew the clip/);
});

test('film uses the Windows Dogfight player, never the checkout or a conflicting override', t => {
  const dir = mkdtempSync(join(tmpdir(), 'clip-source-'));
  t.after(() => rmSync(dir, { recursive: true, force: true }));
  const receipt = { result: 'Succeeded', target: 'StandaloneWindows64', scene: 'Assets/SpaceDragon/Dogfight/Generated/Dogfight.unity' };
  const stamp = { codeWord: 'COMET', commit: 'a'.repeat(40) };
  const identify = (env = {}) => dogfightIdentity(dir, receipt, env);
  assert.throws(() => identify(), /Unstamped/);
  const manual = identify({ SPACE_DRAGON_CLIP_COMMIT: stamp.commit });
  assert.match(labelLines('BEFORE', manual), /MANUAL REVISION/);
  assert.throws(() => verifyLoggedBuild(manual, 'Build stamp: COMET aaaaaaa'), /do not match/);
  const save = value => writeFileSync(join(dir, 'build-code-word.json'), JSON.stringify(value));
  for (const commit of ['local', '1234567', null]) {
    save({ ...stamp, commit });
    assert.throws(() => identify({ SPACE_DRAGON_CLIP_COMMIT: stamp.commit }), /Invalid/);
  }
  save(stamp);
  const build = identify();
  assert.deepEqual(build, { ...stamp, identity: 'player' });
  verifyLoggedBuild(build, 'Ready\r\nBuild stamp: COMET aaaaaaa\r\nStarting');
  for (const line of ['', 'Build stamp: COMET aaaaaab', 'Build stamp: ORBIT aaaaaaa'])
    assert.throws(() => verifyLoggedBuild(build, line), /do not match/);
  for (const env of [{ SPACE_DRAGON_CLIP_COMMIT: 'b'.repeat(40) }, { SPACE_DRAGON_CODE_WORD: 'OTHER' }])
    assert.throws(() => identify(env), /differs/);
  for (const change of [{ result: 'Failed' }, { target: 'WebGL' }, { scene: 'Other.unity' }])
    assert.throws(() => dogfightIdentity(dir, { ...receipt, ...change }, {}), /receipt/);
});

test('gallery distinguishes absent footage, stills and historical video for the actual scene', () => {
  const web = { madeAt: '2026-12-26', engine: 'Unity WebGL', unityVersion: '6000.6.7f1',
    commit: 'a'.repeat(40), codeWord: 'COMET', folder: 'old', screenshots: ['map.png'] };
  const page = entries => clipIndex(entries, 'example/game');
  const gallery = page([{ ...web, video: 'first.webm' }, { ...web, madeAt: '2026-12-27', folder: 'new', codeWord: 'NOVA' }]);
  assert.match(gallery, /First Contact \| \[WebGL · COMET · aaaaaaa/);
  assert.match(gallery, /Dogfight \| No Unity video here/);
  assert.match(gallery, /Screenshots only/);
  assert.doesNotMatch(gallery, /Dogfight comparisons show/);
  const dog = { ...web, engine: 'Unity Windows', scene: 'dogfight', video: 'flight.mp4', frames: 7200 };
  assert.match(page([dog]), /Dogfight \| \[Windows · COMET/);
  for (const entry of [{ ...web, engine: 'Three.js' }, { ...web, scene: 'dogfight' },
    { ...dog, scene: 'unknown' }, { before: { commit: 'abcdef1' }, video: 'bad.mp4' }])
    assert.throws(() => page([entry]), /inconsistent/);
});

test('the boarding comparison and receipt stay with the new take when the gallery is rebuilt', () => {
  const meteor = { engine:'Unity Windows', scene:'boarding', video:'boarding.mp4', frames:2171, fps:60,
    framing:{offScreen:0}, camera:{comparable:true, underTestBound:true}, sha256:'a'.repeat(64),
    folder:'old', codeWord:'METEOR', commit:'a'.repeat(40), madeAt:'2026-12-27' };
  const next = { ...meteor, folder:'new', codeWord:'SUNBEAM', commit:'b'.repeat(40), madeAt:'2026-12-28',
    report:'2026-12-28-perigee', comparison:{video:'side-by-side.mp4', sha256:'b'.repeat(64)} };
  const index = clipIndex([meteor, next], 'example/game');
  assert.match(index, /Boarding \| \[Windows · SUNBEAM · bbbbbbb · 60 fps/);
  assert.match(index, /Dogfight \| No Unity video here/);
  assert.match(index, /clips\/new\/side-by-side\.mp4/);
  assert.match(index, /\.\.\/2026-12-28-perigee\/README.md/);
  assert.match(index, /\.\.\/2026-12-27-boarding\/README.md/);
});

test('a matched set of vehicle photos leaves the video index alone', () => {
  const comparisons = ['traffic.sedan','traffic.suv','traffic.van','dogfight.fighter'].map(slot => ({
    slot, original:'BEACON-Unity-Windows-aaaaaaaaaaaa-'+slot+'.v0.png',
    candidate:'BEACON-Unity-Windows-aaaaaaaaaaaa-'+slot+'.v1.png',
  }));
  const entry = { folder:'test', engine:'Unity Windows', scene:'slot-review', codeWord:'BEACON',
    commit:'a'.repeat(40), madeAt:'2026-12-27T06:00:00.000Z', comparisons };
  const index = clipIndex([entry], 'example/game');
  assert.match(index, /Town Drive \| No Unity video here/);
  assert.match(index, /dogfight\.fighter\.v1\.png/);
  assert.throws(() => clipIndex([{...entry,comparisons:comparisons.slice(1)}], 'example/game'));
});

test('street props are listed when their player has them on', () => {
  const pair = slot => ({ slot, original:'ECLIPSE-Unity-Windows-bbbbbbbbbbbb-'+slot+'.v0.png',
    candidate:'ECLIPSE-Unity-Windows-bbbbbbbbbbbb-'+slot+'.v1.png' });
  const entry = { folder:'props', engine:'Unity Windows', scene:'street-review', codeWord:'ECLIPSE',
    commit:'b'.repeat(40), madeAt:'2026-12-28T12:00:00.000Z', comparisons:['street.bin','garden.fence'].map(pair) };
  const index = clipIndex([entry], 'example/game');
  assert.match(index, /## Town Drive street props · ECLIPSE/);
  assert.match(index, /street\.bin\.v0\.png/);
  assert.match(index, /garden\.fence\.v1\.png/);
  for (const comparisons of [[], [pair('street.bin'), pair('street.bin')], [pair('dogfight.fighter')], [{...pair('street.bin'),candidate:'other.png'}]])
    assert.throws(() => clipIndex([{...entry,comparisons}], 'example/game'));
});

test('labels say before or after, the code word, engine and commit', () => {
  const clip = { commit: 'abcdef1234567', codeWord: 'COMET', filmedAt: '2026-12-26T22:00:00Z' };
  assert.equal(labelLines('BEFORE', clip), 'BEFORE  COMET · Dogfight · Unity Windows\nabcdef1  2026-12-26');
  assert.equal(labelLines('AFTER', { commit: '1234567890' }), 'AFTER  NO CODE WORD · Dogfight · Unity Windows\n1234567');
});

test('Windows paths survive the ffmpeg filter syntax', () => {
  assert.equal(filterPath('C:\\Windows\\Fonts\\arial.ttf'), 'C\\\\:/Windows/Fonts/arial.ttf');
});

test('side by side keeps both halves, the labels and the new build sound', () => {
  const args = sideBySideArgs({ before: 'a.mp4', after: 'b.mp4', beforeLabel: 'l.txt', afterLabel: 'r.txt', out: 'o.mp4', font: null });
  const graph = args[args.indexOf('-filter_complex') + 1];
  assert.match(graph, /hstack=inputs=2:shortest=1/);
  assert.match(graph, /textfile=l\.txt/);
  assert.match(graph, /textfile=r\.txt/);
  assert.deepEqual(args.slice(args.indexOf('-map'), args.indexOf('-map') + 4), ['-map', '[v]', '-map', '1:a:0']);
  assert.equal(args[args.indexOf('-t') + 1], '30');
  assert.ok(args.includes('-n'), 'never overwrites');
});

test('encode trims the frames and keeps the game mix when there is one', () => {
  const args = encodeArgs({ start: 1, seconds: 30, audio: 'mix.f32le', rate: 48000, channels: 2, out: 'o.mp4' });
  assert.equal(args[args.indexOf('-ss') + 1], '1.00000');
  assert.ok(args.includes('mix.f32le'));
  assert.ok(!encodeArgs({ start: 0, seconds: 30, audio: null, out: 'o.mp4' }).includes('-c:a'));
});

test('compares with the newest clip of another commit on the same path', () => {
  const clips = [
    { commit: 'c3', path: 'p', filmedAt: '3', folder: '/c3' },
    { commit: 'c2', path: 'q', filmedAt: '2', folder: '/c2' },
    { commit: 'c1', path: 'p', filmedAt: '1', folder: '/c1' },
  ];
  assert.equal(previousClip(clips, clips[0]).commit, 'c1');
  assert.equal(previousClip(clips.slice(0, 1), clips[0]), null);
});

const hasFfmpeg = (() => { try { execFileSync('ffmpeg', ['-version'], { stdio: 'ignore' }); return true; } catch { return false; } })();

test('ffmpeg makes a labeled side by side from two clips', { skip: !hasFfmpeg && 'ffmpeg not installed' }, () => {
  const root = mkdtempSync(join(tmpdir(), 'clips-'));
  const make = (name, commit, filmedAt, color) => {
    const folder = join(root, name);
    mkdirSync(folder);
    execFileSync('ffmpeg', ['-v', 'error', '-f', 'lavfi', '-i', `color=c=${color}:s=1280x720:r=30:d=3`, '-f', 'lavfi', '-i', 'sine=f=440:d=3',
      '-shortest', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-c:a', 'aac', join(folder, 'dogfight.mp4')]);
    writeFileSync(join(folder, 'clip.json'), JSON.stringify({ commit, codeWord: name.toUpperCase(), filmedAt, path: 'p', seconds: 3 }));
    return folder;
  };
  make('comet', 'aaaaaaa111', '2026-12-26T01:00:00Z', 'navy');
  make('nova', 'bbbbbbb222', '2026-12-27T01:00:00Z', 'darkgreen');
  const clips = listClips(root);
  assert.equal(clips[0].codeWord, 'NOVA');
  const result = compare(previousClip(clips, clips[0]), clips[0]);
  assert.ok(existsSync(result.out));
  assert.match(result.out, /side-by-side-comet-to-nova\.mp4$/);
  const probe = JSON.parse(execFileSync('ffprobe', ['-v', 'error', '-show_streams', '-of', 'json', result.out], { encoding: 'utf8' }));
  const video = probe.streams.find(s => s.codec_type === 'video');
  assert.equal(video.width, 1920);
  assert.equal(video.height, 540);
  assert.ok(probe.streams.some(s => s.codec_type === 'audio'));
  assert.match(readFileSync(join(clips[0].folder, 'label-before.txt'), 'utf8'), /BEFORE {2}COMET/);
  if (result.preview) assert.ok(statSync(join(clips[0].folder, result.preview)).size < 4.8 * 1024 * 1024);
});

test('an older player without the clip path can still give a first "before"', () => {
  const w = trimWindow(['0.75000 [P0] READY', '0.75000 [P0] SEGMENT combat', '9.0 [P0] SEGMENT transition', '9.0 [P0] DOGFIGHT restart {}', '9.1 [P0] SEGMENT combat',
    '64.80000 [P0] SEGMENT transition', '64.8 [P0] DONE'], 'dogfight');
  assert.equal(w.start, 0.75);
  assert.equal(w.seconds, 30);
  assert.equal(w.path, 'reactive-pilot');
  assert.equal(w.restarts, 1);
});

test('reads the code word the build stamp writes beside each player', () => {
  const folder = mkdtempSync(join(tmpdir(), 'stamp-'));
  assert.equal(readStamp(folder), null);
  writeFileSync(join(folder, 'build-code-word.json'), '\uFEFF{\n  "codeWord": "COMET",\n  "commit": "62d6ad4"\n}\n');
  assert.deepEqual(readStamp(folder), { codeWord: 'COMET', commit: '62d6ad4' });
  writeFileSync(join(folder, 'build-code-word.json'), 'not json');
  assert.equal(readStamp(folder), null);
});

test('the phone index lists clips newest first with links that play', () => {
  const text = clipIndex([
    { before: { commit: 'aaaaaaa1', codeWord: 'COMET' }, after: { commit: 'bbbbbbb2', codeWord: 'NOVA' }, madeAt: '2026-12-27T01:00:00Z', folder: '2026-12-27-comet-to-nova', video: 'side-by-side.mp4', preview: 'preview.webp' },
    { before: { commit: 'ccccccc3' }, after: { commit: 'aaaaaaa1', codeWord: 'COMET' }, madeAt: '2026-12-26T01:00:00Z', folder: '2026-12-26-ccccccc-to-comet', video: 'side-by-side.mp4' },
  ], 'paulmalmquist/space_dragon');
  assert.ok(text.indexOf('COMET to NOVA') < text.indexOf('ccccccc to COMET'));
  assert.match(text, /!\[COMET on the left, NOVA on the right\]\(2026-12-27-comet-to-nova\/preview\.webp\)/);
  assert.match(text, /\(https:\/\/github\.com\/paulmalmquist\/space_dragon\/raw\/lenovo\/results\/docs\/reports\/clips\/2026-12-27-comet-to-nova\/side-by-side\.mp4\)/);
  assert.equal(repoSlug('git@github.com:someone/thing.git'), 'someone/thing');
});

test('publish copies the newest side by side into a lenovo/results worktree', () => {
  const root = mkdtempSync(join(tmpdir(), 'publish-'));
  const results = join(root, 'results');
  mkdirSync(results);
  const git = (...a) => execFileSync('git', a, { cwd: results, stdio: 'ignore' });
  git('init', '-q', '-b', 'lenovo/results');
  git('remote', 'add', 'origin', 'https://github.com/paulmalmquist/space_dragon.git');
  const clipFolder = join(root, 'archive', '2026-12-27-bbbbbbb');
  mkdirSync(clipFolder, { recursive: true });
  writeFileSync(join(clipFolder, 'dogfight.mp4'), 'x');
  writeFileSync(join(clipFolder, 'side-by-side-comet-to-nova.mp4'), 'video');
  writeFileSync(join(clipFolder, 'clip.json'), JSON.stringify({ commit: 'bbbbbbb222', codeWord: 'NOVA', filmedAt: '2026-12-27T01:00:00Z', path: 'p' }));
  writeFileSync(join(clipFolder, 'side-by-side.json'), JSON.stringify({ before: { commit: 'aaaaaaa111', codeWord: 'COMET' }, after: { commit: 'bbbbbbb222', codeWord: 'NOVA' }, madeAt: '2026-12-27T02:00:00Z', video: 'side-by-side-comet-to-nova.mp4', videoSha256: 'abc' }));
  process.env.SPACE_DRAGON_CLIP_ARCHIVE = join(root, 'archive');
  try {
    const result = publish(results);
    assert.equal(result.name, '2026-12-27-comet-to-nova');
    assert.equal(readFileSync(join(result.dir, 'side-by-side.mp4'), 'utf8'), 'video');
    assert.match(readFileSync(join(results, 'docs/reports/clips/README.md'), 'utf8'), /COMET to NOVA/);
    assert.equal(result.page, 'https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips');
    assert.throws(() => publish(results), /Already published/);
    const repeat = (a, b) => publish(results, {
      folder: clipFolder, video: 'side-by-side-comet-to-nova.mp4', madeAt: '2026-12-27T04:00:00Z',
      before: { codeWord: 'NOVA', commit: a.repeat(40) }, after: { codeWord: 'NOVA', commit: b.repeat(40) }
    });
    assert.equal(repeat('b', 'c').name, '2026-12-27-nova-bbbbbbb-to-nova-ccccccc');
    assert.equal(repeat('c', 'd').name, '2026-12-27-nova-ccccccc-to-nova-ddddddd');
    assert.throws(() => repeat('c', 'd'), /Already published/);
  } finally { delete process.env.SPACE_DRAGON_CLIP_ARCHIVE; }
});

test('only a player code word and full matching source revision can label a WebGL capture', () => {
  const build = { codeWord: 'COMET', commit: 'a'.repeat(40) };
  assert.deepEqual(webStamp({ ...build, extra: 'private' }, build.commit), build);
  assert.throws(() => webStamp(build, 'b'.repeat(40)), /differs/);
  for (const invalid of [null, { commit: 'local' }, { commit: 'abcd123' }, { codeWord: '../folder' }])
    assert.throws(() => webStamp(invalid && { ...build, ...invalid }), /code word/);
});

test('WebGL publication needs the results branch, passing player state and exact capture list', t => {
  const root = mkdtempSync(join(tmpdir(), 'web-reject-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const git = (...args) => execFileSync('git', args, { cwd: root });
  git('init', '-q', '-b', 'build/together');
  git('remote', 'add', 'origin', 'https://github.com/paulmalmquist/space_dragon.git');
  assert.throws(() => publishWeb(root, root), /not lenovo\/results/);
  git('symbolic-ref', 'HEAD', 'refs/heads/lenovo/results');
  const check = (report, reason) => {
    writeFileSync(join(root, 'report.json'), JSON.stringify(report));
    assert.throws(() => publishWeb(root, root), reason);
    assert.ok(!existsSync(join(root, 'docs')));
  };
  check({ ...webReport(), comparisons: [] }, /Incomplete set/);
  check({ ...webReport(), comparisons: Array(4).fill({slot:'sofa', v0:'home.sofa.v0.png', v1:'home.sofa.v1.png'}) }, /identical furniture/);
  check({ ...webReport(), result: 'FAIL' }, /passing Unity WebGL/);
  check({ ...webReport(), restored: {} }, /passing Unity WebGL/);
  check({ ...webReport(), initial: { performance: { graphicsApi: 'WebGPU' } } }, /passing Unity WebGL/);
  check({ ...webReport(), screenshots: ['../private.png'] }, /five First Contact/);
  for (const clip of [null, { file: 'private.webm' }, { file: 'pod-to-map.webm', audio: true }])
    check({ ...webReport(), clip }, /silent pod-to-map/);
  check({ ...webReport(), clip: undefined, build: undefined }, /code word/);
  check({ ...webReport(), clip: undefined, errors: ['failed'] }, /passing Unity WebGL/);
  check({ ...webReport(), clip: undefined, externalRequests: ['https://example.invalid'] }, /passing Unity WebGL/);
  writeFileSync(join(root, 'home.png'), 'from another run');
  check(webReport(), /differs from the verified run/);
  check({ ...webReport(), clip: undefined }, /differs from the verified run/);
});

function webReport() {
  return {
    result: 'PASS', forceWebGL: true, errors: [], externalRequests: [], madeAt: '2026-12-28T03:04:05.000Z',
    initial: { performance: { graphicsApi: 'OpenGLES3', platform: 'WebGLPlayer', unityVersion: '6000.6.7f1' } },
    build: { codeWord: 'ORBIT', commit: 'b'.repeat(40) }, sha256: {},
    restored: { podRewardCount: 1, scanStored: true, mapOnline: true },
    screenshots: ['home.png', 'arrival.png', 'reveal.png', 'pod-open-play.png', 'home-map-linked.png'],
    clip: { file: 'pod-to-map.webm', audio: false }, extra: 'private',
  };
}

function humReport() {
  const report = webReport();
  delete report.clip;
  const title = { story:true, scene:'FrontDoor', panel:'Title', controlsReady:true, saveFailed:false };
  const tomorrow = { ...title, day:2, next:'Blocks', pieces:1, notes:1, dayCard:true };
  const screenshots = ['title.png', 'living-room.png', 'pod.png', 'map.png', 'flight.png', 'goodnight.png',
    'day-two.png', 'blocks-map.png'];
  return {
    ...report, route:'The Hum', screenshots, sha256:Object.fromEntries(screenshots.map(file => [file, sha256(file)])),
    initial:{ ...report.initial, ...title, day:1, next:'Opening', pieces:0, notes:0 },
    samples:Array.from({length:11}, (_,beat) => ({beat, measurement:{ ...title, scene:'FirstContact', panel:'Playing',
      beat, day:1, notes:0 }})),
    pod:{ beat:7, podOpened:true, mapOnline:false }, map:{ beat:7, podOpened:true, mapOnline:true },
    completed:tomorrow, restored:tomorrow,
    blocks:{ ...tomorrow, scene:'FirstContact', panel:'Playing', dayCard:false, podOpened:true, mapOnline:true, atMap:true },
  };
}

test('The Hum publisher requires the WebGL chapter, saved sunrise and eight distinct allowlisted shots', t => {
  const root = mkdtempSync(join(tmpdir(), 'web-hum-check-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const report = humReport();
  const reject = (change, reason = /passing Unity WebGL/, commit = report.build.commit) => {
    writeFileSync(join(root, 'report.json'), JSON.stringify({ ...report, ...change }));
    assert.throws(() => webCapture(root, commit), reason);
  };
  reject({ route:'unknown' });
  reject({ result:'FAIL' });
  reject({ externalRequests:['https://example.invalid'] });
  reject({ forceWebGL:false });
  reject({ samples:report.samples.slice(1) });
  reject({ samples:report.samples.toReversed() });
  reject({ map:report.pod });
  reject({ completed:undefined });
  reject({ restored:{ ...report.restored, dayCard:false } });
  reject({ blocks:{ ...report.blocks, notes:2 } });
  reject({ blocks:{ ...report.blocks, atMap:false } });
  const initial = { ...report.initial, stampOnly:true };
  const resumedFlight = { ...report.samples[8].measurement, ...report.map, beat:8, pieces:0, stampOnly:true };
  const aloft = { ...resumedFlight, beatSeconds:33 };
  const current = { initial, resumedFlight, aloft, reopened:report.blocks };
  reject({ ...current, initial:{ ...initial, stampOnly:false } });
  reject({ ...current, resumedFlight:{ ...resumedFlight, beat:0 } });
  reject({ ...current, aloft:{ ...aloft, beatSeconds:5 } });
  reject({ ...current, reopened:{ ...report.blocks, dayCard:true } });
  reject(current, /title.png/);
  reject({}, /revision differs/, 'a'.repeat(40));
  reject({ clip:webReport().clip }, /eight distinct/);
  reject({ comparisons:[] }, /eight distinct/);
  reject({ sha256:{ ...report.sha256, 'map.png':report.sha256['flight.png'] } }, /eight distinct/);
  reject({ screenshots:[...report.screenshots, 'failure.png'] }, /eight ordered/);
  reject({ screenshots:['../private.png', ...report.screenshots.slice(1)] }, /eight ordered/);
  writeFileSync(join(root, 'title.png'), 'changed');
  reject({}, /differs from the verified run/);
});

test('The Hum publishes only the eight labeled canvas images and a public receipt', { skip: !hasFfmpeg }, t => {
  const root = mkdtempSync(join(tmpdir(), 'web-hum-publish-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  execFileSync('git', ['init', '-q', '-b', 'lenovo/results'], { cwd:root });
  execFileSync('git', ['remote', 'add', 'origin', 'https://github.com/example/game.git'], { cwd:root });
  const report = humReport();
  execFileSync('ffmpeg', ['-v', 'error', '-f', 'lavfi', '-i', 'testsrc2=size=96x54:r=2', '-frames:v', '8',
    join(root, 'fixture-%d.png')]);
  report.screenshots.forEach((file, i) => {
    const image = readFileSync(join(root, `fixture-${i+1}.png`));
    writeFileSync(join(root, file), image);
    report.sha256[file] = sha256(image);
  });
  writeFileSync(join(root, 'report.json'), JSON.stringify(report));
  writeFileSync(join(root, 'pod-to-map.webm'), 'leftover');
  writeFileSync(join(root, 'failure.png'), 'private');
  const result = publishWeb(root, root, report.build.commit);
  const labels = report.screenshots.map(file => 'ORBIT-Unity-WebGL-bbbbbbbbbbbb-' + file);
  assert.deepEqual(readdirSync(result.dir).sort(), [...labels, 'first-contact.json'].sort());
  const receipt = readFileSync(join(result.dir, 'first-contact.json'), 'utf8');
  assert.doesNotMatch(receipt, /private|leftover|video|preview|samples|restored/);
  const entry = JSON.parse(receipt);
  assert.equal(entry.route, 'The Hum');
  assert.deepEqual(entry.screenshots, labels);
  const index = readFileSync(join(root, 'docs/reports/clips/README.md'), 'utf8');
  assert.match(index, /First Contact · The Hum · ORBIT · Unity WebGL/);
  assert.match(index, /\[Day 2 map\]/);
  assert.doesNotMatch(index, /undefined|Map linked|silent video/);
  assert.ok(result.url.endsWith(labels.at(-1)));
  for (const file of labels) {
    assert.ok(index.includes(file));
    assert.equal(entry.sha256[file], sha256(readFileSync(join(result.dir, file))));
  }
});

test('older WebGL preview and original video links survive beside screenshot-only runs', () => {
  const entry = { madeAt: '2026-12-27T00:00:00.000Z', engine: 'Unity WebGL', unityVersion: '6000.6.7f1',
    codeWord: 'OLD', commit: 'a'.repeat(40), folder: 'old', screenshots: ['map.png'] };
  const index = clipIndex([
    { ...entry, preview: 'pod-to-map-12fps.mp4', video: 'pod-to-map.webm' },
    { ...entry, madeAt: '2026-12-28T00:00:00.000Z', folder: 'new', codeWord: 'NEW' },
  ], 'example/game');
  assert.ok(index.includes('https://github.com/example/game/raw/lenovo/results/docs/reports/clips/old/pod-to-map-12fps.mp4'));
  assert.ok(index.includes('https://github.com/example/game/raw/lenovo/results/docs/reports/clips/old/pod-to-map.webm'));
  const latest = index.split('## First Contact · OLD')[0];
  assert.match(latest, /NEW · Unity WebGL · Map linked\]\(new\/map.png\)/);
  assert.doesNotMatch(latest, /undefined|silent video|12 fps|short clip/);
});

test('both publishers preserve the other engine and only copy verified canvas media', { skip: !hasFfmpeg }, t => {
  // The entire scratch repository is disposable. No test picture enters a real results worktree.
  const root = mkdtempSync(join(tmpdir(), 'web-media-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const results = join(root, 'repo');
  mkdirSync(results);
  const git = (...args) => execFileSync('git', args, { cwd: results });
  git('init', '-q', '-b', 'lenovo/results');
  git('remote', 'add', 'origin', 'https://github.com/paulmalmquist/space_dragon.git');
  const report = webReport();
  report.software = true;
  const fixture = (filter, options) => execFileSync('ffmpeg',
    ['-v', 'error', '-f', 'lavfi', '-i', filter, ...options, 'pipe:1']);
  const still = fixture('testsrc2=size=96x54', ['-frames:v', '1', '-c:v', 'png', '-f', 'image2pipe']);
  for (const file of report.screenshots) {
    writeFileSync(join(root, file), still);
    report.sha256[file] = sha256(still);
  }
  function record(filter) {
    const video = fixture(filter, ['-c:v', 'libvpx', '-f', 'webm']);
    report.clip.bytes = video.length;
    report.sha256[report.clip.file] = sha256(video);
    writeFileSync(join(root, report.clip.file), video);
    writeFileSync(join(root, 'report.json'), JSON.stringify(report));
  }
  record('color=c=black:s=96x54:r=10:d=2');
  assert.throws(() => publishWeb(results, root), /Blank or frozen/);
  record('testsrc2=s=96x54:r=10:d=2');
  const windows = (word, date) => publish(results, {
    folder: root, video: 'dogfight.mp4', madeAt: date,
    before: { codeWord: 'COMET', commit: 'a'.repeat(40) }, after: { codeWord: word, commit: 'c'.repeat(40) },
  });
  writeFileSync(join(root, 'dogfight.mp4'), 'clip fixture');
  windows('NOVA', '2026-12-27T01:00:00Z');
  const published = publishWeb(results, root);
  const index = () => readFileSync(join(results, 'docs/reports/clips/README.md'), 'utf8');
  assert.match(index(), /COMET to NOVA · Unity Windows/);
  assert.match(index(), /ORBIT · Unity WebGL/);
  const history = () => index().slice(index().indexOf('## '));
  assert.ok(history().indexOf('ORBIT') < history().indexOf('NOVA'));
  const files = readdirSync(published.dir);
  assert.equal(files.length, 7);
  const manifest = readFileSync(join(published.dir, 'first-contact.json'), 'utf8');
  assert.doesNotMatch(manifest, /private/);
  for (const file of [...report.screenshots, report.clip.file]) {
    const labeled = 'ORBIT-Unity-WebGL-bbbbbbbbbbbb-' + file;
    assert.ok(index().includes(labeled));
    assert.equal(JSON.parse(manifest).sha256[labeled], sha256(readFileSync(join(published.dir, labeled))));
  }
  windows('MOON', '2026-12-29T01:00:00Z');
  assert.ok(history().indexOf('MOON') < history().indexOf('ORBIT'));
  assert.match(index(), /ORBIT · Unity WebGL/);
  assert.throws(() => publishWeb(results, root), /Already published/);

  // A new software run only records stills. A leftover video, old quick clip
  // and unlisted diagnostics in the local folder must stay out of the result.
  report.madeAt = '2026-12-30T01:00:00.000Z';
  delete report.sha256[report.clip.file];
  delete report.clip;
  writeFileSync(join(root, 'pod-to-map-12fps.mp4'), 'leftover');
  writeFileSync(join(root, 'failure.png'), 'private');
  const blank = fixture('color=c=black:size=96x54', ['-frames:v', '1', '-c:v', 'png', '-f', 'image2pipe']);
  writeFileSync(join(root, 'home.png'), blank);
  report.sha256['home.png'] = sha256(blank);
  writeFileSync(join(root, 'report.json'), JSON.stringify(report));
  assert.throws(() => publishWeb(results, root), /Blank or frozen capture: home.png/);
  writeFileSync(join(root, 'home.png'), still);
  report.sha256['home.png'] = sha256(still);
  writeFileSync(join(root, 'report.json'), JSON.stringify(report));
  const plain = publishWeb(results, root, report.build.commit);
  assert.equal(readdirSync(plain.dir).length, 6);
  assert.ok(plain.url.endsWith('ORBIT-Unity-WebGL-bbbbbbbbbbbb-home-map-linked.png'));
  assert.doesNotMatch(readFileSync(join(plain.dir, 'first-contact.json'), 'utf8'), /video|preview|private/);
  report.madeAt = '2026-12-31T01:00:00.000Z';
  const changed = fixture('smptebars=size=96x54', ['-frames:v', '1', '-c:v', 'png', '-f', 'image2pipe']);
  report.comparisons = ['sofa', 'tv', 'desk', 'shelves'].map(slot => {
    const v0='home.'+slot+'.v0.png', v1='home.'+slot+'.v1.png';
    report.screenshots.push(v0, v1);
    for(const [file, pixels] of [[v0,still],[v1,changed]]){
      writeFileSync(join(root,file),pixels);
      report.sha256[file]=sha256(pixels);
    }
    return {slot, v0, v1};
  });
  writeFileSync(join(root,'report.json'), JSON.stringify(report));
  const review = publishWeb(results, root);
  const entry = JSON.parse(readFileSync(join(review.dir, 'first-contact.json')));
  const expected = report.screenshots.map(name => 'ORBIT-Unity-WebGL-bbbbbbbbbbbb-' + name);
  assert.deepEqual(readdirSync(review.dir).sort(), [...expected, 'first-contact.json'].sort());
  assert.deepEqual(Object.keys(entry.sha256).sort(), expected.sort());
  assert.equal(entry.comparisons.length, 4);
  assert.equal(entry.video, undefined);
  assert.equal(entry.preview, undefined);
  assert.match(index(), /Furniture in the same build/);
  assert.doesNotMatch(index(), /12fps|undefined|failure\.png/);
  assert.equal(index().match(/silent video/g)?.length, 1);
  assert.ok(index().includes('| First Contact | [WebGL · ORBIT · bbbbbbb](' + published.url + ') |'));
  assert.match(index(), /ORBIT-Unity-WebGL-bbbbbbbbbbbb-home.shelves.v1.png/);
});
