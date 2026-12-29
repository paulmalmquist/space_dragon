# CANOPY · Pilot seat and target tracking

December 29, 2026 · SD-185 · DF-27 · Unity Dogfight · `lenovo/canopy`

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

**VERIFIED** · Reference compilation passed. All 563 standalone state tests and 29 build note tests passed. The 19 new cases cover target selection, eligibility, limited charges, tags, view motion, reversal, reduced motion and controller edges. For the scalar seat blend, peak acceleration at 60 and 240 Hz was 71.76 and 85.02 per second squared. The ratio is 1.185. Repeated reversals at the guard gave 92.82 and 105.78, ratio 1.140. Both meet the M2 limit of 1.25. These are motion tests, separate from actual frame intervals.

## Tracking updates

Paul on December 29, 2026, CONFIRMED under SD-185 and DF-27, “go ahead and do the cockpit view for the dogfight. use that video for visual reference and use tripo where you can. coordinate with the other sessions” and “tripo mcp now connected to this app”. Keep the broader four-view item open until cabin stations and their switches have evidence. No story or save change. No release approval.
