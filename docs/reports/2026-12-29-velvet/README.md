# VELVET · Shared hair and skin

December 29, 2026 · Dogfight and The Hum · SD-176, SD-185, DR-02 and DF-28

> go ahead and keep improving the hair and skin textures to make them more photorealistic. coordinate with the other session so the improvements carry over to the Hum too

**CONFIRMED** · Improve material realism for the five characters. The [previous direction on likeness and clothing](../2026-12-29-roster/README.md#tracking-updates) stands. These are the fitted, text-based Tripo models. No new family media, uploads, credit spend or recognition of people in photographs.

## One material for two environments

The [common reader](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Family/FamilyFigure.cs) from UNISON supplies the model, skin maps, rig, expression data and distance from the midpoint of the rest-pose eyes. It scales those coordinates consistently for adult and child models. This gives both scenes the same reference surface even when the head turns or an eyelid moves. The original low-resolution regions of the clothing and face atlas no longer determine the size of a pore or the direction of the hair.

[PortraitWeave](../../../tools/tripo/portrait_weave.py) generates a single 512 × 512 linear lookup. Red and green hold the slopes of recessed follicles. Blue adds pigmentation at different scales. Alpha carries fine strands, larger overlapping locks and loose hairs. A 36 mm skin patch and longer hair patches repeat with trilinear filtering and mipmaps. The shader treats the eyelids and lips separately and softens the pore response on the children. Reproduce with `python -B tools/tripo/portrait_weave.py --check` using Python and NumPy.

[PortraitSurface](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/PortraitSurface.hlsl) runs from the same [material shader](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources/CabinPortrait.shader) for both scenes. The comb follows a swept crown, a part and shoulder-length fall, short locks, a high tie or two bunches. The beard gets shorter strokes. The deformed surface determines the direction of two reflected bands. A first study showed abrupt changes at the temples, so the final chart transition uses a smooth approximation of the skull. The film and stills show the actual game shader.

The material responds to task lamps on the flight deck. In The Hum it uses spherical harmonics, the main light with shadows and local lights through the Universal Render Pipeline. The character also casts a shadow in that scene. The lighting approximations draw on [NVIDIA’s hair rendering study](https://developer.nvidia.com/gpugems/gpugems2/part-iii-high-quality-rendering/chapter-23-hair-animation-and-rendering-nalu-demo) and [The Coalition’s discussion of skin detail and backlighting](https://www.unrealengine.com/developer-interviews/the-coalition-dives-deep-into-the-tech-of-gears-5). Geometry and hair motion remain those of the existing models. Hair tips still have solid silhouettes and subtle detail disappears at a distance.

## Review in the Windows players

Launch `Fly-Velvet.cmd` on the Lenovo and press F4. Use WASD to walk, and the arrows or right drag to look. Maria operates the shield on the right. Paul pilots at the front. The local `Review.html` viewer has 16 views at matching camera positions, a magnifier, all five room close-ups, a side-by-side lighting comparison and a recording with five cuts. The comparison and its portable copy are under `artifacts/velvet` in the Dogfight worktree. The stills below come directly from the players. The cameras used for close inspection can get closer than the normal walk camera.

| Crew | Station | The Hum |
| --- | --- | --- |
| Paul | [Pilot's seat](paul-three-quarter.png) | [Room lighting](paul-room.jpg) |
| Maria | [Shield](maria-three-quarter.png) | [Room lighting](maria-room.jpg) |

Paul's previously painted side stripes now resolve into finer, swept strands. There is more texture along the lower jaw and chin. Maria's hair picks up separate highlights over her part and down her back. The change in skin is subtler, especially in the aisle. The nose and cheeks catch light differently and the face is less uniformly coloured. Bright highlights can still read as bands on the crown. The ends of Maria's hair, the children's eyes and the chunky locks on Luke still look sculpted. A future geometry pass should address those limits before claiming photographic results.

## Windows verification

The Lenovo 82XM used AMD Radeon integrated graphics, Direct3D 11, DogfightURP Ultra, render scale 1, Unity 6000.6.7f1. The player was built from the warmed local project with stamp `VELVET 4f0e3004`. The Family and Dogfight runtime, assets, tests and build notes matched `553eaedd`. I checked the project against the previous hashes after returning it to its original branch and restored DAYSTAR. All 1,534 files and the prior Git status matched.

- The standalone compile passed, as did 625 gameplay tests, 29 build stamp tests and 688 Unity EditMode tests, including texture import and material coverage. The lookup regenerated byte for byte. The final Windows build succeeded without a Cabin Portrait shader error.
- The first Editor attempt failed during material reimport with an I/O assertion. I restored the project and retried with fewer workers. To recover space I compressed scratch files, linked identical immutable copies from earlier local tests after checking their hashes, and trimmed temporary JPEG sequences from earlier captures after decoding the saved films. The films and original playable builds remain available.
- A separate private development copy of each player loaded the same observer (`9a8f93c2`). The game DLLs matched their respective unmodified builds. The ROSTER baseline was `805c6658`. The 1280 × 720 checks matched all 421 portrait-route and 770 inspection camera samples. The timing route used the normal camera.
- Visibility and tap events matched across all five characters in 756 recorded poses. The largest head or hand position difference was 0 mm. The maximum gaze vector difference was 0.
- The 47 samples from each inspection had the same median draws (58) and triangles (349,495). Both peaked at 156 draws and 548,806 triangles. Allocated texture memory changed from 433.91 to 434.25 MiB. Two extra portrait capture samples showed 435.25 MiB, a larger difference of 1.33 MiB during readback. The Windows build grew by 1,440,768 bytes. GPU time and display presentation intervals were unmeasured.

### Frame times

Matched runs used a fixed 60 Hz simulation and measured real elapsed time at the end of each frame. The builds had the same camera at all 3,600 samples in each pair. Real-time runs used the live game clock and can drift. All used 1366 × 768, a cap of 60 fps, 90 initial warmup frames and no recording. The route entered the cabin twice, walked to a station, operated it and returned. Capture and encoding ran separately.

| Windows run | Seconds | Frames | fps | Median ms | p95 ms | p99 ms | Slowest 1% mean ms | Max ms | >33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| ROSTER matched | 60.019 | 3600 | 59.98 | 16.66 | 17.59 | 18.18 | 19.37 | 32.17 | 0 |
| VELVET matched | 60.018 | 3600 | 59.98 | 16.67 | 17.47 | 18.12 | 19.34 | 31.72 | 0 |
| VELVET real time | 60.004 | 3599 | 59.98 | 16.67 | 17.55 | 18.14 | 19.71 | 34.67 | 1 |
| VELVET real time repeat | 60.005 | 3599 | 59.98 | 16.67 | 17.44 | 17.90 | 19.20 | 36.21 | 1 |
| ROSTER real time | 60.002 | 3599 | 59.98 | 16.66 | 17.55 | 18.13 | 19.45 | 36.30 | 1 |
| VELVET matched repeat | 60.015 | 3600 | 59.98 | 16.66 | 17.64 | 18.16 | 18.97 | 31.69 | 0 |
| ROSTER matched repeat | 60.013 | 3600 | 59.99 | 16.66 | 17.31 | 17.71 | 18.52 | 31.28 | 0 |

Neither matched pair had a frame over 33 ms. The p95 difference changed sign when I reversed the run order (−0.12 ms, then +0.33 ms). The two real-time builds used the same input. Only 228 of 3,599 camera samples matched exactly in the real-time comparison, so only the fixed pairs establish matched views.

Both live VELVET passes missed the zero-hitch goal on first entry at frame 55 (34.67 and 36.21 ms). Their second entries took 21.99 and 21.88 ms. No later frame exceeded 33 ms in either pass. Replaying ROSTER on the live clock after VELVET reproduced the outlier on exactly the same frame (36.30 ms on entry, 22.24 on return). ROSTER also had an outlier in [earlier tests](../2026-12-29-roster/README.md#player-timing). This transition cost predates the new shader. The measurements do not isolate the cause or establish a speedup. A fresh-start profile of first entry remains open. The previous material and reader are preserved at `03f2fa83`.

The [measurements](measurements.json) include the player stamps, observer and game hashes, camera matches, separate cabin times and frame outliers. The local film contains 960 frames at 60 fps with 48 kHz stereo over 16 seconds following 70 pre-roll frames. It decoded to completion. The local viewer passed an Edge check of every view, five side-by-side pairs, both slider endpoints, reset, zoom, movie seeks and a 390 px layout. I verified the portable review archive against all 39 source files.

## The Hum

Two optional exports meant to attach the new material to a private PALMETTO replay failed. Unity rejected both the compressed and uncompressed bundle as incompatible. No part of the final game depends on those exports.

I built First Contact directly with the UNISON session's 107 files from `73996616` and the six shader, texture and metadata files from `b8cf45e6`. All 19 import checks passed. The resulting Windows player `eba96bb9` uses the PALMETTO stamp from its base. All 151 packaged story files matched the source files byte for byte. The UNISON session verified that all five characters loaded the shared material. The separate [UNISON Story branch](https://github.com/paulmalmquist/space_dragon/tree/lenovo/shared-cast) keeps the civilian wardrobe and performance changes. The VELVET merge carries the shared material and base actor loader.

The initial room capture showed a dark sawtooth at the boundary between the neck and the separately dressed body. The flight suit's baked collar shading was visible above a civilian neckline. UNISON adjusted the vertex colours, materials and tangents in its own runtime. A further fitting pass aligned 613 shared points and bone weights. The close room stills were captured with the UNISON session’s final `448c60fd` Story and Family assemblies over the verified player. The dark serrated line is gone in these images. Warm room lighting still leaves some abrupt colour variation down the neck, most visibly on Maria. The five underlying head files and lighting masks, shader and detail map match the Dogfight sources.

The UNISON session also tested a clean player compiled separately from the same `448c60fd` sources. Nine snapshots between 26 and 326 seconds covered indoor clothing, the yard and the suit sequence. The player exited successfully. The UNISON session then recorded the full chapter with the shared material. The development capture and the playable build have different binary hashes, recorded separately.

UNISON timed its 1280 × 720 cast route after 160 initial frames, advancing the simulation at 60 Hz with no recorder. Of 3,356 measured frames, the 95th percentile was 7.71 ms versus KINSHIP's 7.84 ms. Two opening frames exceeded 33 ms with a peak of 88.34 ms. The 2,429 action frames had a maximum of 24.50 ms. This is a comparison across two whole revisions. It cannot isolate the cost of a material. These timings preceded the civilian clothing seam adjustment.

The final `448c60fd` repeat on the same route measured a 6.54 ms median, 8.19 ms p95 and 45.24 ms maximum. The transition at frame 160 was the only interval over 33 ms. Across the 2,429 action frames the p95 was 8.36 ms and maximum 26.02 ms. This uncapped, fixed-step room check at 1280 × 720 does not establish a full minute at the 1366 × 768 target.

## Tracking updates

- **VERIFIED** · Windows builds, matched cameras, five characters in both environments, test counts and timings above. Both live timing and room checks are reported separately from visual review.
- **IMPLEMENTED** · Keep this under SD-176 and SD-185 and the existing [Dogfight plan](../../plans/DOGFIGHT_PLAN.md). The [master list](../../plans/MASTER_LIST.md) tracks progress under DF-28. Story integration stays with UNISON. No change to controls, progression, motion rules, rewards or party selection.
- **REVIEWED** · ROSTER, the first VELVET study and the final close-up pass on the Lenovo, plus the indoor images received from UNISON. Source models and textures still limit realism. No likeness approval.
- **NOT TESTED** · Browser gameplay, physical controllers, touch, other graphics hardware or independent human assessment. No deployment or release approval.
