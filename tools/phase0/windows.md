# Phase 0 on the Windows review PC

Fetch from `origin` and use a current `main` checkout. Run `node tools/phase0/next.mjs --revision` to verify the branch and read the expected commit before opening Unity. An existing `integrate/story-to-build` checkout must also include the latest Unity and launcher changes on `main`. Close every Unity Editor and Space Dragon player. Keep local edits safe before running the generators. The runner rejects pending source edits in the Unity project, Unity tools, Phase 0 tools and launchers. It logs recognized generated assets, project settings and first-import metadata expansions that preserve the original GUID. Before a new revision, `node tools/phase0/next.mjs --fresh` keeps the last builds.

Use Windows PowerShell 5.1, Git with Git LFS, Node 24 with npm, the .NET 8 SDK for engine-free checks, and FFmpeg with libx264 and ffprobe on PATH. Activate Unity 6000.6.7f1 in Hub with Windows and Web build support. Run from the repository root.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1
```

For custom installs append `-EditorPath "D:\Unity\6000.6.7f1\Editor\Unity.exe" -FFmpegPath "D:\ffmpeg\bin\ffmpeg.exe"`. The default Editor path starts at `%ProgramFiles%\Unity\Hub\Editor`.

To run a subset and exercise the real `Record Space Dragon.cmd` launcher once, use

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FirstContact,TownDrive,LukePlayground -UseRecordLauncher
```

Other IDs are `FrontDoor`, `LukeArena`, `RelayRun`, `Dogfight`, `LaunchLab` and `OrbitLab`. Selecting either launch scene includes both. Omit `-Scenes` to build Story and run all eight standalone scenes. The launcher switch requires Town Drive and suppresses the automatic review windows. On a retry the runner archives the previous summary, carries forward unselected entries only from a successful preflight on the same revision and Editor version, and keeps their original run IDs. A failed preflight on that revision gets its own archived summary and leaves the prior successful summary in place.

For only the combined game and its automatic rehearsal, run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FrontDoor
```

This regenerates the opening, town, practice scenes and launch with its additive orbit. A generated title is first in `Builds/FrontDoorWindows/SpaceDragonStory.exe`. Each quality level has URP and full skin weights during the build. The script includes the reviewed launch videos and credits beside the executable. The existing seven player folders stay separate.

Three consecutive launches share a new disposable save under `Logs/<runId>/FrontDoor/saves` in the private review. The runner requires all three exits, the matching Unity build ID and the correct step in each log. See `frontDoor` in `BuildReceipts/windows.json` and **Preflight and verification** on the dashboard. The first process uses `-humTiming` at 1366 × 768. It records intervals between Unity LateUpdate samples during the eleven beats of The Hum. No frames are captured. After all three exits the runner writes `Logs/<runId>/FrontDoor/hum-timing.json`. Raw intervals stay in the private saves directory.

Read the indoor p95 (Countdown, Home and Goodnight), the first uninterrupted minute’s p99 and count over 33 ms, and the worst frame and beat for the full route. The first exterior camera move, loading and the title are excluded from the indoor group. The report keeps render scale and treats reduced resolution, downscaling and known software renderers as references only. Confirm the physical machine before claiming a Lenovo result. Recorded movie timestamps cannot establish live performance. Keep failures with their logs and set aside the Story build before a retry.

The runner checks LFS working files against their SHA-256 hashes, prepares missing dependencies, imports the pinned project and runs setup, EditMode tests and player builds serially. Independent entries continue after a scene failure. OrbitLab shares the LaunchLab player. Only scene-specific cases count on shared traversal and launch test runs. The XML keeps all cases. Dogfight builds Windows and Web. A Web build alone leaves the browser and combat comparison checks pending.

Town Drive runs the existing 17-view Windows rehearsal and movie command without opening review windows. It checks every EditMode and scene case in the sources. [Get-TownDriveCases.ps1](../unity/Get-TownDriveCases.ps1) counts them, so a new test needs no number changed here. It keeps the four original segments in `artifacts/unity-town-journey` and attempts to join them to `Videos/02-Town-Drive.mp4`. An existing take is preserved. Use the recorded `townRehearsal` path to retry the [join and review](media.md).

Local results live in `artifacts/phase-0-review`. Read `BuildReceipts/windows.json` for the latest run, hardware and per-player receipt hashes. Find archived receipts, test XML and logs by run ID under `BuildReceipts`, `TestResults` and `Logs`. A nonzero exit means at least one operation needs attention. No raw evidence belongs in Git.

Follow up with [player captures](capture.md), separate unrecorded frame measurements and [media review](media.md). Regenerate the dashboard with `node tools/phase0/review.mjs`. Built players, automated checks and family playtesting are separate milestones. The owner gate remains open.
