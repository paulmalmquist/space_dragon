# Space Dragon · From the driver door to aisle 55

December 19, 2026 · [SD-112](../../ideas/INBOX.md#native-immersion-and-player-videos) · [SD-113](../../ideas/INBOX.md#minivan-cockpit-references) · [Windows controls](2026-12-18-unity-immersion.md)

**The Unity source and managed route checks are ready. Native capture is still open.** The Linux workspace had the pinned Editor but no usable activation or Windows build support. The package manager also failed to start. There was no built player to record. The local source snapshot has 77 unresolved Git LFS pointers under Town Drive.

## Inside the minivan

The [two private cockpit photos](../world/REFERENCE_LOG.md#nr-11--minivan-cockpit) guide the N06 pass. The game uses original geometry. The driver door view informs seat colors and wheel controls. The console view informs the sloped selector, start ring, screen knob, cable, small horned dash toy and flip-top bottle in the front cup well. The steering trim follows the existing hub. The gear controls are decorative. The body, door pivot, driver eye and collision model retain their existing anchors.

At the open door the small controls should already be visible while the display faces stay dark. The displays wake 1.9 seconds into boarding. They stay on through the final roll at the store, turn off just after stopping and wake again as the driver gets back in. Check the live speed and rear view separately from the existing navigation texture. The boarding still now fires just after 1.12 seconds.

The new [cockpit geometry](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveCockpitGeometry.cs) adds 8,340 triangles across two meshes with one shared material. The static pieces follow the car and the moving pieces follow the wheel. The [runtime](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Runtime/TownDriveCockpit.cs) builds them once. A Blender fit check placed these meshes against the earlier vehicle geometry using studio lighting. The two inspection stills show the parked model with the steering centered. The driver's headrest is hidden and the door is omitted for the exterior view. Check final lighting and sightlines in the Windows player.

## Six changes to inspect on the trip

| Where | Implementation | What to watch |
| --- | --- | --- |
| Front step and streets | Porch details, mailboxes, collection bins, benches, hydrants and shelters placed along the route | Look for floating props and repeated patterns. |
| Home, ponds and medians | Planters, tree rings, waterside plants and median grass with localized wind | Watch the edge of the path and the original bird habitat. |
| Floors and pavement | Mineral finishes in the hall and material variation on asphalt, gutters and the forecourt | Check for shimmer, doubled surfaces and changes at distance. |
| Daylight and garden | Moving cloud cover, outdoor fill, sheltered aisle lighting and pickup spill | Watch sunlight across the windshield, shelf and floor. |
| Other vehicles | Stable body colors, alloy finishes, racks and cargo for the simulated traffic | Compare passing cars in both directions and check the brake lights. |
| Jog Road and the store | Guided inbound and outbound lanes, four separate tire heights and a shadow that follows the ramp | Check the turn, raised crossing, stop, reboarding and return to the same road pose. |

The guided route connects the road and bay. A blocked or unsuitable free-drive approach can still fade at the apron. Road traffic and pedestrians remain frozen during a store visit to preserve the road checkpoint. The return ends at Jog Road. Driving the part home and installing it remain separate work.

## Recording the Windows player

Use a Git LFS checkout and activated Unity 6000.6.7f1 with Windows build support. Close this project in the Editor and close its existing player. Run [Record Space Dragon.cmd](../../Record%20Space%20Dragon.cmd) for the full rehearsal or [Review Space Dragon.cmd](../../Review%20Space%20Dragon.cmd) for the gallery alone. Keep the game window visible. A fresh run builds Town Drive, checks 87 EditMode and 14 scene cases, and uses isolated in-memory progress.

The full rehearsal records the player's framebuffer at 1280 × 720 and 30 frames per simulated second. It includes the game mix when available. A missing mix produces a warning and silent video. Capture time does not measure real-time frame rate. The encoder uses a local FFmpeg or downloads the pinned Windows encoder and checks its digest. Keep the raw frames, receipts and logs local under `artifacts/unity-town-journey/<run>/`. The player, gallery and movie receipts must agree on the build ID.

| Movie | Review frames in order |
| --- | --- |
| 01-From-home.mp4 | Hall, threshold, driveway, boarding, road |
| 02-Neighborhood.mp4 | Neighborhood, approach |
| 03-Home-Depot.mp4 | Turn-in, parking, crossing, nursery, aisle, recovered |
| 04-Return.mp4 | Exit, reboarding, lot exit, returned |

## Checks completed in the workspace

- The .NET 8 journey suite passed 71 cases. Five trip variants exercise the actual C# route, traffic, saved pickup, paused reboarding and return. Four new managed cockpit checks cover the mesh, paint atlas, sightline, cup socket and steering sweep.
- The road parity harness passed all 14 groups and 161,426 assertions.
- Reference compilation passed with Windows development, Windows release, Editor test and WebGL symbols. It used the matching UnityEngine assemblies with stand-ins for Input System and URP APIs. Editor import, shader variants and player linking remain unchecked.
- A managed rehearsal with rendering omitted reached all 17 shot markers in both modes. A 120-frame synthetic encoder fixture produced four correctly sized clips with and without audio. Rejected cases included mismatched build IDs and missing frames.
- Still open are the actual Unity tests and build, the four native movies, manual steering, audio, hardware timing and owner review. Record the first visual or audible break with its build ID and timestamp.
