# The Hum · Expressions, hands and ground detail

December 30, 2026 · SD-194 · lenovo/seated over 4a837bc4 · [Previous chapter](living.md)

## Scope

SEATED used a private Windows development player copied from DEW 19572538. DEW and OSCAR confirmed the slot. The local recorder compiles review assemblies against that player's managed references, uses the fitted d6ac2b0d Family sources and starts the automatic chapter with saving disabled. The DEW installation, shared scenes, dialogue, encounters and checkpoint rules are unchanged.

### Expression

StoryRig splits smile, frown, brow lift, brow compression, sad brow and squint into six pairs. The cheek displacement comes from the fitted smile and squint. A smooth transition over the centre 24 mm of each portrait partitions existing deltas. Subtracting the first half from the original gives the complementary half. Equal weights recover the original pose. Each side has an attack and release driven by individual preference, gaze and speech emphasis. The speech shapes, iris motion and blink controls stay separate. The result remains a limited facial rig. There is no captured actor performance or new likeness asset.

### Grip

After solving the wrists, represent the other hand with four palm capsules and two segments per digit. Test the last two pads of each finger against that surface. Estimate the change in clearance with three degrees of extra flexion and extension, then distribute a bounded correction through three joints. Thumb pressure follows finger closure. A short lift probe showed that the initial setting increased possible intersection at the outside hands. Reduce the adjustment on Luke's shorter fit and on Maria's grip with Luna, and cap extra inward flexion at seven degrees.

The recording-only sampler bakes both suit meshes immediately before and after fitting at 180-frame intervals when all four pairs are present and the first hold is closed. Each hand includes vertices whose strongest bone descends from its wrist. For each direction, measure the closest finger vertex to any opposing glove vertex. A vertex pair gives an upper bound on the gap at the closest point. The normal test flags vertices that project behind their nearest opposing vertex. It cannot certify a watertight contact, count distinct collisions or measure exact penetration. The same vertex may contribute on many frames.

### Ground

GRADE supplied the revised SDT1 turf tile with SHA-256 aef5be9ea396b04f4864bbae86a28a121d69e7eff543ad839b543024167f5a43. Reproduce the local projection with the following command.

    python tools/story/dew_ground.py C:/Projects/sd-flyer/artifacts/grade/turf.bytes artifacts/shoot/Local

Apply both output JPEGs to the private StreamingAssets/Story folder alongside the [previous local motion and VERANDA bake](living.md). The yard atlas uses approximately 126 pixels per metre. The 860 m town sheet uses a filtered repeat of roughly 12 m. A chroma mask preserves existing paths and roads, shading the grass edge beside pavement. The normal map supplies a restrained baked relief term. Story uses its own lighting and UV pages. This adaptation does not import Town Drive street geometry, moving grass or its full URP shader. The new pages are local inputs, outside Git.

## Verification

IMPLEMENTED and VERIFIED in a private player. REVIEWED through matched frames and the supplemental camera reel. APPROVED FOR RELEASE remains open. No Editor rebuild, EditMode suite, manual steering, touch, console, WebGL or release approval. The review retains development stamps and input prompts.

Live Windows 1280 × 720 samples on AMD Radeon Graphics 0x15e7. The before build uses 4a837bc4 with its original ground pages. The after build uses the new face and finger solver and turf pages. Both use the same DEW player base, fitted family, motion pack and VERANDA town. The local dewlive.py runner uses automatic chapter starts with recording off, 14 s of warm-up followed by 10 s of wall-clock samples. Each row is a single run.

| Start | Frames | Mean fps | Median ms | p95 ms | p99 ms | Max ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Conversation before | 1530 | 153.00 | 6.72 | 8.44 | 11.06 | 30.24 |
| Conversation after | 1504 | 150.42 | 6.75 | 8.48 | 11.58 | 30.76 |
| Flight before | 1025 | 102.54 | 9.69 | 11.08 | 11.57 | 17.15 |
| Flight after | 1012 | 101.24 | 9.85 | 11.23 | 12.05 | 19.76 |

No sampled frame exceeded 33.33 ms. These short comparisons predate the final millimetre clearance change and are separate from the fixed 60 Hz recording. The alternate angles in Close-ups.mp4 use the same acting with review-only cameras. The 1,275-frame reel cuts from the room to the hands at 15 s. The main chapter keeps its story cameras.

