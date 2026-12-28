# Space Dragon cloud checks

[Cloud workflow](../../../.github/workflows/first-contact-cloud.yml) · [Current plan](../../../docs/plans/astra/9-unity-in-the-cloud.md) · [Capture and review](../../clip/README.md)

## Build budget

Read the [cloud build budget](../../../docs/plans/quality-loop.md#cloud-build-budget) before `build`, `windows`, `export` or `film`. Each requests a new build. Batch changes on `build/together` until the family would notice a difference in play. The agent records the tested milestone and verified free balance in the **Next build** row. The client checks the date, target and balances. An unknown balance blocks the request. It counts failed, cancelled and deleted jobs toward the daily target limit. It refuses to resubmit a failed revision even on a later day.

Never use a cloud build to troubleshoot. After a failure, reproduce and fix it on the Lenovo and [queue the fix](../../../docs/plans/quality-loop.md#waiting-for-next-cloud-build) for the next milestone. Never change Unity settings or use paid minutes. Log any automatic builds and tell Paul. The read-only operations `inspect`, `logs`, `windows-logs`, `fetch`, `refilm`, `rehearse`, `photos`, `street-photos` and `home-check` require no new build.

## Sound on the recording runner

The first Town Drive and Dogfight attempts on Windows #3 reached their initial gameplay events but stopped in `AudioRenderer` before picture zero. Use a player that supports `-filmGameMix` for these two scenes. The workflow supplies `--game-mix` to the recorder automatically. The player mixes the active sound engines’ voices in 800 stereo pairs per game step. Speed, pitch, brake, roll, road, pedestrian and action cues follow gameplay. Distance, pan and filtering are approximations of the device mix. Ordinary Windows play continues to use the native audio sources. The Hum uses its existing StoryVoice mix and can still be retrieved from #3. Do not publish game sound files, isolated samples, executables, saves or raw logs.

## SUNRISE targets

The two manual Unity configurations still run one at a time. Both start with the shared story title. WebGL follows The Hum to the saved map and stops before Town Drive. Windows includes the title, The Hum, Town Drive and Dogfight. The three recording targets select scenes in **one** stamped Windows export. This saves build minutes and keeps all recordings on the same code. There are no new dashboard configurations or player uploads.

Only after the milestone and budget checks pass, use the export operation on the integration branch to build once without holding the Unity queue while recording. Check the usage, revision, scene inventory and result. Use the returned **Windows** build number and full SHA for every scene.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=export
# After the completed Windows build
for scene in first-contact town-drive dogfight; do
  gh workflow run first-contact-cloud.yml --ref build/together -f operation=refilm \
    -f scene="$scene" -f build_number="$WINDOWS_NUMBER" -f revision="$COMMIT" -f film_width=960
done
# Read sanitized Unity diagnostics for a failed export
gh workflow run first-contact-cloud.yml --ref build/together -f operation=windows-logs -f build_number="$WINDOWS_NUMBER"
```

The recorder starts on a disposable save for the chapter. Each other target loads its scene without the title or a campaign. Verify every take separately. Only checked, credited clips belong in the results branch.

## Before a build

From the repository root, run the player assembly check. The second command also breaks the three previously missing dependencies in disposable copies and checks desktop code isolation. It needs the .NET SDK and the repository's usual reference assemblies. Neither command starts Unity.

```sh
dotnet run --project tools/unity/web-player-check
python3 tools/unity/web-player-check/regressions.py
python3 -B -m unittest discover -s tools/unity/cloud
```

## Inspect and run

Use the existing GitHub Actions connection. The workflow reads the project-scoped credentials only during the Unity API step. No local credentials, Editor, target reconfiguration, schedule or deployment are needed.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=inspect
gh workflow run first-contact-cloud.yml --ref build/together -f operation=logs
gh run list --workflow first-contact-cloud.yml --limit 5
```

Inspect shows the two targets and the current month's project minutes. Logs reads builds 1–3, reducing repeated C# errors to unique locations, codes and identifiers. Add `-f build_number=4` for a single log. Category matches outside the C# diagnostics are clues only. Use the actual result to decide if a build passed.

For a verified WebGL milestone with enough free minutes, request one export explicitly. The workflow checks the 19 prepared assets, the WebGL assembly boundaries and the automation tests. It submits the GitHub run's exact commit on `build/together`. A normal push does not start a build.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=build
```

Both targets are Windows-hosted. The project's starting balance was [0 of 200 Windows minutes](../../../docs/reports/2026-12-26-cloud-targets/README.md). The service account can read the project's combined build history, including deleted builds. It cannot verify other projects' usage. Count each duration rounded up and stop at 150 minutes for the month. The client waits for a running job, reserves three minutes for cancellation, and caps the next job at the lesser of 35 minutes and the remaining budget after that reserve. It refuses to start when fewer than 15 minutes remain after the reserve, since recent exports took 10 to 14 minutes and a capped job is cancelled unfinished. It never replays an ambiguous submission. If interrupted, inspect the queue before any further request.

## Replay the same export

For a successful build that failed to download or play, use the Unity build number and full verified source SHA. This downloads the existing player without using more build minutes.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=fetch \
  -f build_number="$NUMBER" -f revision="$COMMIT"
gh run list --workflow first-contact-cloud.yml --limit 5
gh run watch "$RUN_ID" --exit-status
gh run download "$RUN_ID" --name "unity-webgl-$RUN_ID" --dir "artifacts/unity/$RUN_ID"
```

A successful run checks the stamped player, starts a loopback server, opens Chromium with SwiftShader and checks the title, pause, eleven beats of The Hum, Day 2 after reload and the Space Blocks map. Before the reloads in flight, after bedtime and at the reopened map, it checks the saved scene and all three campaign copies against IndexedDB. It keeps eight stills and a report. Historical exports still run the older checks. The runnable ZIP stays out of the public artifacts. Check the pixels and gameplay before [putting the media on lenovo/results](../../clip/README.md). A browser pass cannot establish the native frame budget.

## Compare furniture in the same export

AURORA adds four pairs of original and candidate views under **Local comparison tools**. Use **Play** to put the originals back. The workflow recognizes the controls in the downloaded HTML and captures all eight additional images. A missing asset reports v0, which fails the request for a v1 screenshot. The browser also checks the matching camera poses and different frame hashes. Inspect both views before judging them.

The existing night shift supplies the eight disabled assets and their provenance. The Editor verifies a pinned inventory during pre-export. The [offline staging check](../../night_shift/stage_unity.py) needs only Python. Use a separate scratch output for the optional standalone stage. Inputs inside the Unity project take priority over the root checkout.

```sh
python3 -B tools/night_shift/stage_unity.py --verify
python3 -B tools/night_shift/test_stage_unity.py
```

The [workshop preview](../../asset-workshop/README.md) reads the newest complete, hash-checked set on `lenovo/results`. Review never changes live slots. The presentation-only switch `-nightShiftSlot home.desk` selects one imported slot on Windows. The other options are `home.sofa`, `home.shelves`, `home.tv`, `traffic.sedan`, `traffic.suv`, `traffic.van` and `dogfight.fighter`, each in its own prepared scene. A standalone Town Drive or Dogfight project must call `SpaceDragon.Editor.NightShiftImport.Prepare()` in the Editor after selecting URP and before export.

## Recheck a completed Windows export

Use the shared export number and the exact revision. This step only downloads the existing build.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=rehearse \
  -f build_number="$WINDOWS_NUMBER" -f revision="$COMMIT"
```

The Windows player must pass bedtime, the first sunrise and a second restart at the map. The runner checks each process exited successfully with the same build ID. Only a small JSON receipt leaves the runner. The disposable family save, logs and executable stay private. Players containing the live meter report per-beat cadence at 512 × 288 on software rendering. Older shared players report the three checks with no frame data. Use the [physical Windows run](../../phase0/windows.md) for the 1366 × 768 target.

## Prepare a matching Windows player

The manual Windows operation uses the existing Windows x64 target. Pass the **WebGL** build number. It accepts only a successful pinned integration build, retrieves its revision from Unity, applies the shared cap and submits that revision. Replaying an ambiguous submission is unsafe. Inspect Unity history first.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=windows -f build_number="$NUMBER"
```

The workflow checks the executable, data, chapter and stamp inside the archive without launching it. The executable stays in Unity Build Automation. On the Lenovo, extract that build and use the [home benchmark](../../../docs/reports/2026-12-26-cloud-targets/README.md#review-the-native-player) with recording off. Keep the raw intervals on the laptop. Only a real hardware run can establish the 16.7 ms p95 target.

## Record the Windows chapter at 60 fps

Use **film** once on the integration branch for a new Windows build. It checks prepared files and player assemblies, uses the same existing Micro target and project limit, and pins the workflow commit. It does not require a second WebGL export. If a stamped player is already available, use **refilm** with the **Windows** build number and the full revision. This only reads the player from Unity. Both operations run the player in a window with software rendering on an ephemeral Windows runner. The Unity Editor stays on Unity's service.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=film
# Alternatively reuse the export, including after a recording or encoding error
gh workflow run first-contact-cloud.yml --ref build/together -f operation=refilm \
  -f build_number="$WINDOWS_NUMBER" -f revision="$COMMIT" -f film_width=960
```

The recorder uses one completed frame per 1/60 s of game time. SUNRISE starts at the title on a disposable save. Recording pauses during loading and resumes at the living-room countdown. The older standalone ORBIT take starts upstairs and ends at the map. The chapter receives taps, holds, movement and scanner directions. All five suits, all three scan targets, seven rings, landing, return home, bedtime and the Day 2 sunrise must be reached. The encoder keeps matching audio and picture windows around all 29 chapter events to fit the requested runtime. The chapter renders the original sound takes, with their pitch, pan, levels and ducking, directly into the offline mix. Each recorded frame has 800 stereo samples at 48 kHz. The runner converts the full-range JPEGs to limited-range H.264 and peak-limits the game mix before AAC encoding. Wall time on this runner says nothing about live player speed.

For review, download every `film-*` artifact from the same successful run into a fresh folder. The parts are consecutive bytes of one verified file. The report contains its SHA-256 and frame numbers. Never publish individual parts, player files, raw takes or logs.

```sh
gh run download "$RUN_ID" --pattern 'film-*' --dir "artifacts/unity/$RUN_ID" --merge
capture="artifacts/unity/$RUN_ID"
cat "$capture"/movie.part* > "$capture/movie.mp4"
node tools/clip/clip.mjs verify-offline "$capture" "$COMMIT"
# After watching and listening
node tools/clip/clip.mjs publish-offline ../sd-results "$capture" "$COMMIT"
```

An extracted, stamped scene player can also run the same recorder from Windows with Node 24, FFmpeg and FFprobe on PATH. Choose `first-contact`, `town-drive` or `dogfight` to match the actual player. Windows exports before SUNRISE carry only First Contact. A new shared export checks the scene inventory and the recorded flight credits. See the [routes and checks](../../clip/README.md).

```powershell
python tools/unity/cloud/film.py player $Commit --player $PlayerExe --scene $Scene --width 960
```

The new folder is `artifacts/film/<scene>-<short-commit>`. Keep the executable in its extracted directory beside its build stamp. Never capture a hardware benchmark with the film switch enabled.

## Check the rendered frames

Run `node tools/unity/check-hum-frames.mjs <capture-folder>` for the chapter, or `node tools/unity/check-first-contact-frames.mjs <capture-folder>` for an archived export on the downloaded report and PNGs. The fixed reveal view must contain the cyan strip of the rescue pod. This catches the missing shell on COMET and PULSAR despite successful gameplay. For the furniture pairs the checker projects the measured camera and brief dimensions, verifies each instance changed and flags differences outside the expected areas. The left shelf is in deep shadow. Inspect the pictures before drawing any conclusions about lighting. The [first receipt](../../../docs/reports/2026-12-27-first-contact-webgl/README.md) records the positive and negative cases.

## Compare moving vehicles

Choose **photos** on the manual First Contact workflow. Supply the number and full commit of a Windows export with the BEACON camera. It downloads the existing player and uses no Unity build minutes. The executable stays on the runner. Each process starts a fresh scene at 60 fixed steps a second with the campaign and filming pilot disabled.

The scene chooses a real moving traffic ID or the first fighter and reports whether the replacement mounted. Both passes use the same pivot, lens, random seed and renderer. Only the second process gets `-nightShiftSlot`. The check rejects a missing replacement, fallback cube, changed camera or pose, mismatched player, wrong size, duplicate frames or a missing subject. Normal gameplay keeps the originals.

Inspect the eight PNGs in `unity-slot-review` for visibility and unintended changes. Keep only the verified manifest and these pictures in the `lenovo/results` checkout under `docs/reports/clips/<UTC>-<word>-Unity-Windows-<12-character commit>-slot-review`, using the manifest timestamp with colons and the decimal point replaced by hyphens. Rebuild the index with `node tools/clip/clip.mjs index <results checkout>`. The workshop checks the filenames and fingerprints and shows the newest complete set beside the WebGL furniture. A comparison alone grants no visual approval. The physical Windows frame budget still applies.

## Compare the street props

Choose **street-photos** with the number and full commit of a Windows export that has these cameras (any player built after December 28, 2026). It works like **photos**, but the new models are already in the game: the plain player shows them, and `-oldStreetProps <slot>` brings back the old shape. A prop that is switched off in that player is skipped.

```sh
gh workflow run first-contact-cloud.yml --ref build/together -f operation=street-photos \
  -f build_number="$WINDOWS_NUMBER" -f revision="$COMMIT"
```

Look at the pictures in `unity-street-review`, then keep them on `lenovo/results` as above, in a folder ending in `-street-review`. The clips page lists them.

## The judge at the end of a run

After `build`, `fetch`, `photos` and `street-photos` on `build/together`, a `judge` job runs the [screenshot judge](../../screenshot_judge/README.md) on the new pictures and the earlier builds'. Its report is in the run's summary. If a new model that's on looks worse than the shape it replaced, the job switches it off, runs the checks that read those lists, and commits to `build/together` as "screenshot-judge". It asks Unity for nothing.

GitHub starts no other checks after a commit like that. If one appears, mention the change in the next [build notes](../../../docs/plans/quality-loop.md#code-words), because the next build will look different.

## Exercise the Windows desk benchmark

For the shared BEACON export or later, choose **home-check** with its existing Windows number and full commit. The runner requests the real home benchmark on WARP. It checks a focused Direct3D 11 window, the detailed desk, isolated progress, 60 uncapped seconds and an independent calculation of p95. The action reports the software timing separately and never uploads individual intervals. Passing this check verifies the launch and data. FC-01 requires the physical laptop.

On the Lenovo the existing [benchmark script](../benchmark-windows.ps1) with `-HomeReview` retains the minute in `homeIntervalsMs` in the local `native-home-measurements.json`. Never send the raw report to the results branch.
