# HORIZON · combined Unity review

December 30, 2026 · SD-199 · lenovo/horizon over d60883fa · local Windows review

## Scope

Paul requested one current game and a comprehensive set of videos. Start with `Downloads/Space Dragon HORIZON/Review/index.html` or `Review.cmd`. The playlist has direct scene links, chapter buttons, local progress and time-stamped notes with text export. `Space Dragon.cmd` opens the regular campaign. The Hum and flight shortcuts bypass the campaign checkpoint. The labs remain separate from the ordinary campaign menu. This review covers the nine-scene Windows player. Prior browser prototypes, unfinished design work and retired menus are outside it.

SEATED coordinated the final intake with SKYLINE, SWEEP and OSCAR. The other sessions finished source and recorder handoffs and held player work. Runs used one Windows player at a time, the shared ledger and the SpaceDragonPhase0 mutex. No simultaneous Editors, original folder edits, cloud calls for recording, purchases, family uploads or deployment. Keep the complete SKYLINE folder for rollback.

## Assembly and source

* The base is the verified SKYLINE Windows Mono player from e23cf4cc on lenovo/veranda. It carries GRADE town and ground assets, the 42 Story additions, the eight-file shared cast, launchers and the optional Oscar helper. The executable still reports the old LIFELIKE export stamp. Identify this review by the package inventory.
* The overlay changes four managed assemblies and their symbols. Story uses [Silk](silk.md). Playground and Traversal.Core use SPRING d6ac2b0d from c5832080. Dogfight combines OSCAR bd4e386b, close pursuit ea8fc4d0, MANTLE 3c143d63 and fitted cabin hardware from 2308aa38. The setter uses the same Tripo data as the embedded fallback. Oscar ports take priority over ruins. The initial combat test exposed a missing post-jump environment, so the accepted film uses the combined cabin and ruins version.
* The source change integrates the managed gameplay, shared Family source and tests. Town, FrontDoor, scene data and local assets still come from SKYLINE. The four-assembly build recipe needs that specific local export and the Unity 6000.6.7f1 compiler. It writes a new staging folder. It does not recreate the base project from scratch. Recording overrides ran in a separate temporary player with original files restored between sessions. No new recording code or raw art distributed in Play.

## Checks

| Check | Result and evidence |
| --- | --- |
| `python -B tools/story/horizon/build.py "<SKYLINE folder>" artifacts/shoot/Horizon/FinalRecheck` | PASS. Recompiled all four assemblies. The Cecil comparison of method bodies found zero differences in Dogfight 2716, Playground 407, Story 1353 and Traversal.Core 301. Compiler warnings include legacy Unity lookups and unused fields. Symbol paths differ. |
| State tests | PASS. 726 combat and 120 traversal tests in the adapted .NET harnesses. See local `Merge/Cabin/tests.log` and `../LabPrep/enginefree.log`. The combat harness used the matching FamilyMember and FamilyMotion definitions. |
| Chapter launch | PASS. `python smoke.py` used the clean preview and beat 8 shortcuts with screenshot flags. Twelve chapter images and ten flight images before the unrelated traversal and combat changes. |
| Input tests | PASS. `queue3.py` and `queue4.py` used shipped traversal and Playground assemblies with a separate scene bootstrap and virtual input. 7 Playground, 11 Arena and 17 Relay checks passed. The first Playground test ran out of observer frames before the roof. A longer budget and 90 fps cap completed the roof and returned home with five sparks. Relay persisted its own best of five rings after the deliberate misses and replay. |
| Capture | Scripted controls, automated prompts, selected diagnostic views and isolated setups. The Day 2 recorder initially aimed through a wall. The corrected route used the real doorway. The first pursuit pilot accidentally deployed a boarder in wave four and did not return before the recording limit. That recorded run remains excluded. The isolated racer and carrier routes both returned aboard. Check repeat boarding during manual play. |
| Device and scope | Windows, AMD Radeon Graphics, D3D11, Unity Mono. The review movies use fixed simulation or recording clocks. Hardware frame-time percentiles, hitches, render-scale comparisons and manual controls are NOT TESTED for this combination. This pass integrates existing graphics. It does not establish a performance improvement. |
| Approval | IMPLEMENTED for local review. Owner visual review and release approval are OPEN. Fresh Editor export, Unity EditMode, browser game, full manual campaign, real microphone, live Convai, hardware controller and other devices are NOT TESTED in this pass. |

## Review guide

The full first chapter and face close-ups reuse the matching Silk captures. The daylight flyover reuses the unchanged SKYLINE town scene. The Hum includes automatic fallback at two prompts. Eyelid reflections remain approximate and tied hairstyles can retain broad silhouettes. Town Drive cuts ahead on the mapped approach. Both town videos are silent. The launch route has a short boost cue. The Day 2 observer checks two saved states in memory. It does not show a full scene restart.

