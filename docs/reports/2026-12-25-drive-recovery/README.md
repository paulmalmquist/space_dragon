# Town Drive · checkpoint recovery · December 25, 2026

**IMPLEMENTED** · SD-148, Phase 0. On the road back from the garden, a dropped write could leave the route guide enabled after a restart. A later attempt to save the same state could report success without writing it. Town Drive now checks both road slots before skipping a repeat, verifies backup rotation before replacing the primary and verifies the primary after flushing. An unsuccessful write can be retried. A newer format or a slot above 16,384 characters protects both slots. A stale session cannot roll a later checkpoint back. When only the backup is unreadable, a valid main save is still playable with writes disabled. The version, garden marker and campaign rewards are unchanged.

**VERIFIED** · Linux, .NET SDK 8.0.408, in-memory preferences. The 32 inputs matched the Git blobs at `7fda9d29591facc4f9015b85975fef9691fdf5e8`. Run `dotnet test tools/unity/town-journey-tests/TownJourneyTests.csproj -c Release -p:NuGetAudit=false`.

| Source under test | Result |
| --- | --- |
| Unchanged baseline | PASS · 71/71 |
| Baseline with eight new cases | FAIL · 71 passed, all eight new cases failed |
| First candidate with save and test-host fixes | PASS · 79/79, zero skipped |
| Three additional cases on that candidate | FAIL · two stale writes and an inaccessible backup |
| Final candidate | PASS · 82/82, zero skipped |

The new cases cover dropped primary and backup writes, repeated saves, a guided trip from leg 2 to the shelf and back with exactly one practice find, oversized and future data in either slot, and malformed primary recovery. The .NET host maps malformed JSON to the argument exception the Unity adapter handles.

| Tested changes relative to the base | SHA-256 |
| --- | --- |
| `unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveSave.cs` | `2d67fe7deaca7ad97611dee91b6cc92af6f0e807027fc9a089e708bd8727f3c6` |
| `unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Tests/Runtime/TownDriveJourneyTests.cs` | `08f79f4af1066db08e86b61b7f6deb07c4984ccca233d289e33c14e414fa14dc` |
| `tools/unity/town-journey-tests/Host.cs` | `0fcfa0381fccf54935898e0989c621ab1acaf6247ed9a2e2bf24a1db95fc1ed6` |

**NOT TESTED** · Unity serialization, durable disk writes, simultaneous writers, browser, Windows player, frame timing and physical controls. Readback verifies what the preferences API returns.

**REVIEWED** · No human play or release approval.

## Tracking updates

Keep the [Town Drive return route](../../../TEST_ENVIRONMENTS.md) open with the [First Contact reloads](../2026-12-25-contact-recovery/README.md).

**Next** · In a disposable Windows profile, return from the shelf and close the player before leg 3. Relaunch and check leg 2, the route guide off and one saved garden find.
