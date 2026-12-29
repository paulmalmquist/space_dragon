# CANOPY · Pilot seat and target tracking

December 29, 2026 · SD-185 · DF-27 · Unity Dogfight · `lenovo/canopy`

![Windows flight with three numbered contacts and the Tripo fighter on the panel](tracks.jpg)

## Flying from the seat

Chase remains the default. Press **V** or click the right stick to move inside or back. On Windows, `-cockpit` starts and restarts in the seat. Hold L2 and click the right stick to center aim. The view switch takes 0.35 seconds, with a 0.25 second guard and an immediate switch in reduced motion. Boarding takes priority and returns to chase. Pause freezes the switch. Restart clears selections and tags.

| Action | Keyboard and mouse | Controller |
| --- | --- | --- |
| Pick a contact | Wheel or brackets | Hold L2 and tap L1 or R1 |
| Add or remove a numbered tag | Y | L2 and Triangle |
| Fire on lock | Enter or middle click | Square |
| Fire a charged beam | Space | Triangle |
| Pick a part with `-largeCraft` | Alt and wheel or brackets in the seat, plain wheel or brackets in chase | Keyboard |

**IMPLEMENTED** · Three numbered tracks show role, remaining health, intact front shield and threat. Amber marks the pick, mint the missile lock. The lead circle predicts where the selected contact is moving during visible bolt travel. Both wing ray tests still resolve at trigger time. A shot on a tagged ship can queue another tagged contact with an existing spare charge. It needs a fresh lock within range, cone and line of sight. A view change, pause or new selection cancels the follow-up. Tagged targets also take priority during normal word-beam acquisition. Typing leaves combat live.

The panel reads hull, drive, weapons, boost, speed, missile charges, lock progress, laser recovery and the word prompt. The existing eight-second room tone fades in the cockpit. No added damage, charges or automatic aiming. The proposed heat mechanic, Maria's shield arcs and cabin stations remain separate work.

## Visual reference and assets

