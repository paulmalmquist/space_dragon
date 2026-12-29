# JUMPSTART · Inside Evenfall

December 29, 2026 · SD-185 · DF-27, DF-28 and DR-02 · Unity Dogfight · `lenovo/engine-room`

## Getting around

From chase or the CANOPY cockpit, press **G** or **F4**. When a word needs G, type it as usual and use F4 to enter. Aboard the dragon, click a screen, press **1–5** or select a station on the strip. Use **0** for the aisle. **G** or **F4** returns to the previous view. Esc pauses the flight and the controls together. The pilot's Tab kit keeps its existing timer, code and salvage costs. Finish any quick repair or outside sortie before leaving the seat.

Use the mouse or arrow keys and Space. Right click or the left bracket turns a control backwards. On a pad, click the left stick to enter or leave. The bumpers cycle stations, the D-pad selects, the lower face button activates, the left face button reverses and the right face button backs out.

| Station | How to use it | What changes |
| --- | --- | --- |
| 1 · Hull bay | Drag or select three plates and match the sockets by outline | Up to 35 hull points |
| 2 · Engine room | Turn the pipes until the blue path reaches the right outlet | Up to 40 propulsion points and a full boost reservoir |
| 3 · Weapons | Turn each needle to the diamond. Pitch follows the dial | Up to 40 weapons points and cleared laser recovery |
| 4 · Power | Select a circuit for four of the six cells. Select again to balance | 25% more speed, 40% higher tapping ceiling or 33% less damage |
| 5 · Hyperspace | Rotate all diamonds to the top. Select Jump or press Space when aligned | A short fold along the nose, then a return to the pilot view |

Evenfall keeps flying at roughly 60% throttle with a gentle weave. Enemy attacks and collisions continue. Hits light the cabin and can displace a ring at most once per three seconds during alignment. Alignment holds once complete. A fold covers 2.4 km, drops locks and grapplers, breaks incoming missile guidance and gives six seconds to regroup. The drive recharges over 60 seconds. No automatic attacks, immunity, story travel, persistent rewards or learner records are added. Partial puzzle progress lasts for this encounter. Restart clears it. Repeating a completed input never awards a second repair. Damage patches use the existing exterior attachment points.

## Art and sound

The [measured layout](../../../assets/game/dragon_cabin/v1/cabin-layout.json) sets the five seat positions, aisle, galley and Core inside an 8 by 3.6 metre room. The camera travels directly to the stations. The independent interior layer borrows the orbit stars. The shell uses two mesh batches with 14,674 triangles total and two 416 by 32 trim textures. The hardware reuses CANOPY’s Tripo switchboxes and BLOOM’s pressure plate. The existing recorded repair, cabin and fold cues now respond to the stations.

- Original Tripo Studio v3.1 text model, standard texture, no reference image. Task `01a2c309-5bfd-7412-9d88-8d27d6b3ed42`, model `01a2c30b-4fc9-76d4-a32d-78c297f23a5f`, GLB export `01a2c30b-d7b1-700c-bf55-45c087dcf159`. Studio's published reference is 20 base plus 10 texture credits and zero for own-model export. The connected tools returned no account charge. The original CLI estimate of 25 differed from Studio's 30.
- GLB SHA-256 `e5e10bed1edfd9e787e8f0c1fd0ec93fe0083f19e988057b84bd720f9cd38391`. Run `node tools/tripo/cockpit-rail.cjs artifacts/engine-room/core.glb --core` with project dependencies. The runtime uses 6,314 vertices, 8,234 triangles and a 1,024 square texture packed into 437,141 bytes.

## Verification

**VERIFIED** · Unity 6000.6.7f1 on the Lenovo, Windows development player, Direct3D 11 on AMD Radeon (TM) Graphics.

