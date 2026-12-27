# Space Dragon · Phase 0 review

Run these commands in Windows PowerShell from the root of the game checkout. Fetch the latest refs first. Use `main` for the current Story rehearsal. The existing `integrate/story-to-build` checkout also works once it includes the current Unity and launcher changes. Check the [Windows prerequisites](windows.md) first. Use the existing `unity/SpaceDragon` project, keep one Editor or player active at a time and use separate practice saves. See the [eight scene receipts](../../docs/reports/2026-12-21-phase-0/README.md) for routes and missing coverage. Automated input verifies behavior in the built game. The owner and family playtests stay separate.

## Resume from a nudge

The agent runs [next.mjs](next.mjs) from the game repository root using Node 24. The default plan reads the local build and timing records without launching anything.

| Command | Scope |
| --- | --- |
| `node tools/phase0/next.mjs --revision` | Check the branch against its fetched remote and print the full commit. Both Windows launchers use this check. |
| `node tools/phase0/next.mjs --plan` | List missing builds, unfinished rehearsals, captures and problems for the checked-out revision. |
| `node tools/phase0/next.mjs --check` | Run Phase 0 tests, six .NET 8 suites including the campaign, three fictional family runs, traversal comparisons and five reference compiles. No Editor. |
| `node tools/phase0/next.mjs --fresh` | Before building a new revision, move the last players and their evidence to `Space Dragon players` beside the checkout. Nothing is deleted and those games still open. |
| `node tools/phase0/next.mjs --run` | On the prepared Lenovo, build and rehearse the missing Story player, run the standalone launchers for missing scenes, rehearse built players serially, test the First Contact reloads, then capture and inspect movies and refresh the dashboard. |

**A new revision starts with `--fresh`.** The plan stops when the evidence on disk belongs to another revision, and it never builds over a player that is already there. Close every game and any File Explorer window showing `Builds` first, or Windows refuses the move. Then run `--plan` and `--run`.

**To play,** double-click [Play Space Dragon.cmd](../../Play%20Space%20Dragon.cmd). It opens Story when available. Pass `-All` to see the separate diagnostic players. While new players build, it opens the ones that were set aside. `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/play/menu.ps1 -List` prints the same list for an agent.

Use the details below for diagnosis or a targeted retry. The helper never switches branches, merges code, starts a server, or overwrites a movie. It rejects a detached checkout or a branch missing commits from its fetched tip. On the integration branch it also checks for Unity or launcher changes on `main`. An interrupted helper may leave `artifacts/phase-0-review/next.lock`. Confirm the old process has stopped before removing that empty directory. For a failed scene, read its logs, repair it and use the existing scene selector. Run the helper again to resume.

A measured route can still have a failed check. The helper reads the driver logs and rejects failed routes, missing encounter counters and incomplete reloads. A movie on disk only prevents a retake. Complete the browser comparison, playback, privacy inspection and owner play separately.

## 1. Build and test

For a complete run that exercises both [Run Phase 0.cmd](../../Run%20Phase%200.cmd) and [Record Space Dragon.cmd](../../Record%20Space%20Dragon.cmd), run

```powershell
& '.\Run Phase 0.cmd' -UseRecordLauncher
```

The first launcher imports the pinned project, runs the setup, test and build wrappers in sequence and opens the dashboard on success. The Record launcher builds Town Drive once with development hooks, runs every EditMode and scene case in the Town Drive sources and captures the 17-view journey with game audio when available. The runner suppresses the extra gallery windows. Without `-UseRecordLauncher` the runner calls the same movie script directly. A separate double-click on Record makes a new build and changes the live receipt.

