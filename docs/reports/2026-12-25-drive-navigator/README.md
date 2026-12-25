# Town Drive · Street, signal and stop

December 25, 2026 · TownDrive-7 remains open. Compare the commit adding this receipt on `build/keep-building` with rollback point `f3a3f693db665a1dd2c4d1cf503d8e9df0c52e41`.

At 320 × 180, Pause covered part of the directions and the stop prompt covered the street. The guide could say “Right now” while waiting for pedal release. After its cutoff, the display could still point to the store.

The compact navigator reserves space for Pause and gives the street a separate row. A short window with a save notice places the action and hint side by side. At 320 × 180 this raised the clear gap between panels from 14 pixels in the first draft to 34. Stop and traffic prompts follow the guide. When backing up near a queue, the heading shows the motion and the lower panel warns about traffic. Steering, braking, checkpoints and saves are unchanged.

## Evidence without Unity

- A temporary .NET recorder exercised the display methods with substitute controls and scripted states at nine sizes from 320 × 180 through 1280 × 720. Each size covered road, home, store approach, parking, stop, traffic, door, return and reboarding with and without a save warning. Across 162 matched draws per version, navigator overlaps with Pause fell from 36 to zero and overlaps with actions from 28 to zero.
- Of 108 road draws, clear street rows increased from 80 to 108 and clear destination rows from 62 to 108. All 54 road warnings stayed clear. The three off-road modes still omit the navigator. Liberation Sans and DejaVu Sans estimates checked the compact wording. Actual Unity fonts and road visibility still need a player.
- A separate probe used the real route and session with simulated controls. At the first stop the heading showed “Stop sign”. The guide stopped claiming the store beyond its cutoff. Green, amber and red signal labels followed the clock. After 15 brake ticks at route metre 760 with guidance off, a stopped vehicle 7.5 m ahead and guidance restored, all five sampled frames at each of three sizes kept “Reversing” and a traffic notice. The first draft had shown “Hold W” during that maneuver.
- `dotnet test tools/unity/town-journey-tests -c Release` passed 98 cases including [layout checks](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyTests.cs) and [guide transitions](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyGuideTests.cs). `node --test tests/phase0-*.test.mjs` passed 51. Town Drive parity passed 14 groups and 161,426 assertions. Extracted display methods compiled against UnityEngine 2021.3 reference modules with host substitutes and no warnings or errors.

## Next native check

Start integration at the desk and complete both First Contact reloads. In a Windows player containing this change follow [TownDrive-7](../../../TEST_ENVIRONMENTS.md#2--town-drive) on disposable progress. Verify legibility in motion, the first stop, guidance while reversing, parking beside a save warning and the cabin camera. Native input, rendering, saves and performance remain unverified.
