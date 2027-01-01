# WAYPOINT · Racer deck framing · December 29, 2026

**IMPLEMENTED** on `build/together` from `2649e060`. The [SLINGSHOT preview](../2026-12-28-slingshot/README.md#windows-review) recorded a racer run where the cable came into view before the landing surface. The member HUD also stopped drawing the gold latch marker as soon as the tether engaged. The suited boarding route now shares its aim between the flyer and the deck as the line tightens. The existing marker keeps pointing to the latch through the pull, including when it is off-screen. The HUD shows recall during the pull and offers work as the flyer docks.

The lean toward the deck uses the current latch used by the tether. It leaves the camera seat and lens alone, limits the target bias around the suit to 20°, and settles back into the close deck view at docking. Reduced Motion keeps the existing follow aim. `-boardingSingleFocus` restores the single-subject camera on Windows for comparison. Reverting this change also restores the previous HUD. Use the existing `-largeCraft` development route for a racer run. There are no new assets or licenses.

**VERIFIED outside Unity** on Linux with .NET 8.0.419. The matched camera test runs 24 jinking approaches per timing schedule. It projects the suit and the moving latch through the same 4:3 camera frustum with a 10% edge margin. The suit pivot stayed in frame at all five schedules. Camera seat and FOV matched exactly. The added rotation peaked at 81.6°/s across the comparison. The recall case returns aboard and hands back to chase, and Reduced Motion matches the single-subject camera.

| Timing | Latch in frame before | Latch in frame after | Tether frames |
| --- | ---: | ---: | ---: |
| 30 Hz | 224 | 326 | 534 |
| 60 Hz | 441 | 643 | 1,065 |
| 144 Hz | 1,074 | 1,585 | 2,554 |
| 240 Hz | 1,804 | 2,626 | 4,253 |
| Uneven | 468 | 679 | 1,134 |

The side-by-side offline projection at 3.27 s on the −40° approach showed the latch drop from 1.43 to 0.87 screen half-heights above the centre. The suit moved from −0.22 to −0.64, inside the frame in both views. These are projected points. Hull occlusion, animation, HUD legibility and comfort need a matched Windows capture. The latch still exits the frame on steeper approaches, where the marker matters.

## Checks and next build

- `dotnet test tools/unity/dogfight-statetest` · 538 passed, including six new camera cases.
- `dotnet build tools/unity/dogfight-compile` and `dotnet build tools/unity/journey-compile` · passed against reference assemblies.
- `dotnet run --project tools/unity/web-player-check` and its regression script · zero assembly errors. `dotnet test tools/unity/buildstamp/tests` · 29 passed.
- `node --test tests/phase0-boarding.test.mjs` · 3 passed. Foundation and family reference inventory passed. The Python suite passed 133 and skipped 1.
- **NOT TESTED** · Unity Editor import, graphics and marker placement, a new Windows player, the matched racer clip and human review. The build is queued under the December free-minute gate. On the next existing Windows build, compare the same racer with and without `-boardingSingleFocus`, including catch, work and early recall. Repeat the ordinary two-trip boarding probe to cover the hatch path.

Tracking update for DF-23: projection gate passed. The assisted Windows capture and the on-screen marker check remain open. See the [cloud build queue](../../plans/quality-loop.md#waiting-for-next-cloud-build).
