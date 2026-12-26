# Whole-game fixes · December 26, 2026

Paul asked for a whole-game pass on `build/together`. This pass started at [a6aa0cb](https://github.com/paulmalmquist/space_dragon/commit/a6aa0cb052b6e720ff9bfcfe0c11a714d72373e8) and focused on places a player could get stuck, lose progress or trigger the wrong action.

## IMPLEMENTED

| Area | What changed |
| --- | --- |
| [The Hum](../../engineering/THE_HUM.md) | The right trigger starts the story, answers a prompt and resumes. M reaches voices already speaking. Stick drift and quick taps can no longer postpone help indefinitely. Resume includes Goodnight. Chapter previews and capture runs leave the family checkpoint alone. |
| Title and saves | Resume waits for menu controls to come up. If a checkpoint write fails, play can continue. The game retries on resume and every two seconds during play. Home keeps the scene open until the save succeeds. |
| Town Drive | If the van gets stuck and returns home, the guide requires a fresh stop and pedal release before merging again. |
| Luke’s Arena | The hub protects Luke from a strike or floodlight even during the exit grace period. A catch clears queued jumps and does not repeat stale jump cues. |
| Launch and Orbit | Enter can retry a failed trip after a timeout or loss of focus. The video clock counts small advances between polls and still detects a real stall. |
| Dogfight | Releasing Share or Create first after choosing a repair no longer turns a held direction into a throttle change. |

The standalone chapter and the title’s existing First Contact, Blocks and Drive route still have separate checkpoints. No chapter order or dialogue changed.

## VERIFIED outside Unity

| Check | Result |
| --- | --- |
| Six .NET 8 suites | 734 passed, none skipped. Campaign 108, First Contact and story 101, Town Drive 123, traversal 69, Dogfight 319, Launch 14. |
| Phase 0 tools | 58 Node tests passed. Three fictional families completed the campaign simulation. |
| Movement comparisons | 35,996 traversal assertions and 161,426 Town Drive assertions passed. |
| Reference builds | First Contact desktop and WebGL, story, Playground, Dogfight and the combined journey compiled. Story has four existing unused-field warnings. |
| Environment checklist | All eight routes are affected through shared code. The inventory includes the new story script and metadata. |

Run `node tools/phase0/next.mjs --check`, `dotnet build tools/unity/story-compile -c Release`, `dotnet run --project tools/unity/town-drive-parity -c Release` and `node tools/environments/board.mjs --check` from a checkout. The regular Dogfight suite now runs the 22 controller mapping cases. The synthetic Input System device case stays in Unity.

### Targeted local simulations

These were temporary diagnostic programs using generated inputs and stand-ins for Unity. Counts are separate from the suites above.

- With the actual title host, scene bridge and campaign files, 8 of 24 checks passed before and 24 after. Tests blocked a scene save, locked a campaign, retried, and checked that a completed handoff gave one piece and one note. Input, timing and scene callbacks were simulated.
- The scanner math ran at 15, 30, 60, 120 and 144 steps per second, with ten steering patterns and eight starting phases. Within 60 simulated seconds, 80 of 400 runs finished before and 400 after. The slowest now took 31.13 seconds. Aiming directly still took at most 5.07 seconds.
- Using generated sound samples and simulated controls, audio checks improved from 11 of 18 to 18 of 18 and input checks from 2 of 6 to 6 of 6. The probes checked source state and gain, including a line started while muted.

## REVIEWED and NOT TESTED

Reviewed source changes and test outputs. No human playtest or release approval. Unity Editor, Windows player, physical controllers, audible output, visuals and device performance were NOT TESTED here.

## Tracking updates

[Quality loop](../../plans/quality-loop.md) and [test checklist](../../../TEST_ENVIRONMENTS.md) updated. The next native run should use the exact new revision, exercise the title route through a save and reload, then play The Hum through the scanner and Goodnight. Include the three practice scenes, a failed Orbit retry and a repair during flight.
