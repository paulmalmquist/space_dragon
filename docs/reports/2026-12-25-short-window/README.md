# First Contact in short windows

December 25 · FirstContact-7 · Native check open

Reproduce on `2b198d0e4d2e8c3caf4fee2037b1dac8c83f1a8a`. The candidate is the commit adding this receipt on `build/keep-building`.

At 320 × 180 the mission panel covered Walk at y = 52–83. In Space Blocks the action row started at y = 182, below the window. A click on the title could start the house walk. The puzzle buttons could not be reached by pointer.

Walk now sits at y = 16–47 beside the session controls when it cannot fit on a separate row. The lower panel starts at or below y = 52. Small menus can scroll. The mission action stays visible with measurements on. The puzzle keeps its two rows and 26 × 26 minimum tile targets. Help or Lift together and Put away now occupy y = 142–176. Below 259 pixels high the control guide moves to Pause. No change to puzzle rules, saves or story.

## Checks without Unity

- Rechecked the [scanner revision](../2026-12-25-pod-controls/README.md) from a clean checkout after a workspace interruption. All 71 managed and 51 Phase 0 tests passed. Both reference compiles passed.
- The candidate passed 73 managed and 51 Phase 0 tests. The two new layout tests cover Walk, the mission action, session controls and both puzzle rows. Windows and WebGL reference compiles each covered 33 sources with zero warnings or errors, using UnityEngine 2021.3 reference modules and stand-in input.
- A temporary C# sweep checked 1,569,168 panel cases at every integer size from 320 × 180 through 960 × 485, with measurements on and off. It found 105,779 previous Walk overlaps and none after the change. Of 14,416 board cases across 16 widths and heights 180–1080, 576 clipped actions before and none after. Board geometry stayed identical at heights of 259 and above.
- A temporary GUI substitute checked visible rectangles and synthetic center clicks against the actual puzzle panel and state. The previous panel passed 82 of 88 checks, the candidate 88 of 88. Sizes were 320 × 180, 200, 240, 258 and 259 high, then 390 × 844, 640 × 360 and 1280 × 720.
- Liberation Sans and DejaVu Sans measurements fit 19 mission titles, 12 details and three compact hints at 240 pixels wide. The opening and return headings used at most two lines at 224 pixels. These are font estimates.

Run `dotnet test tools/unity/contact-statetest`, `node --test tests/phase0-*.test.mjs` and `dotnet build tools/unity/contact-compile` from the repository root. Repeat the build with `-p:DefineConstants=UNITY_WEBGL`. The wider sweeps and simulated clicks were separate scratch checks.

## Next native check

Start on integration at the desk and verify both reloads. On a player built with this change, follow [FirstContact-7](../../../TEST_ENVIRONMENTS.md) with measurements on and off through the opening, installation, puzzle and Archive. Confirm actual glyphs, button edges, scrolling, controller focus and the return walk. No Unity frames, native input or save files were tested here.