The Evenfall encounter starts with a scripted volley of hostile plasma. Actual hull, engine and weapon repairs went from 71.9, 93 and 81 respectively to 100. The new ruins are visible at 79 seconds. Spelling continues in active flight with two shots, one using F1. Oscar used five synthetic inputs, seven offline replies, a roll, arrival at Market Moon, cancellation and manual steering. Luna deployed after Lyla’s scan, exposed the reactor and returned. Luke used a single staged racer with agile pull enabled and normal lock, deployment and dismantling controls. Both Arena assists showed eight contact frames, 82 planted frames and 46 web frames. These measurements do not settle pose quality.

The accepted pursuit used a separate steering script without the unintended boarding input. It completed all four waves in one take with 12 kills, victory, cockpit and chase views, 27 close passes, 17 passes aft and seven turns back. This demonstrates the route with scripted controls. Human difficulty and wing clearance remain open.

## Media verification

The 18 local H.264 movies total 18 minutes 57 seconds and 68,218 frames. The catalog order below matches the direct links. Durations round to the nearest second.

| Recording | Duration | Jumps | Origin |
| --- | --- | --- | --- |
| Title and controls | 0:26 | 6 | HORIZON |
| The Hum | 5:50 | 11 | Silk · matching story |
| Day 2 · Space Blocks | 2:15 | 14 | HORIZON |
| Town Drive and Afternoon | 0:54 | 9 | HORIZON |
| Green Island from above | 0:32 | 5 | SKYLINE · same town |
| Close pursuit | 1:41 | 4 | HORIZON |
| Evenfall · repair and jump | 1:20 | 8 | HORIZON |
| Spelling under fire | 0:42 | 5 | HORIZON |
| Oscar in the cockpit | 0:34 | 7 | HORIZON |
| Luna boards the carrier | 0:22 | 6 | HORIZON |
| Luke catches a racer | 0:20 | 7 | HORIZON |
| Luke at the lake | 0:20 | 6 | HORIZON · lab |
| Luke and Paul | 0:19 | 6 | HORIZON · lab |
| Luke and Maria | 0:19 | 6 | HORIZON · lab |
| Arena trials | 1:14 | 5 | HORIZON · lab |
| Relay Run | 1:02 | 5 | HORIZON · lab |
| Launch and orbit | 0:31 | 2 | HORIZON · lab |
| Faces in close-up | 0:15 | 5 | Silk · portrait camera |

* PASS. `python -B scan.py` from the local HORIZON capture directory decoded every stream to completion with FFmpeg and checked frame counts against the catalog. `node ../ReviewUI/check.cjs "<HORIZON folder>/Review/index.html"` launched Edge, played all 18 files, checked 117 chapter jumps and 18 posters, restored a timestamp and checked the 390 and 1366 pixel layouts.
* PASS. `python -B verify.py --finish --observer` verified all 583 SKYLINE files and 577 HORIZON runtime, voice and launcher inputs. The restored private player matched the clean runtime with zero extra files. The inventory includes 617 items. It excludes itself and the run-generated story-notes.txt. The exported player has the original OfflineFilm component and no additional observers. To save disk, the private player reuses only identical immutable asset pages over 2 MiB through hard links. Keep them read-only in practice. Code, manifests, runtime settings and launchers remain independent. Reclaimed temporary capture spools only after matching both video and audio packet hashes against the delivered clips.
* Local evidence is under `artifacts/shoot/Horizon`. Use `current-*.log`, `methods.log`, `edge.log`, `scan2.log`, `spools.log` and `verify.log`. The full digests for the films, voice files, launcher scripts and player are in the package inventory.

| File | SHA-256 |
| --- | --- |
| sha256.json | `8c036b0d889c6c6070dadf29e337e9bf9b5b728383329ee947b34bab637d1c76` |
| SpaceDragon.Dogfight.dll | `0bdb79222674553790353bae17ac90b3d38a19839e00fb03bb5aaafa587d09d3` |
| SpaceDragon.Playground.dll | `c16a252fcc2e44bfec0f4d4bc8df1e22e70f825c6ba62e9de060174d0a79e80b` |
| SpaceDragon.Story.dll | `36ce2987bb2e84c877bc1a29b8a7e5e45323948fcffd64f4f8f11cd5b99f7819` |
| SpaceDragon.Traversal.Core.dll | `43ba4b940e429d5415240534ea4398349c564f34bd4ecfc9bd03e4f58bedf837` |


## Next review

Mark issues at their playback times and export the notes. Prioritize the face and grip at launch, the transition between home and school, the stability of the returning flyer, the legibility of the battle HUD, and scene cutovers. Check the combined player under normal input and live timing before a release decision.
