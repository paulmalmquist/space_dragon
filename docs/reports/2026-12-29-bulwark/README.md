# BULWARK · Walk inside Evenfall and raise Maria’s shield

December 29, 2026 · SD-185 · DF-27, DF-28, DR-02 · Unity Dogfight · `lenovo/bulwark`

## Play it

In `C:/Projects/sd-flyer/artifacts/bulwark/`, launch **Fly-Bulwark.cmd**. It starts in chase with the clean HUD and allows boarding. **V** changes the pilot view. **G** or **F4** gets you out of the seat or back into it. If the current word needs G, type it normally and use F4. Evenfall flies while you work and the fight continues.

- **WASD** walks in the direction you face. Look with the arrows or hold the right mouse button and drag. Turn right at the hatch for the violet station beside the Core. Walk forward past the seats for hyperspace.
- **E** uses the nearby station. **E** or **0** stands you back up at the same spot. You can also click the stations or press **1–6** to skip the walk. The [first five stations](../2026-12-29-jumpstart/README.md) keep their puzzles. The third option on station 4 now raises recharge from 8 to 12 points per second, superseding the temporary hull bracing.
- **6** opens Maria’s panel. **Space** or the Augment control puts both gauntlets on the relay for six seconds. A broken arc lights a five-point trace. Drag across it, click the lit points, or press the corresponding digits in order. A miss costs time only. Press 0 first to use number shortcuts during a trace.
- In flight, **comma** favors the front, **period** favors the rear. Repeat to balance. The four compass segments report current coverage. A red segment calls for Mend.
- On a pad use L3 to enter, left stick to walk, right stick to look, south face button to interact, east to back out, and bumpers to change stations. The D-pad advances a trace. In flight hold LT and press left or right for focus.

![View from the hatch](walk.jpg)

## What changes in combat

**IMPLEMENTED** · Front, back, left and right each start at 100. Damage drains the local arc, with overflow continuing to the original subsystem. A fatal rock strike still ruptures the dragon. Each arc starts recovering three seconds after its own last hit. Focusing changes the front and back limits to 150 and 50, moving only excess charge. Mend restores a broken arc up to its current limit. Ordinary regeneration also works.

Augment doubles current and maximum charge without healing a broken arc, starts regeneration immediately and reflects every fourth eligible plasma bolt. The shot changes sides and flies back toward its source, taking obstacles and target movement into account. Missiles can be absorbed. The effect extends to a flyer within 40 m of the chest hatch. The suit gains a new charge on cabin entry or flyer return. The 30-second cooldown remains independent. All changes are encounter-local.

The standalone lab defaults to playing Maria at the station. `-mariaSidekick` gives her the five-step automatic mend and lets you call Augment with H or LT plus down. `-noMaria` leaves passive protection and focus. The encounter also accepts a host-set role and recognizes Maria as party sidekick. This does not supply campaign party selection or a separate flyer endurance system.

![Repairing the front arc](mend.jpg)

![Hands on the relay](relay.jpg)

![Active field from chase](field.jpg)

## Art and sound

One text-only Tripo job made the dual-pad emitter. The Core, hatch and switchboxes reuse the game's existing Tripo assets. No photos, references or new likenesses were sent. The Studio guide estimate was 30 existing credits for textured generation and standard export of our model. Actual balance movement was unavailable.

| Asset record | Value |
| --- | --- |
| Generation | `01a2c33c-a503-79b9-9e74-648bc65457f6` |
| Model | `01a2c33d-cc43-7169-be5e-5e2387daa466` |
| GLB export | `01a2c33e-3f1c-7905-9e5c-37738e55108f` |
| Local GLB SHA-256 | `b9514d9fe225914c3cbb6b0fc8efa8a544a3eba283723cbf1d7e506de2bd7047` |
| Packed relay | 4,376 vertices, 6,872 triangles, 1,024 px paint, 283,930 bytes |

Repack with `node tools/tripo/cockpit-rail.cjs artifacts/bulwark/emitter.glb --emitter`. The relay uses the existing SDR1 reader. Both gauntlets share a generated mesh. The dragon and flyer share a 162-cell field mesh and the existing energy shader. Shield up, hum, impact and down use the current combat sound bank. The reduced-motion setting suppresses the moving ripple and pulse.

## Windows checks

**VERIFIED** · Unity 6000.6.7f1, Windows x64 development build, Direct3D 11 on AMD Radeon (TM) Graphics. Gameplay source `2b5a795e`. Build stamp `675bffd5` is the local commit on the shared, warmed Unity checkout. The Dogfight runtime, assets, tests and build notes match the feature branch. Tests passed at 616/616 in the isolated state suite, 29/29 for the build stamp and 677/677 in Unity EditMode. The standalone reference compile passed with no warnings or errors.