The private full recording ran without an exception and reached the next chapter. It contains 21,002 frames at 1280 × 720 and 60 Hz with 48 kHz stereo. All five six-pair facial meshes initialized. Weight logs showed unequal sides for smiles, squints and three brow controls. A frown difference above the 1.5-point logging threshold was not confirmed. All five suits, seven flight rings and landing were logged. Automatic playback passes the manual yard and town choices without entering input. Wrist-vector error peaked at 1.2 mm in 1,868 fully closed flight samples, matching the previous take.

The local command for the flight samples is below. The recorder hook lives in artifacts/shoot/gloves.txt. The complete local automatic run used python artifacts/shoot/dewrecord.py full Hands --width 1280 after private compilation.

    python tools/story/check_glove_samples.py artifacts/shoot/Hands

| Metric on the same 28 poses and 224 directional samples | Before finger fit | After finger fit |
| --- | ---: | ---: |
| Median closest pair, mm | 1.41 | 1.55 |
| p95 closest pair, mm | 2.83 | 2.55 |
| Largest closest pair, mm | 2.93 | 2.73 |
| Possible overlap flags beyond 3 mm | 2384 | 2058 |
| Possible overlap flags beyond 8 mm | 106 | 58 |

The deeper flags fell from 57 to zero for Lyla and Maria, and rose from 49 to 58 for Paul and Lyla. Luke and Paul had more 3 mm flags, from 333 to 519, with zero 8 mm flags. This is a mixed result. Check Paul's left thumb and the small palm through the roll before accepting the fit. The visual review showed how the darker adult gloves hide the smaller fingers from the front. The supplementary reel uses reverse views as well. Lyla looks down at blocks in the extra shot, which limits the facial review for her.

The initial continuous take before the clearance correction was 307,381,677 bytes, SHA-256 5dda9dd09c0aeecb59baaff20e45deeb7ca963fcee86e62ffbf0dac3a7d65ece. The recording passed FFmpeg decode. The chapter remux preserved the audio and video hashes. Compare.html requires The Hum - Living/The-Hum.mp4 alongside the new folder. Matched views included the opening conversation, yard grip, first ring, the dialogue in flight and landing. The turf is most visible before takeoff. The two ground sheets match DEW at every vertex, normal, UV and index. Other geometry differs between the two branches.

## Final flight correction and delivery

A second Unity capture adds up to 4 mm of lining clearance for Paul and Lyla, 1.8 mm for Paul and Luke. It blends with the forward tilt. The private lift recording uses a frame offset of 12,186 from the full chapter. This offset matched takeoff, rings four through seven and landing. The pickup replaces frames 12,901 to 17,708 inclusive, from takeoff to the cut after touchdown. The rest of the picture and all audio are stream copies. Close-ups.mp4 shows the first fitting pass. The corrections apply as the family banks forward.

The following comparison uses only the 27 matching in-flight samples, 216 hand directions. The earlier table includes a pre-launch pose. Reproduce with artifacts/shoot/checklining.py and the local Hands and Lining samples.

| Metric | Wrist only | First fit | Final |
| --- | ---: | ---: | ---: |
| Median closest pair, mm | 1.39 | 1.56 | 1.60 |
| p95 closest pair, mm | 2.83 | 2.55 | 2.08 |
| Largest closest pair, mm | 2.93 | 2.73 | 2.25 |
| Flags beyond 3 mm | 2220 | 1928 | 1743 |
| Flags beyond 8 mm | 91 | 53 | 37 |

The remaining 37 deeper warnings are all on Paul and Lyla, equal to that pair's original count in these poses. The shallower flags for Luke and Paul remain above baseline. The final pickup's 1,592 wrist samples peaked at 1.0 mm error. Final finger clearance remains open for visual approval.

The delivered Downloads/The Hum - Hands/The-Hum.mp4 is 330,810,412 bytes. SHA-256 544e876572e25309de16164ee69e3a355f641fcb93b7281f4ce6e2a4da902b61. Verified full decode, all 21,002 frame timestamps, identical AAC packet hash, all 11 chapter start times, both cut boundaries, Edge playback and 11 comparison links at 390 and 1300 px layouts. The supplementary reel is 21.25 seconds. DEW received the texture compatibility results and player handoff.
