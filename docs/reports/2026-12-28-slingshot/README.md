# SLINGSHOT · Boarding choreography · December 28, 2026

## Scope and provenance

Paul asked for a visible release and recovery by the dragon, a physical pull and closer prone flight using the actual family suits and closed helmets. See the [decision](../../decisions/2026-12-28-boarding-choreography.md) and [controls](../../gameplay/SUBSYSTEM_TARGETING.md). This work extends the existing SD-164 and SD-182 lab. It leaves the default encounter switches and scene files alone.

- Branch `lenovo/slingshot` started at `887a65c0`. First choreography at `0103cf2e`. We included the orbital visuals and sound code through `e405ab3c`, revised the pickup at `a26c8868`, then merged the incoming `build/together` tip `86e2c6c1` into `76264326`. The glove correction is `afda55f8`. The first clean timing runs used that Windows source. The merge at `48a9b474` preserves the additional incoming WebGL argument guards through `31659347`, which leave the Windows paths unchanged.
- We reserved the Windows player after SALVO released the shared slot. A private copy of SALVO `b5f805f2` supplied the Unity 6000.6.7f1 Win64 development player and packed resources. The private Mono runtime was recompiled from the branch with Unity's compiler and the player's references. The original player and the warmed project were left in place. This is a mixed development preview. The SALVO stamp identifies its base. The two revised repair-completion and laser-overheat audio assets in the later source still need a normal Unity rebuild to reach this preview.
- The earlier CLOSE FLIGHT and QUICKSILVER footage shows an upright figure and an invisible handoff. The new films use the same lab actions with the SALVO environment. The armoured sill, sliding shutters, wrist lines and dynamic jets reuse game materials and shaders. The hatch and grips have no physics colliders. The visible wrist solve follows the moving ship, separate from the rule that checks relative speed and distance.
- The first recovery let the dragon turn under the camera while Luke was still on the grips. Keeping the dragon coasting through closure fixed that, but a full-throttle flyby then missed the firing window. The first Luke plate take logged one closed window. The ship now eases down to at most normal cruise during a large-craft sortie using the existing acceleration limit. The pilot's stored throttle, the 12-second exposure and the damage rules are unchanged.

## Windows review

The private takes use 1280 × 720, Direct3D 11, AMD Radeon Graphics. The film probe steps at 60 Hz and records the game mix in stereo at 48 kHz. The development input pilots generate keyboard and mouse events. They take the normal game path, including lock, B, steering, Space, return and the dragon's follow-up shots. These are assisted recordings. The game's own idle help stayed off. Film frame counts do not establish live performance.

| Take | What happened |
| --- | --- |
| Luke on the plate | B at 2.03 s, free flight at 3.48, landed at 8.48, opened the lock at 10.53, back aboard at 16.60. One sabotage and no expired window. Worst latch error during work was 4.87 cm. |
| Luna on the plate | The same steering dogleg landed at 8.48 s. Luna opened the plate at 9.93 and returned at 15.82. Worst latch error was 7.89 cm. Closed-plate clearance to her displayed hip pivot was at least 51.8 cm. The goo effect still uses the seam cue. |
| Flight and grip | The normal chase distance for Luna dropped from 2.25 to 1.38 m, for Luke from 3.29 to 1.93 m. The hips and helmet centres stayed in frame across 808 visible Luna samples and 855 visible Luke plate samples. Worst palm-centre distance to either bar with full grip was 1.2 mm across these two takes. These measurements track palm centres. Individual fingers were not measured. |
| Luke on the racer | The line caught at 68.70 m. Relative speed rose from 58.92 to 89.68 m/s during the take-up. He landed at 2.45 m/s relative to wraith-7 at 10.50 s, dismantled once at 12.55 and was aboard at 21.45. All 1,144 visible hip and helmet centres stayed in frame. Maximum full-grip error was 2.2 mm. |

The first racer pass exposed up to 5.29 mm of glove lift at full strain. We reduced the spine brace from twelve degrees to seven and repeated the skinned-mesh check against the same deck. Over 123 working frames, left and right shin clearance stayed at or above 0.544 and 0.563 mm respectively. Signed glove-to-deck distance ranged from −0.328 to +0.075 mm on the left and −0.269 to +0.136 mm on the right. Negative means a slight intersection. These are the rendered contacts. The independent rule pivot trailed the moving latch by up to 1.136 m during work. The deck pose compensates for this difference.

