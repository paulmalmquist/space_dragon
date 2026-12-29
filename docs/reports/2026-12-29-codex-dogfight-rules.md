# Dogfight rules · 29 December 2026

**IMPLEMENTED and VERIFIED in managed tests** on Windows at `cf0b5f107f53`, branch `codex/dogfight-rules`, based on `build/together` at `8f9c6112`. [Step 2](../plans/DOGFIGHT_PLAN.md#9-order-of-work) covers DF-27–29. The [master list](../plans/MASTER_LIST.md#g5--dogfight) on this base ends at DF-32. No DF-33–37 rows were present.

## Scope

`DogfightEncounter.Rules` creates only the requested C# states on restart. All seven switches default off. No scene, input, art or audio changes.

| Switch | State tested |
| --- | --- |
| `-mariaShield` | Four arcs, focus, overflow, regen, augment, reflection, hatch cover and leader or sidekick mend |
| `-flyerSwarm` | Live deadline, attack cadence, 100 charge, 12/30 costs, 2.5 s rescue to a moving hatch, 25 s per-member lockout and preserved work |
| `-flyerDefense` | Targeted dash, perfect dodge, recharge, flares and decoy |
| `-cabinRepairs`, `-cabinPower`, `-hyperspaceRings` | Plates, pipe flow, note matching, help, pip transfers and one-shot fold result |
| `-dogfightViews` | Chase, cockpit, cabin and flyer weights, 0.25 s guard and 0.35/0.60/0.50 s springs |

All balance, puzzle details and switches remain **PROPOSED**. The existing `DogfightTuning.asset` holds the defaults. All 70 fields plus difficulty matched the compiled values. Where §§3 and 7 differ, the difficulty table wins here (two Normal dials, ring knockback on Ace). The fold uses the midpoint of its distance range. Reflection uses every fourth eligible bolt.

## Checks on Windows with .NET SDK 10.0.400, Python 3.14.4 and Node 24.15.0

- **PASS** · `dotnet test tools/unity/dogfight-statetest/DogfightStateTests.csproj` ran 655/655 with the math shim, including tether recovery at 30, 60 and 240 Hz. Across five M2 blend routes, the highest 240 Hz to 60 Hz peak ratio was 1.185 (limit 1.25).
- **PASS** · `dotnet build tools/unity/dogfight-compile/DogfightCompile.csproj` gave zero warnings and errors against reference assemblies.
- **PASS** · `tools/check_foundation.py` and Python unittest discovery (132 passed, three symlink tests skipped for Windows privileges). The byte comparison used the tracked LF version of the cabin diagram.
- **PASS** · `npm.cmd run check` passed 562 Node tests, the TypeScript/Vite build, 73 development and 11 production browser tests, and the photo inventory. Browser tests cover the retained prototypes. The run began on `9c71975b`. The rebase changed no browser sources or Dogfight files.

**Unity NOT TESTED.** Run EditMode including the imported-asset test. The next integration pass needs to feed real inputs, contact events and clocks into the states, apply their results once, and check targeting, hatch clearance, camera motion and balance in a player. No Editor, player build or release approval in this pass.
