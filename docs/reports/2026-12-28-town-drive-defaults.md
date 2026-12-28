# DAYSTAR · Town Drive road visibility and defaults

**SD-171 · December 28, 2026 · VERIFIED on Lenovo Windows.** The white dash and signal shadow at Hypoluxo Road stand out more clearly, and the gap under the car on Le Chalet is shaded. Both routes passed the driving minute at the new defaults. The original route still has a store transition hitch. [Owner decision and rollback](../decisions/2026-12-28-town-drive-defaults.md) · [SKYLIGHT comparison](2026-12-27-town-drive-surfaces.md).

## What changed

- The same Town Drive runtime selects the original window detail, mapped walls, ground and road lighting at startup. The existing Story route stays the original drive. The standalone `-townPrologue` choice selects the mapped pickups. The separate house kit keeps its own switch.
- Scanned asphalt keeps the normal and roughness maps. Removing the second coat and additive road glint lets cast shadows show through. The gutter retains a wet edge. The lane paint stays lit, with low gloss and no emission. The mapped stripes widen from 11 to 15 cm along the same paths. No changes to physics, cameras during play, lane selection, traffic decisions or saving.
- The van's footprint now clears the 50 mm mapped road and 60 mm markings, while the driveway and parking ramp keep their previous alignment. A shared material and one ten-triangle mesh per vehicle shape add soft tire and underbody shadows to nearby traffic. The contacts turn off at 95 m and return below 85 m. They have no colliders or shadow casters.
- Street review refreshes the mirror on a camera cut. The normal mirror cadence, sky, exposure and shadow maps are unchanged.

## One shared build

The change landed at `2e15ab31` on `build/together` after `8c82113d`. The TD-07 owner merged it and built once at `7f781ed925317f78436677283bc893145e1d120d`. The Windows development player reported Unity 6000.6.7f1, GUID `85ced65df5a64eceaad1840f03183399` and 487,120,393 build bytes. The subsequent `414dbc7e` guarded a test import for the engine-free suite. It changed no player code. The TD-07 owner measured the original route. The graphics session held the exclusive player window for comparisons, the original journey smoke test and the mapped timings, then released it for filming and Story.

| Check | Result | Evidence |
| --- | --- | --- |
| Local C# diagnostics | PASS | Current Town Core, Windows development and Editor runtime, Editor, runtime tests and scene tests checked against Unity assembly references. |
| `npm.cmd run unity:drive:statetest` | PASS | 35/35 |
| `dotnet test tools/unity/buildstamp/tests` | PASS | 29/29 |
| Shared engine-free and browser checks | PASS | 145 journey tests, 559 Node checks and 73 + 11 browser tests. These exercise separate layers. |
| Town Drive ReviewBuild and Unity tests | PASS | BuildWindows `132127-344`, EditMode `133001-419` 191/191, scene `133208-428` 16/16. |
| Original route `-journeySmoke` with no graphics flags | PASS | 8,985 ticks, 17 captures, matching GUID and `SPACE_DRAGON_JOURNEY_SMOKE_OK`. |
| Matched cameras | PASS | 84 captures. All 56 pairs decoded in the comparison viewer. Both toggles and both routes checked. |
| Screenshot diagnostic | PASS | 23 tests with `PYTHONUTF8=1`. The visibility tool also reproduced the six measurements below and rejected a cross-route pair. |
| Combined Story `1340023a` | PASS | 100/100 EditMode tests, all three FrontDoor rehearsals and seven additional Town scene views. |
| WebGL, other devices, human approval | NOT TESTED | Separate from Windows results. |

## Inside Space Dragon Story

The combined Story build at `1340023a604eda334f4ea7315a1069206b16f0a9` has GUID `6c8f8c1840c040f2ab2867f1626dd933`. All three cold starts recorded that GUID and their own PASS under `phase-0-review/Logs/20261228-141757-531-24824/FrontDoor`. Those checks reach the campaign map. A separate in-process scene check used the same Story executable with `-offlineFilm town-drive -filmOutput <scratch> -townStreetReview <stills>` at 1366 × 768. The scene selector bypassed the campaign slot and the review camera took precedence over recording. No graphics overrides were set.

The Story log in `lenovo-gravity/story-street/player.log` confirmed ground, façades and road lighting enabled on v1 with 14 residential pane cells. All seven fixed cameras completed. The yellow line in Story measured the same 135.34 levels of contrast as standalone. Across the top 735 rows of each frame, outside build labels, fewer than 0.002% of pixels differed by more than ten levels in any RGB channel. This verifies the packaged scene. Playing the entire campaign through to that drive by hand remains untested.

## Readability in the cabin

Watch the [original drive and garden center](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T14-09-55-716Z-DAYSTAR-Unity-Windows-7f781ed92531-town-drive-60fps/DAYSTAR-Unity-Windows-7f781ed92531-town-drive-60fps.mp4) or the [mapped afternoon and return home](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T14-15-39-681Z-DAYSTAR-Unity-Windows-7f781ed92531-town-afternoon-60fps/DAYSTAR-Unity-Windows-7f781ed92531-town-afternoon-60fps.mp4). The same DAYSTAR player recorded both with the graphics defaults. The 960 × 540 offline captures contain 10,646 and 9,919 frames respectively at 60 fps with game audio. Use the live timings below to judge performance.

For each route, run `-screen-fullscreen 0 -screen-width 1366 -screen-height 768 -townStreetReview <empty-folder> -townFacadeReview`. Add `-townPrologue` only on the mapped route. Compare three configurations of the same executable.