The lab still has placeholder large-craft geometry and no general hull collision avoidance. The return tests check the dragon's central body volume. They do not certify clearance from every wing or tail triangle. The plate is dark from below and the moving racer can be outside the frame as the tether first catches. In the racer take the camera sees the cable before it sees the landing surface. A debris flash briefly obscures the suit as Luke pushes away.

## Checks

The first clean timing runtime, with the original probe restored, had SHA-256 `18c2a9174a875a5bf1bab294d7a87ed1f2739b345da613655b81d000272d82f7`. The player GUID is `65c31ffc45ad486fbdd0d382fe96f323`. On the stock sabotage route the 60 fps pass delivered 1,164 timed frames at 59.98 fps, p95 16.96 ms and worst 20.52 ms. The uncapped pass delivered 4,443 at 228.46 fps, p95 5.99 ms and worst 25.04 ms. Neither had an interval over 33 ms. Both reached Aboard with one sabotage, no expired windows, no help and a destroyed heart.

The ordinary two-trip boarding probe initially completed, but missed the DF-16 camera deadline. The seat needed 2.0 s after the doors shut. The final change speeds the empty return only. Both trips then reached chase weight below 1% after 1.417 s. The repeated one-minute check passed with 3,599 frames, 59.97 fps, p95 17.03 ms, worst 23.57 ms, zero inactive samples and all 1,679 outside pivot samples in frame. It recorded one dismantle, a separate recall and both returns. Final local Dogfight DLL SHA-256 is `d81e289a6ab3d0a57683269da111b60c8449671b11452d2f25e4b29adf0bfd5a`. The films and large-craft timings precede this post-seal adjustment.

### Reproduction

In a Windows development player, set `SD_PHASE0_OUTPUT` to a new folder per run. Use `-largeCraft -phase0Probe -phase0Route sabotage` for the live pilot and add `-boardingUncapped` for the uncapped run. Add `-phase0Film -cleanHud -boardingSteer` for Luna's dogleg, plus `-lukePlate` for Luke. Use `-phase0Probe -phase0Route boarding` alone for the standard minute.

- Run `python docs/reports/2026-12-28-spanner/check.py --helmets <Luna-folder>` for the normal plate checks. Luke's plate run passed the route, latch and film checks without that option. The historical two-helmet check requires Luna to be preloaded, so it reports false on Luke's solo run. We separately verified the Luke SDH1 marker, absence of capsule fallback, and minimum hip clearance of 0.747 m below the closed plate.
- Run `node tools/phase0/boarding.mjs <boarding-folder>` to check the standard route and return time. The private racer recorder and per-frame palm observer are local review instruments. They were removed from the playable preview. The local folder `C:/Projects/sd-slingshot/artifacts/slingshot/` holds the traces, checks, launcher and three 60 fps H.264/AAC takes. `current/Boarding.mp4` is an 18.33 s edit, slowing the catch and plate pull to half speed. The separate takes run at normal speed.
- Managed compilation with `dotnet build tools/unity/dogfight-compile` passed with zero errors and warnings. The Win64 player compiler separately reported the existing obsolete lookup in DogfightAssetInspection and unused lastRoll field.
- `dotnet test tools/unity/dogfight-statetest` passed 521/521. The transfer tests include different statures and frame rates, high recall, recall during release, held carrier motion through sealing, retained throttle, held work and return to chase. Peak camera turn in the scripted 60 Hz transfer was 122.4°/s during launch and 75.6°/s during capture. The camera test covers one controlled route.
- Foundation passed. The three suit tests and three phase-zero boarding measurement tests passed.
- New Unity Editor build, EditMode, physical gamepad, direct human input, browser and device release checks were **NOT TESTED**. No change to the shared installed player. **Not approved for release.**

## Tracking updates

Route the [dated owner request](../../decisions/2026-12-28-boarding-choreography.md) to SD-164 and SD-182 with the SD-185 feedback work. The ledger, inbox, status, roadmap and master list remain with their shared writers. Record the Windows preview against DF-13 through DF-16, DF-20, DF-23 and DR-03. Keep the remaining family-specific work effects and final craft art open. Repeat the two launches and the racer deck measurements on the next combined Editor build.
