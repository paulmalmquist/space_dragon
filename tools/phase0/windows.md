# Phase 0 on the Windows review PC

Use the `integrate/story-to-build` checkout. Close every Unity Editor and Space Dragon player. Keep local edits safe before running the generators. The runner stops for pending changes under `unity/SpaceDragon` or `tools/unity`. Back up any builds you want to keep from `unity/SpaceDragon/Builds`.

Use Windows PowerShell 5.1, Git with Git LFS, Node 24 with npm, the .NET 8 SDK for engine-free checks, and FFmpeg with libx264 and ffprobe on PATH. Activate Unity 6000.6.7f1 in Hub with Windows and Web build support. Run from the repository root.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1
```

For custom installs append `-EditorPath "D:\Unity\6000.6.7f1\Editor\Unity.exe" -FFmpegPath "D:\ffmpeg\bin\ffmpeg.exe"`. The default Editor path starts at `%ProgramFiles%\Unity\Hub\Editor`.

The runner checks LFS working files against their SHA-256 hashes, prepares missing dependencies, imports the pinned project and runs setup, EditMode tests and player builds serially. Independent entries continue after a scene failure. OrbitLab shares the LaunchLab player. Only scene-specific cases count on shared traversal and launch test runs. The XML keeps all cases. Dogfight builds Windows and Web. A Web build alone leaves the browser and combat comparison checks pending.

Town Drive runs the existing 17-view Windows rehearsal and movie command without opening review windows. It checks 87 EditMode and 14 scene cases, keeps the four original segments in `artifacts/unity-town-journey` and attempts to join them to `Videos/02-Town-Drive.mp4`. An existing take is preserved. Use the recorded `townRehearsal` path to retry the [join and review](media.md).

Local results live in `artifacts/phase-0-review`. Read `BuildReceipts/windows.json` for the latest run, hardware and per-player receipt hashes. Find archived receipts, test XML and logs by run ID under `BuildReceipts`, `TestResults` and `Logs`. A nonzero exit means at least one operation needs attention. No raw evidence belongs in Git.

Follow up with [player captures](capture.md), separate unrecorded frame measurements and [media review](media.md). Regenerate the dashboard with `node tools/phase0/review.mjs`. Built players, automated checks and family playtesting are separate milestones. The owner gate remains open.
