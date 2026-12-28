# Prompt 18 on the Lenovo

[Watch Luke cross the kerb at 0:07 and swing at 0:14](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4) · [Compare the original and new street props at 0:05](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/street-comparison.mp4) · [Open the full Windows receipt and pictures](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-meteor/README.md)

**IMPLEMENTED** on December 28. The seven requested source commits were recovered with their related fixes on `lenovo/prompt-11-code` and integrated into `build/together` through [414dbc7e](https://github.com/paulmalmquist/space_dragon/commit/414dbc7e41558d89fe2405c7238776815f336699). The Launch dissolve and closer, brighter orbit now default on. Use `SD_LAUNCH_FIXES=0` to roll both back. The recovered look, models and motion options remain off. Existing shared route and street graphics settings are preserved.

## Windows results

**VERIFIED** in the shared players. METEOR is the task name. The recordings retain the build stamps visible when they were made. Each timing pair uses the same executable, route and camera, with live Unity intervals collected separately from filming. These are the first minutes of motion for Playground and uninterrupted driving for Town.

| Build and option | p95 | Worst | Frames over 33 ms |
| --- | ---: | ---: | ---: |
| SKYLIGHT `39d53006` Playground, smoothing on | 4.58 ms | 12.50 ms | 0 |
| Same player, both switches off | 4.40 ms | 12.70 ms | 0 |
| DAYSTAR `7f781ed9` Town v001, original street props | 10.64 ms | 22.34 ms | 0 |
| Same player, four replacements | 10.80 ms | 22.01 ms | 0 |

With the new props, p95 was 0.157 ms higher in this pair, below the 0.3 ms warning threshold. The full journeys both passed, but the garden transition still hit 86.96 ms with the originals and 85.52 ms with the replacements. A focus resume in the second trip happened at 122.31 seconds, after the driving minute ended at 75.31 seconds. The [comparison film](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/street-comparison.mp4) uses two matched STARDUST `29429360` takes. Originals are on the left. DAYSTAR provided the fresh measurements and close-ups.

**REVIEWED** Luke crossing the raised edge both ways, then swinging from oak to palm. No obvious pop or sustained gap underfoot. The measured rope-to-grip gap was zero. The tree briefly obscures the landing. Kept `StepStiffness` at 22. The existing SKYLIGHT build, 92 passing checks and one-minute film were reused to avoid a duplicate build.

All four street models imported in the shared DAYSTAR development build. The [3, 10 and 30 metre pictures](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-meteor/road-views.jpg) show the mailbox, bin, light and garden fence facing the road. The wheels are visible on the verge. No apparent floating bases or sudden silhouette jumps in the [detail pairs](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-meteor/lod-views.jpg). Distant fence shimmer remains difficult to judge from stills. The white fence retains its original design.

**VERIFIED** in Unity 6000.6.7f1 with 900/900 integrated EditMode tests at `5e181161`, including 102 Traversal and 19 Launch cases. The DAYSTAR merge passed 191 Town EditMode and 16 scene checks. A later test-only import guard allowed all engine-free suites to pass at `414dbc7e`. Foundation, Python, reference inventory and retained browser checks passed with three Python skips. The [full receipt](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-27-meteor/README.md) includes commands, intervals, source commits and limitations.

**NOT TESTED** by a human or with a physical gamepad. No new orbit movie, GPU timing or release approval in this pass.

## Tracking updates

PG-03 and TD-07 have Windows evidence. LO-03 and LO-04 leave the default-setting gap. FC-03 and TD-06 still require matched reviews. The garden transition remains a separate profiling target. Shared status, roadmap, ledger and story files are unchanged.
