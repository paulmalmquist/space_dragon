# First Contact · Keep the installed module after a second session closes

December 25, 2026 · SD-148 · [First Contact reloads](../../../TEST_ENVIRONMENTS.md) · [Storage](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/FirstContactStorage.cs) · [Regression cases](../../../unity/SpaceDragon/Assets/SpaceDragon/Tests/EditMode/FirstContactProgressTests.cs)

## IMPLEMENTED

An old session at the map could save over a completed installation. Before saving, compare the slot with the text observed by this session. On conflict leave the slot alone and keep playing with temporary progress. Verify the result after flushing before reporting success. A failed flush can leave the attempted value visible. Retry only if the store still shows the prior value or that attempt.

This protects changes observable through the preference store. It cannot lock a separate process, detect a change hidden by a cache or prove a disk write. No save format, key, reward, mission order or presentation changes.

## VERIFIED

The base was [7fda9d2](https://github.com/paulmalmquist/space_dragon/tree/7fda9d29591facc4f9015b85975fef9691fdf5e8). The original 49 tests passed. Six of seven additional cases failed against that version. All 56 passed with this change. A synthetic second session kept one pod reward, one installation and one restored note through reload. Cases include loss of a slot, replacement by a future save or invalid data, a dropped write, failed flush and retry. No player data was used.

Linux x64, .NET 8.0.408 and Node 24.24.0, including the [adjacent road changes](../2026-12-25-drive-recovery/README.md) in the same commit.

- Five C# suites passed 463 checks, zero skipped. First Contact 56, Town Drive 82, traversal 36, Dogfight 281 and launch 8.
- Traversal parity passed 35,996 assertions. Town Drive parity passed 161,426. All 478 Node unit tests passed.
- First Contact reference compiles included 31 C# sources each for Windows and WebGL. Both finished with zero warnings and errors, using the repository's UnityEngine.Modules 2021.3.33 reference package.

Run from the repository root with the [managed tools](../../../tools/phase0/README.md#resume-from-a-nudge). The focused commands are below.

~~~sh
dotnet test tools/unity/contact-statetest -c Release --nologo
dotnet build tools/unity/contact-compile -c Release --no-incremental
dotnet build tools/unity/contact-compile -c Release --no-incremental -p:DefineConstants=UNITY_WEBGL
npm run test:unit
~~~

## REVIEWED

No human play, adoption or release decision.

## NOT TESTED

Unity, PlayerPrefs persistence, power loss, physical controls, Microsoft Windows and native play. The automated checks use in-memory stores and a JSON substitute.

## Tracking updates

Keep SD-148 and the native journey open. Next, run First Contact on the prepared Windows machine with disposable saves and verify both reloads. The integration branch and the separate campaign memory system are unchanged. The fixes here need their own native evidence before adoption.
