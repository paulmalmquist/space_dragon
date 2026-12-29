# Close third-person flight from the hatch

**December 28, 2026 · SD-164 and SD-182 · DF-15, DF-16, DF-20, DF-23**

[Steer Luna](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff/suit-flight.mp4) · [Guided flight](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff/sabotage.mp4) · [Racer catch](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff/racer.mp4) · [PERIGEE comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff/side-by-side.mp4) · [Measurements and hashes](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff/measurements.json)

**IMPLEMENTED** in [4d57dffa](https://github.com/paulmalmquist/space_dragon/commit/4d57dffa697f61f87dbf6b56ebf537f284a4b292), including [a4cb287](https://github.com/paulmalmquist/space_dragon/commit/a4cb2872e3b557a6fb22941debe12691656f2287), on top of the [SPANNER work](../2026-12-28-spanner/README.md) merged in `2ec0f497`. The [owner decision](../../decisions/2026-12-28-suit-flight.md) covers both fighters and the weak spot. Boarding, large craft and agile pull remain off by default.

## Try it

Start the Windows Dogfight with `-largeCraft`. Select the gold weak spot with the aim or brackets. Press **B** to deploy. Steer during the drop with **WASD** or the **arrows**. **R** speeds up, **F** brakes. In mouse flight mode, a fresh mouse movement also steers. Centre it and release the flight controls to resume tracking. Hold **Space** to work, or press **B** to recall. The tether, final dock and journey home stay guided. Control returns to the dragon at the hatch.

The encounter now reads suit controls before dragon commands. While the suit is in control, steering, work and recall cannot simultaneously trigger the dragon's rolls, wingman, spelling, weapon or repair actions. The pilot can turn away from the selected craft. The initial push clears the hatch even when climbing. The suit HUD follows the original latch, keeps the middle clear and points toward off-screen targets. The normal chase rig continues in the background.

## What changed on screen

In the first iteration, the camera followed Luna at 3.5 m but pulled back to a median 28.88 m on her return. In the final run, the median was **2.26 m in both directions**. The follow radius scales with head height from 2.25 to 3.5 m. The view eases onto the hands at the plate and widens at the hatch. No model, material, lighting, quality setting or game difficulty changed here.

In the steered take the keyboard turns right during the drop, turns left with throttle, then climbs while braking. It releases all steering before the final approach. The player recorded **62 frames** of steer or throttle. Compared at the same flight age, the paths separated by **34.78 m**. Both reached the same gold weak spot. All 882 outside suit centres in the steered take and 814 in the guided take projected inside the screen. Projection alone cannot prove visibility. In sampled frames the helmet, torso and boots were visible in flight, the hands rose under the plate, and the dragon came back into view before handoff.

## Verification

**VERIFIED** for the listed checks on the Lenovo. Unity 6000.6.7f1, Windows development build, AMD Radeon (TM) Graphics, Direct3D 11, Ultra, 1280 × 720 window. The upgraded local checkout was PALMETTO `a644fb24` plus the two flight changes, stamped `082e5ed2fd1759b173b8e2a7680ea7dced5d35bc` in the player. The Dogfight runtime and EditMode test trees matched `4d57dffa` exactly. Player GUID `6a9c48ca483b4a6faca2fd2254ea247c`, Unity build size 382,068,222 bytes before the separate suit files. Build settings restored. Restored the pre-existing DAYSTAR player and confirmed all 1,534 snapshot hashes and working-tree status after the review.

| Check | Result |
| --- | --- |
| Dogfight EditMode, `tools/unity/run-dogfight.ps1 -Action test` | PASS 533/533, including the original 520 cases and 13 new cases |
| Same tool with `-Action windows` | PASS. Helmet imports for both Luna and Luke confirmed in the player log |
| `dotnet test tools/unity/dogfight-statetest` | PASS 472/472 |
| `dotnet build tools/unity/dogfight-compile` | PASS, zero errors or warnings |
| `node --test tests/phase0-boarding.test.mjs` | PASS 3/3 |
| [Film comparison check](check.py) | PASS. Pass the guided and steered output folders in that order |
| Repository checks | Foundation and 18 reference checksums passed. Python discovery on the upgraded checkout had 117 passes, three symlink skips and one failure comparing a CRLF cabin SVG byte for byte. The committed LF copy matched after normalizing line endings. All ten cabin cases passed on that copy. The shared drawing was left unchanged |

Use a fresh `SD_PHASE0_OUTPUT` for each run. The ordinary route uses `-phase0Probe -phase0Route boarding` without `-largeCraft`. For sabotage use `-largeCraft -phase0Probe -phase0Route sabotage`, then separately add `-boardingUncapped` or `-phase0Film`. Add `-boardingSteer` to the film command for the input comparison. The review pilot uses Unity's virtual keyboard and mouse. It does not move the suit or change the target directly.

| Run | complete | lyla | sabotages | closedWindows | landedAt | sabotagedAt | Worst working gap |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| 60 cap | True | True | 1 | 0 | 7.13 s | 8.59 s | 0.07847 m |
| Uncapped | True | True | 1 | 0 | 7.16 s | 8.60 s | 0.07561 m |
| Uncapped repeat | True | True | 1 | 0 | 7.18 s | 8.62 s | 0.07355 m |
| Fixed 60 guided | True | True | 1 | 0 | 7.15 s | 8.60 s | 0.07730 m |
| Fixed 60 steered | True | True | 1 | 0 | 7.70 s | 9.15 s | 0.07693 m |

Luna opened the plate once and returned without in-game help. Every recorded working gap stayed under 0.12 m. The original [plate and turret checks](../2026-12-28-spanner/README.md#additional-weapons-check) used the earlier camera.

## Live pacing

Each entry uses stopwatch intervals after the 0.75 s warmup, excluding load and transition. Boarding uses the first complete minute. Sabotage runs through the two-second hold. The films use fixed simulation steps and supply no live frame times.

| Route | Load ms | Frames / s | fps | Median / p95 / p99 ms | Slowest 1% mean / worst ms | >33 ms |
| --- | ---: | ---: | ---: | --- | --- | --- |
| PERIGEE boarding 60 | 4310 | 3600 / 60.006 | 59.99 | 16.667 / 16.963 / 17.113 | 17.310 / 19.616 | 0 |
| SPANNER helmet 60 repeat | 5348 | 1070 / 17.842 | 59.97 | 16.672 / 17.175 / 17.518 | 17.956 / 19.734 | 0 |
| First close flight 60 | 8299 | 1067 / 17.924 | 59.53 | 16.675 / 17.217 / 19.678 | 30.904 / 61.475 | 4 |
| Final 60 | 6366 | 1069 / 17.840 | 59.92 | 16.681 / 17.259 / 17.506 | 19.530 / 28.156 | 0 |
| Final uncapped | 5461 | 3898 / 17.921 | 217.51 | 4.338 / 7.162 / 8.778 | 12.405 / 42.390 | 3 |
| Uncapped repeat | 5484 | 3793 / 17.926 | 211.59 | 4.455 / 7.171 / 8.687 | 10.313 / 24.483 | 0 |
| Boarding without flag | 5344 | 3594 / 60.006 | 59.89 | 16.672 / 17.226 / 17.623 | 19.943 / 33.962 | 1 |
| Boarding repeat | 5325 | 3593 / 60.004 | 59.88 | 16.675 / 17.260 / 17.715 | 20.553 / 35.758 | 2 |
| Boarding, isolated repeat | 5339 | 3596 / 60.004 | 59.93 | 16.670 / 17.263 / 17.781 | 19.550 / 26.922 | 0 |

The first close build `e57f71d5` had four long frames on the return at 11.136, 11.636, 12.165 and 12.371 s. Its no-flag minute passed at 59.94 fps. The final build passed the capped sabotage interval check. **FAIL** on three uncapped intervals at 1.066, 1.109 and 1.142 s (42.390, 33.192 and 35.453 ms) before deployment. The repeat passed. **FAIL** on one ordinary boarding interval at 48.261 s after both trips. The next minute had two more at 36.412 and 36.445 s (33.368 and 35.758 ms), also after the trips. The isolated repeat passed DF-16. Each ordinary run had one dismantle, one recall, zero in-game help and zero off-screen centres in 1,518, 1,517 and 1,518 samples respectively. These are observed timing misses. The cause is unverified. No claim of consistently hitch-free play.

## Films

All four H.264 files decoded end to end at 60 fps with stereo 48 kHz game audio. The solo films are 1280 × 720, with 18.45 s guided, 19.58 s steered and 32.82 s on the racer. The 1920 × 618 comparison holds the opening PERIGEE frame for 31 extra frames to line up the deployments. The shorter side holds its last frame with an end label. This comparison uses the guided sabotage sound and ends at 24.77 s. The game clock runs at 60 fixed steps a second for captures. Watch the steered take at 2–4 s and 10–14 s to see the new view on the way out and back.

## Wave three with Luke

[Watch the racer run](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-close-flight-4d57dff/racer.mp4) from the handoff. A local recording copy used the same gameplay sources with a development-only observer. A pilot flew the first two waves, then removed its input devices. I looked at live frames and placed the cursor through the review mouse at 3.12, 7.75 and 9.98 s. I pressed B and held and released Space through the review keyboard using local switches. No automatic aim, launch, combat pilot or scripted work commands ran in wave three. No health, pose, lock or route overrides. I let the suit track after launch. The steering exercise is in Luna's separate film.

| Active time | Observation |
| --- | --- |
| 9.72–12.37 s | Acquired wraith-7, pressed B and deployed Luke at 394 m. Helmet and full body visible from behind. |
| 18.53 s | Tether engaged at a measured 68.04 m after the step, closing at 59.92 m/s relative speed. |
| 20.18 s | Landed after 1.65 s, 0.53 m from latch, at 2.39 m/s relative speed. A clear pull followed by a gentle stop. |
| 20.20–22.23 s | Space advanced work. One dismantle. The shins intersected the raised panels, and the hands did not meet the deck cleanly. |
| 32.40 s | Ended aboard with full peak pull, one dismantle and no in-game help. |

This is an operator-directed recording with virtual input. It provides a recorded view of the mechanic and does not establish how it feels on a physical controller. The earlier assisted take, five-minute attempt and missed direct takes remain in the [original receipt](../2026-12-28-spanner/README.md). The local recording scripts are outside the project.

## Review limits and tracking updates

The pilot and operator films are technical checks. Human **REVIEWED** and **APPROVED FOR RELEASE** remain open. **NOT TESTED** in this pass are physical gamepad feel, WebGL, the retained prototype browser suite, the four optional alternate saboteur Editor takes and person-by-person hand contact. The unattended dragon remains vulnerable. Suit collision with arbitrary hull geometry remains open. The close camera does not fix the racer's knee or glove contact.

Per the [shared prompt rules](../../plans/astra/README.md#rules-every-prompt-shares) leave the planning queue, inbox, ledger, status and roadmap to their owners. Link Paul's December 28 wording in the [decision](../../decisions/2026-12-28-suit-flight.md) to the existing SD-164 and SD-182 entries. Record the Windows camera and steering evidence separately from human review. Preserve DF-17 and the racer deck issue. For a rollback, use the earlier [SPANNER build](../2026-12-28-spanner/README.md). The existing `-boardingOldMotion` comparison also changes braking and orbit, so it cannot isolate this change.
