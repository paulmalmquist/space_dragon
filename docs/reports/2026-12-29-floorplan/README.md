# FLOORPLAN · House and The Hum · December 29, 2026

**Family across scenes** - [ENSEMBLE](ensemble.md) compares Evenfall, Town Drive, Playground and Arena with the [UNISON chapter](unison.md).

**Chapter actor review** · [KINSHIP](kinship.md) covers collar fit, eye movement and hand contact.

**Room review** · [HOMECOMING](homecoming.md) shows the corrected layout in The Hum with the five Tripo characters.

**Follow-up** · [Updated films and verification](updates.md) cover the furniture revisions and both Hum fixes. The findings below describe the first pass.

[Watch the three films and compare the ten views](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN) · [Prompt 29](../../plans/astra/29-house-rooms-on-the-lenovo.md) · SD-190 · FC-11

**House passed. The Hum passed four of six visual checks.** The automatic chapter hides the kitchen behind the yard’s exterior wall. Dad reaches out, but no separate remote is visible. Keep the branch separate until those two checks are resolved.

## IMPLEMENTED

Based on `build/together` at `8f9c6112`. House source `949c5c51`. The Hum footage uses `3c997463`, with identical Story code through `949c5c51`.

- Fixed a first-frame null reference when the offline walk starts before its movement controller. Five points on the route had picked a nearer room through a wall. Room bounds now drive the labels, with a fallback for older plans. The order of the rooms already matched the house.
- In the shared blueprint and model, adjusted the vanity and laundry blockers, TV supports, desk and monitor, closet rods and shelf, homework nook, stacked laundry and louvered doors, sinks and tub clearance. The marker now rises onto stair treads. Regenerated `ContactPlan.json` from source.
- In `StoryNight.Room.cs` only, shortened the signal push from 5 to 3 s to reach 19° before the cut. Moved both reaction camera positions 0.05 m toward negative X and 0.26 m toward positive Z to keep the hand in frame. Screen light intensity went from 1.4 to 4.2, range from 5.2 to 6 m and final signal tint from (0.35, 0.85, 1) to (0.24, 0.58, 1). No story beats, props or baked assets changed.

## VERIFIED on the Lenovo

**Method.** No new Windows export. A private copy of the PALMETTO FrontDoorWindows player (`a644fb24`, Unity 6000.6.7f1, Radeon D3D11) ran with freshly compiled runtime assemblies and the current plan, room and sound data. The corner reads FLOORPLAN and identifies the Windows replay. Local instrumentation opened First Contact directly, drove normal movement and stair actions, displayed the room roster and recorded frames and story audio. No changes to the shared player. The warmed Editor project was restored and all 1,534 original hashes and working-tree status matched.

- Final Unity EditMode selection **120/120**, including ContactPlanTests **21/21** and FirstContactPlayerTests **17/17**. Managed Contact **137/137**, BuildStamp **29/29**, blueprint **7/7**. Home export verification passed with 517 and 466 parts. Contact and Story compile checks both passed, with four warnings in Story.
- `-storyOff` scripted [walk](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/final-audit.json) covered **19/19 labels, 12/12 openings** and both stair actions in 4,585 movement ticks. Minimum clearance 0.853 ft for a 0.70 ft collision radius. No snag or visible fixture penetration along the route. [Stair comparison](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/stairs-compare.jpg). The silent 49.08 s cutaway clip follows the requested route. The longer sweep also covers the other bedrooms, laundry, garage and exterior doors.
- `-offlineFilm first-contact` started in the girls’ bedroom, went downstairs at frame 211 and reached **Theater room** at 354. No `Missed`, `unavailable` or exception in the final log. Capture stopped at the house endpoint.
- [Frame intervals](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/sweepclock.json) with the same controller and camera path, original and revised plan, uncapped 720p, no capture, fixed 1/60 s simulation. One run each, 4,465 samples after 120 warmup frames. Median 2.135 → 2.121 ms, p95 2.787 → 2.700, p99 3.254 → 3.166, worst 7.274 → 7.538. Neither exceeded 33 ms.
- All three H.264 films decoded at 1280 × 720, 60 fps. Local Edge playback, advance, seek and end checks passed. The Hum includes 48 kHz stereo. [Markers](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/proof.json) · [Measurements](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/review.json).

### The Hum

All ten `-storyShots` views are paired with Blender, left, and Unity, right. The TV sits squarely on the checked wall over the console. In these isolated views the screen is off and the kitchen is visible, with darker base cabinets than the reference. The following results use the **actual automatic chapter** (`-storyAuto 1`). Times refer to each clip.

| Check | Result | Evidence |
| --- | --- | --- |
| Stream, signal, map and blue light | Yes | All three fill the display. Blue light on faces is clearest at 40–43 s in Title to crash. |
| Both telephoto views clear | Yes | 36.92–39.95 s, unobstructed at 22° and 19°. |
| Map rings and button readable | Yes | Map and goodnight, 7–9.68 s. Button visible at 8.87 s. |
| Dad points with a visible remote | **No** | At “It’s off” (40.22 s), the [hand](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/gesture.jpg) stays in frame and clears his lap and seat. The grip gesture has no distinct visible remote. |
| Tower clears the play table | Yes | At 51.22 s the blocks fall to the rug beside the table. |
| Kitchen visible behind family | **No** | [Opening at 18.95 s](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/opening.jpg) and at 14.60 s in Map and goodnight. A dark striped surface blocks the view. Compare the [isolated kitchen](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN/pair-kitchen.jpg). |

The chapter loads the yard as well as the room. The solid face at X = −7.6 m in `yard.sds` matches the `home.up` box in [set_yard.py](../../../tools/story/set_yard.py#L141). It spans the opening. A camera adjustment cannot remove it. Separate the exterior shell for interior shots in the next bake and check the remote attachment separately. Unity also logged repeated overlapping submesh index range warnings during automatic playback, with no exception.

## Tracking updates

**SD-190 / FC-11** · Record the house walk and offline route as verified in the Windows replay. Keep both Hum issues open. Repeat the automatic shots and offline route in the next scheduled packaged build.

**REVIEWED** remains pending human review. **NOT TESTED** in a fresh Windows export, by a human at the keyboard or controller, or on physical speakers. No release approval or merge.
