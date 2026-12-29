# HOMECOMING · Inside The Hum

December 29, 2026 · SD-190 / SD-176 · FC-11 · Story source `18447d60` on `lenovo/floorplan` · [Three films and stills](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-29-HOMECOMING) at `01ff5894`

## Implemented

Paul’s [furniture corrections](../../plans/HOUSE_LAYOUT.md) now apply to the chapter’s furnished rooms. They supersede prompt 29’s earlier centered-TV reference. The previous [two-floor model and kitchen opening](updates.md) remain in the branch.

* The opening looks across the desk chair to the bed. Both share the same center line. A shaded bedside lamp, two connected displays, window blinds, a wardrobe and framed prints dress the bedroom. The view then cuts to the theatre and the kitchen during the existing narration.
* The L-shaped sectional has three seats facing the big wall TV and an open-ended chaise beside the stair rail. The only table for meals is in the adjoining dining room. The kitchen has an island and stools. The opening between the kitchen and playroom is clear.
* The smaller screen, mount, laptop and cabinet occupy the corner of the yard wall. The sliding door is shown open farther along that wall. The remote, screen light, stream, signal, map and button use the new screen position. Dad’s chair faces the television. A lower stack of cartons leaves the signal visible.
* The [five existing Tripo exports](../../../assets/game/characters/tripo-v1/PROVENANCE.json) use the chapter skeleton, hand targets, motion clips and 25 expressions per actor. Each character has a separate triangle order for covering clothes as the suit appears. The reveal releases the previous glow strip before reusing its triangles. Dogfight suit files and the original chapter models are unchanged. The chapter falls back to the earlier skin when its Tripo mesh or clothing map is absent. [Rebuild instructions](../../../tools/story/README.md).
* This review moved mesh parts in the packaged room while keeping the baked UVs. The Blender room source has corresponding placement edits. A new wall lining covers the old television’s baked shadow. The slider and bedroom are chapter geometry. No new photo, likeness, generation job or purchase was used.

## Verified on the Lenovo

A separate Windows PALMETTO replay used current Story assemblies and packaged data. The previous session confirmed JUMPSTART finished at `afc6808a`. No intervening upstream chapter changes were present. The shared slot was held from 13:56:07 to 14:10:52 ET for private players only. No shared Editor, player files or build stamp were changed. No merge or release.

The automatic chapter ran once from title through the next-chapter cue and exited successfully. The recorder saved the opening through the crash and the return through goodnight. The tour used a separate review camera path in the same set. All three files passed complete FFmpeg decoding, frame-count and stereo audio duration checks. Edge played every file locally, sought to all 22 markers and reached all three endings. A narrow viewport check found no horizontal scroll.

| Visual check | Observation |
| --- | --- |
| Bedroom and downstairs | The tour shows the bed and desk at 0:04, banister and chaise at 0:17, big TV at 0:23, island at 0:29 and slider at 0:40. |
| Signal and reflected light | The screen stays clear through the 22° to 19° move. Cool highlights reach Luke and Dad against the warm lamps. |
| Dad’s hand | The remote stays in his right hand on “It’s off”. Sampled wrist height was 1.080–1.126 m while he spoke. |
| Tower and kitchen | The tower falls onto the rug without a play table in its path. The island, cabinets and pendant lights remain visible beyond the family. |
| Map and goodnight | Both gold rings and the prompt are visible around 0:09. The recorded selection reached the next beat. |

### Automated checks

* Story compile completed with zero errors and four existing warnings. The five-actor data test checked bind poses, finite geometry, expression keys, skin weights, texture headers and wardrobe triangle order. All 14 blueprint and story-data checks passed.
* The managed test runs passed 137 First Contact cases, 8 chapter cases and 4 camera framing and turn-rate cases (recorded and automatic). The chapter harness now supports the additional vector, transform and index-count operations used by the set and wardrobe.
* All 567 Dogfight state cases on this branch passed with the shared test math changes. The initial sparse checkout omitted the scene source read by the shader-name test. Including that existing file resolved the failure. These are managed checks outside the Editor.

### Frame timing

Two separate uncapped Windows replays used the same new rooms and views on the Lenovo AMD Radeon at 1280 × 720. Only the choice of actor meshes and matching wardrobe changed. Each used a fixed 1/60 s simulation step and measured real update intervals without encoding or a frame cap. Both recorded 3,516 frames, all focused. The first 160 title frames are excluded below.

| Cast | Frames | Median | 95th percentile | Maximum | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Original | 3,356 | 4.31 ms | 6.62 ms | 43.00 ms | 1 |
| Tripo | 3,356 | 5.49 ms | 7.57 ms | 41.55 ms | 2 |

The two slower Tripo frames coincided with the opening and the signal cut. These single runs measure the additional cast cost on this laptop. The videos use a fixed output clock. Continuous 60 fps in a live integrated build remains unverified.

## Review boundaries

The five people are temporary, description-based characters. Painted eyelids deform during blinks and hair or clothing can intersect the collars in close-up. Exact dimensions, wall finishes and decor are proposed. The furnished scenes use camera cuts between floors. The tour does not add a free-roaming mode or an operable sliding-door interaction. Family recognition is open. A fresh Blender rebake, Unity Editor tests, integrated Windows export and manual controller or web play were not performed here.
