# UMBRA · Oscar’s boost and braking handoff

December 28, 2026 · Dogfight DF-04 and DF-11 · [Starting revision](https://github.com/paulmalmquist/space_dragon/commit/21e10ea07c1d99dd500fc6e6addb392242a5f157)

**IMPLEMENTED** — Oscar's rear plume, core and rings fade as the four forward braking jets build. Boost clears the forward jets while the brake plates fold at their own rate. The change runs through the existing spacecraft presentation in normal Dogfight. At tank exhaustion, Oscar uses only the remaining boost time, resumes cruise for the rest of the step and drops the live boost cue. Recharge counts only the time after its delay.

The shared WebGL source check had six errors from desktop launch switches. The separate fix gives WebGL the existing feature defaults and preserves the desktop flags for matched comparisons.

**VERIFIED** — Six regression cases failed on the starting revision and passed with the fix. All 412 managed Dogfight tests passed, including the 30, 60 and 240 Hz exhaustion cases. Dogfight, Playground and Journey compiled against reference assemblies with zero warnings or errors. The cross-assembly WebGL source check and all its deliberately broken variants passed. These checks ran on Linux with .NET 8.0.419.

| Managed simulation, 100 ms after input changes | Before | UMBRA |
| --- | ---: | ---: |
| Boost to brake, rear boost strength | 0.705 | 0.091 |
| Boost to brake, forward jet strength | 0.699 | 0.699 |
| Boost to brake, main thrust visual | 0.881 | 0.218 |
| Brake to boost, residual forward jet strength | 0.607 | 0.091 |

**REVIEWED** — The [prior METEOR/STARDUST Windows comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-meteor-to-stardust/side-by-side.mp4) shows the rear boost core clearly from the chase view. The numbers above measure the new exhaust controls, with no new footage or assets.

**NOT TESTED** — Unity Editor, a new player or frame timing. In the next matched Windows capture, run full boost, hold B, return to boost and drain the tank. Check both wings, sound and camera cues at exhaustion, and both reduced-motion settings. The new Oscar EditMode fixture also checks both renderers' shader tint during the handoff. Roll back by reverting the UMBRA gameplay commit. The WebGL flag fix can stay on its own.

**Tracking updates** — Leave DF-04 open for the Windows capture and include UMBRA in DF-11’s next native test count. The existing test-environment index stops at the unmapped houses package on the starting revision. The stale Arena menu assertion is already corrected on [PR #43](https://github.com/paulmalmquist/space_dragon/pull/43).
