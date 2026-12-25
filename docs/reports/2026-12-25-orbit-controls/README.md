# Launch and Orbit · Steering after the cut

December 25, 2026 · [LaunchLab-3 and OrbitLab-3](../../../TEST_ENVIRONMENTS.md#7--launch-lab) remain open for the shared Windows player. The tested sources and four new [regressions](../../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/LaunchLab/LaunchSessionTests.cs) are in the commit adding this receipt on `build/keep-building`. The comparison used parent `255c26aaa869dae9a993578a913f516224841988`.

## Player impact

Hold A and D across the cut into flight. Release only A. The old game saw the combined zero as a full release, then applied the still-held D. In a one-second simulation this added 52° of yaw. A stick sample of +0.10 could both unlock steering and add 5.2° in one second.

The input reader now checks each direction before mixing keyboard and stick. Samples inside the existing release tolerance produce zero steering. Straight flight continues while old controls are held. The prompt switches to free flight once steering, boost and skip have all been released. The first button changes from Skip to a disabled Wait during handoff and Replay in flight. Paused flight no longer offers a skip that does nothing.

The active controls now sit in a strip above the flight path. At 640 × 360, the panel bounds fell from 435 × 324 to 360 × 80, or 61.2% to 12.5% of the viewport with stats hidden. Optional measurements sit at the bottom. The dragon, camera, flight rates, rig, sound and progress data are unchanged.

## Engine-free results

| Exercise | Result |
| --- | --- |
| Simulated input before and after | 112/232 passed on the parent, 232/232 on the change |
| Intentional turns and boosts | 52/52 matched original output |
| Layout with measurements on and off | 220/220 kept the camera target and projected root clear |
| Managed tests | 517 passed across Launch (12), First Contact (68), traversal (64), Town (92) and Dogfight (281) |
| Node tests | 486 passed, including 50 Phase 0 checks |

Run `dotnet test tools/unity/launch-statetest -c Release`, `node --test tests/phase0-*.test.mjs` and `npm run test:unit` at the tested revision. The [checklist generator](../../../tools/environments/README.md) assigns the new panel to both scenes. All 194 native, asset and campaign checks remain open.

Separate scratch trials used the C# input reader, session, release gate and turn calculations with simulated devices. Each of normal launch, skip, replay and resume had 58 cases. The layout trial used 11 states and 10 viewport sizes with two local font substitutes. At 320 × 180 the camera target clears the panel by just four pixels. A separate harness ran the strip drawing methods against stand-in GUI calls at six sizes and exercised Skip, Wait, Replay, Pause, Menu and the stats toggle. These tests establish no rendered frames or real input timings.

## Next native check

Use a Windows player built with these sources. Try the launch, video fallback and replay at 640 × 360 and 800 × 600 with reduced motion. Check the full silhouette, labels, paused menu and buttons with measurements on and off. Hold opposite keys through the cut and through resume, let go of one, then try a key against the stick. Verify a fresh turn and boost only after full release. Keep the capture and raw logs private.

No Unity Editor, actual gamepad, Windows player, recording or human play was used here. The integration build remains separate.
