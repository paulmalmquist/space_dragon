# Continue safely after a lost or conflicting save

December 25, 2026 · [Campaign store](../../../unity/SpaceDragon/Assets/SpaceDragon/Campaign/Core/CampaignStore.cs) · [Tests](../../../tools/unity/campaign/tests/RecoveryTests.cs) · [Save contract](../../../tools/unity/campaign/README.md)

**Result** · A disagreement in the third copy can no longer be silently overwritten. Recovery after losing one file between pickup and installation kept one reward and the correct checkpoint in 120 synthetic interruptions.

## IMPLEMENTED

Branch `build/campaign-memory`, based on [c707b47](https://github.com/paulmalmquist/space_dragon/commit/c707b472ee11f78ce290bb295da7a39faef8a0bb). The [test checklist](https://github.com/paulmalmquist/space_dragon/blob/9280af813d033ae62a26647d42d71bbb5aa8115a/TEST_ENVIRONMENTS.md) calls for recovery before and after installation under R21 and the campaign harness.

The save reader previously compared only the first two copies when the highest generation was tied. An independently valid third copy could contain a different checkpoint at the same generation. With that copy in slot C, Load selected a checkpoint without warning and Update could replace C. Both failure cases reproduced. The store now checks all copies tied for newest, rejecting disagreements before invoking the edit callback. A genuinely newer complete copy still wins over older ones. No schema, migration, historical fixture, story, scene or lab-save edits.

## VERIFIED

Linux · .NET 8.0.408 · Node 24.24.0. The original 67 campaign tests passed before the change. Two new tests failed against the original code with the differing checkpoint in C. Both now pass.

| Check | Result |
| --- | --- |
| Campaign memory | 78 passed, zero skipped. Includes all slot positions on read and update, three matching copies, one newer generation over two conflicting older saves and both permanent fixtures. |
| Interrupted pickup | Three tests cover 40 registered save slots each. After each pickup, damage one copy, reopen, retry the reward, install and finish. Recheck card order and exact inventory after every restart. |
| Scenario mapping | All 40 save keys mapped once to the [scenario list](https://github.com/paulmalmquist/space_dragon/blob/9280af813d033ae62a26647d42d71bbb5aa8115a/tools/environments/campaign.json) using PlanningId or the two-digit chapter ID. Ten chapters, 25 off-Earth slots and five provisional secret slots. The extra garden stop, eight travel legs and two ending scenarios have no separate mission IDs. |
| Three fictional journeys | Day 1 through 47 output matched the original byte for byte. SHA-256 `b8c978e6a9ec7ec477f7412962ce05b8891613accf34e3b285259a6c30b72dac`. |
| Existing scene rules | 445 passed, zero skipped. First Contact 49, Town Drive 71, traversal 36, Dogfight 281, launch 8. Separate assembly inputs, unchanged at c707b47. |
| Parity | Traversal 35,996 assertions over 16 scenarios. Town Drive 161,426 across 14 groups. |
| Node and metadata | 456 unit tests passed, zero skipped, including a repeat with the revised campaign sources present. Campaign Unity sidecars present. |

Run these commands at the repository root. The [original receipt](../2026-12-24-campaign-memory/README.md) lists the separate five scene suites and parity commands.

~~~sh
dotnet test tools/unity/campaign/tests/CampaignTests.csproj -c Release --nologo
dotnet run --project tools/unity/campaign/families/ThreeFamilies.csproj -c Release
node tools/unity/ensure-metas.mjs Campaign --check
npm run test:unit
~~~

## REVIEWED

No family play or human approval recorded. Only synthetic saves in temporary directories were used.

## NOT TESTED

Windows, Unity import, controller input, actual power loss, device storage, native Continue or game integration. The tested rules remain on the campaign branch. No real player save was opened.

## Tracking updates

Keep the existing Phase 0 Windows gate. Next, test the First Contact map and installation reloads in the native player with a disposable slot. Keep those lab saves isolated. When the campaign host is connected, test one complete recovery through quit and Continue. A conflict should preserve the slot and never trigger an automatic new game.
