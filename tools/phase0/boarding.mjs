// node tools/phase0/boarding.mjs <60 Hz folder> <uncapped folder> [film folder]
// Each folder is SD_PHASE0_OUTPUT for a separate -phase0Probe -phase0Route boarding run.
import { readFileSync, statSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

// Same uneven-frame derivative as BoardingSmoothnessTests. Use the camera's
// actual simulation step, never the cap or a rounded wall clock. Keep even
// tiny positive steps. A stopped clock breaks the pair and is reported.
export function acceleration(rows, keys = ["x", "y", "z"]) {
  let last, priorDt, priorVelocity;
  let peak = 0, at = null, minMs = Infinity, gaps = 0, pairs = 0;
  for (const row of rows) {
    const dt = Math.fround(row.dt);
    const position = keys.map(k => Math.fround(row[k]));
    if (!Number.isFinite(dt) || position.some(v => !Number.isFinite(v)))
      throw Error("Invalid camera sample at frame " + row.frame);
    if (dt <= 0) {
      gaps++;
      priorVelocity = null;
    } else if (last) {
      minMs = Math.min(minMs, dt * 1000);
      const velocity = position.map((p, i) => (p - last[i]) / dt);
      if (priorVelocity) {
        pairs++;
        const a = Math.hypot(...velocity.map((v, i) => v - priorVelocity[i])) / ((dt + priorDt) * .5);
        if (a > peak) {
          peak = a;
          at = { frame:row.frame, phase:row.phase, ms:[priorDt * 1000, dt * 1000] };
        }
      }
      priorDt = dt;
      priorVelocity = velocity;
    }
    last = position;
  }
  return { peak, at, minMs, gaps, pairs };
}

// The hatch closes before the camera settles. Check each trip during its
// own Aboard phase, before the pilot can roll at +1.5 s. Weight describes
// the seat only. Aim still needs the film and BoardingAimTests.
function seatHomeSeconds(rows, trip) {
  const first = rows.findIndex(r => r.phase === "Aboard" && +r.runs === trip);
  if (first < 0) return null;
  let elapsed = 0;
  for (let i = first; i < rows.length; i++) {
    const r = rows[i];
    if (r.phase !== "Aboard" || +r.runs !== trip) break;
    if (i > first) elapsed += +r.dt;
    if (!(+r.dt > 0) || elapsed > 1.5 + 1e-6) break;
    if (r.weight && +r.weight >= 0 && +r.weight < .01) return elapsed;
  }
  return null;
}

export function measure(folder) {
  const read = name => readFileSync(join(folder, name), "utf8").trim();
  const run = JSON.parse(read("run.json"));
  if (!run.complete) throw Error("Incomplete probe in " + folder);
  const [header, ...samples] = read("boarding.csv").split(/\r?\n/);
  const fields = header.split(",");
  const rows = samples.map((sample, frame) => {
    const values = sample.split(",");
    return Object.fromEntries([["frame", frame], ...fields.map((k, i) => [k, values[i]])]);
  });
  const end = rows.findIndex(r => r.runs === "2" && r.phase === "Aboard");
  const start = rows.findIndex(r => r.phase === "Deploying");
  const phases = rows.filter((r, i) => r.phase !== rows[i - 1]?.phase)
    .map(({ phase, frame }) => ({ phase, frame }));
  const expected = "Aboard Deploying Flying Docking Dismantling Returning Boarding Aboard Deploying Flying Returning Boarding Aboard";
  const home = [1, 2].map(trip => seatHomeSeconds(rows, trip));
  const route = run.events.some(e => e.includes("BOARDING complete=True") && e.includes("helped=False")) &&
    phases.map(r => r.phase).join(" ") === expected && rows[end]?.dismantles === "1" &&
    +rows[end].kills >= 1 && rows.some(r => r.command === "Work" && r.phase === "Dismantling") &&
    rows.some(r => r.command === "Recall" && r.runs === "2" && r.phase === "Returning") &&
    rows.some(r => +r.weight > .99) && home.every(time => time !== null);
  // Keep METEOR's acceleration window for a like-for-like comparison.
  const clip = rows.slice(Math.max(0, start - 1), end < 0 ? rows.length : end + 1);
  const outside = clip.filter(r => r.phase !== "Aboard");
  const missed = outside.filter(r => !(+r.suitDepth > 0 && +r.suitU >= 0 && +r.suitU <= 1 && +r.suitV >= 0 && +r.suitV <= 1));
  const output = { folder, guid:run.guid, mode:run.recording ? "film" : "timed", route, phases,
    framing:fields.includes("suitDepth") ? {outside:outside.length, offScreen:missed.length,
      first:missed[0]?.frame, last:missed.at(-1)?.frame} : null,
    camera:acceleration(clip), rendered:acceleration(clip, ["renderX", "renderY", "renderZ"]),
    seatHomeSeconds:home, inactive:rows.filter(r => r.active !== "1").length };
  if (run.recording) {
    const audioSeconds = statSync(join(folder, "mix.f32le")).size / (4 * run.channels * run.rate);
    const fixed60 = run.fixedStep && run.pictureFps === 60 && rows.every(r => Math.abs(+r.dt - 1/60) < .000001);
    output.film = { pictures:run.pictures, fps:run.pictureFps, rate:run.rate, channels:run.channels,
      audioSeconds, fixed60, passed:route && fixed60 && output.framing?.offScreen === 0 &&
        Math.abs(audioSeconds - run.duration) < .05 };
    return output;
  }
  const ms = [];
  let total = 0;
  for (const line of read("intervals.csv").split(/\r?\n/)) {
    const [segment, duration] = line.split(",");
    if (segment !== "boarding") continue;
    if (!(+duration > 0)) throw Error("Invalid interval in " + folder);
    ms.push(+duration);
    total += +duration;
    if (total >= 60000) break;
  }
  ms.sort((a, b) => a - b);
  const over33 = ms.filter(x => x > 33).length;
  output.minute = { frames:ms.length, durationMs:total, fps:1000 * ms.length / total,
    p95:ms[Math.ceil(ms.length * .95) - 1], worst:ms.at(-1), over33 };
  output.DF16 = route && !output.inactive && output.framing?.offScreen === 0 && total >= 60000 && !over33;
  return output;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  if (!process.argv[2]) throw Error("Pass at least one SD_PHASE0_OUTPUT folder");
  const runs = process.argv.slice(2).map(measure);
  const [base, fast] = runs;
  const result = { runs };
  if (base.minute && fast?.minute) {
    const ratio = fast.camera.peak / base.camera.peak;
    result.DF15 = { ratio, underTestBound:ratio < 1.25,
      comparable:base.guid === fast.guid && base.route && fast.route &&
        fast.minute.fps > base.minute.fps && !base.camera.gaps && !fast.camera.gaps };
  }
  console.log(JSON.stringify(result, null, 2));
}
