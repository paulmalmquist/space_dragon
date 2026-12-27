# First Contact · Keep the walker in view

December 25, 2026 · FirstContact-8 remains open. The tested sources and regression tests are in the commit adding this receipt on `build/keep-building`. The comparison revision is `9043e2af728beda2ff7350a17412e082a140b60a`.

## Reproduction

At 320 × 180 the old Walk panel began at y = 38 and covered the marker at y = 90. In Overview, fitting the floor to the entire window ignored the controls. Holding W when opening Walk and clicking the stairs twice produced a second problem. After 90 simulated frames, the label read Upstairs while the last view still showed the ground floor.

The camera now centers the cutaway above the panel. At 320 × 180 the marker's feet project to y = 43 and the shorter panel begins at y = 86. Follow keeps its scale. Overview fits the rotated footprint and its margin into the clear area. Pointer choices update the view while held motion waits for release. The porch guide distinguishes returning to Pause from continuing to the Core. Neither exit advances the mission.

## Cloud checks

- Projected 7,144 corners of the two floors' part bounds at 72 headings, 11 pitches from 43° to 82° and 19 window sizes. In the same 30,096 simulated Overview cases, 23,325 previously crossed the panel and zero crossed after the change. Minimum clearance was 3.32 pixels. These projections model static geometry.
- A temporary C# harness used the Walk methods, actual floor data and mission state with simulated input, window events, button rectangles and a camera recorder. All 123 assertions passed. Direct and paused entry, stairs, follow and overview, 90 held frames, both orders of focus and resume, a neutral background frame, re-press and return through the porch were exercised. A neutral frame while inactive initially let held W move the marker. The final version waited for a fresh press.
- Both test fonts fit all 16 room headings, four compact guides and nine button labels at 320 × 180. Font measurements do not establish Unity glyph rendering.
- All 75 First Contact managed tests and 51 Phase 0 tests passed. The Windows and WebGL compiles against reference modules and stand-in input each had zero warnings or errors. Reproduce with `dotnet test tools/unity/contact-statetest`, `node --test tests/phase0-*.test.mjs` and `dotnet build tools/unity/contact-compile` with default settings and again with `-p:DefineConstants=UNITY_WEBGL`. The projections, input harness and font checks were separate scratch experiments.

## Next native check

Start with the integration desk, map reload and installation reload. In a Windows player containing this change, follow [FirstContact-8](../../../TEST_ENVIRONMENTS.md). Check the marker, floor edges and camera restoration after rotating, changing floors, switching windows and exiting. Keep native input, rendering, saves and performance open until verified in Unity.