A separate observer in a private copy of the fresh build supplied virtual controls, read state and recorded the game. The built gameplay DLL was unchanged. [Checks and frame times](checks.json) retain the measured results. The player, unedited traces and movie are in `C:/Projects/sd-flyer/artifacts/bulwark/`. Only the development runs used scripted attacks, a forced break or damage fixtures. The launcher starts ordinary play.

- **BULWARK.mp4**, 1,840 frames, 1280 × 720 at 60 fps, 30.67 seconds with stereo game audio. The H.264/AAC file decoded end to end. Stereo capture peaked at 0.302. The recording used a fixed step and virtual keys, two four-bolt volleys and one scripted front-arc break. E opened hyperspace at 7.92 s and power at 12.83 s. The walk covered 7.44 m. Standing up restored the recorded position exactly. The front arc broke at 15.30 s, the trace completed, the gauntlets engaged at 19.20 s and a bolt reflected at 22.03 s. The mouse-only trace and activation also succeeded.
- In a separate fighter setup, Luke launched on a confirmed lock and returned. Protection stopped between 39.36 m and 40.18 m and resumed between 40.45 m and 39.77 m. He reached 49.42 m. The protection flag matched the range and timer across 334 outside frames, including 178 covered. This verifies the coverage boundary and return. The run did not establish an impact on the moving flyer.
- The impact run pressed against the Core, seats, forward limit and galley without penetrating them. Maria as sidekick mended automatically and answered H. With Maria absent the same break and commands produced no mend, augment or reflection.

![Luke crossing back into range](cover.png)

**REVIEWED** · Compare the [prior hatch view](../2026-12-29-jumpstart/aisle.jpg) to the [same view now](walk.jpg). The Core still partly hides the engine panel from the hatch. From [along the aisle](aisle.jpg) the player can see past it. The original pressure wells were too high under the overlay. Lowering them clears both gloves. The flyer’s close-up field was too strong against the sky, so the final field is dimmer there. The first preview also exposed fractional charge after an exact hit. A new test exercises hits after 59 different partial recharge intervals.

### Regression and timing

A virtual controller alone walked past both rows of seats, operated a drive ring, stood back up, turned toward power, entered the relay, activated Augment, returned to chase and cycled front, rear and balanced coverage. All 15 assertions passed. Additional runs covered reduced motion, pause, restart, mouse dragging, the three prior repairs, routing and the fold. With seeded repair damage the gains were 35 hull, 40 engine and 40 weapon points. The general verifier initially lacked assertions for the spelling route. A direct check of the recorded frames showed F4 preserved three letters, G completed KING before opening the cabin, and the single fold cleared the incoming threat.

The capped live runs used 1366 × 768, a 90-frame warmup, no screenshot capture and a full minute each. Flight switched between chase and cockpit. The cabin route also walked, used stations, mended a break, raised the shield and took two controlled volleys. Each route ran separately with no loss of focus or restarts. These measurements are specific to this Lenovo at a 60 fps cap.

| Build and activity | Frames | FPS | Median ms | P95 ms | P99 ms | Worst ms | Over 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| [JUMPSTART flight](../2026-12-29-jumpstart/README.md) | 3,600 | 59.993 | 16.674 | 17.223 | 17.592 | 23.872 | 0 |
| JUMPSTART flight and stations | 3,600 | 59.986 | 16.670 | 17.259 | 17.652 | 24.006 | 0 |
| BULWARK flight | 3,599 | 59.972 | 16.670 | 17.446 | 17.889 | 23.619 | 0 |
| BULWARK flight and stations | 3,599 | 59.974 | 16.673 | 17.449 | 17.973 | 25.250 | 1 |

The slowest frame occurred outside, 14 frames after the cockpit toggle. The slowest of 2,272 inside frames was 23.138 ms. Neither pass had a frame over 33 ms. JUMPSTART used the same cap and resolution with different tasks. This comparison cannot isolate the cost of one effect.

## Tracking updates

Paul, December 29, 2026, CONFIRMED under [SD-185](../../plans/DOGFIGHT_PLAN.md), “go ahead and make it so you can walk around inside the dragon and do maria's shield too. use tripo where you can and coordinate with the other sessions”.

**IMPLEMENTED** · This extends [JUMPSTART](../2026-12-29-jumpstart/README.md) in the existing Unity Dogfight. KINSHIP used its own Story player in an exclusive slot between previews. The shared Editor and Windows player were reserved through the coordination ledger and mutex. The original DAYSTAR player and prior working state were restored. The [master list](../../plans/MASTER_LIST.md) and [sound list](../../plans/SOUND_LIST.md) record the increment.

**NOT TESTED** · Physical gamepad, browser, touch, other devices, human play or listening, cinematic framing of a seated family, and campaign integration. Balance, timings and bindings are tuning choices. Next, check whether players notice a broken arc and can finish the trace while the fight continues. No release approval or deployment.
