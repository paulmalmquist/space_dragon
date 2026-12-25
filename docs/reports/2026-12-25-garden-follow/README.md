# Town Drive · Follow the path to aisle 55

December 25, 2026 · TownDrive-5 remains open. Compare `01b0b400b6e366ba10f8af1a5c60e4d41527e515` with the commit adding this receipt on `build/keep-building`.

On the way to the shelf, holding W while pressing Space canceled automatic walking in the same update. The walk back worked. The session confused accepting a follow command with collecting a piece. It now releases held input on both Start and Stop. The core garden action still reports only the pickup, and only that action records the practice find. The active hint shows how to stop or take over even on a repeat visit.

## Reproduction and results

- The two new [journey cases](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyTests.cs) failed on the parent at the automatic-walking assertion. Both passed after the change, with and without Space in the held controls. A fresh directional press took over. Following stopped at the shelf without writing a find. An explicit pickup wrote once.
- A separate temporary .NET harness ran the session, real route data, extracted input-release methods and simulated controls. Across two visits, forward distance during the first 120 ticks after release went from 0 to 4.08 m. On return it stayed at 3.25 m. Pausing stopped reboarding. Both trips restored the road position, clock and visited checkpoints. The in-memory marker had one write and flush overall.
- `dotnet test tools/unity/town-journey-tests -c Release` passed 94 tests, up from 92. `node --test tests/phase0-*.test.mjs` passed 51. `dotnet run --project tools/unity/town-drive-parity -c Release` passed 14 groups with 161,426 assertions.

## Next native check

Start integration with First Contact at the desk and both reloads. In a Windows build containing the fix, follow [TownDrive-5](../../../TEST_ENVIRONMENTS.md#2--town-drive). Check W with Space, F and a pointer during both walks. Verify the visible hint, single find, van entry and the return to Jog Road. The simulated checks did not run Unity, read real saves or measure frame times.
