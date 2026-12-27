# Town Drive · Getting out of the van

December 25, 2026 · [TownDrive-9](../../../TEST_ENVIRONMENTS.md#2--town-drive) remains open. Compare the commit adding this receipt on `build/keep-building` with rollback point `4d71bafb2e293ec7a3fae18528e0670c63b40fd5`.

Holding W from the start of parking kept the character still. Pressing it in the final second moved the character 2.04 m during the first second on foot. An earlier neutral frame had already unlocked movement. At lower display rates a frame can finish parking and advance several walking steps before the next input sample.

The game checks for held movement before advancing the clock. If the keys are still down at the door, the player stays beside the van and gets a release hint. A neutral final parking frame lets a new press move immediately. Keyboard, development input and the real-time rehearsal share this check. Pressing Q and E together now cancels the look direction on the lot and on foot as it does on the road.

## Checks outside Unity

Temporary .NET probes ran the production update and interaction methods with the route, simulation and in-memory preferences. Key states, display timing and presentation objects were simulated.

- At 60, 30 and 20 updates per second the parent passed 168 of 249 assertions. All 249 passed on the candidate. The failures were 48 late key holds, 24 partial releases and nine frames spanning both parking and walking. The latter moved up to 6.8 cm before the next update. No such frame moved on the candidate. Fresh movement, following, manual takeover, pickup, reboarding and driving after release still worked.
- A second probe including 10 updates per second passed 84 of 84 assertions, up from 60. It included Space, F, opposite arrows, pause, escape and look direction. The two look keys together previously turned the camera 50 degrees left during half a second on foot. The revised camera stayed centered. A label recorder checked the release, walk, follow and pickup messages at four sizes from 320 × 180 through 1280 × 720.
- Six real-time rehearsals per version finished at leg 2 with the guide off and exactly one pickup write. The three update rates each ran uninterrupted and with pauses during turn-in, the garden walk, return and reboarding. The trip endpoints and simulated durations matched the parent at each rate. The development input test also blocked a held throttle after focus returned.
- `dotnet test tools/unity/town-journey-tests -c Release` passed 118 tests, including the [parking cases](../../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyTests.cs). `node --test tests/phase0-*.test.mjs` passed 51. Town Drive parity passed 14 groups and 161,426 assertions. The extracted HUD methods compiled against UnityEngine 2021.3 reference modules with host substitutes and no warnings or errors.

## Next native check

Start integration at the desk with both First Contact reloads. In a Windows player containing this change, repeat TownDrive-9 on disposable progress with the keyboard and pointer. Check the actual camera, release hint and walking response under varying frame times. Unity rendering, physical input and native performance remain unverified.
