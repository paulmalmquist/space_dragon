# Arena · A second jump during a floodlight catch

December 25, 2026 · SD-150 · [Stealth and assistance checklist](https://github.com/paulmalmquist/space_dragon/blob/9280af813d033ae62a26647d42d71bbb5aa8115a/TEST_ENVIRONMENTS.md) · [Regression](../../../tools/pretend/Checks.cs)

## IMPLEMENTED

The optional button feedback now distinguishes a fresh jump from the frozen pose that the floodlight holds. A second tap can request a spark once while that pose is frozen. The movement queue stays intact. The simulation report counts only fresh hero events. All three experiments remain off by default. The baseline still repeats the old jump notification in this edge case.

## VERIFIED

Linux x64, .NET 8.0.408. Tested the changes in this commit against [77ef1c5](https://github.com/paulmalmquist/space_dragon/tree/77ef1c5927884b55d47248165c6abb12185b2fb5). The fixture enters the yard, puts its sentry on alert and jumps on the catch tick. With feedback enabled, the old code failed at the next tick by repeating the jump. A separate probe found no new response to a re-press and only one response to two short taps.

- `python3 tools/pretend/run.py` now checks takeoff, two fresh taps, no repeated answer during a hold, pause, restore and a zero-time frame. For 240 steps through release it compares position, movement mode, Arena events and stars with feedback on and off. The final saves matched.
- The original 16 input tapes retained their recorded digest. The full [simulated tables](../2026-12-24-arena-rules/results.md) for Arena and Dogfight matched byte for byte. SHA-256 `816119e2b815d2105b24b093efbb157729bdddb47d28bc968d1656deac439ca6`.
- `dotnet test tools/unity/traversal-parity/editmode -c Release` passed all 36 original tests before and after. `dotnet run -c Release --project tools/unity/traversal-parity/harness` passed 35,996 comparisons across 16 scenarios.

## REVIEWED

No human play or adoption decision. The experiment remains on its own branch.

## NOT TESTED

Unity, physical controls, sound, rendering and family play. The optional spark is a rules signal. The scene has no effect wired to it. No native checklist item closed.

## Tracking updates

Leave SD-150 open. Next, during the first Windows Arena rehearsal on the unchanged integration build, check for a repeated takeoff cue when jumping into the floodlight. Keep observations local.
