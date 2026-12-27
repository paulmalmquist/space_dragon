# Lenovo Windows run · December 25, 2026

SD-154 · [Get it playable](../../plans/astra/1-get-it-playable.md) · integration checkout fast-forwarded from `d51f877` to `d9d1006f5a718b3be785348088b1b75c642c0471`. Windows 11, Lenovo 82XM, Radeon integrated graphics, driver 31.0.21914.9003, Unity 6000.6.7f1, Node 24.15.0. One Editor at a time.

**IMPLEMENTED** Desktop shortcut to `Play Space Dragon.cmd`. **VERIFIED** After `node tools/phase0/next.mjs --fresh`, the menu listed all six December 21 builds. Choosing 3 via the shortcut opened the archived Arena in a responsive window. The archive and evidence remain under `Space Dragon players/2026-12-25-d51f877` beside the checkout. The shortcut tries newer successful receipts first.

Native checks use `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes Dogfight`, then `node tools/phase0/next.mjs --run`. Local evidence root is `artifacts/phase-0-review`. Only summaries go to Git. FPS counts Unity updates in unrecorded runs, excluding pauses and transitions. Films are independent rehearsals. Family play and physical controllers are NOT TESTED. No human REVIEWED status or release approval.

## Windows results

- **Dogfight** BUILT, receipt aba44af6313c · 371/371 Unity checks · run 20261225-224342-163-34812. Native rehearsal and timing pending.

- **Dogfight Web** BUILT, receipt ba43856bd4bb · 371/371 Unity checks · run 20261225-224342-163-34812. Browser play NOT TESTED in this pass.

- **Dogfight** unrecorded autopilot check failed. 1280x720, 3835 frames in 63.98 s, 59.9 fps, p95 17.00 ms, p99 17.22 ms, 2 over 33 ms.

- **FrontDoor** FAILED, build did not complete · no separate EditMode suite · run 20261225-230535-355-43696. Three launches . No timings.

- **FirstContact** BUILT, receipt 5b46e0019602 · 66/66 Unity checks · run 20261225-230535-355-43696. Native rehearsal and timing pending.

- **TownDrive** FAILED, build, tests and 17-view movie did not complete · Unity count unavailable · run 20261225-230535-355-43696. Check the movie log.

- **LukePlayground** BUILT, receipt 0def5d54f61c · 10/10 Unity checks · run 20261225-230535-355-43696. Native rehearsal and timing pending.

- **LukeArena** BUILT, receipt 3c1450a2060d · 9/9 Unity checks · run 20261225-230535-355-43696. Native rehearsal and timing pending.

- **RelayRun** BUILT, receipt 46e3c067b8b9 · 6/6 Unity checks · run 20261225-230535-355-43696. Native rehearsal and timing pending.

- **LaunchLab** BUILT, receipt f1a4ebfb94ea · 14/14 Unity checks · run 20261225-230535-355-43696. Native rehearsal and timing pending.
- **OrbitLab** BUILT, receipt f1a4ebfb94ea · shares LaunchLab · run 20261225-230535-355-43696. Native rehearsal and timing pending.

- **FirstContact** unrecorded autopilot finished (5 checks). 1280x720, 39010 frames in 86.89 s, 449.0 fps, p95 3.61 ms, p99 4.33 ms, 1 over 33 ms.

- **LukePlayground** unrecorded autopilot finished (7 checks). 1280x720, 20241 frames in 76.13 s, 265.9 fps, p95 5.20 ms, p99 5.72 ms, 0 over 33 ms.

- **LukeArena** unrecorded autopilot finished (11 checks). 1280x720, 21492 frames in 69.34 s, 309.9 fps, p95 4.11 ms, p99 4.77 ms, 0 over 33 ms.

- **RelayRun** unrecorded autopilot finished (17 checks). 1280x720, 12618 frames in 66.92 s, 188.6 fps, p95 7.11 ms, p99 7.87 ms, 0 over 33 ms.

- **LaunchLab** unrecorded autopilot finished (7 checks). 1280x720, 8195 frames in 23.92 s, 342.6 fps, p95 3.86 ms, p99 4.40 ms, 0 over 33 ms.
- **OrbitLab** unrecorded autopilot finished (13 checks). 1280x720, 25377 frames in 62.01 s, 409.3 fps, p95 3.31 ms, p99 3.76 ms, 0 over 33 ms.

## What the first run showed