For staged runs or retries, the following four groups cover the combined Story player and its eight standalone scenes. Run each group separately. Use these commands **instead of** repeating the complete run above.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FrontDoor
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FirstContact,LukePlayground,LukeArena,RelayRun,LaunchLab
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes TownDrive -UseRecordLauncher
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes Dogfight
```

The first command alone generates all scenes, builds the combined Windows game and rehearses the title flow. The [Windows notes](windows.md) explain the three launches, live chapter timing and evidence.

Check the exit code and scene logs after each group. Continue independent checks when one fails. Selecting either launch scene includes OrbitLab and LaunchLab in the same player. Dogfight builds both native and Web players. An unselected scene keeps its previous evidence only after a successful preflight with the same Git revision and Editor version. A selected scene gets a fresh result. Archive any existing take before recording its replacement. Keep the tested checkout at that revision until player runs finish.

## 2. Run the Windows players

Start with `BuildReceipts/windows.json` under `artifacts/phase-0-review`. Choose scene IDs with a successful Windows build. The commands below start each player, supply automated input and wait for it to exit. Keep the game in focus and leave recording tools closed during timing. A failed command leaves the per-run logs for diagnosis.

```powershell
$players = 'FirstContact','TownDrive','LukePlayground','LukeArena','RelayRun','Dogfight','LaunchLab'
foreach ($scene in $players) {
    node tools/phase0/player.mjs $scene time
    if ($LASTEXITCODE) { Write-Warning "$scene timing needs review" }
}
node tools/phase0/player.mjs FirstContact reload
```

Use `node tools/phase0/player.mjs LukeArena time` for a single rerun. First Contact's separate `reload` run tests early skip, replay and two scene reloads with a temporary save key. Check for one pod reward, one installation and one restored note. LaunchLab enters OrbitLab additively and writes both results. Run `LaunchLab` once per mode. Town Drive's real-time trip uses an isolated save and the normal frame loop. Read the gameplay checks after each command. The helper branch's player script rejects a missing Dogfight action after saving the diagnostic results. Older integration launchers may still exit successfully.

For First Contact, time the full route first. The [portable helper](../../docs/reports/2026-12-25-contact-rehearsal/README.md) matches the player identity across timing, reload and a fresh film. It checks the ordered tour of 15 views and requires separate loads at Map and Complete during reload. A partial run can leave a successful exit code or a video on older integration builds. Preserve the original logs and take. Resolve the failed check before using that recording.

### What the timings measure

The `time` pass requests a 1280 × 720 window. Record the actual resolution, quality and renderer from the player. The instrumented Unity player measures wall-clock intervals between updates with frame capture and fixed-step playback disabled. It excludes pauses and separates transitions, boarding and reboarding. The launch scenes share process metrics and transition evidence. OrbitLab has no independent cold start.

Check elapsed sample time and aim for 60 seconds of representative play where applicable. Cover a shorter cinematic in full. Record FPS, median, p95, p99, worst frame time, counts strictly above 33 and 50 ms, elapsed time and frame count. FPS uses the full retained interval sum. The chart displays peaks in groups, while percentiles use every retained frame. Compare sustained combat p95 with the **below 33 ms** target.

Unity reports startup to the driver’s ready marker and total process CPU seconds. Where Windows exposes process counters, the timing pass also stores peak working set and `resources.json` samples. GPU 3D usage is the average of the busiest matching 3D engine at each sample for the player PID. It covers the process run and is separate from GPU frame time. Record visible hitches, defects and power-mode changes separately. Mark unavailable measurements **NOT TESTED**. Never derive gameplay performance from an encoded video or the fixed-clock journey.

### Optional independent measurement

For manual play, open the matching executable without a recorder or automated route. Use the [PresentMon console](https://github.com/GameTechDev/PresentMon/blob/main/README-ConsoleApplication.md) with v1 metrics. Replace the example settings with the actual values.

```powershell
node tools/phase0/measure.mjs LukeArena --realtime-only --backend D3D11 --quality High --resolution 1920x1080 --delay 5 --seconds 60 --section play --presentmon C:\Tools\PresentMon.exe
```

Return focus before sampling. Use `--section transition` for a separate handoff and `--load-ms` only with an independently timed load. This path checks the executable, receipt, PID and one swap chain. It discards the first interval at the sample boundary and measures time between presents. CPU seconds include the focus delay and memory is the final working set. The dashboard prefers matching Unity data for each section, then checks for matching PresentMon data.

## 3. Verify Dogfight in the browser

Follow the [SD-095 guide](dogfight.md) for the reference build and comparison requirements. With the integrated development Web player and matched, frozen v002 reports and probes in `TestResults/legacy`, run

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/verify-flight.ps1
```

