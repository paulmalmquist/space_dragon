# Luke’s Playground on the Lenovo

**VERIFIED** · December 27 local evening · [SKYLIGHT 39d53006](https://github.com/paulmalmquist/space_dragon/commit/39d530063f35f7acb014231427dee1f47905a9da) · [Watch the minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4) with game sound.

The 92 Unity EditMode tests passed (`playground-editmode-20261228-031336-315-24556.xml`). The Windows build passed. Both live routes and the 1,800-frame edit passed the automatic checks. The raised step is beside the trampoline at 0:07–0:11. Luke crosses it in both directions without an obvious jump or sustained foot gap in the sampled frames. Watch the two swings at 0:14–0:18. The measured rope-to-grip separation was 0 m. The dark shoreline and a passing tree make the landing harder to see.

| First live minute | Frames | p95 | Worst | Over 33 ms |
| --- | ---: | ---: | ---: | ---: |
| Smoothing on | 17,654 | 4.58 ms | 12.50 ms | 0 |
| Both switches off | 18,331 | 4.40 ms | 12.70 ms | 0 |

Unity 6000.6.7f1, Windows x64, Radeon integrated graphics, D3D11 Ultra at 1280 × 720. Run `tools/unity/run-playground.ps1` with setup, test and windows. Use `-phase0Probe -phase0Luke -playgroundMotion on`, then off, then on with `-phase0Film`. Each uses a fresh output directory. The clip runs at a fixed 30 fps. A previous hidden-window attempt gave identical images and skipped rendering. Those measurements are excluded. No physical gamepad or human playtest.

## Prompt 18 · recovered code and Windows evidence

**New to watch** — [Luke crosses the step both ways and swings from the south oak to the palm](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4). The [side by side on the street](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/street-comparison.mp4) shows the original props on the left and the replacements on the right. Both films were already published by the shared Lenovo sessions. Neither movie has been relabeled METEOR.

**VERIFIED** again from the SKYLIGHT interval logs at `39d530063f35f7acb014231427dee1f47905a9da`, GUID `d0d8a3283ce24bebb3aea979eb56f1af`. The phase script calls this scene `LukePlayground`. The original run used its underlying setup, test and Windows commands. The Windows pilot used a virtual pad in a disposable session. The camera, controls and path were identical. Intervals start at the first live sample and stop at the first frame reaching 60 seconds. Values are milliseconds except for time and count.

| Both switches | Seconds | Count | Median | p95 | p99 | Worst | Over 33 ms | Slowest 1% mean |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| On | 60.002 | 17,654 | 3.332 | 4.582 | 5.157 | 12.503 | 0 | 5.564 |
| Off | 60.003 | 18,331 | 3.173 | 4.400 | 4.860 | 12.702 | 0 | 5.234 |

**REVIEWED** the Playground recording from 0:07 to 0:18. The vertical transition is short, the landing is dim and the tree briefly blocks the view. No change to `StepStiffness` (22). For the street pair, STARDUST `29429360` ran v001 both ways. The 900-frame comparison uses 30 fps and a shared street marker at source frame 1,390. The same van and journey appear on both sides. The [full takes](../2026-12-28-lenovo-rebuild/README.md#matched-street-props) retain the garden stop. Earlier footage cannot show changes made after its stamp.

**IMPLEMENTED** on `lenovo/prompt-11-code` from the December 25 trials. All seven requested sources were recovered, including the bake, model, camera, lighting and orbit work. Their original hashes were `03deb0e3`, `26f0cfa0`, `6c048561`, `3f1c8ceb`, `83c16f76`, `88f021c2` and `06e85306`. Integrated with related fixes at `9b71aeb4`. Existing named street treatments, the current slot validation, the five flight switches, armor panels and the mapped route take precedence. The opt-in house, street, model and motion trials remain off. `SD_LAUNCH_FIXES` now defaults on with `0` for rollback. The [prior paired orbit timings and blind votes](../2026-12-25-photoreal/README.md#launch-and-orbit--select-both-fixes) support that selection. The bank is easier to see. The dissolve still briefly shows two shadows.

**VERIFIED** on the integrated candidate `5e181161`, Unity 6000.6.7f1. One initial test attribute was unsupported by this Unity NUnit version. The first full pass then had 898/900. One test measured lines before the flash and another looked for the old combined room mesh. The rerun measured visible lines and checked both individual furniture pivots. It passed 900/900 (First Contact 100, Launch 19, Traversal 102, Dogfight 492, Town 187). Reproduce with `-batchmode -nographics -runTests -testPlatform EditMode` on the pinned project using the seven non-scene test assemblies. The test output is in `artifacts/lenovo-dec28/all03.xml`. The repository foundation, reference inventory and Python tests passed with three Python skips. `node tools/phase0/next.mjs --check` passed after the local check tree included the referenced data and shaders.

**NOT TESTED** with a human player or physical controller. Timing is from Unity intervals. Display presents, separate GPU time and headset comfort are unmeasured. No cloud player or release was requested.

## DAYSTAR street review on Windows

**VERIFIED** on December 28 with [7f781ed9](https://github.com/paulmalmquist/space_dragon/commit/7f781ed925317f78436677283bc893145e1d120d). This integrated build includes DAYSTAR `2e15ab31` and the recovered trials. The shared development player was built once for this review, the graphics check and recording. The earlier [matched film](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/street-comparison.mp4) shows STARDUST. Watch for the blue bin at about 0:05. The stills and live timings below are from DAYSTAR.

Unity 6000.6.7f1 produced `TownDriveWindows/TownDrive.exe` in 315.88 seconds, 487,120,393 bytes, GUID `85ced65df5a64eceaad1840f03183399`. The guide prepared 13 cues. The setup log `artifacts/unity-town-drive-scene/BuildWindows-20261228-132127-344.log` includes `Street props in: street.mailbox, street.bin, street.pole, garden.fence`. None fell back. The white rail fence keeps its original shape. Town passed 191/191 EditMode checks and 16/16 scene checks.

**REVIEWED** all 28 pictures from the road. The rows show the first mailbox, bin, street light and garden fence. The columns show 3, 10 and 30 metres. The bin sits on the grass verge with its wheels visible. No obvious gap beneath a post or wheel, buried wheels or reversed faces. The smallest road-facing dot product was above 0.997. The base of each mesh matched its placed height to within 0.001 mm across all three levels. That comparison measures the models against their placement, so the pictures matter for ground contact.

![Road views at three distances](road-views.jpg)

Both detail changes are shown below, with a near and far view for each transition. The camera stayed in place and the lens changed to sample projected sizes on either side of each threshold. In the [capture measurements](props.json) the renderer masks change from 1 to 2 and from 2 to 4. No obvious jump in position or silhouette in the pairs. Cars and planters obscure part of the fence and its distant bars are thin. Still frames cannot rule out a brief shimmer in motion.

![Detail transitions for all four props](lod-views.jpg)

### Live driving minute

**VERIFIED** on the Lenovo 82XM, Ryzen 7 5825U, integrated AMD Radeon graphics, Windows D3D11 Ultra at 1366 × 768. The scripted v001 journey passed twice in the same DAYSTAR executable. Recording and fixed stepping were off. The first continuous driving minute begins at wheel control, about 15.3 seconds into the trip. The last sample crosses 60,000 ms. The columns from median through worst and the last column are Unity frame intervals in milliseconds. Percentiles use the nearest rank rounded up.

| Street props | Seconds | Frames | Median | p95 | p99 | Worst | Over 33 ms | Slowest 1% mean |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Original, first | 60.001 | 6,776 | 8.8467 | 10.6394 | 11.7525 | 22.3370 | 0 | 12.7015 |
| Four replacements, second | 60.004 | 6,731 | 8.8633 | 10.7964 | 12.2459 | 22.0124 | 0 | 13.0616 |

The p95 difference was **+0.1570 ms**, below the 0.3 ms reporting threshold. All four remain on. This is one ordered pair. It cannot establish a repeatable performance difference.

The whole journey still hit one frame over 33 ms each way. Both occurred in the garden transition near 166 seconds. The second run logged a focus resume at 122.31 seconds, well after the measured minute ended at 75.31 seconds. Full-route figures are diagnostic only. No interval was removed.

| Other observations | Original | Replacements |
| --- | ---: | ---: |
| Player load | 5.10 s | 4.45 s |
| Walk to the van, worst | 15.42 ms | 13.71 ms |
| Garden transition, worst | 86.96 ms | 85.52 ms |
| Garden turn-in, worst | 10.30 ms | 8.91 ms |
| At the nursery, worst | 8.37 ms | 8.77 ms |
| Full interval duration | 294.058 s | 294.057 s |
| Full interval count | 37,473 | 38,376 |
| Total CPU time reported | 1,125.30 s | 1,125.00 s |

That transition deserves separate profiling. Neither run identifies the cause.

### Reproduction and checks

- In `tools/unity`, run `prepare-town-guide.ps1`, `run-town-drive-scene.ps1 -Action BuildWindows -ReviewBuild`, `run-town-drive-tests.ps1` and `run-town-drive-scene.ps1 -Action TestScene`.
- Use the development player in a normal window at 1366 × 768, `SD_TOWN_MAP=v001`. For the pictures use `-townPropReview` with an empty absolute folder. For each live run set `SD_PHASE0_OUTPUT` to a new directory, pass `-phase0Probe -phase0Journey`, and append `-oldStreetProps` only to the original run. No house overrides or extra surface switch. Both runs used the same scripted camera and journey. No extra warmup or frame cap was requested. Render scale and effective frame cap were not logged.
- Local evidence in `artifacts/lenovo-dec28` includes `route.log`, `shots1`, the `old1` and `new1` intervals and manifests, plus engine, foundation and browser logs. The columns in [the timing summary](metrics-new1.json) are count, seconds, median, p95, p99, maximum, count over 33 ms and mean of the slowest 1%. It also includes SHA-256 hashes of both source CSVs. The `minute` field starts with the walk. Only `driving` is used for the TD-07 threshold.
- `414dbc7e` limits a graphics import in the Town test fixture to the Unity Editor. Player code is unchanged from `7f781ed9`. All seven .NET suites and 69 JavaScript checks passed with `node tools/phase0/next.mjs --check`. Foundation, 18 reference checks and 100 Python cases with three skips were checked at the player revision. `npm.cmd run check` with native Chrome passed 559 unit, 73 browser and 11 production checks for the retained browser prototypes. The slower software-rendered run was stopped before that rerun.

**NOT TESTED** by a person. No physical gamepad, display-present timings, GPU counters, separate memory sample or launch of a newly rebuilt orbit scene in this pass. No release approval.

### Tracking updates

SD-155 and the master list now cover PG-03 and TD-07 on Windows. LO-03 and LO-04 use the earlier winning treatment by default. FC-03 and TD-06 still await controlled views and votes. The recovered model switches do not enable any optional replacements. Leave the shared project status, roadmap, inbox, ledger and story to their owners.
