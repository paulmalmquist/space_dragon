# BEARING · Oscar’s hatch · December 29, 2026

**IMPLEMENTED** · The suited boarding view now eases toward Oscar’s open hatch while tracking the flyer as the bay receives or releases them. On the guided return, a cyan bracket or edge arrow shows where the hatch is and how far away it is. The marker clears inside 5 m, and the HUD confirms when the cradle catches. The existing seat, lens, flight rules and handoff timing are used. Reduced Motion uses the existing camera aim and still shows the direction cue. Compare with `-boardingLegacyHatchView` in the next Windows Dogfight build.

**VERIFIED outside Unity** · Matched Linux tests use the same suit path and aim from the same camera seat. The check projects the eight points of the open rim and the suit pivot through a 4:3 frustum with 10% edge room. It counts close transfer frames with the suit still below the sill.

| Timing | Suit height | Full rim inside margin before | Full rim inside margin after | Eligible frames |
| --- | ---: | ---: | ---: | ---: |
| 30 Hz | 0.73 m | 16 | 48 | 50 |
| 60 Hz | 1.10 m | 22 | 94 | 98 |
| 144 Hz | 1.53 m | 221 | 236 | 236 |
| 240 Hz | 1.77 m | 391 | 394 | 394 |
| Uneven | 1.10 m | 25 | 102 | 106 |

At 60 Hz the launch improved from 15 of 34 frames to 34 of 34, and the return improved from 7 of 64 to 60 of 64. The inspected offline projection at 0.60 s puts the highest rim point at 0.71 screen half-heights above centre, down from 0.90. The suit pivot stayed in the safe frame at all five timings. The managed turn stayed under 121°/s at departure and 78°/s at capture. A sixth case reverses the cradle mid-drop and checks that Reduced Motion uses the matching position, rotation and lens.

The Dogfight state suite passed 544 cases and the build stamp suite passed 29. Dogfight and journey compiled against Unity reference assemblies without warnings or errors. The WebGL/Windows assembly check reported zero errors. The three boarding probe checks, foundation check and family-reference inventory passed. The Python suite passed 133 with one skip. All ran from WAYPOINT `171c5c94` plus this change.

**NOT TESTED** · Unity import, Windows player, visibility through Oscar’s rendered hull and hands, cyan marker placement and physical comfort. Projection measures what fits in frame. The next existing Windows build can compare ordinary boarding and the racer return with and without `-boardingLegacyHatchView`, then repeat with Reduced Motion. No cloud build was started under the [free-minute gate](../../plans/quality-loop.md#cloud-build-budget).

**Tracking** · DF-16 now has a hatch framing regression check. Keep the mesh-occlusion and filmed handoff checks open. [Build queue](../../plans/quality-loop.md#waiting-for-next-cloud-build).
