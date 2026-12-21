# Space Dragon · Phase 0 review

Use this on the Windows review PC from the root of `integrate/story-to-build`. The runner needs the activated Unity 6000.6.7f1 Editor, Windows and Web modules and URP 17.6.0. See the [preflight and build notes](windows.md). Keep a single Unity Editor or build active. Preserve local work, close earlier players and use separate practice saves.

## Run in order

1. Open [Run Phase 0.cmd](../../Run%20Phase%200.cmd). It invokes the existing setup, test and build wrappers serially. It opens the report on success. A blocked scene leaves a log and the runner tries the remaining independent scenes. See the [eight receipts](../../docs/reports/2026-12-21-phase-0/README.md) for the routes. OrbitLab enters through LaunchLab.
2. Town Drive invokes the same movie rehearsal as [Record Space Dragon.cmd](../../Record%20Space%20Dragon.cmd) without opening its gallery. To check that launcher itself, run it separately after closing the other player. It makes a new build. Keep its evidence separate from the first build.
3. Run the [SD-095 Web checks](dogfight.md) on both graphics backends. Save the actual renderer and keep the v002 comparison separate from the legacy all-off run.
4. For each Windows route, make two passes. [Record the player window](capture.md) with game-only sound where available. In the second pass close recording tools, disable rehearsal mode and measure normal input and rendering. The runner cannot play those routes or certify footage by itself.
5. [Inspect recordings, review privacy and assemble highlights](media.md). Update the scene receipts with counts from the fresh XML, build IDs, commands, actual timings, quality, defects and timestamps. Keep videos and raw logs local. Record family observations separately after play. Do not start Phase 1.

## Measure the Windows player

Use the [PresentMon console](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md) with v1 metrics. Open the exact executable from the build run. This example assumes those resolution, renderer and quality settings have been confirmed in that player. Replace them with the actual values. Use the IDs in the [capture guide](capture.md).

~~~powershell
node tools/phase0/measure.mjs LukeArena --realtime-only --backend D3D11 --quality High --resolution 1920x1080 --delay 5 --seconds 60 --section play --presentmon C:\Tools\PresentMon.exe
~~~

Return focus before sampling begins. Capture at least 60 seconds of representative play where applicable. For a short cinematic cover its full duration. For a separate handoff sample use `--section transition`. Include `--load-ms` only with an independently timed load. Record externally measured GPU usage, stutters and any power-mode changes separately. Mark unavailable data NOT TESTED.

The tool checks the exact executable path, live build receipt, PID and one swap chain. Confirm the route and the absence of recording or fixed-step playback before using the real-time flag. Both launch scenes share a process. The first interval is discarded because it may cross the sample boundary. FPS uses elapsed time between presents. Median uses the middle values, p95 and p99 use nearest rank, and the two hitch counts use strict thresholds. CPU seconds include the focus delay. Memory is the final working set. Keep transition spikes out of the combat target of p95 below 33 ms.

## Rebuild the offline dashboard

~~~powershell
node tools/phase0/review.mjs
Start-Process .\artifacts\phase-0-review\index.html
~~~

The dashboard reads the [managed test snapshot](../../docs/reports/2026-12-21-phase-0/managed.json) separately. It checks receipt hashes, Git revision and raw timing file hashes before rendering the latest matching play and transition samples. The chart shows the peak in each group of frames. Statistics use every retained interval. Keep the folder together so local video and thumbnail links work.

Only the scripts, tests, documentation and sanitized summaries belong in Git. A successful build does not establish play, review or release approval.
