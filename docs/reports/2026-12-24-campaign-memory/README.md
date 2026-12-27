# What the family brings home

**[Read the three journeys from Day 1 to Day 47](families.md)** · [Save contract and commands](../../../tools/unity/campaign/README.md)

The family that took every Offer can choose the same ending as the family that did everything by hand. The difference is in the memories. In the mixed save, the fruit stall sings, the hat stall stays quiet, and the pottery comes back when someone returns to do it by hand. The dragon's help leaves no Offer, score or penalty.

## Scope

**IMPLEMENTED** on `build/campaign-memory`, Phase 1 rules only, authorized before the Windows review. Base `be1d594b0f1494454941e792ab99148b617ad11d` combines integration `d51f877` and main `3930351`. Changes are confined to `unity/SpaceDragon/Assets/SpaceDragon/Campaign` and its metadata, `tools/unity/campaign`, the existing managed CI job and this report directory. No scene, narrative, tracking or lab-save edits.

- A .NET Standard 2.1 assembly with no engine references remembers days, checkpoint, roster, recovered and installed parts, vocabulary, flags, inventory, cards in acquisition order, rescues, stamps, broken yeses, completed missions and unlocked endings. World facts, Offers, promises, egg history and nine bounded tendency counters belong to a save. No account, learning profile, names of players, input recordings or audio are collected.
- All 12 assigned parties match the storybook, including all five Market Moon rosters. The opening, Earth finale and Crossing have no field party. Future roles are open. Five reserved secret slots are provisional. Including them gives the test 40 slots. The demo places them on Day 47 and uses a four-year gap on a simulated calendar. Those examples and proposed responses to choices make no story decisions.
- Commit only through `CampaignStore.Update`. Two checked copies rotate around a previous good file. Repeated keys cannot increase balances. Clock rollback preserves the last observed UTC day and sets a warning. A bad or newer save cannot silently become a new game. No reset command is included.
- Version 1 is a synthetic earlier campaign schema. Version 2 was written by this implementation. Its [permanent fixture](../../../tools/unity/campaign/tests/fixtures/v2.save) has SHA-256 `d28270597b933d356af966cd19ddd9abebe12f4b373345f2f38a9f5e0415e444`. Future versions must read both original files. CI runs the compatibility tests and three journeys.

## Evidence

**VERIFIED** on Linux x64, .NET SDK 8.0.408, Node 24.24.0. The cloud checkout used the exact source and test inputs for each suite. Repeated all five existing managed projects and the Node set with the final campaign sources present. No test was skipped.

| Check from repository root | Result |
| --- | --- |
| `dotnet test tools/unity/campaign/tests/CampaignTests.csproj --configuration Release --nologo` | PASS 67/67 in 2 s of test time. Includes mid-mission reloads and replay across every slot, rewards, migration, invalid facts, storage failure, overlap, dates, help and habits. |
| `dotnet run --project tools/unity/campaign/families/ThreeFamilies.csproj --configuration Release` | PASS twice. 11.1 s with build, 3.4 s warm. Three temporary campaigns reloaded and removed. Identical output SHA-256 `b8c978e6a9ec7ec477f7412962ce05b8891613accf34e3b285259a6c30b72dac`. |
| `node tools/unity/ensure-metas.mjs Campaign --check` | PASS. All eight metadata files present. |
| `dotnet test tools/unity/<project>.csproj -c Release --no-restore --nologo` after restore | PASS 445/445. Contact 49, Dogfight 281, Launch 8, Town 71, Traversal 36. Projects listed below. |
| `dotnet run --project tools/unity/town-drive-parity/TownDriveParity.csproj -c Release` | PASS 161,426 assertions in 14 groups. |
| `dotnet run --project tools/unity/traversal-parity/harness/TraversalParity.csproj -c Release` | PASS 35,996 assertions over 10,329 steps. |
| `npm run test:unit` | PASS 456/456, 70 files, 22 s on final run. |

```sh
for project in contact-statetest/ContactStateTests dogfight-statetest/DogfightStateTests \
  launch-statetest/LaunchStateTests town-journey-tests/TownJourneyTests \
  traversal-parity/editmode/TraversalEditModeTests
do
  dotnet test "tools/unity/$project.csproj" -c Release --nologo
done
```

A first checkout read a partial Town JSON and lacked seven Node fixtures. Town initially passed 70/71 and Node 441/456. After restoring and verifying those inputs, both suites passed unchanged. The second full run with campaign sources also passed.

The recovery test truncated the 533-byte sample at all 533 incomplete lengths for both the first write and the mirror. All 1,066 reloads selected a complete generation. It separately checked bit flips, a bad spare, loss of all copies, malformed data with a matching checksum, conflicting generations, an unsupported future schema and a clock moved back nine years. Corruption of all copies raises an error and preserves the files.

**REVIEWED** — No human review or family play. **NOT TESTED** — Unity import, Editor, Windows filesystem and player, scene wiring, physical power loss and multi-year real time. Local checks do not establish a green remote workflow. No deployment or release approval. Leaving the branch unmerged keeps every existing lab independent.

## Tracking updates

Record SD-150 Phase 1 managed coverage and the permanent fixture requirement. Keep the Windows play gate, ending choices, secret mission count and future parties open. Save adapters in scenes, menus and any later content remain outside this change.
