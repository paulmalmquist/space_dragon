// One completed, fixed-step Windows film. The public receipt is allowlisted.
// Never publish the raw frames, PCM, runner logs or the original report.
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { closeSync, lstatSync, openSync, readFileSync, readSync } from 'node:fs';
import { join } from 'node:path';

export const sceneNames = new Map([
  ['first-contact', 'First Contact'], ['town-drive', 'Town Drive'], ['dogfight', 'Dogfight'],
]);

function checkRoute(scene, markers, frames) {
  if (!Array.isArray(markers) || markers.some((m, i) => typeof m?.name !== 'string' || !m.name.trim() ||
      !Number.isInteger(m.frame) || m.frame < 0 || m.frame >= frames || (i && markers[i - 1].frame > m.frame)))
    throw new Error('Invalid or out-of-order movie markers.');
  // Actions can share a frame. Dogfight has independent combat and wave events.
  const requireOrder = names => {
    let next = 0;
    for (const marker of markers) if (marker.name === names[next]) next++;
    if (next !== names.length) throw new Error(`Missing or out-of-order ${scene} marker: ${names[next]}`);
  };
  if (scene === 'first-contact') {
    const chapter = markers[0]?.name === 'title';
    if ((!chapter && markers[0]?.name !== 'bedroom') || markers[0].frame !== 0)
      throw new Error('Expected the title or archived bedroom opening at frame zero.');
    const roomToMap = ['opening-room', 'tower-built', 'pod-arrived', 'yard', 'suit-paul',
      'suit-maria', 'suit-luke', 'suit-luna', 'pod-open', 'suit-lyla', 'scan-tail', 'scan-wing', 'scan-legs',
      'map-revealed', 'map-complete'];
    if (chapter) requireOrder(['title', ...roomToMap, 'takeoff', 'ring-1', 'ring-2', 'ring-3', 'ring-4',
      'ring-5', 'ring-6', 'ring-7', 'landed', 'town-selected', 'goodnight', 'next-chapter', 'day-2']);
    else requireOrder(['bedroom', 'downstairs', ...roomToMap]);
  } else if (scene === 'town-drive' && markers[0]?.name === 'afternoon') {
    if (markers[0].frame !== 0) throw new Error('The afternoon must start at frame zero.');
    requireOrder(['afternoon', 'hall', 'front-door', 'boarding', 'street', 'stop-sign', 'groceries',
      'soil', 'girls', 'click-1', 'click-2', 'boy', 'click-3', 'home']);
    requireOrder(['boarding', 'spring-steering', 'groceries']);
    if (markers.filter(m => m.name.startsWith('click-')).length !== 3)
      throw new Error('Expected one click per passenger.');
  } else if (scene === 'town-drive') {
    requireOrder(['hall', 'front-door', 'boarding', 'street', 'stop-sign', 'leg-one', 'leg-two', 'store',
      'nursery', 'pickup', 'walk-back', 'reboarding', 'returned']);
    requireOrder(['boarding', 'spring-steering', 'store']);
  } else {
    if (markers[0]?.name !== 'flight') throw new Error('Dogfight must start in flight.');
    requireOrder(['first-shot', 'first-hit']);
    requireOrder(['first-roll']);
    for (const cue of ['recorded-loops', 'recorded-roll', 'recorded-brake']) requireOrder([cue]);
    requireOrder(['wave-two', 'final-wave', 'victory', 'restart']);
  }
}

