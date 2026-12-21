# Space Dragon · Home to Home Depot in Unity

December 18, 2026 · [SD-110](../decisions/2026-12-18-unity-authority.md) · [Owner request](../../ideas/INBOX.md#unity-and-c-as-the-source-of-truth) · [Assets](../../ASSET_CHECKLIST.md)

**Implemented in the existing Unity project.** The C# simulation passed the whole trip. The Windows player still needs to be built and played on a licensed Unity machine. This document makes no claim of a real Unity capture, photorealism, frame rate or release approval.

[SD-111](2026-12-18-unity-immersion.md) extends this route through the walk back and reboarding. The controls and rehearsal below reflect the current source.

## Start the game

Use the checkout of `codex/first-contact-journey` with Git LFS and an activated Unity 6000.6.7f1 installation including Windows build support. Close the project and its previous player. Double-click **Start Space Dragon.cmd** at the repository root. On a first build, allow time for the Git LFS models and Unity packages. The launcher checks that the project is idle, retrieves missing Unity inputs, regenerates Town Drive and builds the Windows player. It verifies the receipt before starting the executable. No web server or browser game is involved.

When only playing a previously verified build, open `unity/SpaceDragon/Builds/TownDriveWindows/TownDrive.exe` with its whole output folder intact. Rebuild after a source change. The separate Idea notebook and historic browser comparison are still available from Command Prompt with `"Start Space Dragon.cmd" --browser`.

## Walk, drive and recover the piece

| Location | What to do | What should happen |
| --- | --- | --- |
| Downstairs hall | Hold W. Press Space or F at the front door. | The door swings open. Steps change from the interior to the outside walk. A and D sidestep. Drag to look. |
| Driveway | Walk around the van to the driver’s side. Press Space or F. | The door opens and the camera ducks into the cabin. A seat belt and ignition follow. |
| Driver’s seat | Release W and press again. At the stop sign release W, check both ways, then press W. | The first left turn lines up with the street, then the route guide waits for a gap for the right onto Green Island. |
| Neighborhood | Hold W to follow the route. S brakes. A and D steer. C changes camera. F toggles guidance away from the store. | The guide follows the mapped roads and regulates speed for turns, vehicles and signals. It needs the player to accelerate. R resets to the last checkpoint. |
| Jog near Lantana | Come to a stop at the Home Depot prompt. Press F or click the prompt. | A short fade covers the unmapped turn-in. The van rolls to a stop in the lot. The driver gets out and faces the crossing. |
| Garden center | Hold W or press Space to follow the signal. Look past the annuals and the tank toward the covered aisle. | The sound quickens. The camera turns toward the yellow bags in aisle 55. Use Q/E or drag to look around. |
| Shelf | Press Space or F when the fragment is in reach. | The fragment reacts, a confirmation sounds and the device records one find. Repeating the visit replays the search without adding a duplicate. |
| Return | After the pickup, press Space or F to turn and walk back. Press again beside the van to board. Esc skips to the road. P pauses and M toggles steady camera. | The van returns to the stopped road position with the same heading, traffic clock and checkpoint. Release held keys before driving. |

A fresh Windows save opens in the hall. An existing trip can resume at the last checkpoint. To start again from a road checkpoint use Esc, **Start a new drive**, then confirm. This resets route progress. The separate find remains. **Quick drive** in the departure pause menu skips the walk.

## What the trip covers

- The guided 28.4 m hall and driveway walk, cabin, neighborhood, store and aisle run in the same Unity scene. The interior is an estimated furnished route. It does not include unrestricted access to all rooms.
- The public road is compressed. The drive covers about 1.36 km before the store prompt. The guide assists the route by feeding the regular driving simulation. The van parks automatically. Manual steering through the retail junction remains future work. The walk back through the nursery supports assisted and manual movement.
- The visit pauses road traffic and keeps the last road pose. C# samples parking and the exit at the same fixed rate as the walk. The player crosses the lot and walks through the gate. The low shelf is roughly 45 m from the first controllable parking lot position.
- The [NR-10 reference](../world/REFERENCE_LOG.md#nr-10--garden-center-walkthrough) informed the shade, nursery tables, tank, cart, orange racks and yellow stock. Source video, voices and shopper images stay out of the player. Layout and shelf placement are provisional.
- The device marker `space-dragon.unity.drive.garden.v1` is independent of the browser, learner and campaign. If storage is unavailable the game identifies a session-only recovery. No Assembly name, party or story reward has been chosen.

## Automated Windows rehearsal

Double-click **Review Space Dragon.cmd** to open the gallery on success. For an unattended run, use Command Prompt at the repository root.

```bat
"Start Space Dragon.cmd" -Smoke
```

For an Editor outside the normal Unity Hub path, append `-EditorPath "D:\Unity\6000.6.7f1\Editor\Unity.exe"` with the actual path. The rehearsal builds a Development player, checks the 69 EditMode cases and 14 generated-scene cases, then runs the visible player with an isolated memory store. It uses semantic controls and the production session. Its clock advances in steps. It is unsuitable for measuring frame rate, physical keyboard latency or real device persistence.

The rehearsal requires an affirmative player log, a JSON report, both checkpoints, a recovery, the original road pose on return and 15 fresh PNGs under `artifacts/unity-town-journey/<timestamp>/`. Inspect the [local gallery and checklist](2026-12-18-unity-immersion.md) before signing off. Rebuild normally for play. The release player has no rehearsal driver.

## Original SD-110 verification receipt

Base `286d1e3` plus the SD-110 change set on `codex/first-contact-journey`. Tested on Linux with .NET SDK 8.0.428. Changed source lives under [TownDrive](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive), [Unity tooling](../../tools/unity), the root launcher and production documentation.

| Check | Result | What was measured |
| --- | --- | --- |
| `dotnet test tools/unity/town-journey-tests/TownJourneyTests.csproj -c Release` | PASS | 46 NUnit cases. This host compiles actual Core, session, save and JSON source. It supplies a filesystem path, a field JSON adapter and test storage outside Unity. |
| Full trip with 1, 3 and 6 physics ticks per input frame | PASS | 64 traffic vehicles, 1,759 imported obstacle proxies plus route closures. All three stopped at 1,356.82–1,356.84 m with zero recorded contacts. The middle run reloaded at leg 1. All reached leg 2, parked, recovered, returned and replayed with exactly one find write. |
| Parking path and garden boundaries | PASS | 552 samples cover stopping, the door swing and driver eye clearance. Both aisle edges, interrupted parking, pauses, storage failures, unknown save values and duplicate interactions are covered. |
| `dotnet run --project tools/unity/town-drive-parity/TownDriveParity.csproj -c Release` | PASS | 14 historical regression groups and 161,426 assertions. Separate 17,500-tick lap with zero contact ticks. |
| Sidewalk and neighborhood comparison | PASS | The old frozen pedestrian sample differed from the reviewed sidewalk changes. The C# population now respects separate walking runs on each side of the connector and the gaps between driveway aprons. A deliberate fixture refresh changed pedestrian positions and provenance only. The traffic frames stayed identical. The ambient comparison passed with `--verify`. |
| Repository checks | PASS | Unity metadata and foundation checks, 51 Python tooling tests, 18 reference records and 430 Node comparison tests. No browser footage was substituted for Unity. |
| Managed reference compilation | PASS | Core, Unity JSON adapter, runtime and non-Editor-dependent tests compiled separately with Windows, Windows development, Editor and WebGL defines. Public Unity 2021.3.33 module references and stand-ins for Input System and the URP rear camera were used. This does not run the pinned Editor. |
| Geometry and audio diagnostics | PASS | Off-engine checks of generated buffers found no invalid nursery triangles or tested walkway intrusions. Parking and pedestrian footprints were clear in storefront samples. Ten generated clips had finite samples. Lighting, shaders and audible mix need a player. |
| Launcher control flow | PASS | 24 PowerShell scenarios with simulated Windows, LFS, Editor and player outcomes, including bad captures, wrong build, unavailable models and launch failure. |
| Unity asset import, EditMode, generated scene, native launch, real screenshots and manual controls | BLOCKED | No licensed Editor or Windows player environment here. There are 77 unresolved Town Drive Git LFS files in this checkout and 216 across the shared Unity Assets tree. The Windows launcher checks and hydrates them before import. |

**Review state** · Human visual, sound, gamepad and hardware review remain open. No production deployment or release approval. The earlier HTML and footage show the [browser study](2026-12-18-drive-from-home.md). They are not evidence for the Windows build.
