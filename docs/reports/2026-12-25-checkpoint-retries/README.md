# Interrupted saves · Space Blocks and the drive back

December 25, 2026 · SD-148 · Compare the commit adding this report on `build/keep-building` with rollback point `8e695822e9d7403cad975fe8a5419410b0802f44`. [FirstContact-10](../../../TEST_ENVIRONMENTS.md#1--first-contact) and [TownDrive-8](../../../TEST_ENVIRONMENTS.md#2--town-drive) remain open.

A fitted block could disappear when saving failed on focus loss and storage recovered before suspension. The game was already paused and skipped the second chance to save. On leaving the garden, a dropped write could bring back the guide on reload. An interrupted pickup could also stay in memory for the entire trip.

First Contact now retries the failed snapshot on a distinct second inactivity event. Town Drive retries pending saves on manual pause, focus loss, suspension and normal quit. It also retries a pending pickup on the next road checkpoint, including the return to the van. A visible marker left by a failed flush must finish flushing before the game says it is saved. A retry checks for changes to both road slots. No new keys, formats, rewards or campaign links.

## What the simulated reloads showed

Temporary .NET probes exercised the production callbacks with in-memory preferences, substitute presentation and the repository JSON shims. The First Contact probe kept flushed data separate from visible values and reloaded the flushed copy before a normal quit. The road probe drove from leg 2 through the shelf and reboarding with 1,759 additional collision proxies.

| Scenario | Parent | Candidate |
| --- | --- | --- |
| Failed read, write, dropped write or flush while fitting a block, both callback orders, running or already paused | 0 of 16 retained the fit | 16 of 16 retained the fit, hint and single pod reward |
| Healthy, replaced or protected First Contact slots | 40 of 40 passed | 40 of 40 passed |
| Dropped road save followed by pause, focus loss, suspension or quit | 0 of 4 restored the correct guide state | 4 of 4 restored leg 2 with guide off and one piece |
| Dropped pickup on five return trips, four also losing a road write | 0 of 5 retained the piece | 5 of 5 retained it with one accepted marker write each |

Five clean drive starts made no writes. Five successful return controls needed no extra save. A dropped road write without a later checkpoint or lifecycle event still left the old guide on reload. No retry can recover after a process is lost without another opportunity to save.

A new test caught the first candidate replacing a changed backup. Both changed-slot tests now preserve the original bytes. The tests cover visible changes in the same preference store. They cannot establish cross-process locking, power-loss behavior or physical disk persistence.

## Repeatable checks

- `dotnet test tools/unity/contact-statetest -c Release` passed 80 tests, including [interrupted snapshots](../../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/FirstContactProgressTests.cs).
- `dotnet test tools/unity/town-journey-tests -c Release` passed 112 tests, including [backup protection](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyTests.cs) and [pickup retries](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveGardenTests.cs).
- Town Drive parity passed 14 groups and 161,426 assertions. `node --test tests/phase0-*.test.mjs` passed 51 tests. First Contact Windows and WebGL reference compiles and an extracted Town Drive lifecycle compile with stand-ins produced no warnings or errors.

## Next native check

Start with the desk and both First Contact reloads on integration. In a player containing this change, repeat the interrupted sequences using disposable test storage. Check the save notice and cold reload after each. Native Unity callbacks, PlayerPrefs, controls and frame times remain unverified.
