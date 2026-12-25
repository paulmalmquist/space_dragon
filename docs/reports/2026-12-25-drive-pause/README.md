# Town Drive · One Resume target

December 25, 2026 · TownDrive-6 remains open. Compare `c981a39b5374c7409e13e08168fdf165bf52aa40` with the commit adding this receipt on `build/keep-building`.

At 320 × 180, the old Resume rectangle overlapped 2,726 square pixels of the Route guide button. A simulated click at the guide's center selected Resume first. The fixed panel also placed Steady camera below the window in all three modes.

The paused view now owns its input area. Each menu has one Resume target. The save notice and controls have separate rows. The road shortcut guide describes F for the current situation. New drive opens a separate confirmation with Cancel. Confirm restart occupies a different spot, so a repeated click cannot start over.

## Evidence without Unity

- A temporary .NET harness compiled the menu methods and their layout with substitute controls and first-hit rectangle tests. The parent reproduced the collision at 320 × 180 and 320 × 200. On the candidate, 104,104 layouts across eight menu states, widths 320–410 and heights 180–322 had no clipped or intersecting control and label regions.
- At 130 selected sizes, 7,410 simulated center clicks passed, including 1,040 guide or assist changes while still paused. Another 1,560 clicks at the former New drive position did not restart. Cancel and Resume cleared the request. Explicit confirmation invoked a substitute restart once. No player saves were accessed.
- Two font estimates fit the three headings, storage warnings and keyboard instructions at the minimum size. Extracted menu and journey display methods compiled against UnityEngine 2021.3 reference modules with host substitutes, without errors or warnings.
- `dotnet test tools/unity/town-journey-tests -c Release` passed 95 cases, including the [layout regression](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyTests.cs). `node --test tests/phase0-*.test.mjs` passed 51. `dotnet run --project tools/unity/town-drive-parity -c Release` passed 14 groups and 161,426 assertions.

## Next native check

Start integration with the desk and both First Contact reloads. In a Windows player containing this change use disposable progress and follow [TownDrive-6](../../../TEST_ENVIRONMENTS.md#2--town-drive). Check text legibility, button edges, camera, guide and resume. Actual pointer input, rendering and performance remain untested. While driving, the unpaused navigator and prompts remain a separate layout issue at short heights.