export function offlineEntry(report, expectedCommit) {
  const { result, engine, platform, scene, unityVersion, madeAt, fps, width, height, frames, audio, markers } = report;
  const { commit, codeWord } = report.build ?? {};
  if (result !== 'PASS' || engine !== 'Unity Windows' || platform !== 'WindowsPlayer' ||
      !sceneNames.has(scene) || typeof unityVersion !== 'string' || !/^\d+\.\d+\.\d+[abfp]\d+$/.test(unityVersion))
    throw new Error('Expected a passing Unity Windows capture of First Contact, Town Drive or Dogfight.');
  if (typeof commit !== 'string' || !/^[0-9a-f]{40}$/.test(commit) ||
      typeof codeWord !== 'string' || !/^[A-Z]{3,12}$/.test(codeWord))
    throw new Error('Expected a build code word and full source revision.');
  if (expectedCommit !== undefined && expectedCommit !== commit)
    throw new Error('Movie revision differs from the requested build.');
  if (typeof madeAt !== 'string' || !Number.isFinite(Date.parse(madeAt)) || new Date(madeAt).toISOString() !== madeAt)
    throw new Error('Expected the capture time in UTC.');
  if (fps !== 60 || !Number.isInteger(frames) || frames < 7200 || frames > 10800 ||
      !Number.isSafeInteger(width) || !Number.isSafeInteger(height) || width < 640 || height < 360 || width * 9 !== height * 16)
    throw new Error('Expected a 16:9 film at least 640×360, 2–3 minutes at 60 fps.');
  const gameMix = audio?.source === 'Unity AudioRenderer' ||
    audio?.source === (scene === 'first-contact' ? 'Unity StoryVoice' : 'Unity GameVoices');
  if (!gameMix || audio.sampleRate !== 48000 || audio.channels !== 2 ||
      audio.samples !== frames * 800)
    throw new Error('Expected 800 stereo samples of the Unity game mix per frame.');
  checkRoute(scene, markers, frames);
  const digest = report.sha256?.['movie.mp4'];
  if (typeof digest !== 'string' || !/^[0-9a-f]{64}$/.test(digest)) throw new Error('Missing movie hash.');
  const label = scene === 'first-contact' && markers[0].name === 'title' ? 'the-hum' :
    scene === 'town-drive' && markers[0].name === 'afternoon' ? 'town-afternoon' : scene;
  const video = `${codeWord}-Unity-Windows-${commit.slice(0, 12)}-${label}-60fps.mp4`;
  return { codeWord, commit, engine, platform, scene, unityVersion, madeAt, fps, width, height, frames,
    audio: { source: audio.source, sampleRate: audio.sampleRate, channels: audio.channels, samples: audio.samples },
    markers: markers.map(({ name, frame }) => ({ name, frame })), video, sha256: { [video]: digest } };
}

export function checkTimeline({ streams, packets }, entry) {
  const video = streams.find(s => s.codec_type === 'video');
  const audio = streams.find(s => s.codec_type === 'audio');
  if (streams.length !== 2 || video?.codec_name !== 'h264' || video.pix_fmt !== 'yuv420p' ||
      video.width !== entry.width || video.height !== entry.height ||
      audio?.codec_name !== 'aac' || audio.channels !== 2 || audio.sample_rate !== '48000')
    throw new Error('Expected only the reported H.264 picture and stereo 48 kHz AAC game mix.');

  // MP4 stores H.264 B frames out of presentation order. Check each presentation
  // time in integer track ticks. An average of 60 alone can hide dropped frames.
  const [num, den] = video.time_base.split('/').map(Number);
  const step = den / (num * 60);
  const images = packets.filter(p => p.stream_index === video.index).sort((a, b) => a.pts - b.pts);
  if (!Number.isSafeInteger(step) || step < 1 || video.start_pts !== 0 || video.avg_frame_rate !== '60/1' ||
      Number(video.nb_frames) !== entry.frames || images.length !== entry.frames ||
      video.duration_ts !== step * entry.frames ||
      images.some((p, i) => p.pts !== i * step || p.duration !== step))
    throw new Error('Expected the exact frame count and an uninterrupted 60 fps timeline.');

  const sounds = packets.filter(p => p.stream_index === audio.index);
  // AAC can start with a discarded encoder priming packet before time zero.
  if (sounds[0]?.pts === -1024 && sounds[0].duration === 1024 &&
      sounds[0].side_data_list?.some(data => data.skip_samples === 1024)) sounds.shift();
  const samples = entry.audio.samples;
  if (audio.start_pts !== 0 || audio.time_base !== '1/48000' || audio.duration_ts !== samples ||
      sounds.length !== Math.ceil(samples / 1024) ||
      sounds.some((p, i) => p.pts !== i * 1024 || p.duration !== Math.min(1024, samples - p.pts)))
    throw new Error('Audio must start at zero and cover every frame without gaps or drift.');
}

