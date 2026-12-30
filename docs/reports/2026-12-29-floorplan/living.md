# The Hum · Family motion and VERANDA

December 30, 2026 · SD-194 · lenovo/seated over 609ab057 · [Previous take](portrait.md)

## Implementation

DEW handed the player to SEATED after Editor work. This review used an independent copy of the VERANDA Windows development player identified by DEW as 773099b3. Review assemblies were compiled with the Unity 6000.6.7f1 toolchain against the copy's managed references. The shared younger Luke and other Family sources came from the SPRING worktree at Family revision d6ac2b0d. Recorder instrumentation runs the automatic chapter with saves off, captures mixed audio and frames, and logs contact errors. The original VERANDA player and Town Drive are unchanged.

### Local inputs

[Unity Asset Library search](free-motion.md). Keep the raw and derived animation and house data outside Git.

| Source | Contribution |
| --- | --- |
| [Everyday Motion Pack Free](https://assetstore.unity.com/packages/3d/animations/everyday-motion-pack-free-115067) | Two seated conversations and the shoulder and upper-arm lead from two greetings |
| [Human Basic Motions FREE](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) | Torso, arm and finger accents from Talk01 for non-seated poses |
| [Casual Character Collection 3](https://assetstore.unity.com/packages/slug/399046) | Combined lid closure plus brow and lid offsets from smile, surprise and sadness |
| VERANDA TownDriveLocal/suburb.bin | 11 design entries repeated across 64 lots, using far meshes and both color sheets |

The greeting only leads into contact. Mirror the active arm for left reaches, ease out as the grip closes and solve each wrist to its fitted target. Take rotation deltas from frame one in performer coordinates, removing chair and parent motion. The standing rig lacks a middle spine segment, so that channel stays neutral. Fade across pauses and clip boundaries. Keep the family's proportions, blocking, gaze and speech. Remap the 333 ms blink to an 80 ms close and 137 ms release.

### Reproduction

Use Blender 5.2 with the four Everyday FBXs in catalog/hands1, HumanM@Talk01.fbx in catalog/stand and the four expression clips in catalog/face. Use the tracked Portrait town as the baseline.

    blender -b --factory-startup --disable-autoexec -t 2 -P tools/story/retarget_family.py -- artifacts/shoot/catalog artifacts/shoot/Local
    python tools/story/veranda_flight.py artifacts/shoot/Visitor/SpaceDragonStory_Data/StreamingAssets/TownDriveLocal/suburb.bin artifacts/shoot/Local
    python tools/story/check_performance.py artifacts/shoot/Local

For private review, copy acting.bin, town.sds and both town_residence JPEGs together into the private player's StreamingAssets/Story with this branch's Story assembly. A fresh checkout alone uses the preceding town and base acting. Local recording and comparison scripts are in artifacts/shoot.

The bake checks passed. Five tracks of 301, 61, 301, 61 and 57 frames contain 23 normalized rotations per frame. The first four run at 30 Hz and the last at 25 Hz. The town check compares each retained position, normal, UV and triangle against the baseline. The 64 lots lie 10.51 to 49.17 metres from the horizontal flight polyline. One replacement section has 152,722 vertices and 62,105 triangles. Seven groups and 17 sections remain. The town rises from 375,612 to 387,369 triangles. The two 2048 by 1024 JPEGs total 927,966 bytes. The light page uses a night grade derived from albedo.

### Reducing manual work

All five TripoCrew meshes at 609ab057 have the same 29 facial labels, including 14 speech visemes. The blinks are separate. Smile, frown and brow controls are bilateral. The smile already lifts the cheeks, so adding full cheek squint can double that displacement.

1. Unity's [Live Capture mapper](https://docs.unity3d.com/ja/Packages/com.unity.live-capture%404.0/api/Unity.LiveCapture.ARKitFaceCapture.DefaultMapper.DefaultFaceMapper.html) can share mappings across matching renderer paths. For procedural rigs, bind by label or use a [custom mapper](https://docs.unity3d.com/ja/Packages/com.unity.live-capture%404.0/api/Unity.LiveCapture.ARKitFaceCapture.FaceMapper.html). Bind blinks directly, average paired lip and brow weights for now and retain StoryVoice for speech.
2. Proposed next step in tools/story/tripo_expressions.py is to split smile, frown and outer brow with complementary weights across the portrait centreline. Equal inputs should recover the original displacement. Check a half-smile, a raised brow and a closed-lip consonant together.
3. Reuse the partner-relative grip and one approach timeline with individual reach constraints. Check actual glove surfaces under load. Wrist centres cannot establish fingertip contact.
4. The project uses URP 17.6. Unity's [Digital Human package](https://github.com/Unity-Technologies/com.unity.demoteam.digital-human) documents HDRP requirements for its eye and skin shaders. No renderer change or capture package installation.

## Verification

IMPLEMENTED and VERIFIED in the private player. REVIEWED in matched samples. APPROVED FOR RELEASE remains open. No Editor build, EditMode run, manual steering, WebGL or device tests. Handed the player to OSCAR and notified DEW.

The uninterrupted 1280 × 720 Windows recording has 21,002 frames at 60 Hz, 350.033 seconds, 48 kHz stereo and 11 chapters. The player exited normally. Checked the five acting track IDs, all five family members, five suits, seven rings, takeoff at 215.017 s, landing at 294.450 s and the next chapter cue. Automatic playback logs missed-yard and missed-town-selected as it passes the manual prompts. Across 1,868 sampled closed grips from takeoff to landing, maximum error in the solved relative wrist vector was 1.2 mm, matching the previous take.

Live comparison at 1280 × 720 with recording off, 14 s warm-up and 10 s measured per start. Baseline is 609ab057 with the previous town. Each row represents one run.

| Start | Frames | Mean fps | Median ms | p95 ms | p99 ms | Max ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Conversation before | 1523 | 152.19 | 6.77 | 8.54 | 11.13 | 29.80 |
| Conversation after | 1476 | 147.57 | 7.00 | 8.54 | 10.97 | 29.44 |
| Flight before | 1043 | 104.30 | 9.58 | 10.86 | 11.50 | 15.56 |
| Flight after | 980 | 98.00 | 10.02 | 11.86 | 14.28 | 20.58 |

No sampled frame exceeded 33.33 ms. Flight cost increased in this sample. These short runs do not characterize the full chapter.

The Hum - Living/The-Hum.mp4 in Downloads is 294,515,706 bytes. SHA-256 b1d58b6fde0ee27e17c42e4f04e3e3f23fd46375d3bae84b69a19736ecf7c214. Verified audio and video stream hashes across chapter remux, complete FFmpeg decode and Edge playback. Checked all 11 chapter and 11 comparison jumps, half speed, frame stepping and 390 and 1300 px layouts. Compare.html uses the adjacent The Hum - Portrait movie.

Matched frames at 3:45 and 4:40 show replaced roofs, siding and window layouts. Some windows are dark beside brighter background houses. Simple distant blocks and repeated trees remain visible. The conversation changes are subtle. At 4:31 the child turns toward the parent, but the shot is too wide to establish finger clearance. The preview retains input prompts and a development stamp.
