# Luke’s Playground on the Lenovo

**VERIFIED** · December 27 local evening · [SKYLIGHT 39d53006](https://github.com/paulmalmquist/space_dragon/commit/39d530063f35f7acb014231427dee1f47905a9da) · [Watch the minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-39d530063f35/playground.mp4) with game sound.

The 92 Unity EditMode tests passed (`playground-editmode-20261228-031336-315-24556.xml`). The Windows build passed. Both live routes and the 1,800-frame edit passed the automatic checks. The raised step is beside the trampoline at 0:07–0:11. Luke crosses it in both directions without an obvious jump or sustained foot gap in the sampled frames. Watch the two swings at 0:14–0:18. The measured rope-to-grip separation was 0 m. The dark shoreline and a passing tree make the landing harder to see.

| First live minute | Frames | p95 | Worst | Over 33 ms |
| --- | ---: | ---: | ---: | ---: |
| Smoothing on | 17,654 | 4.58 ms | 12.50 ms | 0 |
| Both switches off | 18,331 | 4.40 ms | 12.70 ms | 0 |

Unity 6000.6.7f1, Windows x64, Radeon integrated graphics, D3D11 Ultra at 1280 × 720. Run `tools/unity/run-playground.ps1` with setup, test and windows. Use `-phase0Probe -phase0Luke -playgroundMotion on`, then off, then on with `-phase0Film`. Each uses a fresh output directory. The clip runs at a fixed 30 fps. A previous hidden-window attempt gave identical images and skipped rendering. Those measurements are excluded. No physical gamepad or human playtest.
