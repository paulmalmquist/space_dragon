# BEACON · See Play on the title screen

December 27, 2026 · TT-03, RV2, RV3-02

## What the player showed

[DAYBREAK WebGL #7](https://github.com/paulmalmquist/space_dragon/actions/runs/52057315100) used commit `963629259ce4`, Unity 6000.6.7f1 and 15 build minutes. Project usage reached 104 of 150, leaving 46 at that point. Chromium used SwiftShader. The script played all 11 beats of The Hum, paused and resumed in the living room, then restarted in flight before earning anything. The resumed player reported beat 8 at frame 32. The next reload kept Day 2 with one note and one piece. A third reload opened the playable map without a repeated sunrise or extra reward.

All [eight WebGL stills](https://github.com/paulmalmquist/space_dragon/tree/ccac039f587b3cba6f098e41f92e8d76362cdee6/docs/reports/clips/2026-12-27T05-14-15-067Z-DAYBREAK-Unity-WebGL-963629259ce4-first-contact) matched the downloaded player evidence byte for byte. The corner shows the scene, word, revision and engine. At 640 × 360 the title reported ready at frame 2 with Play covered by the automatic announcement. Its last line ran over the stamp. The flight still at five seconds shows the yard before takeoff. These are real defects in the review sequence despite a successful run.

## What changed

The local WebGL check requests `sdCapture=1`. That single launch skips the automatic announcement without marking it read. It keeps the corner stamp and F2. Normal players can pin the announcement with F2 and scroll long notes above the stamp. New browser runs require the unobstructed stamp, check the first playable beat after restarting and photograph the resumed flight after 32 seconds. Older exports have no stamp probe, so the runner allows their notice to expire.

**Verified outside Unity.** All 29 build note tests and 26 clip tests passed. The Editor reference build passed. The 14 WebGL assemblies compiled in the managed check and all six deliberate regressions were caught. Next check the title and flight against a fresh export. A software route check cannot establish hardware performance.

## Windows home benchmark

With the shared executable the benchmark looked for a home scene while the title was still the active scene. The explicit benchmark now bypasses the campaign, loads First Contact once and waits at most 60 seconds for the scene and its visuals together. Direct players keep their loaded scene. The benchmark rejects an offline recording clock and skips normal chapter startup, preferences and checkpoint writes.

Two launcher wiring tests, the Journey reference build and 14 simulated iterator cases passed. The latter included missing and stalled scenes, a bad output folder and both direct and shared launches. The [one-minute procedure](../../../tools/unity/benchmark-windows.ps1) still needs a focused physical Windows player. Keep the raw intervals on the Lenovo.

### Preserve the full minute

The benchmark formerly sorted and discarded the list after computing p95. It now saves all frame intervals in chronological order in the machine-local home report before sorting. Both direct and shared-scene simulated launches returned 3,601 intervals totaling 60.017 simulated seconds. A second calculation matched the reported p95. The 58 cloud tests include rejections for incomplete samples, the wrong camera, capped clocks and mismatched summaries.

The manual `home-check` run uses Direct3D 11 software rendering to exercise the same player entry point. It recomputes p95, prints only aggregates and discards the runner's temporary folder. Only a physical Lenovo run can settle FC-01.

## BEACON · Windows #5

[Unity Build Automation](https://github.com/paulmalmquist/space_dragon/actions/runs/52071619172) verified the shared title, chapter, Town Drive, Dogfight and credits on December 27. The export used [4c2b66fe2edc](https://github.com/paulmalmquist/space_dragon/commit/4c2b66fe2edc78f1b908e26c679f7662c8b5175e), Unity 6000.6.7f1 and 10 build minutes. That left 26 of the 150-minute project limit. The following checks all downloaded #5 again without starting a new build.

### Fixed views on the player

[Eight pictures on lenovo/results](https://github.com/paulmalmquist/space_dragon/tree/1b8776b3d4d195547774cf52ff9e05541310597e/docs/reports/clips/2026-12-27T07-12-26-737Z-BEACON-Unity-Windows-4c2b66fe2edc-slot-review) · [Windows check](https://github.com/paulmalmquist/space_dragon/actions/runs/52073445344) · [AI review](vehicle-review.json)

The first 1280 × 720 attempt failed its sedan frame check. The retry used the film runner's 960 × 540 window on Direct3D 11 WARP. A separate process loaded each original and its opt-in replacement. The scene reported the actual mount, subject ID and pivot. Both passes had to agree on the build GUID, camera, pose and subject. The candidate process failed closed on a fallback. Each pair passed, and the eight published PNGs matched the source hashes.

| Subject | Pixels changed by more than eight levels¹ | Blind result |
| --- | ---: | --- |
| Moving sedan | 22.97% | Both readers preferred the more rounded roof and integrated lights. |
| Moving SUV | 11.73% | Both preferred the arches, grille and lamps. The roof rack remains attached. |
| Moving van | 31.55% | Both preferred the minivan silhouette, long cabin and door detail. The bumper is close to the bottom edge. |
| First fighter | 16.60% | Both preferred the wing silhouette and layered metal. The rear is dark at this angle. |

¹ Mean-weighted RGB difference converted to greyscale before thresholding. This describes the image change. The review used the full images.

Two independent AI readers scored 10/10 each on the calibration exam, including reversed presentations. Each then assessed neutral views with the corresponding anonymous in-game pictures in both orders. The [workshop preview](https://github.com/paulmalmquist/space_dragon/actions/runs/52073445428) contains 16 image links. All matched the manifests, eight for BEACON and eight for AURORA. The branch preview leaves the live site alone. Across both sets the readers selected seven candidates and retained the original desk. No new assets, license changes, switched defaults or human approvals.

### Full-minute software reference

The [first run](https://github.com/paulmalmquist/space_dragon/actions/runs/52073245922) reached the desk but failed the display gate. On the [retry](https://github.com/paulmalmquist/space_dragon/actions/runs/52073537325), Windows reported that the player window had been limited to 1024 × 768 twice during startup. The runner sized only the foreground Unity window to 1366 × 768. The player independently required that size, focus, Direct3D 11, the detailed home and an empty checkpoint.

The uncapped minute recorded **169 frames, p95 379.91 ms, all 169 over 33 ms**. The software renderer misses the performance target. The recomputed p95 matched the player. All individual intervals stayed on that disposable machine. FC-01 still needs a physical Lenovo minute under the same display conditions. Leave the seven candidates off until the physical comparisons and remaining design gates pass.

## APERTURE WebGL 8

[Unity build and browser run](https://github.com/paulmalmquist/space_dragon/actions/runs/52073839898) · [Eight gameplay screenshots](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T07-37-10-062Z-APERTURE-Unity-WebGL-8774d5340173-first-contact) · [Source](https://github.com/paulmalmquist/space_dragon/commit/8774d5340173def0f22936f9c47a4e21e682a8b4)

The corrected title shows the entire Play button at frame 2. The bottom left of each picture identifies the scene, APERTURE, `8774d53` and Unity WebGL. The automatic announcement obscured one of eight views in #7 and none in #8. The new flight view shows the family crossing the water. All eight PNGs downloaded from `lenovo/results` at `55dbd739` matched the recording artifact byte for byte.

Chromium used SwiftShader at 640 × 360. The game paused and resumed in the living room and played all 11 beats. Three cold starts checked different saved states.

| Reload | What came back |
| --- | --- |
| Mid-flight | First playable beat 8 at frame 39 with zero pieces. The flight photo followed at 32.24 seconds of the beat. |
| After bedtime | Day 2 with one note and one piece. The sunrise card led to Space Blocks. |
| From Space Blocks | The map opened directly with the same rewards. The card stayed dismissed. |

The browser reported zero errors and zero requests outside the local player. This tests scripted capture. Scrolling the regular F2 panel and judging lighting on a physical display remain separate checks.

WebGL #8 used 14 Windows host minutes after rounding. Windows #5 had brought usage to 124 minutes. The new total is **138 of 150**, leaving 12 under the project stop. Reuse the existing exports for review.
