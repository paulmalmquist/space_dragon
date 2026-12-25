# Click to look in narrow windows · 25 December 2026

**Scope** · [LukePlayground-4, LukeArena-4 and RelayRun-4](../../../TEST_ENVIRONMENTS.md#native-routes). The tested sources are in the commit adding this receipt on `build/keep-building`. Compare with [e716e2e](https://github.com/paulmalmquist/space_dragon/tree/e716e2e0df3e2e45b228dfb695c7692bb7d9e4d7), the rollback point.

In a 390 × 844 window, the previous Arena input test required a click beyond x = 445.4. Playground and Relay required x > 422.0. Neither threshold was reachable. The fixed Arena prompt extended 180.1 pixels past both sides.

The [shared layout](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Core/PracticeHudLayout.cs) scales the panel and gives a wrapped prompt space to grow upward. The presenter measures the current text with the active GUI style. Left clicks use both coordinates and ignore the panel and prompt. Capture stays off while paused. Help folds away during reset confirmation. This changes no simulation, camera motion, save format, binding or touch support.

## Matched checks

A .NET 8 probe compared the prior expressions with the new C# struct for the two layouts at 1280 × 720, 960 × 720, 720 × 720, 405 × 720, 540 × 720, 320 × 568, 390 × 844, 360 × 800, 640 × 360 and 1280 × 360. Playground and Relay use one layout. The test repeated each size in play and pause, with and without a save notice. The revised prompt used 108 logical units of height as a wrap stress case.

| During play, without a notice | Prior failures out of 20 | Revised failures out of 20 |
| --- | ---: | ---: |
| Prompt crosses window edge | 9 | 0 |
| Panel crosses window edge | 4 | 0 |
| Center click cannot capture | 12 | 0 |
| No point can capture | 4 | 0 |

Across all 80 revised combinations the probe checked 34,413,760 pixel centers. No click inside a panel or prompt captured the mouse. All 40 playing cases allowed the center click. All 40 paused cases rejected capture. At 390 × 844 the prompt now has a 15.6 px margin on each side. The 1920 × 1080 short prompt retains the prior size and placement.

A separate local browser diagram used the same measured bounds with representative game strings and substitute fonts. It reproduced the cut-off Arena and Relay cues. The revised panels and cues fit in 120 samples including reset confirmations. These diagrams only check approximate spacing.

## Regression and next step

- [Twelve repeatable layout cases](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Tests/EditMode/PracticeHudLayoutTests.cs) run with `dotnet test tools/unity/traversal-parity/editmode -c Release`. All 64 traversal tests passed. First Contact 66, Town Drive 92, Dogfight 281 and Launch 8 also passed. Total 511, zero skipped. Traversal and Town parity passed 35,996 and 161,426 assertions.
- The reference build compiled all 32 inputs with zero errors or warnings against the project’s Unity 2021 references and shims, excluding Windows-only review code. Both new metadata files passed the sidecar check. All 480 Node unit tests passed.
- The checklist now includes a resize and input check for each affected scene. All three stay open for Windows. Check native font wrapping, the longest live cue, cursor lock, the Relay boarding button and pause confirmations in the same build. The first native prerequisite remains First Contact through two reloads on integration. No Unity Editor, player, hardware timing, VR or release verification occurred here.