- Dogfight source `3ac6b6c4`. The warm Unity project used local build commit `9de993fd`. Dogfight runtime, resources, tests and the build notes matched the source checkout by Git diff. The Windows build reported success. Its gameplay DLL SHA-256 was `da3ed2d723e90b8f9425cef527b41822bc0cdfd6a518171652e8533d1f76c118`. The observer ran from a private copy with a separate assembly and simulated Input System devices. The playable folder has no observer.
- Engine-free Dogfight tests passed 583/583, build stamp tests 29/29 and the Dogfight compile check had no errors. First Editor import ran out of memory. On retry the same source passed 644/644 Unity EditMode tests including 16 new cabin cases. See `dogfight-editmode-20261229-183726-793-26704.xml` and `dogfight-windows-20261229-183822-849-26704.log` under `C:/Projects/sd-phase0/artifacts/unity/`. The previous DAYSTAR player, shared branch and all 1,534 saved files were restored with matching hashes and matching Git status.
- In the word replay the observer selected KING using the existing word reset and typed K, I and N. F4 opened and closed the cabin with three letters retained. G then completed KING and the next G opened the cabin. A development fixture introduced an incoming guided missile during spool. It tracked for 21 frames, through frame 352. The threat cleared on the single fold at 353. A second attempt while charging produced no jump. Forced disable at 600 yielded to comeback.
- The input replay held the scene paused for 54 frames. Repeated G within the guard, station input while paused and flight actions under station control did not switch views, roll, launch a missile or advance spelling. Returning to the cabin kept the first fitted plate. Restart cleared it. Separate reduced-motion and simulated controller runs completed all three repairs, routing and a fold. The latter started with R3, L3, a bumper and a mouse drag onto the correct socket.
- **REVIEWED** · The first camera hid most of the Core and the standby screens all looked alike. The revised overview backs away from the seat, shows each station's symbol, and turns the Tripo crystal toward the aisle. The Core partially obscures the engine screen from that angle. The station strip stays available. The focused instrument view gives the puzzle the full width of the physical screen. The cockpit return streaks are disabled in reduced motion.

![Aisle and five workstations](aisle.jpg)

![Engine pipes after restoring power](engine.jpg)

![Three aligned rings with the jump button ready](drive.jpg)

### Live frame times

Both capped runs used 1366 × 768, a 90-frame warmup, the same fresh build and observer, 60 seconds of wall time, no screenshot capture, no injected damage and no resets or loss of focus. The flight comparison uses chase and cockpit. The cabin route enters from both views, visits the five stations, folds and returns to check the cooldown. These are different activities in the same player. They do not establish an uncapped performance ceiling or switch comfort at 240 Hz.

| Activity | Frames | FPS | Median ms | P95 ms | P99 ms | Worst ms | Over 25 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Flight | 3,600 | 59.993 | 16.674 | 17.223 | 17.592 | 23.872 | 0 |
| Flight plus cabin | 3,600 | 59.986 | 16.670 | 17.259 | 17.652 | 24.006 | 0 |
| Cabin frames within that run | 2,686 | — | 16.670 | 17.262 | 17.632 | 24.006 | 0 |

The live cabin route restored 9.8 hull, 28 propulsion and 7 weapons points under normal fire. The wider [four-view plan](../../plans/DOGFIGHT_PLAN.md) still calls for playtesting balance and comfort.

### Local player and film

In `C:/Projects/sd-flyer/artifacts/engine-room/`, run `Fly-Evenfall.cmd` to start in the cockpit or `JUMPSTART-Windows/SpaceDragonDogfight.exe` for ordinary chase. Local film `JUMPSTART.mp4` is 32 seconds, 1,920 frames at 1280 × 720 and 60 fps with stereo game audio. The H.264/AAC file decoded end to end. The capture uses a fixed simulation step, virtual keyboard and two development damage calls to demonstrate engine and weapon repair. The hull damage was from play. The recorded changes were +35 at 10.50 s, +40 at 14.95 s and +40 at 18.67 s. The ring launch returned to the cockpit at 28.15 s with a 2,401.1 m frame displacement including ordinary flight. The audio mix peaked at 0.36008 before encoding.

The `film`, `words`, `devices`, `controls`, `calm`, `timeCabin` and `timeFlight` folders contain frame-level input and state traces. The two additional seeded device checks used the same damage calls. [Selected measurements](checks.json) are retained here. The earlier local preview, filmed frames and encoding time are excluded from live timings.

**NOT TESTED** · Physical controller, browser, touch, other hardware and human play. No story mission, production deployment or save schema change.

## Tracking updates

Paul, December 29, 2026, CONFIRMED under [SD-185](../../plans/DOGFIGHT_PLAN.md), “go ahead and do the inside of the dragon now too. the repair stations and hyperspace controls. use tripo where you can and coordinate with the other sessions” and “unless you are using alot at once, you can use tripo without asking for approval”. Existing credits only. No change to purchases, likeness permissions or publication.

**IMPLEMENTED** · Five stations and a combat fold. These controls, benefits and timings remain playtest choices. Bracing is a defensive routing option while Maria's shield and augment remain open. Difficulty variants, voiced dynamic tasks, walking between seats, a continuous boarding hatch and the full story interior are outside this increment. Keep DF-27, DF-28 and DR-02 partial. No release approval.