- First Contact passed an additional reload rehearsal. Map returned with pod 1, installed 0, notes 0. Complete returned with 1, 1, 1. All 15 view markers arrived in order. In 01-First-Contact.mp4 the dark opening, moving between desk and pod, matching shapes to number keys, sorting out the cubby and changing floors on the overhead map look likely to need adult help.
- Arena passed again in 04-Lukes-Arena.mp4. I inspected the recording from hub to pickup in one-second steps and checked the 11 action outcomes. In the opening, Dad's marker competes with the pickups. The first climbing wall and the swing release take timing. At about 25–30 seconds the wall hides the small hero. T changes meaning with distance. The aerial dive needs a second key during a brief window. In the yard Dad stops following, and the player nearly disappears against the dark floor. The cone edges and the last pickup are easy to miss. These are AI observations and possible sticking points, not child play notes.
- Dogfight won four waves with 12 kills but failed the repair check. The weakest system finished at 86 and the pilot waited for less than 76. No repair was observed. The validator correctly declined the film. The fix uses ordinary Tab and digit inputs for any eligible damage. It leaves player rules alone.
- Both Story and Town Drive stopped on the same shared-settings guard. The previous pipeline reference did not survive scene generation. Fix `6ab27b4` saves its Unity object ID and keeps the original guard. The patch also adds an unload test and desktop controls. Four Windows-script tests and four isolated C# compiles passed. Unity rerun pending.
- First Node launcher attempt inherited PowerShell 7 module paths and Windows PowerShell could not find Get-FileHash. Retrying with the normal Windows PowerShell module path for that process fixed preflight. No profile or power-plan edit.
- `node tools/phase0/next.mjs --check` passed 58 Node checks, 667 managed tests, simulations, parity and compile checks. The Python foundation, unittest discovery (62 run, 2 skipped) and inventory of 18 references passed. `npm.cmd run check` passed 498 Node tests and the build. I stopped its browser portion after two cases under memory pressure. GitHub [game](https://github.com/paulmalmquist/space_dragon/actions/runs/51852253266) and [controller](https://github.com/paulmalmquist/space_dragon/actions/runs/51852253277) runs passed on the initial revision.

## Affected players only · 6ab27b4

The first run completed six timings and six films from the first five successful players, counting Orbit separately. The archived local path is `Space Dragon players/2026-12-25-d9d1006`. Those five players are unchanged. After `node tools/phase0/next.mjs --fresh` the menu still selected them. The subsequent command is `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FrontDoor,TownDrive,Dogfight -UseRecordLauncher`, followed by separate `node tools/phase0/player.mjs` calls for Dogfight time, TownDrive time and Dogfight film. Results below supersede the three first-run failures only where successful.

- **FrontDoor** BUILT, rehearsal did not complete · no separate EditMode suite · run 20261225-233853-201-35704. Three launches FAILED. No timings.

- **TownDrive** BUILT, receipt b0eb499574ca · 149/149 Unity checks · run 20261225-233853-201-35704. 17-view rehearsal completed. Timing pending.

- **Dogfight** BUILT, receipt 597f9eed105b · 371/371 Unity checks · run 20261225-233853-201-35704. Native rehearsal and timing pending.

- **Dogfight Web** BUILT, receipt fa3bbdae89ac · 371/371 Unity checks · run 20261225-233853-201-35704. Browser play NOT TESTED in this pass.

- **Dogfight** unrecorded autopilot finished (8 checks). 1280x720, 3835 frames in 63.96 s, 60.0 fps, p95 16.98 ms, p99 17.09 ms, 2 over 33 ms.

- **TownDrive** unrecorded autopilot finished (1 checks). 1280x720, 32108 frames in 247.19 s, 129.9 fps, p95 11.66 ms, p99 12.79 ms, 0 over 33 ms.

## Desktop and recordings · VERIFIED for the three requested games

On December 25 I opened the Space Dragon desktop shortcut separately three times, selected **2** Town Drive, **3** Arena and **4** Dogfight with Enter, checked each new window was responsive and closed it. All three returned to the menu and Q exited with code zero. Arena opened from the d9d1006 archive. Town Drive and Dogfight opened from the 6ab27b4 checkout. This checks the launcher. The full routes below used the **automatic Windows rehearsals**. No family playtest is claimed.

- **Town Drive** completed walk, boarding, drive, turn, nursery, recovery, return walk and reboarding. The unrecorded run passed. The separate 8,341-frame movie and all 17 fixed views passed the runner. I inspected 02-Town-Drive.mp4 from door to return in three-second steps. Likely hurdles include the separate door and van presses, releasing W to start or leave the stop sign, the driver-side walk and the changing viewpoint. Around 43 seconds a street sign covers much of the chase view. A small speed limit, P while moving and navigation text compete with steering. At about 150 s the road edge gives little warning of the turn. Parking needs a stop and F. The bright object in aisle 55 helps, but the change from driving to following, collecting and returning takes different inputs. The movie ends back on the road, not back in the house.
- **Dogfight** now won all four waves with two repairs in both the unrecorded run and the separate film. I inspected the full 06-Dogfight.mp4 sequence at one-second intervals. Likely hurdles are the small targets and several simultaneous HUD panels, distinguishing the aim marker from a lock, using the mouse to steer while typing, holding Tab before a digit and firing breath with Space. Rolls briefly hide the horizon and the dark ship gets lost on the star field. The pilot restarts after winning. This is the original camera and sound, before the concurrent e8e7e73 update.
- The combined Story build got past the renderer guard and then failed its very first cold start. All six title graphics were imported as cubemaps. I removed that build from menu discovery and retained it under local artifacts. Fix `441954f` imports and checks each resource as Texture2D. `5d4d031` also fixes the stale console message that said fourteen instead of fifteen. The XML confirms 134 EditMode and 15 scene cases including the pipeline unload test. The four Windows script tests passed.

## Final Story launch and tracking updates

**VERIFIED** `powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FrontDoor` on `5d4d031ddca762923d9fe87269db80f4438b41b4`. Run 20261226-001515-211-31992 (December 25 local), receipt 37cdc5fae4eb, player 591ac8c32de0449cb3ae25027ffc1c2b. All three cold starts passed. The first reached the map, the second resumed the correct day, the third reopened the same checkpoint, paused and went home. No timing claim for Story. `integrate/story-to-build` pushed to 5d4d031. All eight menu entries now show December 25 builds.

The launcher reads the latest successful copy per game. Five standalone players live under 2026-12-25-d9d1006, two under 2026-12-26-6ab27b4 and Story in the active build at this checkpoint. Local folder dates use UTC. These are distinct build receipts, not a single-revision benchmark. Use the matching evidence folder for each. Rollback copies were retained. No raw media, saves or personal data were added to Git.

Track SD-154 as Windows builds and automatic rehearsals VERIFIED for the versions above. The subsequent Dogfight camera and audio commit is outside these results. Browser comparison, headset, physical pads, family play, sound approval and Blender are NOT TESTED here. CI for the fixes is pending. No human REVIEWED status, deployment or APPROVED FOR RELEASE.