**REVIEWED** · [Flight reference at 7:09](https://www.youtube.com/watch?v=yGSkCalsisU&t=429s) through 7:21. The raked framing, glimpses of the horizon through side glass, dark structure and low illuminated instruments informed the composition. All geometry here is original or from the project's Tripo account. No video frames, logos or game assets from the reference were imported.

- The pressure frame and wells share one procedural mesh. Both articulated grips share another. The seat camera sits 1.25 m aft of the brow, with a 1.2 m seated eye height. Optical framing adapts to the lens and screen. The seat does not change the dragon's collision sphere, sockets or skeleton.
- The actual Tripo E01–E04 distant meshes are borrowed for the live identification display. The two sill consoles share a new Tripo model, generated from text with HD v3.1, standard triangles and 2K texture. Task `01a2c200-0b2c-774d-a616-d9d2b776cb3a`, model `01a2c201-68ee-77f5-974a-f6b1a844bd0d`. Export SHA-256 `53cffe6604795acdf7ecda89fa4f210b4e51941f8125f67cd50dc401c9191c27`. Use `node tools/tripo/cockpit-rail.cjs artifacts/canopy/rail.glb` after installing repository dependencies. The packed file reproduced byte for byte, with 4,932 vertices, 5,572 triangles and a 1,024 square texture in 331,566 bytes.
- BLOOM owned the suit, tether and armor plate in a separate worktree. I passed that session the separate Tripo pressure plate GLB. Each of the two text generations has a documented reference cost of 20 base credits plus 10 texture credits. Account-specific usage was unavailable.

## Checks

**VERIFIED** · Reference compilation passed. All 567 combined standalone state tests and 29 build note tests passed. The 19 new cases cover target selection, eligibility, limited charges, tags, view motion, reversal, reduced motion and controller edges. For the scalar seat blend, peak acceleration at 60 and 240 Hz was 71.76 and 85.02 per second squared. The ratio is 1.185. Repeated reversals at the guard gave 92.82 and 105.78, ratio 1.140. Both meet the M2 limit of 1.25. These are motion tests, separate from actual frame intervals.

### Combined Windows build

**VERIFIED** · The Dogfight runtime, tests, combat resources and notes at `9aa99652` including BLOOM were transferred to the existing warmed Unity project at `71492b13`. Editor 6000.6.7f1 reported 628 of 628 Dogfight EditMode tests passing in `dogfight-editmode-20261229-140257-790-12352.xml`. StandaloneWindows64 build succeeded at 14:05 UTC. The game DLL matches between the clean build and the copy with a separate capture observer (SHA-256 `8a9a67722d68185209c6840880216877ef69027456e7776830d1cc59a48e3de8`). DAYSTAR, the original branch, working status and 1,534 original hashes were verified after restoring the shared project.

The first Editor crashed during glTF texture import under low disk space. The next attempt ended without results. Duplicate immutable player assets were consolidated after matching hashes, and the runner was limited to one import worker and two job and shader workers. The first completed suite exposed a 150.7°/s turn on the 240 Hz hatch departure. The final shared aim now turns at most 125°/s during that phase. The same test measured 125.0°/s departure and 86.1°/s capture, with all 394 eligible frames showing the port and no suit misses. No thresholds were relaxed.

**REVIEWED** · Windows DX11, AMD Radeon (TM) Graphics, Ultra, 1280 × 720. Fixed 60 Hz virtual device inputs with the same flight controls on both routes. Over 395 frames the largest difference in ship position was 0 m. In the matched zoom frame the reticle is in the same place, the selected contact stays on the glass, and the sunlit switchboxes stay below the aiming lane. The planet occupies less of the frame from the seat.

| Chase, frame 216 | Cockpit, frame 216 |
| --- | --- |
| ![Chase zoom](chase.png) | ![Pilot zoom](cockpit.png) |

| View | Turn frame 115 | Zoom frame 216 | Roll frame 343 |
| --- | ---: | ---: | ---: |
| Chase draws / triangles | 230 / 555,746 | 249 / 559,930 | 224 / 552,340 |
| Cockpit draws / triangles | 234 / 120,770 | 232 / 124,178 | 211 / 115,192 |

**VERIFIED** · Two separate live 60-second scripted routes, cap 60, no recording or screenshots, 90 warm-up frames. Each produced 3,599 intervals, no pauses or lost focus. Sampled wall intervals in ms follow. The cockpit p95 was 0.127 ms higher. Neither route exceeded the SD-167 33 ms limit.

| View | Median | p95 | p99 | Slowest 1% mean | Max | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Chase | 16.668 | 17.433 | 17.898 | 18.351 | 21.945 | 0 |
| Cockpit | 16.680 | 17.560 | 17.959 | 18.451 | 21.669 | 0 |

- The clean player's large-craft sabotage route reported Lyla scanning, Luna landing at 7.92 s and opening the plate at 9.81 s, one sabotage, zero closed windows, success and return aboard. No assistance.
- Earlier private Windows previews used a SALVO shell and the new runtime. A three-contact fixture took one Enter at frame 235, spent a charge and followed with the second missile after the next acquisition by frame 326. A separate fixture left the seat at frame 128, ignored V during transfer, showed Luke flying with the camera fully following by frame 240 and accepted recall. Virtual gamepad checks covered R3, L2 with each shoulder and L2 with Triangle, without triggering a roll. Keyboard checks covered pause, resume, restart, immediate reduced-motion switches and hull recovery.
- The combined player's local 15.5 s film contains 930 frames at 60 fps and stereo game audio. It shows V at 2.00, 10.10 and 12.45 s, three tracks, zoom and laser taps. The film's missile inputs did not acquire a valid shot. The ripple was verified separately. Encoder output decoded end to end, peak −9.0 dB. Recording time is excluded from the live timings.
- The Editor's combat audition loaded and captured 32 cue labels including the paired burst, 60.523 s stereo at 48 kHz. Pause, mute and reset each took three active combat voices to zero. The separate audio session has the audition WAV and cue offsets for listening.

### Local evidence and limits

Under `C:/Projects/sd-flyer/artifacts/canopy/`, open `Fly-Cockpit.cmd` to start in the seat with the compact chase layout, or `CANOPY-Windows/SpaceDragonDogfight.exe` for ordinary chase startup. `CANOPY.mp4`, `match.json`, `times.json`, `plate/run.json` and `audition/run-20261229-140527-640Z/` retain the local evidence. The probe and virtual controls are separate from the playable build.

**NOT TESTED** · Physical controller, other GPUs, WebGL, VR, touch, human comfort and family play. The smallest panel lettering needs a player readability check, especially at smaller resolutions. This is a local development build.

## Tracking updates

Paul on December 29, 2026, CONFIRMED under SD-185 and DF-27, “go ahead and do the cockpit view for the dogfight. use that video for visual reference and use tripo where you can. coordinate with the other sessions” and “tripo mcp now connected to this app”. Keep the broader four-view item open until cabin stations and their switches have evidence. No story or save change. No release approval.
