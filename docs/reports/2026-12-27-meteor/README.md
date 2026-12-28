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
