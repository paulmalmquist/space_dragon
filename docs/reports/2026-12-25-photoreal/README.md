# Lenovo quality pass · December 25, 2026

The [first-run receipt](../2026-12-25-lenovo/README.md) records the playable baseline on this same Lenovo. Work started from build/together d711e86 after integrate/story-to-build 5d4d031 was pushed locally on December 25. Unity 6000.6.7f1, Windows, integrated Radeon. All pictures, audio and players stay local. Checks use automatic rehearsals. Family play and release approval remain open.

## 0 · Dogfight

Rebuilt the Windows Dogfight from ff402e7 with the December 25 flight changes. Unity passed 379 of 379 tests. A development probe can exercise the three switches on the same binary. Timing and recording are separate.

First comparison, before the SD-155 update. The Web build also succeeded. Five unrecorded 64 s runs at 1280 × 720 all completed 8/8 action checks, approximately 60 fps, zero intervals over 33 ms. Independent films each completed four waves and restarted. Only the camera-off timed run reached a win before the clock ended. The others completed the timed rehearsal. Folder names are flight-time- and flight-film- followed by the switch bits. Each clip.mp4 and roll.jpg is local.

| Roll / camera / audio | Frames | p95 ms | p99 ms | Slow 1% ms |
|---|---:|---:|---:|---:|
| 111 | 3839 | 16.969 | 17.171 | 17.318 |
| 011 | 3839 | 17.019 | 17.240 | 17.396 |
| 101 | 3838 | 16.991 | 17.183 | 17.333 |
| 110 | 3839 | 16.977 | 17.098 | 17.237 |
| 000 | 3839 | 17.048 | 17.259 | 17.409 |

I reviewed roll sequences and listened to the mix in each. The softer roll entry and slight lean keep the horizon readable, the air rush fills the roll and the quieter cockpit cues are easier to distinguish from fire. The all-on mix averaged −23.7 dBFS versus −21.8 with the new audio off. No p95 regression, but these sub-millisecond differences are too small to establish a speed gain.

**Sonniss** — [Local GDC 2026 inventory and license evidence](../../../assets/source/audio/sonniss-gdc-2026/README.md) and [existing cue sources](../../../assets/source/audio/sonniss-gdc-2026/dogfight-cues-v002.json). Auditioned AEROJet_Blast Off Clean, AEROJet_Unidentified Encounter, AEROInt_Airplane Interior Small Plane Cruise Altitude Calm Flight 01 and WINDDsgn_Wind, Rush, Whoosh, Long x5 01. The first is already used as a surge. The second swells like a blast, the cruise is plainly a prop plane and the wind has a pronounced second tail after the roll. No better loop or one-shot found. No new samples, chime edits or license changes.

Remote 60fbc75 extended the plan during testing. A second build and comparison below cover propulsion and panels. The first three-bit run alone does not verify those additions.

## 1 · Scene generators

03deb0e adds independent SD_HOUSE_LOOK / SD_TOWN_LOOK selections, off unless full or lite. Per-scene cloned URP renderer and pipeline, Forward+, half-resolution SSAO in full and quarter with shorter shadows in lite, HDR grading, ACES, time-of-day white balance, vignette and flare. House adds five room probes, box projection, blending and 2048 soft shadows. The APV-only path requests graphics and checks fresh probe data, falling back to legacy lighting on failure. Ten tier checks added. Build and bake evidence follows separately. Space Blocks shares the house pipeline. Story still has its own renderer.

## 2 · Model connections

26f0cfa and 6c04856 connect eight slots through NightShiftSlots with separate static three-level prefabs and retain v0 originals. SD_NIGHT_MODELS=1 trials the eight without changing slots.json. Geometry and card hashes checked across 24 exports. Checked paint, wheel and lamp roles in the import logic and sampled the three vehicle roof surfaces. The trial SUV has 10 mm more rubber pad depth to meet its distant roof. Fighter replacement precedes wave scaling. Matched Windows model cameras use -nightShiftViews followed by an absolute, fresh local directory. No family save is used. Planned pairs are home.{sofa,tv,desk,shelves}, traffic.{sedan,suv,van} and dogfight.fighter.

Two fresh GPT-6 agent sessions independently scored 10/10 each in the Blender night-shift calibration. Each point requires both shuffled orders. Only anonymous local images and briefs reach the readers. This is automated visual review, not a family playtest.

## 3 · Four visual issues

3f1c8ce trials a mask over the permanent park lamp while driving and a continuation of the closed road and walk around a planted bend. It leaves drive limits and the imported van alone. SD_TOWN_FIXES=1. SD_LAUNCH_FIXES=1 trials a closer orbit chase with short-range sky bounce and a 320 ms media-clock dissolve over the running launch timeline. No change to flight physics or the dragon. Check road.png, turn-in.png, 07-LaunchLab.mp4 and 08-OrbitLab.mp4.

## 4 · Motion and pacing

83c16f7 adds SD_HOUSE_MOTION=1 and SD_TOWN_MOTION=1. Neither followed target is a Rigidbody. The house uses a CharacterController, the van already has a 60 Hz simulation. Changes include late damped follow, explicit cut handling, interpolated forecourt positions, grounded distance-based gait and pedestrian stride sampling. Expensive map, nursery and audio setup moves earlier. Verify load cost as well as play. Nine motion cases added. A separate 1366 × 768 mode measures through the first frame crossing one minute of play. Slowest 1% means the mean of the worst ceil(N/100) intervals. Pauses, boarding and cuts are separated and checked for stalls.

The combined code passed 59 Phase 0 checks and 669 managed cases with next.mjs --check. Local Roslyn also compiled five affected Windows runtime assemblies against installed Unity references. Native Unity runs, timings and blind decisions follow.