Inspect the actual renderer and each suite under `TestResults/Dogfight/<run>`. Review the event canvases on both WebGPU and WebGL2. The comparison with four effects off retains the nine earlier upgrades. Keep the all-off legacy baseline separate. Missing reference data or renderer fallback leaves the affected check open.

## 4. Record and review

Run a separate capture pass for successful players. The Town Drive launcher already records its own movie. LaunchLab produces both launch and orbit clips.

```powershell
foreach ($scene in 'FirstContact','LukePlayground','LukeArena','RelayRun','Dogfight','LaunchLab') {
    node tools/phase0/player.mjs $scene film
    if ($LASTEXITCODE) { Write-Warning "$scene capture needs review" }
}
node tools/phase0/media.mjs inspect
```

**Dogfight** · Timing and film are separate encounters. The [recording checks](../../docs/reports/2026-12-25-dogfight-capture/README.md) require lasers, hits, rolls, breath, damage, repairs, camera response and a defeated target during the recording. The helper branch's launcher stops before encoding on a failed check. With the older integration launcher, the portable helper checks the new film log after the process exits. A failed recording may already exist. Preserve it with its logs, diagnose the missing action and archive the take locally before retrying. A movie on disk only prevents an overwrite.

These captures use the built player's rendered frames and Unity game mix when available. They request 720p and encode at 30 fps. First Contact, both Luke scenes, Relay Run, Town Drive and Dogfight use a fixed capture clock. LaunchLab uses the media clock and recorded frame timestamps for the video insert. Keep the microphone and webcam disabled. [Window capture](capture.md) is an alternative for manual play.

[Inspect and review the movies](media.md) before marking any take ready. Check motion, colors, scene identity, private content and sound. Keep all individual takes. Build the 120–240 second highlights reel from verified ranges on the tested revision and review the finished reel separately.

## 5. Check the evidence and open the dashboard

The private review folder is `artifacts/phase-0-review`. Keep it together so its offline links work.

| Folder | Evidence |
| --- | --- |
| `BuildReceipts` | Active `windows.json`, archived run summaries and receipt files. The build ID is the SHA-256 of the receipt. |
| `TestResults` | Fresh test XML by run and target, browser reports and optional `managed.json` for the matching revision and Unity tree. |
| `Logs` | Preflight and wrapper logs, per-player `player.log`, `run.json`, `intervals.csv`, captured frames, mixer output and `media.json`. |
| `Performance` | Current Unity intervals and checks by scene, plus any separate PresentMon CSV and metadata pairs. |
| `Videos`, `Screenshots`, `Highlights` | Full player recordings, generated thumbnails and the reviewed reel. Original Town Drive evidence stays in `artifacts/unity-town-journey`. |

```powershell
node tools/phase0/review.mjs
Start-Process .\artifacts\phase-0-review\index.html
```

For an archived review, pass `--root` with the review directory and `--revision` with its full tested Git SHA. The dashboard checks matching receipts, measurements and reviewed media. It labels the [documented managed suite](../../docs/reports/2026-12-21-phase-0/managed.json) separately when a matching local result is unavailable.

Update the eight receipts with the exact commands, build IDs, test counts, timings, defects, fixes and limitations. Commit only tooling, tests, documentation and sanitized results. Keep raw evidence local. Phase 0 ends at the owner playtest gate for the journey, Luke’s Arena with Dad and Dogfight. Leave Phase 1 closed.
