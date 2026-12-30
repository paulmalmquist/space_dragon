# The Hum · Veil

December 30, 2026 · SD-194 · lenovo/seated over [Glint](glint.md), b7c4f354

## Scope

Paul requested realistic eye reflections, hair and the pending mouth shading fix. SEATED coordinated with SWEEP, GRADE and OSCAR. After SWEEP released the shared player, SEATED used the ledger and the Local\SpaceDragonPhase0 mutex for private launches. The base is the existing private GRADE copy, 423cd644, with the fitted family, Glint skin and motion, and local scenery. Original GRADE unchanged. No Editor, paid assets, asset scripts or uploads. Unity 6000.6.7f1 Windows player on Radeon (TM) Graphics. The tested instrumented Story DLL has SHA256 9c236be45f8b6890477fa50f57eca099eefd7a461e14d00ebc5a0e77e89ba29a.

## Asset review

Unity CLI 1.4.0 reported current. Checked unity-cli.md and common-workflows.md. Asset Library searches filtered to free included eye cornea specular and hair strand texture. The [Time Ghost Character](https://assetstore.unity.com/packages/3d/characters/time-ghost-character-characters-2024-303238) Eyes_Cornea result was a separate 11,776 triangle model. The [o3n UMA](https://assetstore.unity.com/packages/slug/102187) long hair result was a low-poly skinned prefab. Neither includes this cast's fitted eye apertures or hair anchors. Kept the current crew and used the CC0 [MakeHuman system eye maps](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html) from Glint. No external face generation.

## Implementation

**Eyes.** The offline bake preserves the old iris maps and adds unlit versions without the painted reflections. StoryRig.Optics separates the existing UVs into two halves of a 256 × 160 page per actor. Each visible highlight is projected from the half-vector between the light and camera relative to that eye. StoryLook supplies the key and active actor lamps after camera placement and the light callbacks. The TV and fill have wider highlights. Separate blink weights attenuate each eye. UV compensation lets the iris move under a highlight. The response fades for small projected eyes. This is a spherical-cap approximation. It does not trace occlusion from room geometry, simulate refraction, or capture an image of the entire room. It adds texture updates on the CPU. The original iris path remains available without the additional maps.

**Hair.** Retained the existing comb direction and varied the highlight pattern both along and across groups of strands. The three RGB channels of the packed skin and hair map match Glint exactly. Alpha percentiles 10, 50 and 90 changed from 45, 103, 162 to 40, 96, 152. The new directional shapes follow head rotation with damped motion. Only free ends move, capped at 6 mm on Maria and 9 mm on Luna and Lyla in local mesh space. Short hairstyles retain their anchors. There is no strand collision solve.

**Mouth.** The HOM1 enamel strip samples part of the wardrobe atlas. Applied light attenuation to those head vertices only. A constant shadow helped Paul's resting mouth but darkened Luke's teeth too much during speech. The final version uses jaw and vowel cues, lip closure and projected size to select one of 13 shade levels. It changes vertex colors only when a step changes. No dialogue or viseme timing edits.

## Reproduction and asset checks

The local review scripts and crew data stay outside Git. From sd-seated in PowerShell, use the matching two MakeHuman source files from the Glint receipt. The baked iris, cornea and weave PNGs go to the private player's StreamingAssets/Story folder alongside the Satin skin maps.

    $r = '../sd-floorplan/unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/Resources'
    python tools/story/portrait_detail.py artifacts/shoot/brown.png artifacts/shoot/brownlight.png "$r/PortraitWeave.png" artifacts/shoot/VeilDetail
    python tools/story/check_portrait_enamel.py "$r/TripoCrew"
    python artifacts/shoot/veilmesh.py
    python artifacts/shoot/veilbuild.py
    python artifacts/shoot/veilclose.py compile
    python artifacts/shoot/veillyla.py compile
    python artifacts/shoot/veilclose.py run
    python artifacts/shoot/veillyla.py run
    python artifacts/shoot/veilrecord.py full Veil --width 1280
    python artifacts/shoot/veilfilm.py

PASS for byte equality of all five page rebakes and installed files. Both fallback iris maps match Glint. The mesh probe found 561 vertices per eye for each performer, no eye indices shared with the face and no triangles crossing eyes. The left blink controls negative chart X and the right controls positive X. Verified each assigned eye aperture remains within its own UV region at full gaze travel. No eye vertices in the loose hair masks. The independent brightness check matched 66 enamel vertices for Paul, 77 for Maria, 90 for Luke, 112 for Luna and 99 for Lyla. All five runtime counts agree.

## Unity review

The runner used automatic input with save writes disabled. PASS for the complete chapter through end-full, all 21,002 frames and 11 chapter markers. Same event frames as Glint including automatic missed-yard and missed-town-selected branches. No runtime exception found in the film or detail logs. Offline capture took 441.02 seconds including startup, separate from live frame times.

All five actors bound the new corneas. The instrumented log recorded the screen, fill, floor lamp, pod, yard lights and directional key contributing highlights. The sample reports a stamp before eyelid clipping and does not prove every stamp was visible. The three hair controls stayed inside their limits in 20-frame samples. Paul, Luke and Maria used the complete 0–12 enamel range. Luna and Lyla reached 11. All 27 matching post-solve pairs in the glove probe had zero maximum difference from Glint in the world positions of the recorded vertices.

Matched Unity frames reviewed at 21, 108, 270, 294 and 338 seconds. In the matched detail shots Luke's teeth remain visible during an open vowel at 1.33 seconds and the bright line is subdued at 1.98. Paul still has a narrow edge where his lips part at 4.85. The difference is easier to see in the matched portraits than wide shots. The loose ends respond to turns but the large locks and eye shapes remain stylized. No photo or likeness approval.

Local output in Downloads/The Hum - Veil, with the adjacent Glint folder used for Compare.html. The private harness scripts include veilfit.py, veilstats.py, veilportraits.py, veildetail.py and checkveil.cjs.

| Item | Result |
| --- | --- |
| The-Hum.mp4 | 350.033 seconds at 1280 × 720, 60 Hz, stereo. SHA256 fd7b55eff3895dc9c4c553ff90f304f33a4f86cb4c2540a3fa6e99741a20dc9d. Stream hashes preserved after adding chapters. Compressed audio matches Glint. |
| Chapter-1.html and Compare.html | All 11 chapter links on each page passed Edge playback checks with desktop and narrow layout checks. |
| Portraits.mp4 | 12.5 seconds with four synchronized portrait views and audio. |
| Close-ups.mp4 | 15 seconds including Lyla's separate block angle. |
| Detail.mp4 | 30 seconds, 900 frames at 30 Hz. Silent 400 × 360 crops from both close-up recordings presented side by side at half speed. No generated intermediate frames. Labels confirmed despite the FFmpeg font configuration warning. |

## Live timing

Run python artifacts/shoot/veilmeasure.py then python artifacts/shoot/veilstart.py. Each automatically controlled private player run starts from the same scene for each version on the same hardware. Room and flight use normal cameras. Close-ups repeat the room with the diagnostic camera on both takes. Each launch warms for 14 seconds then measures 10 seconds, excluding film instrumentation and video encoding. The managed Story sources and hair page switch together. Glint uses its prior baked iris maps. Logs and individual samples stay under artifacts/shoot/PerfVeil.

The post-film pass (trimstart.py, PerfTrim) skips offscreen head updates with a 25 cm margin, uses SetPixelData for the RGBA32 page and gates the new behavior on the optional eye maps. Instrumented Story SHA256 4b0e04097c653f9db3898c57e693655a282c68a1f4fbbf9592e0da4d70d4126d. The full film precedes this optimization. Repeated the 750-frame dialogue diagnostic. Both compressed video streams matched SHA256 a68c079ec13ad6f3c49220084305400274916679f37a7dc3e5436e2580957ffc with decoded SSIM 1.000000 across all channels.

1280 × 720, values in milliseconds except FPS and sample count. Zero frames exceeded 33.33 ms in each sample.

| View | Version | Frames | FPS | Median | p95 | p99 | Max |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Room | Glint | 1559 | 155.8 | 6.75 | 8.23 | 10.72 | 25.25 |
| Room | Film | 1347 | 134.7 | 7.26 | 8.87 | 10.81 | 29.38 |
| Room | Final | 1530 | 153.0 | 6.66 | 8.64 | 10.39 | 25.25 |
| Flight | Glint | 1032 | 103.1 | 9.62 | 10.90 | 11.80 | 19.28 |
| Flight | Film | 939 | 93.9 | 10.72 | 12.11 | 12.69 | 18.88 |
| Flight | Final | 948 | 94.7 | 10.69 | 12.13 | 12.83 | 17.97 |
| Dialogue | Glint | 1630 | 163.0 | 5.62 | 8.64 | 10.45 | 27.89 |
| Dialogue | Film | 1398 | 139.8 | 6.98 | 8.96 | 9.78 | 27.01 |
| Dialogue | Final | 1497 | 149.7 | 6.11 | 8.70 | 9.80 | 27.10 |

The final pass recovered some throughput. Flight and dialogue are still slower than Glint. Profile texture uploads over longer runs before integration. The 1366 × 768 minute target, other hardware, manual play, fresh Editor build and EditMode tests remain untested. Private player evidence only. No approval for release. Rollback uses Glint sources and maps without the new optional pages.
