# FLOORPLAN 02 · House corrections and The Hum

December 29, 2026 · SD-190 · FC-11 · [Three updated films and stills](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-FLOORPLAN-2) · [First pass](README.md)

**The remote is visible in Dad’s right hand. The kitchen is open to the playroom.** In the local viewer, choose **Signal and crash** and then **Dad’s remote** or **Kitchen opening**. The house walk has its own stops for the bed, sectional, kitchen, corner TV and slider.

## IMPLEMENTED

- **The Hum** at `c5a6a19c`. The remote follows the solved right wrist through the reach, press and return. A red button and send light respond at “It’s off”. The prop clears on the fade and resets on chapter setup.
- The yard shell crossed the kitchen at ground level. Trimmed its playroom-facing wall to start at 2.60 m, updated the two affected vertex positions and UVs in `yard.sds` and changed the source in `set_yard.py`. No changes to the room bake, side walls, roof or yard visibility. Added reflected light on the island and appliances.
- **House cutaway** at `132828a6`. Aligned the bed behind the desk chair. Put the small TV near the corner and the sliding door farther along the same wall toward the kitchen. Removed the extra table and chairs. The island and dining table remain. The sectional has three seats facing the large wall TV and a chaise at the banister end. The measured outline remains unchanged. The walkthrough uses the regenerated plan. These furniture changes apply to the shared two-floor model. The Hum uses its separate furnished set.
- **Offline house route** at `0ac80afc`. A room-name check alone had accepted a blocked endpoint. The path now goes around the chaise and stops in the aisle. Short steps land on target and every waypoint must be reached.

## VERIFIED

The Lenovo replay used a private copy of the existing PALMETTO Windows player and current assemblies and data. No new Windows export, shared project edits or concurrent Unity sessions. Player returned to the cabin session at 13:31 ET.

| Check | Result |
| --- | --- |
| House walk · 52.38 s | 4,783 consecutive movement ticks, 19/19 labels, 12/12 openings and both stair actions. Minimum clearance 0.853 ft with 0.70 ft required. |
| Offline route | Bedroom at frame 0, downstairs at 214, Theater room at 384. No missed waypoint, unavailable line or exception. |
| Matched house timing | One uncapped 720p sweep per plan with the same control path and no recording. After 120 warmup frames, 4,264 intervals each. Original → updated median 2.295 → 2.345 ms, p95 3.468 → 3.513, worst 9.226 → 6.760, none over 33 ms. |
| Asset and state checks | 10 blueprint, 4 story data and 137 managed Contact tests passed. The new wall check failed on the original asset and passed on the updated one. Home plan export verified. Story and Contact compiles passed, with four warnings in Story. |
| Blender | 5.2.1 headless, factory scene. Executed the generator’s exterior shell section. It produced one front face from 2.60 to 5.80 m. The side and rear faces still reach the ground. |
| Playback | All three films decoded at 1280 × 720, 60 fps. Edge played and sought to the end of each local copy. All 15 chapter buttons passed. House is silent. Story audio is stereo at 48 kHz. |

### Automatic chapter footage

Times are seconds within the named clip. These observations supersede the two failures in the first report.

| Visual check | Result |
| --- | --- |
| TV fills with the stream, signal and map, with blue light on faces | Yes · Signal and crash, 26–43. Map and goodnight, 7–10. |
| Both telephoto views clear | Yes · 22° to 19° from 36.92–39.95. |
| Gold rings and button | Yes · Map and goodnight, 8.87. |
| Dad’s remote, hand clear of the lap and chair | Yes · Signal and crash, 40.22–43.02. |
| Tower clears the play table | Yes · Signal and crash, 51.22. |
| Island, cabinets and pendant visible through the opening | Yes · Signal and crash, 18.95. Map and goodnight, 14.60. |

## Tracking updates

SD-190 and FC-11 now have Windows replay evidence for the two fixes and the revised layout. **REVIEWED** awaits human feedback. **NOT TESTED** in a fresh packaged build, a full lighting rebake or a human playtest. Unity Editor tests were not rerun this pass. The existing warnings about shared submesh index ranges still appear during suit scenes. No release approval or merge.
