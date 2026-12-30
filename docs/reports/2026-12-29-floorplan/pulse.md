# The Hum · GRADE portrait and grip review

December 30, 2026 · SD-194 · lenovo/seated over 44c1a6bb · [Hands baseline](hands.md)

## Player and inputs

GRADE confirmed the latest Windows candidate at 423cd644 on lenovo/veranda. SEATED coordinated with GRADE and OSCAR and reserved the player ledger and mutex. A private copy of Downloads/Space Dragon GRADE/Play received review assemblies built with Unity 6000.6.7f1 against the copied Managed references. The shared Family sources use the established younger Luke fit. The original GRADE player and the user's working tree are untouched.

The review retains GRADE terrain pages, the 64 fitted VERANDA houses and the local motion pack from the previous chapter review. Assets under artifacts/shoot are private local inputs. The chapter keeps its original camera track, audio, objectives and save policy. The review harness starts automatic playback and disables saving. Prompts and development stamps are visible.

## What changed

**Paul and Lyla.** Compare each hand in the moving frame formed by the fingers, palm normal and thumb. A trial with fixed additional curl pushed Paul's ring and little fingers into the small glove before launch. The fitted upright position adds 3.6, 4.5 and −0.6 mm in that frame. The prone offset adds 6.4, 1.2 and 1.5 mm. These replace the previous 4 mm banking allowance for this pair. Blend by tilt after closure. Use only 8 percent of extra finger correction upright, rising to 84 percent under load. Preserve the underlying posed grip and wrist solve.

**Facial acting.** A gaze change briefly lifts the brow. The jaw eases after speech while consonant closure still takes priority. Cheeks trail the smile. Paul glances at Luke during the count. Maria reacts to Luke before smiling, then checks the blocks. Compute surface-normal changes on each of the twelve expression halves, preserving the base normals. The camera close-ups use the same animation with a separate camera path.

**Skin and lighting.** Project the eye-relative face chart into the original head UVs, limit pigment and oil changes to the fitted skin region, and vary normal strength by age. Keep the original skin shader. Cool the existing reflected light and ease the direct floor lamp to reduce the orange cast. No additional live lights. The five sets of 2048 color, 2048 normal and 512 finish pages total 49,786,702 bytes on disk. Runtime drops the new Windows pages' CPU pixel buffers after upload. GPU residency was not separately measured.

## Reproduction

Use the [previous chapter's local motion and town setup](living.md) with the two GRADE ground sheets. The source folder below is the existing TripoCrew resource folder in the fitted Family worktree. Use the matching bytes and light.bytes files for every member. No new photographs or uploads are needed.

    python tools/story/portrait_finish.py ../sd-floorplan/unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/TripoCrew artifacts/shoot/Skin
    python artifacts/shoot/gradefamily.py
    python artifacts/shoot/gradebuild.py
    python artifacts/shoot/graderecord.py full Pulse --width 1280
    python artifacts/shoot/pulsefit.py

The local runner stages the optional tone, relief and finish PNGs in StreamingAssets/Story. The runtime falls back to the original material if a set is absent. A second bake matched all 15 files byte for byte. The output pages, local runner and movies stay outside Git.

## Verification

**Verified locally.** Downloads/The Hum - Pulse contains The-Hum.mp4, Chapter-1.html with eleven chapter markers, Compare.html with synchronized Hands playback, Faces.html with four matched portraits, and Close-ups.mp4 with five faces and two views of the grip. The 26.25-second detail reel preceded the final texture CPU buffer change. The continuous Unity take ran through end-full at frame 21001. The automatic missed-yard and missed-town choices are part of the review route. The 1280 × 720 stereo film decoded successfully, 21,002 frames at 60 Hz, 350.033 seconds. SHA256 f28af8a5993b3e73cf2ad9d8f179db4c17551b5d3ae5f1fe6b6058fb20409138. Edge playback checks covered all chapter and comparison links at desktop and narrow widths. Reviewed samples from the room through landing and the closing exterior. The skin reads cooler in the room. Faces still look modeled, and Lyla's forearm sometimes covers her face at the blocks.

**Hand checks.** Compare the second hand pair after finger fitting in Pulse frames 12901 through 17708 with Lining frames offset by −12186. In 27 matched poses spaced three seconds apart, the closest finger vertex to the other glove across 54 directions went from median 1.779 to 1.241 mm, p95 2.126 to 1.642 mm and maximum 2.238 to 1.649 mm. Counts within 4 mm rose from 1,294 to 1,354, counting repeated vertices. Worst reported wrist error was 1.2 mm across 1,868 samples.

Nearest vertex projections below −3 mm within 12 mm fell from 576 to 197. Those below −8 mm within 16 mm fell from 37 to four. For the latter group, recheck each point against the nearest triangle and interpolate the opposing normals. Six earlier projections were negative. All four new projections were positive at frames 16200 and 17460, ranging from +5.482 to +13.045 mm. The additional sample at frame 12780 is outside the comparison window. These are warning screens on sampled surfaces. They cannot establish penetration depth, continuous contact or finger pressure.

    python tools/story/check_glove_surface.py artifacts/shoot/Pulse artifacts/shoot/SurfaceB
    python tools/story/check_glove_surface.py artifacts/shoot/Lining artifacts/shoot/SurfaceB

SurfaceB exports Paul's right and Lyla's left glove topology from the same Unity suit meshes. Write the sample count, ordered primary bone finger flags and fully included triangle indices remapped to sample order as little-endian 32-bit integers. The checker validates flags against each recording.

**Live player timing.** Windows AMD Radeon (TM) Graphics 0x15e7, 1280 × 720, identical GRADE scene starts, 14 seconds warm-up then 10 seconds measured per run. See artifacts/shoot/gradetime.log.

| View | Take | Frames | Mean FPS | Median ms | p95 ms | p99 ms | Max ms |
|---|---|---:|---:|---:|---:|---:|---:|
| Flight | Hands | 979 | 97.89 | 10.12 | 11.75 | 12.53 | 20.15 |
| Flight | Pulse | 1021 | 102.12 | 9.72 | 11.16 | 12.04 | 16.43 |
| Conversation | Hands | 1547 | 154.75 | 6.71 | 8.23 | 11.31 | 31.71 |
| Conversation | Pulse | 1575 | 157.50 | 6.57 | 8.16 | 11.46 | 29.86 |

No measured frame exceeded 33.33 ms. These short runs do not establish a general speedup. Editor rebuild, EditMode, manual gameplay and other devices remain untested. Pending visual approval and integration. Next review should check occlusion at the blocks and continuous thumb pressure through banking.
