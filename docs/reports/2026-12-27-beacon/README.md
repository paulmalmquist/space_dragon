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