### Updated Dogfight · SD-155

Rebuilt first with the additional 60fbc75 engine and panel work from build/together, including the review-only five-switch selector in d633f66. Native and Web builds succeeded. Unity passed 383/383 cases in the Windows pass and again in the Web pass. These are the same tests, not 766 distinct checks. No Web gameplay claim.

Each bit is roll, camera, audio, engine states, panels in that order. Same native build 96ef7fe4770b42619903a0588e55c09b, 1280 × 720, 64 seconds. The second timing pass reversed the order. All 14 timed and 7 movie rehearsals finished with 8/8 action checks. W means the four-wave victory was also observed within that specific sample. A dash means no victory observed before the clock ended.

| Bits | p95 forward / reverse (ms) | p99 forward / reverse (ms) | Victory forward / reverse / film |
|---|---:|---:|---|
| 11111 | 17.042 / 17.038 | 17.186 / 17.239 | W / – / W |
| 01111 | 17.036 / 17.019 | 17.155 / 17.225 | W / – / W |
| 10111 | 17.041 / 17.030 | 17.239 / 17.158 | W / W / – |
| 11011 | 16.969 / 16.986 | 17.103 / 17.098 | – / W / W |
| 11101 | 17.045 / 17.035 | 17.224 / 17.174 | – / – / – |
| 11110 | 16.994 / 16.972 | 17.189 / 17.085 | – / – / W |
| 00000 | 16.984 / 16.967 | 17.114 / 17.177 | – / W / – |

I watched the roll sequences and listened to all seven mixes. The panel seams and orange highlights are visible with no pink shader failure. The boost shots show a bright blue-white core. The first all-on pass had a 41.90 ms frame at index 128. No other interval exceeded 33 ms. Hold panels for the next build. Removing them improved p95 on both passes, bringing mean p95 to 16.98 ms, even with all off at two decimals. With all five on, disabling audio also improved p95. Check audio separately without panels before final selection.

Local files are flight-time-*, warm-*, flight-film-*/clip.mp4 and roll.jpg, plus boost11111.jpg, boost11101.jpg and boost11110.jpg. The first hidden-window fighter capture gave three black frames and a ReadPixels warning despite exit 0. Discarded. Visible retry produced real near, rear and orbit shots. 88f021c now rejects blank captures. Individual slot and global rollback are honored at build time outside explicit trials. 06e8530 bakes the runtime room dressing and seven practical lights on an isolated copy.

Additional checks before SD-155 landed included 499 JS tests, foundation, 62 Python cases (2 skipped) and all 18 reference checksums.

## 5 · Windows evidence

**Baseline**. fcd581e street, 46b1c89 house. These differ by the isolated house fixture only. Unity initially caught three stale test calls after the slot API change. Fixed the test calls. The interruption test then tried to open a second scene beside an unsaved one (88/89). Isolated that test in a preview. No game scene or user work was saved to resolve it. The broad Launch runner also saw that test fail even though its own 14 passed.

| 1366 × 768, all off | Tests | Checks | 60 s frames | p95 / p99 ms | >33 | Slow 1% ms | Route frames | Route p95 / slow 1% ms | Load / memory |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| House | 89/89 | 5/5 | 22945 | 3.99 / 4.79 | 2 | 5.77 | 35973 | 3.88 / 5.43 | 2.94 s / 305 MiB |
| Street | 153/153 | 1/1 | 6206 | 12.18 / 13.70 | 1 | 15.20 | 30170 | 12.09 / 14.03 | 4.46 s / 591 MiB |

Completed both autopilots and the separate movies. The house had 33.63 ms at launch and 41.62 ms at the computer, plus a 45.08 ms cut. The street had 63.36 ms at 22.33 s driving plus an 88.07 ms transition at 166.02 s. House tour uses the 15 named markers in 01-First-Contact.mp4 plus 0.4 s. The 17 original PNGs are in 20261226-014304-376 beside the separate movie data. The fixed drive views are 1280 × 720 as in the original recorder, both timing runs are 1366 × 768. All 20 baseline model-camera images captured. The shelves close-up is very dark.

### Launch and orbit · select both fixes

46b1c89. Launch passed 14/14 Unity cases after the fixture fix. Two unrecorded routes and two separate recordings passed all seven launch and thirteen orbit checks per pass. 1280 × 720. Launch p95 3.68 → 3.72 ms (8648 → 8519 frames), orbit 3.00 → 3.43 (27650 → 24461). Zero frames over 33 ms in either run. The larger lit dragon costs 0.43 ms at p95. No motion-speedup claim. Files are 07-LaunchLab.mp4 and 08-OrbitLab.mp4 from both takes.

Both blinded readers chose the revised view in both orders for all four sequences. These are time-ordered frame samples, not family play or real-time headset review. K and T explained their choices as follows.

| Sequence | K | T |
|---|---|---|
| Entry | The deck brightens gradually despite brief double shadows in frames 8–9. | The ground brightens smoothly despite brief ghosting around the posts. |
| Exit | The sky darkens and the wings deepen in color gradually across frames 3–6. | The planet emerges over several frames without a sudden jump in wing color. |
| Orbit | The dragon stays near center as the wing highlights shift through the bank. | The closer camera keeps the wings and tail distinct through the steep bank. |
| Bank | The closer view keeps the spine and wings readable against black space. | Highlights reveal the spine and wing edges against black space. |

Both fixes selected for the next default build. The video and the live pad are still different shots. A post and a double shadow remain briefly visible during the dissolve. Best view so far is the bank against dark space about 35 seconds into the orbit take.
