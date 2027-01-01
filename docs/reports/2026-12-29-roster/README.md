# ROSTER · On watch inside Evenfall

December 29, 2026 · Unity Dogfight · DR-02, DF-28 · SD-185 and SD-176

## Visit the crew

Open **Fly-Roster.cmd** in `C:/Projects/sd-flyer/artifacts/watchcrew/review4`. Press **F4** or **G**. If the current spelling word wants G, use F4. Look to the right for Maria and the shield. Walk around Paul and along the aisle to visit Lyla, Luna and Luke. Use **WASD** to walk, arrows or right drag to look, **E** at a station and **0** to stand. Keys **1–6** still go straight to a station. Return to flight with F4 or G. Combat keeps running.

![Flight deck with all five crew members](crew.png)

The lab puts Paul at the helm, Maria at the standing relay, Lyla at the scanner, Luna on propulsion and Luke on targeting. At the shield you take Maria’s view. Her full figure disappears under the transition and returns when you leave. The existing `-noMaria` role leaves that post empty. These are presentation choices for the standalone lab. The crew cannot expend weapons, answer prompts, fix damage, award progress or select a mission party. Lyla still has a provisional neutral suit.

## Faces and contact

The [Tripo v1 actors](../../../assets/game/characters/tripo-v1/PROVENANCE.json) were generated from text. The source of the fitted meshes, wardrobe and expressions is [KINSHIP, 29bf6206](https://github.com/paulmalmquist/space_dragon/tree/29bf6206f8d1194caf0fdf84cc7ab7988af922d7/unity/SpaceDragon/StoryData). See the [Rocketbox credits and license](../../../unity/SpaceDragon/StoryData/NOTICE.md) for the shared skeleton. No family photograph, new generator job, voice, likeness asset or extra Tripo credit was used. Per Paul's follow-up below, the likeness and wardrobe pass waits for a labeled reference set.

The first cabin pass distorted the jaw in two places. Retargeting drew the chin toward the shoulders and the collar narrowed the lower face again. Turning then twisted the jaw with the neck. The [packer](../../../tools/tripo/cabin-crew.py) now restores lower-face geometry from the original meshes, gives the skull control over the jaw, tucks the legacy suit liner into the seal and smooths abrupt normal changes across facial seams. [Fitted eye surfaces](../../../tools/tripo/cabin_eyes.py) replace the small flat pupil discs. The irises shift independently of the cheeks. A warm local light reaches Maria’s face when she reads the panel. The hair is still sculpted and some underlying skin and eyelid detail is painted.

| Pilot | Shield |
| --- | --- |
| ![Paul](paul.png) | ![Maria](maria.png) |

The four seated crew use individual support heights and pedal or footrest positions. The standing relay has two flat sensor lenses over the recessed Tripo wells. Each arm solver aims the index pad at a point on the actual control plane. The shared metrical rig keeps those targets in place during breathing, bracing and upper-body turns. The panel gives feedback at the hand location.

- The reach curves ease to zero speed and acceleration at their endpoints, informed by [Flash and Hogan’s study of voluntary arm motion](https://pubmed.ncbi.nlm.nih.gov/4020415/).
- Gaze samples the upcoming task before the hand settles. The sequence is informed by [Johansson and colleagues on eye and hand coordination](https://pubmed.ncbi.nlm.nih.gov/11517279/). The exact timing, glances, blinks and pauses are authored.
- [Rempel and colleagues’ keyboard measurements](https://pubmed.ncbi.nlm.nih.gov/8089165/) informed a speed check. The lab includes longer slides and presses, so the typing measurements serve only as a reference. These are procedural performances without captured human motion.

## Materials and lighting

The second pass assigns distinct lighting to skin, hair, eyes, fabric and armor. The [visibility bake](../../../tools/tripo/cabin_visibility.py) uses two distances and 192 cosine-weighted hemisphere samples per welded point. The 35,946,816 ray queries are offline. They leave 941,044 bytes of per-vertex visibility, hair, skin and cavity masks. Run the packer with `--lighting --check` after installing the listed dependencies. Repeat generation matched byte for byte. The masks describe the bind pose and travel with the skin, so they cannot give a moving arm a shadow on another person.

The [cabin shader](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/CabinPortrait.shader) uses warm task light, cool reflected skylight, a softer terminator on skin and directional sheen on hair. The skin follows the [GPU Gems wrap-lighting approach](https://developer.nvidia.com/gpugems/gpugems/part-iii-materials/chapter-16-real-time-approximations-subsurface-scattering). Reflections from the light strips are approximations. The posed palms, fingers and wrists cast local soft contact shadows on four displays and two sensor faces. The shield's separate first-person gauntlets retain their original behavior.

## Verification

The first working build used Dogfight source `fe86b5b3` and player `97ab137d`. The first lighting study used source `87f847f7` and player `c2c397c0`. At that exposure the grain looked coarse up close and the pilot's gloves were lost against the console. The final lighting revision at `355ecd03` softens the grain and broadens reflections, adds diffuse panel light and smooths the wall glyphs. The films show that player, `57485a6b`. The playable build, `805c6658`, uses source `d34a1364`. It prepares the contact map and poses during loading to reduce the spike when the cabin first opens. Runtime, resources, tests and stamp were compared by Git. The standalone game, inspection observer and film are kept separate. The observer in a private copy supplies virtual inputs and reads the same gameplay DLL and packed resources. The close-up cameras are for inspection. The walking film uses the in-game camera.

- All 686 Unity EditMode tests passed in 6000.6.7f1. First result file `dogfight-editmode-20261229-205807-433-6744.xml`, second `dogfight-editmode-20261229-210813-895-28936.xml` third `dogfight-editmode-20261229-211523-626-7252.xml` and final `dogfight-editmode-20261229-212832-323-18312.xml`. The state harness passed 625 tests, the build stamp passed 29 and the standalone C# compile had zero errors and warnings.
- Reproduce the five packs with `python -B tools/tripo/cabin-crew.py PATH_TO_KINSHIP/unity/SpaceDragon/StoryData --check`. Each has 56 bones and 29 expression channels. The five files total 18,234,563 bytes. The source checksums, 21 texture maps, skin weights, triangle bounds, sole and index anchors were checked separately.

- **VERIFIED** · Every intended actor appears. The 35 s normal-camera take walked from z 0.40 to 6.33 m, used the proximity control, returned to the aisle and resumed flight. The reduced-motion route passed too. An independent 900-frame control script visited all six panels, paused, restarted and recovered the crew. In its 182 shield operator frames, the standing Maria was absent in all 182. Maximum measured pause drift was zero.
- **VERIFIED** · In the 770-frame inspection, the largest single 60 Hz head displacement was 1.165 mm and the largest fingertip step was 9.725 mm. All ten index pads reached their targets. Maximum distance between the posed contact anchor and intended surface point on sampled taps was 0.008 mm. This checks a joint-space anchor against a target. It cannot establish clearance of every glove triangle.
- **REVIEWED** · The wide inspection view holds all five heads and working areas within the frame, with the nearest head 1.7405 m from camera. Projection checks allow occlusion. The fitted collars, hand contact, boot support and shield handoff were also inspected in sampled frames. The 421 face frames, 770 inspection frames and 1,030 portrait frames including pre-roll had exactly matching camera fields in the first ROSTER capture and the lighting revision used in the films. All 16 face images were captured. A further inspection compared the lighting and final builds over 756 active cabin frames. All five head positions, gaze vectors, tap states and visibility flags matched. The largest change in a fingertip position was under 0.0005 mm. The wide shot above comes from that final inspection. Maria’s near-side profile is partly obscured by her hair, so the inspection includes the reverse angle.
- **VERIFIED** · Both local MP4s decoded end to end at 1280 × 720 and 60 fps with stereo 48 kHz audio. The station cameras cover 960 frames and the normal-camera walk covers 2,100. Recording used a fixed simulation clock with readbacks. Elapsed recording time does not measure performance. Open `Review.html` in `artifacts/watchcrew/review3` for both films and the comparison slider. A local automated Edge check opened the videos, sought to Maria, loaded both comparison sets for all five actors and checked width at 390 px.

## Player timing

The [measurements](measurements.json) include the observer and gameplay hashes. The Lenovo 82XM used Radeon graphics, Direct3D 11 and DogfightURP at Ultra, 1366 × 768, 100% render scale, a 60 fps cap and 90 warm-up frames. Live and matched runs used elapsed wall time at the end of each frame without image readback or encoding. The matched runs advanced the simulation by 1/60 second per frame. The live runs used the player clock.



| Windows player | Clock | Frames | fps | p95 ms | p99 ms | First entry ms | Re-entry ms | Over 33 ms |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| First ROSTER 97ab137d | Matched | 3,600 | 59.98 | 17.42 | 17.83 | 34.99 | 16.92 | 1 |
| Film build 57485a6b | Live | 3,599 | 59.98 | 17.38 | 17.93 | 38.79 | 20.96 | 1 |
| Final 805c6658, first launch | Matched | 3,600 | 59.94 | 17.49 | 18.18 | 61.07 | 20.58 | 1 |
| Final 805c6658 | Live | 3,600 | 59.99 | 17.47 | 18.08 | 30.82 | 21.92 | 0 |
| Final 805c6658, repeat | Matched | 3,600 | 59.98 | 17.60 | 18.25 | 31.33 | 22.00 | 0 |

Both matched comparisons used the same observer, camera positions, rotations, fields of view, station selections and input across all 3,600 frames, including 3,415 in the cabin. An earlier trial set Unity’s capture rate alone. The player still read unscaled elapsed time, so only 228 camera samples matched. Those trials were excluded from the table. The corrected observer used Dogfight’s existing fixed film delta for both matched runs. The live rows timed the same sequence of inputs on the normal game clock, so their cameras can drift.

**Remaining issue** · A one-frame stall occurred at first entry on frame 55 on the first launch of the final player. This run missed the 33 ms target. The live run and matched repeat both met it. The cause of the single 61 ms frame has not been isolated. No later frame in any of those three runs exceeded 33 ms. Measure a fresh install with rendering and script profiling before claiming that the stall is gone. The captured walk sampled a median of 128 draws and 407,185 triangles, peaking at 352 draws and 550,114 triangles. These are development player results on one machine.

## Tracking updates

December 29, 2026. Paul, CONFIRMED under the existing [Dogfight plan](../../plans/DOGFIGHT_PLAN.md), SD-185 and [character plan](../../plans/CHARACTERS_PLAN.md), SD-176.

> go ahead and put the actual family members inside the dragon too so you can see them working at their stations when you walk around. use tripo where you can and coordinate with the other sessions. Only high quality assets and make sure motion is smooth and realistic. Use outside references where you can to establish smooth realistic motion. Take all the time you need

> That doesn’t look like Maria or me but more importantly it doesn’t look like a human being. Not realistic enough

> Better. The general appearance is still too computer cartoony and not photorealistic enough. Keep going

> skip for now as long as it looks like a person. i will give more organized photo assets for this with front side back for each of the cast, along with full body and fashion

**IMPLEMENTED** · Five visible operators and workstation animations, improved anatomy, material and lighting work. The [master list](../../plans/MASTER_LIST.md) tracks DF-28 and DR-02. KINSHIP confirmed its sources and cleared the shared slot. The Windows builds and captures ran under the exclusive Unity mutex. DAYSTAR was restored and the original working status and all 1,534 prior file hashes matched on handback.

**REVIEWED** · Inspection frames and sampled walking footage. The first fitting, the initial lighting pass and the final build were compared at matched angles. The close-up film uses tracked cameras for inspection. The characters retain the proportions, hair silhouettes and some texture limitations of the text-based models. Likeness, clothing and style approval remain open until the labeled front, side, back, full-body and wardrobe assets arrive.

**NOT TESTED** · Independent human play, physical controller, browser game, touch, other hardware, campaign party selection, dialogue and voice. No deployment or release approval.
