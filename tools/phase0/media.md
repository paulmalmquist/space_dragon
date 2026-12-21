# Phase 0 movie checks

Use only captures of the built Unity players. Keep all evidence in the ignored `artifacts/phase-0-review` folder. These commands require Node 24, FFmpeg with libx264 and ffprobe. Put the executables on PATH or set `FFMPEG_PATH` and `FFPROBE_PATH`. Start in the repository root.

## Assemble and inspect

Use the [built-in player captures](README.md) or [window capture](capture.md) with no microphone or webcam. The Windows runner normally joins Town Drive automatically. Run the first command below only to retry a missing join from the same completed `Record Space Dragon.cmd` rehearsal. Use the `townRehearsal` path from `BuildReceipts/windows.json`. Always run the inspection command after capture.

```powershell
node tools/phase0/media.mjs town artifacts/unity-town-journey/RUN-DIRECTORY
node tools/phase0/media.mjs inspect
```

The join checks build IDs, markers, video metadata and audio presence. Preserve the four originals. The existing Town Drive capture has a fixed clock. Never use video timestamps or encoding FPS to infer player performance.

Inspection decodes each H.264 MP4 and optional AAC track, checks for visible changes and makes a thumbnail under `Screenshots`. Results in `Logs/media.json` include SHA-256, duration, dimensions, encoding cadence, audio presence and color metadata where available. These checks alone cannot establish scene identity, color fidelity or privacy.

## Review each full recording

Watch the recording, confirm the source build and scene, and check the beginning, transitions and end against the live player. Reject frozen or black frames, incorrect colors, unrelated windows, private information or unintended voices. Listen to the entire soundtrack when present. After a clean review, record the actual scene number, full Git SHA and player build ID. The ID is the SHA-256 of the archived build receipt. Match the run to the captured player first. Do not associate an older take with a newer build.

```powershell
$run = Get-Content artifacts/phase-0-review/BuildReceipts/windows.json -Raw | ConvertFrom-Json
$clip = $run.scenes | Where-Object { $_.id -eq 'FirstContact' }
node tools/phase0/media.mjs reviewed 1 $run.revision $clip.buildId
node tools/phase0/review.mjs
```

Use scene numbers 1–8 from the filenames. This review covers footage only. The family playtest gate stays open. Replacing a video or thumbnail invalidates its review. Rerun inspection and review after a change.

## Highlights

Create a private JSON edit list with `revision`, `approved` and `cuts`. Only set `approved` to true after reviewing the chosen ranges. Each cut gives a numeric scene, start and end in seconds, and the full source hash from `Logs/media.json`. Include every ready scene from this revision. The following fragment shows the format. Extend it to 120–240 seconds in total.

```json
{
  "revision": "FULL-40-CHARACTER-REVISION",
  "approved": false,
  "cuts": [
    {"scene": 2, "start": 45, "end": 62, "sha256": "SOURCE-SHA256"}
  ]
}
```

```powershell
node tools/phase0/media.mjs highlights artifacts/phase-0-review/Logs/edits.json
```

The reel uses 720p30 to match the native journey rehearsal. It preserves game audio and inserts silence for silent shots. Check the completed reel separately before running `reviewed` with scene 0, the revision and a reel ID. Regenerate the dashboard. Archive previous movies before re-encoding since the commands refuse to overwrite them.
