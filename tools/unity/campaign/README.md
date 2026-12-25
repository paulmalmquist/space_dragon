# Campaign memory

**Every future version must open every file in [tests/fixtures](tests/fixtures/).** Keep the original bytes, checksums and assertions. Add a migration, a separate synthetic fixture and a test for each new schema. Never regenerate a historical test to make it pass. Version 1 is a synthetic predecessor used to exercise migration. Version 2 is the first complete save emitted by this core. Lab and browser saves are separate formats and remain untouched.

From the repository root with .NET 8, run either command.

```sh
dotnet test tools/unity/campaign/tests/CampaignTests.csproj -c Release
dotnet run --project tools/unity/campaign/families/ThreeFamilies.csproj -c Release
```

The [rules](../../../unity/SpaceDragon/Assets/SpaceDragon/Campaign/Core/) target .NET Standard 2.1, with no engine, renderer or network dependencies. The demonstration deletes its temporary fictional saves. Its choices illustrate possible scenes and leave canon open.

## Saving a checkpoint

Give each campaign its own local directory outside the source tree. Never put a person's name or any identifying information in an ID. Call `Create()` only for an explicitly chosen new game in an empty slot. On return call `Load()`. Never automatically start over on failure.

```csharp
var store = new CampaignStore(localSlotDirectory);
CampaignState before = store.Load();
CampaignState saved = store.Update(edit =>
{
    edit.Begin("market.1");
    edit.Reward("market.1.bell-trade", "bell");
    edit.Free("otter.1", "market");
    edit.Checkpoint("return");
});
// Only now show success. The camera can skip or replay the handoff.
```

Call `Update` once per durable action or group of inseparable effects. The callback receives a private draft under an exclusive slot lock. Do no file I/O or presentation inside it. A stable reward key identifies one award for the entire campaign. Reuse the same key on every replay. A different amount or item for an existing key is an error. Component recovery and installation are distinct, monotone operations. A call to `Finish()` earns the mission's card if it was missed earlier. Multiple cards earned on one date retain their original order. Additional card IDs should be distinct from mission IDs.

Resume at the saved mission, checkpoint and roles. A repeated begin on an active mission preserves the checkpoint. Beginning a completed mission replays it from arrival and keeps all prior rewards. Sunrise takes the next explicit story day so duplicate callbacks cannot advance time twice. The host chooses when to move on. Later parties and the secret slot count remain provisional. No map, scene order or ending is gated by this rehearsal.

## Recovery

[December 25 recovery checks](../../../docs/reports/2026-12-25-campaign-recovery/README.md) cover a lost file at every mission pickup and ties among all three copies. When several readable copies tie for the highest generation, they must describe the same state. If any of them disagree, both Load and Update report a conflict before running a callback or replacing files. Preserve all copies for recovery. Older copies cannot overrule a single complete newer generation.

Three local files rotate. Never choose by file modification time. Each holds a generation, schema, sorted UTF-8 facts and a SHA-256 checksum covering header and payload. Digests detect damage. This is local storage, with no anti-cheat or cloud backup. The reader rejects oversized, duplicate, invalid and inconsistent facts. An unknown newer schema blocks writes. Migration happens in memory until the next successful save.

Each commit writes the two oldest slots in turn, flushes each to disk, opens it again and checks it. The newest previous file stays untouched throughout. On a torn write the highest complete generation wins, even if only one copy landed. If storage fails, report that the save was interrupted and reload before retrying. Never display success on an exception. If `Recovered` is true, tell the player a backup or a single good copy was used. If nothing validates, preserve all originals and surface the error. No automatic reset or erase operation exists.

## Dates and privacy

UTC calendar dates come from the system clock or an injected clock in tests. The last successful date is a lower bound if the clock goes backward. `ClockReversed` flags this case. New cards use that lower bound until the clock catches up. Existing dates never change. `RealDays(now)` counts calendar days since creation. It cannot authenticate an offline clock. There is no penalty or real-time gate.

Use stable content IDs only. Keep identities, learning, difficulty, avatars, audio and input traces outside this store. `Decide(Helper.Dragon, ...)` writes nothing. Only gold Offers carry decisions. Feed `Observe` occasional semantic movement, dodge and route choices, never raw input. Three bounded direction histograms support a prediction. A tie yields none. At saturation counts halve so patterns can change. These are facts about the entire save. They never select an ending.