1. Leave all three graphics variables unset for today's game.
2. Set only `SD_TOWN_ROAD_LIGHTING=0` to isolate the change against the SKYLIGHT look.
3. Also set `SD_TOWN_GROUND=0` and `SD_TOWN_FACADES=0` to compare with the older plain version.

The logs confirmed the actual settings, 14 residential pane cells, three mapped stuccos, scanned asphalt and grass, and 317 mapped trim cells with 209,930 triangles across the route. The casement sheet reported 699,899 bytes with ten mip levels. No new textures or probes were added for contacts.

The table gives the median image brightness difference from nearby asphalt in 8-bit luma levels. Paint should be lighter and shadows darker. A negative shadow value means that patch was brighter than the road. These are local screen measurements. They depend on the fixed cameras and do not establish physical illumination.

| View and feature | SKYLIGHT look | New default |
| --- | ---: | ---: |
| Original 03, yellow center line | 33.76 | 135.34 |
| Mapped 03, white dash | 98.63 | 143.82 |
| Mapped 03, signal arm shadow | 12.56 | 22.17 |
| Mapped 03, pole shadow | 14.63 | 24.56 |
| Mapped 08, double yellow | 130.80 | 150.76 |
| Mapped 08, road under the rear axle | −0.66 | 23.21 |

Reproduce with [town_visibility.py](../../tools/screenshot_judge/town_visibility.py). Inspect the sampling locations again if the route, traffic, camera or output size changes.

```sh
python tools/screenshot_judge/town_visibility.py mapped mapped-control mapped-preview
python tools/screenshot_judge/town_visibility.py original original-control original-preview
```

Two independent blind AI reviewers compared 27 cabin pairs twice, reversing A and B and shuffling the order. They consistently preferred the new look together in 18 views, tied in five and preferred the old look together in two. They split on two. Both favored the updated signal, lane and close-following views. Both preferred the old pavement in mapped 06 and original 09. A wet blue gutter can read as a separate strip against the darker road. The signal poles at Hypoluxo also appear close to the traveled surface in both versions.

The current screenshot judge recorded no losses against the prior plain game in 28 views. Against the SKYLIGHT look, it flagged mapped 06 for reduced road texture, with its shadow estimate essentially unchanged. The earlier scoring method raised mapped 03 shadow contact from 6.36 to 15.62 on this pair but ranked mapped 08–10 and original 06 lower. Estimates from different masks and builds are not interchangeable. The owner selected the default. Keep the comparison settings and review the curb transition in the next residential pass. Human visual review and release approval remain open.

## Real-time frame intervals

AMD Radeon (TM) Graphics, Direct3D 11, Ultra, 1366 × 768. Use `-phase0Probe -phase0Journey` with a fresh `SD_PHASE0_OUTPUT`. Both mapped runs used `-townPrologue`, the same traffic and props, no recording or fixed step and no concurrent Editor. Both completed groceries, soil, both pickups and the return home. The first driving segment started 22.32 seconds after READY. The paired runs were sequential, with the control first. One pair cannot establish a general speedup.

| Interval from `intervals.csv` | Frames / seconds | Median / p95 / p99 ms | Slowest 1% mean / worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: |
| Mapped SKYLIGHT look, opening | 9,892 / 60.001 | 6.05 / 7.97 / 8.76 | 9.54 / 22.46 | 0 |
| Mapped default, opening | 10,295 / 60.002 | 5.84 / 7.62 / 8.41 | 8.93 / 19.40 | 0 |
| Mapped SKYLIGHT look, driving | 10,809 / 60.006 | 5.47 / 7.66 / 8.54 | 9.14 / 11.80 | 0 |
| Mapped default, driving | 10,945 / 60.004 | 5.43 / 7.35 / 8.19 | 8.65 / 12.51 | 0 |
| Mapped SKYLIGHT look, complete intervals | 68,846 / 329.205 | 4.49 / 6.90 / 7.98 | 8.57 / 22.46 | 0 |
| Mapped default, complete intervals | 68,989 / 329.207 | 4.51 / 6.75 / 7.77 | 8.34 / 19.40 | 0 |
| Original default, driving | 6,731 / 60.004 | 8.86 / 10.80 / 12.25 | 13.06 / 22.01 | 0 |
| Original default, complete intervals | 38,376 / 294.057 | 7.79 / 11.49 / 12.58 | 13.68 / 85.52 | 1 |

The [drive target](../engineering/GRAPHICS_AND_PERFORMANCE.md) is p95 below 33 ms, no frames over 33 ms and slowest 1% mean below 25 ms over the first uninterrupted driving minute. Both defaults passed. The shared original `new1` run resumed from a focus pause at 122 s, after that minute. The 85.52 ms interval was during the store transition. TD-07's alternate prop run also had a transition hitch (86.96 ms). Both used the new lighting, so they cannot establish its effect on that transition.

Mapped load times were 4.675 and 4.667 s. Process CPU totals were 794.22 and 795.17 s. Median settled cabin draws and triangles were 306 / 444,988 then 301 / 443,708 mapped, and 3,271 / 2,298,510 then 3,273 / 2,298,520 original. These snapshots include changing visibility. GPU times, render scale, cap, total texture and lightmap memory and peak memory were unmeasured.

Local comparison evidence lives in `artifacts/sd171/daystar-7f781ed9` in the graphics worktree. The shared original timings and test records live under `artifacts/lenovo-dec28`, `artifacts/unity-town-drive` and `artifacts/unity-town-drive-scene` in the Lenovo build worktree.
