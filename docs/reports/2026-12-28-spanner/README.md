# SPANNER · Sabotage and the racer

**SD-182 · December 28, 2026 · Windows development review**

Luna stays below the armour, opens it once and gets home. The worst measured working gap was **7.9 cm** against a 12 cm limit. The close view shows the helmet and both arms. A player still needs to judge the contact and the pull.

[Watch Luna open the plate](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-spanner-6962cc7/sabotage.mp4) · [Watch the racer](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-spanner-6962cc7/racer.mp4) · [PERIGEE beside SPANNER](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-spanner-6962cc7/side-by-side.mp4) · [Measurements and hashes](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-28-spanner-6962cc7/metrics.json)

[Prompt 25](https://github.com/paulmalmquist/space_dragon/blob/lenovo/spanner/docs/plans/astra/25-subsystem-targeting.md) · [DF-18 through DF-23](https://github.com/paulmalmquist/space_dragon/blob/lenovo/spanner/docs/plans/MASTER_LIST.md#g5--dogfight)

**IMPLEMENTED** on [6962cc77](https://github.com/paulmalmquist/space_dragon/commit/6962cc772c440c8cab108c93c10bce841f1a6604). **VERIFIED** for the named Windows checks on consolidated `a644fb24bd22e3faf4a203409bd101c27f80ed8f`. Both feature switches stay off. The PALMETTO stamp identifies the newer combined player. A later section records the earlier SPANNER builds. All times are active seconds unless otherwise noted.

## Close flight follow-up

Paul asked for direct control of the member and a close third-person view after these takes. The [new Windows flight](../2026-12-28-close-flight/README.md) covers the drop, a deliberate change of course and the return to the hatch. The original measurements below refer to the earlier camera.

## Helmet run

Unity 6000.6.7f1, Lenovo, AMD Radeon (TM) Graphics, Direct3D 11, Ultra, 1280 × 720 window. Player GUID `102955d3993149d4b9b179844cf31746`. Unity reported 382,060,527 bytes. The suit pack is copied after Unity builds and includes 783,651 bytes of helmets. All four pilots recorded a Lyla scan, Luna working without help and a return aboard.

| Route | complete | lyla | sabotages | closedWindows | landedAt | sabotagedAt | Peak cling during Sabotage | Gold gone |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 60 cap | True | True | 1 | 0 | 7.10 s | 8.55 s | 0.07892 m at 7.554 s (60 samples) | 15.81 s |
| 60 repeat | True | True | 1 | 0 | 7.11 s | 8.56 s | 0.07258 m at 7.557 s (60 samples) | 15.86 s |
| Uncapped | True | True | 1 | 0 | 7.11 s | 8.55 s | 0.07329 m at 7.568 s (180 samples) | 15.73 s |
| Fixed 60 film | True | True | 1 | 0 | 7.13 s | 8.58 s | 0.07848 m at 7.583 s (60 samples) | 15.93 s |

### Live pacing against PERIGEE

Same graphics settings and pilot routes as the previous pass below. Live stopwatch samples after the 0.75 s warmup, excluding load and transition. Compare the first boarding minute with PERIGEE directly. Sabotage covers a different, shorter activity. Fixed-step film does not establish live performance.

| Route | Load ms | Frames / seconds | fps | Median / p95 / p99 ms | Slowest 1% mean / worst ms | >33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| PERIGEE boarding 60 | 4310 | 3600 / 60.006 | 59.99 | 16.667 / 16.963 / 17.113 | 17.310 / 19.616 | 0 |
| Boarding without flag | 5351 | 3598 / 60.010 | 59.96 | 16.671 / 17.215 / 17.532 | 18.427 / 27.574 | 0 |
| Sabotage 60 | 5443 | 1065 / 17.790 | 59.86 | 16.660 / 17.189 / 17.490 | 21.563 / 57.339 | 1 at 1.884 s |
| Sabotage 60 repeat | 5348 | 1070 / 17.842 | 59.97 | 16.672 / 17.175 / 17.518 | 17.956 / 19.734 | 0 |
| PERIGEE uncapped | 4316 | 14205 / 60.002 | 236.74 | 4.126 / 5.259 / 6.016 | 6.675 / 12.353 | 0 |
| Sabotage uncapped | 5399 | 3136 / 17.713 | 177.05 | 5.329 / 7.947 / 9.220 | 10.548 / 21.649 | 0 |

**PASS** for boarding with the switch off. Neither the framing nor the sequence regressed. Zero of 1,517 outside samples left the screen. One kill by dismantling, another flight recalled, both back aboard with no assistance. **FAIL** for one live pacing interval by the 33 ms threshold on initial deployment. **PASS** for the same executable on repeat. The single launch hitch remains a risk. The uncapped run was slower than the earlier SPANNER run. The two builds were measured hours apart with different player content, so this cannot be attributed solely to the helmet geometry.

## Watch the plate

- **0.00–1.95 s**. The pilot cycles from port to starboard to gold. The continuous rise takes 21 fixed steps, or 0.35 s. The reticle reaches full lock at 1.95 s. It passes over both shields for 0.05 s during reacquisition at 14.05 s. The pilot sends bracket presses, so this does not isolate flicker with a stationary aim. Every fully locked sample in all four runs selected gold.
- **1.97–7.13 s**. Luna leaves the hatch, leans forward and accelerates at 2.65. She is small at first. The camera eases under the craft. The landing beat begins at 6.22 and the state registers contact at 7.13.
- **7.58–8.58 s**. Both arms reach up to the plate. The pink suit and opaque wraparound visor stay visible. The rendered suit pivot is at least 0.518 m below the closed plate during the work. The simulated latch remains within eight centimetres. No obvious rebound or main hull crossing appeared in sampled images. All four runs kept the pivot at least 4.16 m behind or below the main hull on the way in, using its initial aft extreme (Z = 287.5) and lowest belly plane (Y = −31.5) during the forward turn. Finger contact across every frame remains unverified.
- **8.58–15.93 s**. The plate swings away and Luna leaves. The first hit reduces the gold at 14.53 s. She is back aboard at 15.55. The last hit drops the gold at 15.93, with about 4.65 s to spare in the first opening.

## Watch the racer

The pull reads as a smooth rush into a soft landing. Luke is small against the sky until the last part of the approach, so the instant the tether catches is hard to see. At 15.98 s his shins disappear into the raised panels and his hands hover above the deck. An enemy lock notice occasionally crosses his helmet. The mechanical catch worked. The pose needs another look.

| Film time | Observation |
| --- | --- |
| 2.63–6.13 s | Lock on wave three's wraith-7. B requested at 6.12. Luke deploys with his closed red helmet. |
| 13.40 s | The tether engages within the 70 m range. After that step the gap is 68.10 m and relative speed is 59.61 m/s. |
| 15.05 s | On the racer 1.65 s later, 0.55 m from its latch at 2.60 m/s relative. Work starts immediately. |
| 17.10–27.12 s | One dismantle followed by the return. Peak pull 1.00, one fewer hostile, aboard at the end, no in-game help. |

**Assisted capture.** A local copy of the development player used a replacement review pilot and recorder compiled with the same gameplay sources. The pilot cleared two waves, steered and aimed at a live racer in the third. I requested B after lock and Space after deployment via two file switches. The recorder sent B while locked and held Space during work through Unity's test keyboard. The log's `direct=True` refers only to those two operator requests. No position, target health, tether or progress overrides. Neither local observation script ships with the player. The clip starts on wave three. The recorded event time can trail the pilot's loop counter by one step.

**Direct mouse attempts.** The other session took over from the pilot on wave three with the pilot devices removed. Take one locked at 10.48 s, but native key taps did not reach the player. Take two locked at 10.30 s and deployed Luke at 13.20 via the B switch. Focus was lost at 16.02 with 266 m still to go. Take three locked racers at 18.37 and 27.95 without deploying. The requested uninterrupted hand-played racer take remains open.

### Film checks

All three H.264 files decoded at 60 fps with a 48 kHz stereo game mix. The two solo takes are 1280 × 720. Sabotage runs 18.40 s (1,104 frames), the racer 27.68 s (1,661 frames). The comparison is 1920 × 618, 24.72 s (1,483 frames), with SPANNER audio. The original PERIGEE boarding film (SUNBEAM `ea3c2e5`, SHA-256 `93f7e92ec1533359bed8300263d6249ad32fc6b85de4f9893d7a7097459210bd`) holds its opening frame for 28 extra frames to align its launch at frame 90 with SPANNER at frame 118. The right side holds its labelled last frame for 6.32 s as PERIGEE finishes. Playback speed is unchanged.

## Additional weapons check

A development-only recording script used the same Windows player files and gameplay, with the normal pilot replaced by a sequence of key and mouse events in an isolated copy. It recorded laser endpoints, the moving plate, gold health and the turret shot list. Its purpose was to test the closed armour and let an opening expire. It deliberately stops firing before the kill. No health, lock, time or position fixture was used.

| Time in that run | Evidence |
| --- | --- |
| 0.00–0.38 s | Six right bracket presses selected port shield, starboard shield, heart, port turret, starboard turret and engine. Six left presses reversed the order and wrapped. The reticle moved with the switch. The largest single recorded local step was 1.19 m. |
| 1.33 and 1.88 s | The turrets each had an opportunity to fire. Two shots recorded before deployment, zero during 806 outside samples, including 685 in range. |
| 1.95 s | Two laser endpoints probed as deflections on the closed armour. Gold stayed at 60. Spark appearance is still a visual review item. |
| 8.59–9.06 s | One sabotage. The plate opened past 95%. |
| 14.54 and 14.72 s | Gold health went from 60 to 52 to 44. |
| 20.61–21.59 s | One window closed. Health stayed at 44 with no help. The plate settled within 0.05% of its closed position. |

The main sabotage film uses the supplied pilot, which first fires on open gold. The measurements above are from a different run. They establish deflection and retention separately from footage of the kill.

## Why the helmet version looks different

Paul asked on December 28 to use the characters already made and clarified “No faces use helmet”. For this Dogfight check [6962cc77](https://github.com/paulmalmquist/space_dragon/commit/6962cc772c440c8cab108c93c10bce841f1a6604) pairs the articulated chapter suits with the five closed [SD-163 workshop helmets](https://github.com/paulmalmquist/space_dragon/blob/lenovo/spanner/docs/plans/HELMETS_BRIEF.md). Only the existing skeleton is read from the character file. The rendered parts are armour, weave, suit lights and helmet. No head mesh, family photos, face textures, everyday Tripo outfits or new likenesses. Under the closed visor there is no face to show. Lyla’s pearl is provisional. This treatment is confined to the enabled lab. The normal boarding route and Story keep their current appearance.

On the [earlier capture](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-spanner-e2e235a/sabotage.mp4), inspect 7.25–8.58 s. The old suit pivot was as much as 5 cm inside the closed plate for 81 frames, even though it stayed clear of the main hull. The latch is 0.50 m beyond the gold surface and the outer face of the plate is 0.55 m beyond it. The old camera lost the body behind the plate. A small numerical cling distance alone missed this.

The new pose hangs the hips below the latch, raises both arms and brings the work cue to the surface. The plate swings aft with less downward travel. The same camera orbit eases underneath the large craft and above the racer at docking. An initial preview put a HUD notice across the visor, so the final camera sits farther back. These changes affect presentation. The position used for boarding, the 70 m tether, work rates, hit rules and lock thresholds are unchanged.

Blender 5.2.1 LTS ran in an isolated background process. The existing workshop script supplies each mesh and its solid colour, metallic, roughness and emission values. Run `blender -b --factory-startup --python-exit-code 1 -P tools/helmets/boarding.py` from the repo root. The export bakes thickness into a rigid mesh in metres about the head pivot, with Unity +Z forward and +Y up. It carries zero bones or textures. The helmet follows the articulated suit in the player. URP Lit uses opaque materials, smoothness from one minus roughness and a small base glow for the dark side. No further lights, shadow, LOD or render-scale changes.

| Helmet | Triangles | Bytes | Detail |
| --- | ---: | ---: | --- |
| Luna | 8,744 | 157,803 | Pink shell and rounded pods |
| Luke | 9,128 | 164,611 | Blue jaw, red shell and gold collar |
| Paul | 8,560 | 154,384 | Red brow line |
| Maria | 8,456 | 152,469 | Violet collar |
| Lyla | 8,560 | 154,384 | Pale scanner line |

## Direct input observations

Five minutes 42 seconds in the 60 fps capped Windows build at `e2e235a5` with only `-largeCraft` and window/log arguments. Three attempts with computer-operated controls, no pilot or scripted combat. Times below are approximate elapsed wall time. This is an input check. A human playtest remains open.

| Time | What happened |
| --- | --- |
| 0:06–0:14 | Part markers clustered against the dragon. Tried a bracket step and B. No deploy confirmed. |
| 0:36–1:03 | Steering moved the aim. A cyan lock at 422 m showed a fighter and the boarding prompt. A B attempt did not produce a confirmed boarding. |
| 1:51–2:12 | A wheel step showed a distant gold padlock. Hull reached zero and the restart worked. |
| 4:14–4:26 | After the second restart, blue and gold markers were visible on the right of the hull. The orange engine and locked gold could be distinguished. |
| 4:52–5:42 | Reacquired fighters. No confirmed shot sequence into closed gold and no wave-three racer on this pass. |

Fighter fire and incoming warnings continue during boarding. The film does not identify the source of every bolt. The separate weapons check above covers the rules that the direct flight did not reach.

## Checks and reproduction

The first SPANNER build used Unity setup, EditMode and Windows. The second used EditMode and Windows. Both recorded 515/515. The first attempt after fitting the helmets ended in an Editor crash during asset import, before an XML result. The PALMETTO session consolidated the changes and released the queue. I resumed on the upgraded checkout. Its Dogfight runtime, Editor code, EditMode fixtures, recorder and StoryData match `6962cc77`. The lower-left corner now reads **PALMETTO a644fb2** because the later consolidated build carries that code word. Its Town Drive and Story changes remain in place.

| Check | Result and evidence |
| --- | --- |
| `tools/unity/run-dogfight.ps1 -Action test` | PASS 520/520, zero skipped. 12 LargeCraftStateTests, 7 LargeCraftSabotageTests, 4 AgileCraftPullTests, 36 unchanged Boarding cases and 5 WorkshopHelmetTests. |
| `tools/unity/run-dogfight.ps1 -Action windows` | PASS. Development, settings restored. All five helmet exports present in the Windows StreamingAssets. |
| Boarding control | `-phase0Probe -phase0Route boarding`, no large craft flag. Check with `node tools/phase0/boarding.mjs artifacts/spanner/boarding-4`. |
| Sabotage | `-largeCraft -phase0Probe -phase0Route sabotage` as is, then with `-boardingUncapped` only, then with `-phase0Film` only. |
| Trace check | `python -B docs/reports/2026-12-28-spanner/check.py --helmets` followed by the output directories. Rejects missing, nonfinite, negative or excessive working gaps, contact inside the plate, equipment fallback, incomplete routes, incorrect film cadence or a live interval over 33 ms. It checks the pivot and log, not animated fingers. |

Each route runs `SpaceDragonDogfight.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720` with the arguments above and a new empty absolute `SD_PHASE0_OUTPUT` and `-logFile` in it. To try the feature directly, launch with `-largeCraft` alone. Omit the flag to restore normal boarding. No tuning asset changed.

The local launcher is `C:\Projects\sd-spanner\artifacts\spanner\Play SPANNER.cmd`. It starts the preserved Windows development player in `SPANNER-PALMETTO` with the lab enabled for that session. It contains no racer or plate recording overrides. The prior DAYSTAR player is back in its original location. I verified the shared checkout’s original status and 1,534 file hashes before handing the slot to the next session. The films and metrics are on `lenovo/results`. The gameplay source is on `lenovo/spanner` for integration into `build/together`.

The foundation checker, three boarding suit tests and three JavaScript boarding analysis tests passed. The Python foundation suite had 21 passes and one skip because symlinks were unavailable. These cover repository consistency and file formats.

The Lenovo’s `sd-phase0/artifacts/unity` holds the EditMode XML files ending in `205159-624-13572`, `205905-264-5532` and `012710-272-22832`, and Windows logs ending in `205240-728-24692`, `205937-234-5532` and `012843-959-22832`. The last set has a December 29 UTC filename. Player traces are in `sd-spanner/artifacts/spanner`. The earlier review-only racer recorder was based on `213f2978`. It steered to a real third-wave racer and queued B and Space on operator requests through Unity’s test keyboard. Luke caught it and dismantled it once. This was an assisted control recording.

## Tracking updates

SD-182 remains CONFIRMED direction. The encounter, timing and presentation are PROPOSED. SD-163 supplies the closed helmet designs for this lab check. Lyla’s colour remains OPEN. The updated rows are DF-18 through DF-23 and the associated gap (now 39 after concurrent edits). No campaign, save, unlock, story or deployment change. The other session’s later choices and the normal boarding comparison remain intact.

**NOT TESTED** in the Editor with the optional four alternate sabotage roles, on another device, in a browser, with a controller or with a headset. Five mesh checks do not establish which member feels most floaty. No isolated GPU timings, texture allocations, draw counts, sustained device result or speaker audition. Human **REVIEWED** status is pending. **APPROVED FOR RELEASE** has not been granted. No cloud build or deployment.

## Earlier builds and failures

These results predate the new helmets. The film links at the top show the current work.

**IMPLEMENTED** on [26003f14](https://github.com/paulmalmquist/space_dragon/commit/26003f144497abb4af6fbc725a06bf7a142179d7). [81fdebd1](https://github.com/paulmalmquist/space_dragon/commit/81fdebd10858cb46ad57899874975e8dcf9a5a1a) also sets the sabotage recorder to the same 60 pictures and 48 kHz game mix as boarding. The original pilot set the simulation to 60 Hz while the recorder expected 30. First build GUID `171da5a4e686436eb3ec6f0489c8e36c`, 371,589,799 bytes.

Unity setup passed, 515/515 EditMode cases passed, and the Windows build succeeded. Boarding without the switch completed one unassisted dismantle and one recall with 0 of 1,518 outside samples off screen. The first sabotage runs defeated the craft, but failed the 0.12 m latch check. All five had one Lyla scan, one Luna sabotage, zero windows closed and no help.

| Original run | Land / open (s) | Worst gap during Sabotage | Frames over 33 ms, active seconds |
| --- | ---: | ---: | --- |
| Hidden 60 | 7.09 / 8.54 | 0.516 m | 90.52 ms at 1.948 |
| Hidden uncapped | 7.19 / 8.63 | 0.146 m | 79.24 ms at 1.936 |
| Windowed 60 | 7.11 / 8.56 | 0.566 m | 83.52 ms at 1.948 and 40.44 ms at 6.981 |
| Windowed uncapped | 7.19 / 8.63 | 0.239 m | 81.96 ms at 2.013 |
| Fixed 60 film | 7.13 / 8.58 | 0.730 m | No live timing |

The first two measurements used a hidden window. That uncapped run reached 559.52 fps, so the comparison uses the visible player. Bringing the original 60 Hz window forward overlapped the second slow frame. Every live run had a stall on launch.

In the scene, the flyer followed the previous position of the moving latch. The test had already moved the craft first. Also, Luke's suit was ready at startup but the first deployment loaded Luna's suit. [e2e235a5](https://github.com/paulmalmquist/space_dragon/commit/e2e235a59fb5a8a928d515dd2eb25c51f6448cef) brings the scene into the tested order and loads the selected saboteur's suit during initialization only when the large craft is enabled. Neither change adjusts a threshold, trajectory, input or camera setting.

### Windows verification on e2e235a5

**VERIFIED** in Unity 6000.6.7f1 on the Lenovo. Windows development player GUID `a338775aa64048518f8ec387c0e7c70f`, 371,589,835 bytes per build receipt. Settings restored. AMD Radeon (TM) Graphics, Direct3D 11, Ultra, windowed 1280 × 720, no quality overrides. SPANNER and the short commit were visible in the lower left. The two large-craft switches were zero in scene tuning. No mission or save change.

| Route | complete | lyla | sabotages | closedWindows | landedAt | sabotagedAt | Peak cling, Sabotage only | Gold gone |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 60 cap | True | True | 1 | 0 | 7.15 s | 8.60 s | 0.07743 m at 7.602 s (60 samples) | 15.97 s |
| Uncapped | True | True | 1 | 0 | 7.16 s | 8.60 s | 0.07325 m at 7.617 s (231 samples) | 15.92 s |
| Film, fixed 60 Hz | True | True | 1 | 0 | 7.15 s | 8.60 s | 0.07700 m at 7.600 s (60 samples) | 15.97 s |

All three finished Aboard with Luna and `helped=False`. Cling measures the simulated member position against the current latch. Every working sample is below 0.12 m. This is independent of whether the camera shows the hands.

### Earlier frame pacing

Live stopwatch intervals only, after a 0.75 s pilot warmup. First complete minute of boarding and the entire shorter sabotage segment through the two-second hold, excluding load and transition. [PERIGEE baseline](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-perigee/README.md) is the SUNBEAM-stamped `ea3c2e55` boarding route. Different activities and sample lengths limit comparisons.

| Run | Load ms | Frames / seconds | fps | Median / p95 / p99 ms | Slowest 1% mean / worst ms | >33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| PERIGEE boarding 60 | 4310 | 3600 / 60.006 | 59.99 | 16.667 / 16.963 / 17.113 | 17.310 / 19.616 | 0 |
| SPANNER boarding 60 | 4612 | 3597 / 60.004 | 59.95 | 16.670 / 17.094 / 17.366 | 18.440 / 45.949 | 1 at 1.065 s |
| SPANNER boarding repeat | 4401 | 3599 / 60.005 | 59.98 | 16.668 / 17.081 / 17.376 | 17.690 / 21.113 | 0 |
| SPANNER sabotage 60 | 4484 | 1077 / 17.953 | 59.99 | 16.667 / 17.055 / 17.261 | 17.613 / 20.148 | 0 |
| PERIGEE boarding uncapped | 4316 | 14205 / 60.002 | 236.74 | 4.126 / 5.259 / 6.016 | 6.675 / 12.353 | 0 |
| SPANNER sabotage uncapped | 4543 | 3891 / 17.916 | 217.18 | 4.458 / 5.855 / 7.253 | 8.681 / 13.364 | 0 |

Without `-largeCraft`, both rehearsals matched the PERIGEE sequence. One dismantle, one kill, a second deployment and recall, no assistance and no missed suit centres (0/1,518 and 0/1,519). One interval missed DF-16 on the first pass during stamp inspection. A repeat with no window interaction passed. The original PERIGEE times differ because the current branch also includes the subsequent boarding changes.