function checkPicture(bytes, frames) {
  const size = 32 * 18;
  if (bytes.length !== frames * size) throw new Error('Decoded frame count differs from capture.');
  // Compare decoded thumbnails every half second. Require visible motion in
  // each third so a short intro followed by a frozen game cannot pass.
  const moving = new Set();
  for (let i = 30; i < frames; i += 30) {
    const current = bytes.subarray(i * size, (i + 1) * size);
    if (Math.max(...current) - Math.min(...current) < 12) continue;
    let changed = 0;
    for (let j = 0; j < size; j++)
      if (Math.abs(current[j] - bytes[(i - 30) * size + j]) > 12) changed++;
    if (changed >= 3) moving.add(Math.floor(3 * i / frames));
  }
  if (moving.size !== 3) throw new Error('Blank or frozen part of the movie.');
}

function checkSound(bytes, samples) {
  if (bytes.length !== samples * 4) throw new Error('Decoded game mix is shorter than the movie.');
  // Require more than a single click or a DC offset. Compare the peak-to-peak
  // level within 100 ms windows, independently in the two channels.
  const window = 4800 * 4;
  let audible = 0;
  for (let start = 0; start + window <= bytes.length; start += window) {
    for (const channel of [0, 2]) {
      let low = 32767, high = -32768;
      for (let j = start + channel; j < start + window; j += 4) {
        const sample = bytes.readInt16LE(j);
        low = Math.min(low, sample);
        high = Math.max(high, sample);
      }
      if (high - low > 32) { audible++; break; }
    }
    if (audible >= 10) return;
  }
  throw new Error('The game mix is silent or too brief.');
}

export function verifyMovie(file, entry) {
  const options = { windowsHide: true, maxBuffer: 40 * 1024 * 1024 };
  const input = ['-v', 'error', '-protocol_whitelist', 'file', '-f', 'mov', '-i', file];
  const fields = 'packet=stream_index,pts,duration:packet_side_data=skip_samples:' +
    'stream=index,codec_type,codec_name,nb_frames,time_base,start_pts,duration_ts,avg_frame_rate,sample_rate,channels,width,height,pix_fmt';
  const metadata = execFileSync(process.env.FFPROBE_PATH || 'ffprobe',
    [...input, '-show_entries', fields, '-of', 'json'], options);
  checkTimeline(JSON.parse(metadata), entry);
  const decode = args => execFileSync(process.env.FFMPEG_PATH || 'ffmpeg',
    ['-nostdin', '-xerror', ...input, ...args, 'pipe:1'], options);
  // Discard only the AAC encoder's final block padding, never extend the mix.
  checkSound(decode(['-map', '0:a:0', '-af', 'atrim=end_sample=' + entry.audio.samples, '-f', 's16le']), entry.audio.samples);
  checkPicture(decode(['-map', '0:v:0', '-vf', 'scale=32:18:flags=area,format=gray', '-fps_mode', 'passthrough',
    '-f', 'rawvideo']), entry.frames);
}

export function verifyMovieHash(file, entry) {
  const digest = createHash('sha256');
  const chunk = Buffer.alloc(1024 * 1024);
  const fd = openSync(file, 'r');
  try {
    for (let n; (n = readSync(fd, chunk)) > 0;) digest.update(chunk.subarray(0, n));
  } finally { closeSync(fd); }
  if (digest.digest('hex') !== entry.sha256[entry.video]) throw new Error('Movie differs from the capture hash.');
}

export function offlineCapture(folder, expectedCommit) {
  const report = join(folder, 'report.json');
  const file = join(folder, 'movie.mp4');
  if (!lstatSync(report).isFile() || !lstatSync(file).isFile()) throw new Error('Expected regular capture files.');
  const entry = offlineEntry(JSON.parse(readFileSync(report, 'utf8').replace(/^\uFEFF/, '')), expectedCommit);
  verifyMovieHash(file, entry);
  verifyMovie(file, entry);
  const name = entry.madeAt.replace(/[:.]/g, '-') + '-' + entry.video.slice(0, -4);
  return { entry, file, name };
}
