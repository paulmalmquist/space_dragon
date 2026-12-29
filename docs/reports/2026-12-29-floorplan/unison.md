# UNISON · One family across scenes

December 29, 2026 · SD-176 · `lenovo/shared-cast` from ROSTER `03f2fa83` · chapter runtime `448c60fd` · flight-deck changes `f2c2c9bf`

**CONFIRMED by Paul.** Paul is Paul wherever he appears. Every family member carries the same appearance and characteristic movement into each scene. Actions, targets and equipment can change with the situation.

## What to change next time

* Edit [FamilyMember](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyMember.cs) for a person's ID, palette, proportions, gait choices and rhythm. [FamilyMotion](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyMotion.cs) supplies breath, blink, eyelid, eye and head response, shoulder follow and expression rules. Each performance keeps its own clock, bones, gaze target and expression weights. For example, Paul can turn to the TV in the house while his flight-deck instance watches the controls.
* [FamilyFigure.For](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyFigure.cs) resolves one fitted actor per canonical ID while in use. The Hum and Evenfall share the SCC1 mesh, joint layout, expressions, eyes and texture inputs. Each scene instantiates the mutable parts. Cabin operators resolve their own blink and breath timing from the member. A named console determines its display, hand action and readout. Reordering the crew no longer assigns shield gestures to the second entry. Story and the other civilian roles use FamilyCivilian. A paired HOM1 resource adds the civilian clothing, collar transitions and speech data. A mismatched wardrobe fails to load. VELVET's portrait material uses room lights at home and cabin lighting aboard.
* Run the [family export and checks](../../../tools/story/README.md#updating-a-family-member) after changing an actor. The generated resources and travel subset are build products of the same inputs. The original KINSHIP source files are retained for editing and rollback. New geometry requires regeneration and a new player. An existing executable does not pick up edits to the source tree.
* Town Drive resolves riders by identity, including restored seats, and uses Maria for the shopper. Its gestures, belts and parcels stay local. Playground, Arena and the older First Contact follower use the shared Luke with the existing traversal rig driving special moves. His visual scale preserves the old camera and reach. Helmeted boarding uses the same suit palette and retains its dedicated poses. Relay, other followers and legacy browser prototypes are unchanged.

## Verification

| Check | Result | Scope |
| --- | --- | --- |
| Managed chapter tests | PASS | 18/18 on the final chapter including exit and resume. The four walk-meter shot tests also passed. Ten focused tests cover identity by reference, independent instances, wardrobe pairing, blink and speech timing, suit reversal and recorded travel clips. |
| Managed Dogfight state and build stamp | PASS | 626/626 including reversed cabin order and 29/29 respectively. |
| Managed compile | PASS | Story, Dogfight, Journey, Playground and walk meter. No errors. |
| Source assets | PASS | Blueprint and Story data 14/14 in Node, Python Story 2/2 and boarding suit 4/4. |
| Export | PASS | `python -B tools/tripo/cabin-crew.py --all --check --verify-kinship` reproduced five 56-joint, 29-shape packs, paired wardrobe data, travel and lighting against the original KINSHIP inputs. |
| Traversal samples | REVIEWED | 96 poses. Worst estimated sole penetration 13.4 mm in sprint. Check feet, tether grip and eye line in motion. |

## Windows player

The VELVET session built the First Contact player with Unity 6000.6.7f1 in the coordinated slot, using the staged chapter from `73996616` and six portrait files at `b8cf45e6`. Its build receipt is `eba96bb9` (245,808,855 bytes). All 151 StoryData hashes matched. The shared checkout and original build were restored. The private Windows copy in `Downloads/Space Dragon UNISON/Play` uses that player with just the Family and Story assemblies recompiled from `448c60fd`. Its embedded stamp still says PALMETTO. The source notes for a future export say UNISON.

| Local play assembly | SHA-256 |
| --- | --- |
| SpaceDragon.Family.dll | `d98c6cbdfbfc91e5562d965a9b62e9659a10da53fc36d6acaba39aad0de2f9e3` |
| SpaceDragon.Story.dll | `8091e0d7490a4d3af8f7d1411d4d3d82ed86cb27c584f4fcd161e4205e57c631` |

The first in-room check showed a jagged neckline on Paul and Maria. The dressed actor's baked collar shadow had carried into the open neckline. Civilian skin now uses one material, fades the suit occlusion below the jaw and shares the fitted positions, weights, normals, tangents and color along the join. The 613 corresponding vertices matched by UV across all five people. The previous gap reached 13.52 mm. In the reviewed final close-ups the jagged edge was gone. The room still casts strong warm and cool shadows on the neck. Lyla’s suit light is very bright on her sleeve during the reveal. The provisional Tripo figures still have sculpted hair.

The copy in Play produced nine `-storySnap` views at 26, 42, 53, 116, 129, 168, 181, 313 and 326 seconds, using the built-in automatic route with saving disabled. Exit 0, no errors or exceptions in the player log. I checked the images from the room, yard, map and bedtime. The separate timing and film copies used temporary instrumentation. All five lookups returned the same actor reference for repeated requests and the Cabin Portrait shader reported support on all five.

## Matched opening

The private timing copy ran the same uncapped automatic opening on the Lenovo AMD Radeon, Direct3D 11, 1280 × 720. Each simulation step was 1/60 s. The values below are elapsed update intervals, measured without encoding or VSync, after 160 title frames. Both runs had zero unfocused frames. Each includes 3,356 intervals. The slowest 1% is the mean of the 34 longest intervals.

| Windows run | Median ms | p95 ms | p99 ms | Slowest 1% ms | Max ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| KINSHIP | 5.707 | 7.842 | 9.859 | 13.583 | 44.396 | 1 |
| UNISON | 6.541 | 8.190 | 9.569 | 12.935 | 45.237 | 1 |

Median cost rose 0.83 ms. Both peaks were the first measured transition at frame 160. In the 2,429 action frames UNISON p95 was 8.364 ms and the worst was 26.02 ms. An earlier pre-fix run had two intervals over 33 ms, including an 88 ms peak. Single runs cannot establish a stable frame rate on other devices. No GPU breakdown, draw counts, texture allocation or separate render scale measurement. Local traces are in `artifacts/floorplan/compareKin` and `weldtime` under the sd-slingshot checkout.

## Review files

In `Downloads/Space Dragon UNISON`, open `Watch.html` with the MP4s beside it, or play the files directly. The camera study is a separate take. The other three clips are excerpts from one automatic chapter run. Each uses the real Windows renderer and chapter audio. The 60 fps films use fixed-step capture, separate from the performance measurement.

| Film | Seconds | What to check |
| --- | ---: | --- |
| Cast close-ups | 45.40 | One shot per person with speech, eye movement and collar transitions |
| Signal and crash | 58.60 | Luke turns to Paul, Paul reaches with the remote, Maria and Luna react |
| Suit reveals | 80.95 | The five clothing transitions |
| Map and goodnight | 53.45 | Luna and the core through the next chapter marker |

All five suit events, seven flight rings, landing, goodnight and the next chapter were reached in one run. Exit 0. The four 1280 × 720 H.264 files fully decoded in FFmpeg with stereo AAC at 48 kHz. Edge played all four from disk, sought to all 23 markers, reached every ending and showed no horizontal overflow at 390 px. The local `proof.json` records the file hashes, frame counts, cues and audio levels. I reviewed stills across the four recordings. The separate Play copy has no added camera tour or recorder.

## Review boundary

The Hum is the Windows review target. Other modes still need in-player checks for Town Drive seating and hands, Luke’s traversal contacts, the cabin controls and helmet transitions on this exact branch. The VELVET session's independent Editor and cabin checks cover its own revision. No fresh Unity EditMode run or clean full-game export of this branch, handheld, controller, WebGL, Blender or human approval is claimed. No new photos, likeness generation, purchases, upload of the films or deployment. Lyla’s suit color remains provisional.

This is a branch for review. To return to the prior chapter, use [KINSHIP](kinship.md) with its own matching data. Keep existing builds separate. Reconcile the VELVET stamp and shared loader when integrating, and rerun both chapter and cabin checks.
