# What did the level actually ask for? · SD-150

[Read the before-and-after page](results.md) or run `python3 tools/pretend/run.py` with .NET 8 from the repo root. Use a UTF-8 terminal. No Unity or device is needed. Branch `test/pretend-players` starts at `be1d594` (integration `d51f877` plus main `3930351`). These are invented habits, never player records.

## What changed

IMPLEMENTED three independent booleans on the layout returned by `LukeArenaData.Create()`. All default to false. After playing the baseline, set one on that layout before constructing `ArenaSession` to try its rules. Neither generated data nor the scene is edited.

- `answerPresses` sends a presentation flag for a blocked action, dedicated pounce, jump, power or Dad request. Read `ArenaSession.FrameAnswers` across substeps. Holding does not repeat. No reward or save is triggered. An early version put the new bits in the recorded gameplay enum and failed the original coverage test. They now have a separate channel.
- `teamRing` gives credit for a dive with targets or a pounce on Dad’s still-stunned target. The latter powers down a large target in one go. Teamwork shortens the next wave wait. The third star still needs a clean finish. Nobody loses saved stars.
- `watchOpenGround` lets the floodlight turn toward sustained footsteps within sight range, with a clear ray past the crates, before reaching cover or being caught. The existing gentle return and dark spell still apply. The first pass reacted even to brief speed changes, costing the youngest habit one finish. Requiring 0.35 seconds of running restored the entire baseline row.

## Reading the measures

The real C# baseline reproduced all three problems. The masher cleared every ring in a median 15.43 seconds, the runner beat cover, and most of Three’s presses had no matching event. The earlier browser sample counted only action and Dad. These tables also count jump and power. They measure matching events on the press tick, so an acceleration alone or a buffered later jump does not count. Idle has no random decisions and runs once per condition. Its identical result fills the row. Seeds start at 1000 for the ring and 2000 for the yard. Steering, decisions and press delays are in `Mind.cs`. Only the simulated habits share controls.

A direct comparison removes planned cover or Dad calls, leaving the rules intact. The adult beats its own solo time by 7.66 seconds with teamwork. The masher is still quicker, with two stars at most. Three’s ring finish count held steady, and three more runs finished inside two minutes, though its median rose by 5.6 seconds. Three did **not** finish every run. In the yard, attacking still gives the masher a fast route. Verify both drawbacks before choosing settings.

Dogfight uses eight real state classes and the existing math shim for one gunship. The dodging pilot still opens every shield without rolls but takes almost twice as many contacts. The scene owns full camera projection, geometry and physics.

## Verification

VERIFIED on Linux x64, .NET SDK 8.0.408. Scope covers `tools/pretend/`, `ArenaTypes.cs`, `ArenaSession.cs` and `ArenaSimulation.cs` under the existing Traversal Core, and this report folder.

- `dotnet test tools/unity/traversal-parity/editmode/TraversalEditModeTests.csproj -c Release --nologo` passed all 9 unchanged ArenaCoreTests before and after. Only the Arena test source was materialized. No claim for the full traversal suite.
- The original C# rules recorded 50,198 fixed steps across 16 shipped input tapes before changes. `Replay.Digest()` matched SHA-256 `672E12DF28556557CCBAE607B603BE9283C5768B0EB54CD567654A66C1AF0F07` for every original public state field serialized after every tick, excluding new experiment bookkeeping. All 16 original summary rows matched the pre-change run. The exact digest is pinned to Linux x64 .NET 8 floating-point and JSON behavior.
- `python3 tools/pretend/run.py > results.md` passed in 55.8 seconds, including simultaneous press, held, release, pause, save, replay and outcome assertions. Repeating the simulations produced identical tables. Results SHA-256 `816119e2b815d2105b24b093efbb157729bdddb47d28bc968d1656deac439ca6`.

NOT TESTED in the Unity Editor, Windows player, actual controllers or by people. No scene effects are wired to these optional events. No human REVIEWED status, deployment or release approval. Leave the switches off to retain baseline behavior. No story edits.

## Tracking updates

SD-150 can record the C# comparison and leave all three candidates off for the first Arena session. Track the faster attack route and the youngest ring timing for human review. No decision on canon or adoption.
