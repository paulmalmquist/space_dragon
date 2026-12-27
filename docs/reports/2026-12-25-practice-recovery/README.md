# Practice saves · 25 December 2026

**Scope** · [LukePlayground-3, LukeArena-3 and RelayRun-3](../../../TEST_ENVIRONMENTS.md#3--lukes-playground) on `build/keep-building`. The tested source is the commit adding this receipt. Its parent [fc8767d](https://github.com/paulmalmquist/space_dragon/tree/fc8767d90239b493d221a5af669598556b91baad) is the comparison and rollback point. The three practice games retain their separate keys and versions. Campaign progress is outside this change.

## What changed

| Reproduction with disposable records | Observed result after the change |
| --- | --- |
| Damage the primary, leave a newer backup and save twice. Try a clear. Also replace a record after loading. | A newer version in either copy blocks writes and resets. A warning explains why. A failed write or verification stops further attempts during the visit. |
| Truncate a Playground or Relay record before its pickup list. Leave a readable backup. | Load the backup. An explicit empty list still means a fresh start. An older open visit cannot erase the other visit’s sparks. |
| Delete the middle signal from a completed Relay save and retain the receiver and five gates. | Prefer a good backup. Without one, the two known signals remain and the flight stays locked. |
| Load two course pickups and a ring star. Save against a second record with the other three pickups and three stealth stars. | Reload with all five pickups, one course star, the ring and stealth stars and zero recorded lap time. Previously the combined record failed validation. |
| Clear the Arena stars in a second visit and let the old visit save. | The cleared record survives and the prior score remains in the backup. |

## Evidence

- In a temporary .NET 8 harness, the same 51 cases passed **34 before and 51 after**. It compiled the production traversal core and the save methods extracted from the two Unity components. A memory store and presentation stubs isolated the save paths. The idle visit after a clear was a separate case alongside the original 50.
- [Sixteen new permanent tests](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Tests/EditMode/PracticeSavePairTests.cs) cover both copies, missing lists, interrupted storage, recovery, signal and star rules. Run `dotnet test tools/unity/traversal-parity/editmode -c Release`. All 52 traversal tests passed outside Unity. First Contact 66, Town Drive 92, Dogfight 281 and Launch 8 also passed. Total 499, zero skipped. Traversal and Town Drive parity passed 35,996 and 161,426 assertions respectively.
- The Playground reference build compiled 31 C# files with zero warnings or errors against Unity 2021 reference assemblies and the project shims. Windows-only review code was excluded. Both new script sidecars passed the metadata check.
- `npm run test:unit` passed 479 tests. A change to either shared Playground session or runtime source now reopens both Playground and Relay. The save helper reopens all three practice routes. The board covers 2,973 files and 188 checks.

**Still open** · These results cover changes visible through the store at read time. PlayerPrefs has no cross-process lock here. Readback cannot prove an OS flush survived a crash. No real saves, Editor, native player, frame timings, visual review or release tests were involved. Keep all three checks open for disposable Windows profiles on a build containing these changes.

**Next** · The first native prerequisite remains First Contact through both reloads on the designated integration revision. Keep evidence for this branch separate.
