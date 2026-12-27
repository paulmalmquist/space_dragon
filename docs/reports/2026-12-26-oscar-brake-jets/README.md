# Oscar’s braking jets

December 26, 2026 · SD-155 · Dogfight · [Tested code](https://github.com/paulmalmquist/space_dragon/commit/604d15ed5ed0de7cd2b82280a2e540e760d1904a) · [Previous version](https://github.com/paulmalmquist/space_dragon/commit/b7c53b56e29899774a361faed0baffe9d3a5c580)

**IMPLEMENTED** — Holding B in spacecraft mode fires four forward jets. Their old rotations pointed each plume back through the casing. The new pose starts just inside the tapered surface and aims the exhaust mesh’s negative Z axis forward and outward. The existing propulsion switch, reduced motion, flight rules, rig and 2,368 triangles stay intact.

**VERIFIED** — The C# math harness passed 293 tests before the change. All four new direction cases failed when run with the original position and Euler expressions. The fixed version passed 297 of 297 tests with `dotnet test tools/unity/dogfight-statetest`. The reference build `dotnet build tools/unity/dogfight-compile` compiled the runtime and EditMode tests with zero warnings and errors. The environment checklist passed for eight scenes. The changed Unity paths map to Dogfight only.

| Distance from engine axis | Old jet center | New jet center | Casing radius |
| --- | ---: | ---: | ---: |
| Source | 200 mm | 140 mm | 151 mm |
| Shoulder | 152 mm | 189 mm | 120 mm |
| Intake lip | 69 mm | 282 mm | 85 mm |

These are local geometry calculations. The tests also reserve clearance for the width of the tilted plume.

**NOT TESTED** — Unity Editor, rendered frames, player performance and the live input path. Run `BrakeJetsClearBothIntakesAndFadeOnRelease` in EditMode. In the next Dogfight player, compare the same chase view during cruise, a held B turn and release, including reduced motion. Watch for four distinct jets that clear both noses and fade after release.

**Tracking updates** — Keep the live Dogfight checks open. No external assets or new licensing requirements.
