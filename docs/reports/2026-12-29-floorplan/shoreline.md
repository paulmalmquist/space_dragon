# SHORELINE · The family yard

December 29, 2026 · SD-190 and SD-088 · `lenovo/shared-cast`

**IMPLEMENTED** on the branch. **VERIFIED** in the checks below. **REVIEWED** in two private Windows captures. No release approval or merge.

Paul confirmed [the correction](../../plans/HOUSE_LAYOUT.md). There is no treehouse. A white fence about six feet tall borders the lawn leading to the lake. The capped vinyl finish and retaining the 1.6 m opening aligned with the dock are proposed details.

## What changed

* Playground, The Hum and the First Contact house use the same `LakeFence` geometry. The panels rise 1.8288 m with slightly taller caps. The lake opening at x = 10 spans z = −0.4 to 1.2. First Contact retains the separate pool screen and ends walking at the bank. Both traversal maps use the same six-foot height.
* The generator and the packed Hum yard lose the tower, ladder, slide, swings, old perimeter and obstructing shrub. The one-time conversion in `tools/story/clear_yard.py` removes whole components and rejects unexpected counts. Kept geometry uses its original texture pages. The yard is 678,428 bytes smaller. The runtime places the liftable section in the same gap as before. Dad reaches the new rail. Luke runs toward the lights through the opening and his four suit limbs catch him over the lawn. The forward and catch cues, beat index and suit reward remain.
* Playground removes the climbing surfaces, lantern and mast from the scene and traversal data. Old generated scenery is deactivated on startup. Sparks 13 and 14 are within walking reach on the grass. The world ID, fourteen spark IDs and order remain stable.
* The old smoothness replay depended on striking the slide to slow the sprint. Without it the later jump struck the oak. The updated input clears the fence by jumping at 0.75 s and swinging from the two south palms. The same acceleration limits remain. Checks require two attaches, two releases and a dry landing at 30, 60, 144 and 240 Hz and on uneven frames.

## Evidence

| Check | Result |
| --- | --- |
| Node traversal, Playground and both Unity exporters | 29/29. Home block 16 scenarios, 10,329 steps. Playground 4 probes, 1,734 steps. |
| Traversal EditMode source under .NET | 105/105. Peak drawn acceleration at 240 Hz was 1,010 m/s² under the 1,111.44 limit. |
| Night sketches with SKETCH enabled | 10/10 including both exports, one white fence per view, unbridged opening and both palm attachments. |
| Other .NET checks | Chapter 18/18, First Contact state 137/137, stamp 29/29. Playground, Story and Contact reference compiles passed. Story retains four unused-field warnings. |
| Packed yard | `python -B tools/story/clear_yard.py --check` passed. The removed components contained 17,119 triangles. |
| Windows Playground | Virtual pad from the desk via both lawn sparks through the gate to the dock and back. No failed waypoints or focus loss. |
| Windows Hum | Automatic chapter beats 3–5. Paul, Maria and Luke suit markers at frames 498, 1109 and 2111. Luke sees the lake and the suit braces on grass. |

At 1366 × 768, Ultra, 60 fps cap and no capture, the isolated Playground pass measured 1,175 frames, median 16.672 ms, p95 17.196 ms, max 20.759 ms, zero over 33 ms. The earlier ENSEMBLE pass measured 1,075 frames and 16.674 / 17.090 / 20.898 ms. The new route includes a wider lawn view and moved pickups, so these are different runs. The Hum capture ran on the offline clock and supplies no live timing measurement.

The local **Space Dragon SHORELINE** folder in Downloads contains `Watch.html` and two H.264/AAC MP4s at 1280 × 720, 60 fps and 48 kHz stereo. Both decoded fully in FFmpeg. Edge played both to the end and sought to all eleven chapter links. The 19.62 s Playground film shows the opening around 9 s. The 44.77 s Hum film shows the lift around 4 s and the catch around 34 s.

## Scope and follow-up

The private player slot ran 20:11:06–20:14:44 ET. The shared project, original players and other sessions’ builds stayed untouched. Review used recompiled managed code in private copies of the earlier ENSEMBLE and UNISON Windows players with the corrected StoryData. Those players retain their earlier embedded build names. Raw evidence is under `C:/Projects/sd-slingshot/artifacts/floorplan/ensemble` in `LakeRun`, `LakeIsolated`, `WhiteFence` and `shoreline-edge.log`. The subsequent shared traversal export kept the filmed Playground layout. The retimed diagnostic tour was checked in the .NET sketch.

**NOT TESTED** in a fresh Editor import or clean export. Next run Unity EditMode, especially the First Contact collider and restoration fixture, then walk that house to the water and check the regenerated Playground and ordinary in-game cameras. Inspect old baked lighting at the cleared site in the next Blender bake. The isolated footage covers the two filmed routes only. No physical controller, WebGL, full npm suite or release qualification.
