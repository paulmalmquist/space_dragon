# One way into Space Dragon

December 25, 2026 · [SD-154](../../decisions/2026-12-25-one-shared-build.md) · [Front door brief](../../plans/astra/10-the-front-door.md) · [Windows runner](../../../tools/phase0/README.md)

## IMPLEMENTED

**Space Dragon Story** is first in the Windows play menu. Its single player includes the title, First Contact, Town Drive, the Playground, the Arena, Relay Run, Dogfight, Launch and additive Orbit. The seven separate programs remain available for diagnostics.

Press the gold triangle. Follow the signal from the desk to the pod, scan it and come back to the computer. When the map is safely stored, the title shows a solid part of the dragon and plays the first note. Press the triangle again for sunrise. Yesterday's progress determines the next stop, even when the computer has been shut down.

| Story stop | Partial progress | Return home after | Next |
| --- | --- | --- | --- |
| Opening | Pod opened | Map saved at the desk | Day 2, Space Blocks |
| Space Blocks | Fitted shapes, help, assembly | Assembly installed | Day 3, drive |
| Drive | Garden piece saved | Return to the van, reboard and rejoin the road | Day 4, home |
| Home | Existing finished First Contact save | Pause and press the house | Explore or replay without new rewards |

These stops are provisional checkpoints within the opening. They do not complete The Passenger or change the story. Later mission saves retain their objectives. Their scenes have yet to be built.

The gear opens sound, less motion, words, controls, practice, reset and quit. Practice includes the four requested games plus the existing launch. Pause opens Resume, Home and settings. A reset takes a second, separate press and selects a fresh local directory. The original files remain on disk. Standalone games keep their existing saves. The Story player reads its own scene checkpoints in the existing formats and stores campaign progress under the player's persistent data directory. A failed checkpoint write leaves the scene open for retry.

The backyard uses a new illustration and a Blender render from the project's [Oscar rig and texture candidate](../../../unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Imported/dragon-oscar-v001-NOTICE.txt) with [fitted armor](../../../assets/source/dragons/oscar-creativo/mechanical-v004-NOTICE.txt). The blueprint and progressive color reveal adapt [FREE DRAGON CHARACTER 3D by Oscar Creativo](https://sketchfab.com/3d-models/free-dragon-character-3d-by-oscar-creativo-443971c0f42a49e5bedc0bfe2b544407) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). No source model, skin weights or rig changed. A synthesized mallet plays the earned prefix of the existing provisional G–E–A call. No recording or selection of a final score was needed.

## VERIFIED

Cloud source checks on the changes from `2fbd979`. The game sources through the final save fixes are in Git tree `dae2badbd518c870644f501110346bd00f0668c3` before this receipt.

- The six .NET suites passed 667 tests in total. Campaign 108, Town Journey 122, Launch 12, Dogfight 281, traversal 64 and First Contact 80. The traversal comparison passed 35,996 assertions. Five reference compiles passed, including the combined runtime, Windows and WebGL First Contact.
- Three fictional saves reached Day 47. The Act I simulation checked each return and completion with the same mission, party, checkpoint, keepsake count and SOS progress. The separate playable-route tests interrupt all three stops, repeat rewards, break saves and restart without replacing the previous slot.
- Picture tests probed the centers and eight surrounding positions at 320 × 180 and 1280 × 720 for every panel. A temporary .NET harness exercised the production host with simulated scene events, stand-ins for Unity services and words hidden. It used the play, pause and house targets, retried a failed write, entered all five practices and checked cancel and confirmed reset. The phone preview reconstructs the actual draw calls and synthesized samples offline. It uses synthetic progress and substitute text rendering.
- 498 Node tests, 62 Python tests, foundation, reference inventory, 13 asset commands, the generated environment checklist and the web build passed. PowerShell checks and simulated build cases covered player selection, packaging, missing graphics settings, overwrite protection and stale rehearsal evidence.
- Two legacy browser Dogfight production checks timed out locally during the roll and target-lock sequences with software Chromium 141. The [repository workflows](https://github.com/paulmalmquist/space_dragon/actions?query=branch%3Abuild%2Ffront-door) use the project's pinned browser. Keep the remote checks as the merge gate. No change to web gameplay or timeouts.

## REVIEWED

No family playtest, human listening assessment or visual sign-off recorded.

## NOT TESTED

Unity 6000.6.7f1 import, Windows build, scene handoffs, graphics, input devices, sound and frame timing need the Lenovo. The [local run](../../plans/astra/1-get-it-playable.md) takes the shared revision first. The normal runner includes Story. For a targeted run on the prepared integration checkout use

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/phase0/run-windows.ps1 -Scenes FrontDoor
```

The first process must walk to the pod, scan, save the map and return home. The second must show Day 2, restore the map and quit mid-scene. The third must resume the exact map without another sunrise, use picture pause and return with just one piece and one note. Each process uses the same disposable directory, a fresh log and a matching player build ID. A missing pass, exception, shader error or mismatched player fails the run. The build and private evidence stay on the Lenovo.

## Tracking updates

Record the combined Story source under SD-154. Keep the Windows proof, in-person reading check and remaining Act I scenes open. No change to the story, milestone order, integration checkout, website or release.
