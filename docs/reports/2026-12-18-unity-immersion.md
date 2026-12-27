# Space Dragon · The walk back to the van

December 18, 2026 · [SD-111](../../ideas/INBOX.md#unity-journey-immersion) · [Play the route](2026-12-18-unity-journey.md) · [Review register](../../REVIEW_ENVIRONMENTS.md)

**The C# round trip passes in simulation. Windows play and picture review remain open.** This change builds on `0fe0b5c` on `codex/first-contact-journey`. The Unity project and the [Town Drive C# source](../../unity/SpaceDragon/Assets/SpaceDragon/TownDrive) own the experience.

## Play or inspect

Use a Windows checkout with Git LFS and Unity 6000.6.7f1 activated with Windows build support. Close this project and its player first. These launchers select the Town Drive scene explicitly. The project's generic Build and Run targets other labs.

| From the repository root | Result |
| --- | --- |
| [Start Space Dragon.cmd](../../Start%20Space%20Dragon.cmd) | Build the regular game and play with the device save. |
| [Review Space Dragon.cmd](../../Review%20Space%20Dragon.cmd) | Build a Development player, run the Editor checks and play through automatically using isolated memory. Open the local gallery only on success. |
| `"Start Space Dragon.cmd" -Smoke` in Command Prompt | Same checks and isolated trip. Print the gallery location and leave the browser closed. |

For an Editor outside Unity Hub's default location, append `-EditorPath "D:\Unity\6000.6.7f1\Editor\Unity.exe"` with the installed path. Keep the player visible during review. The Development rehearsal advances the clock in steps. Use a regular playthrough to assess timing and sound.

1. Walk with **W**, open the front door and board with **Space** or **F**. Let go of W before driving. At the first stop, release W, check traffic, and press it again.
2. Follow the guide to Home Depot. Press **F** at the stop. Cross the lot with **W** or press **Space** to follow the signal. Collect the piece with **Space** or **F** near the yellow bags.
3. Once the pickup registers, press **Space** or **F** to turn and walk back. W or S takes over. Space pauses or resumes the assisted walk. At the van, press **Space** or **F** to board. **Esc** skips to the road during a visit. **P** pauses.
4. Compare normal motion with **M** or the pause menu's steady camera. It holds the field of view steady within each mode, removes step bob and keeps the cabin horizon level. The van body still moves. The option lasts for this session.

## What to look and listen for

The launcher writes a fresh `artifacts/unity-town-journey/<UTC timestamp>/review.html` with 15 embedded PNGs, Unity version, build ID and route distance. The gallery is local. Use arrow keys to compare frames and click an enlarged image for 1:1 detail. The separate log and JSON may contain machine information. Keep the original captures and logs out of Git.

| Frames | Inspect on the real player |
| --- | --- |
| 1–3 · Hall, threshold, driveway | Look through the framed pane before opening the door. Check the moving light, floor shadows, rug, trim and porch steps against the home reference. |
| 4–6 · Boarding, road, neighborhood | Hold Q/E through boarding as a separate manual test. Check the mirror and headliner. Watch the van settle on its tires, look for two pairs of feeding ibises and listen for passing vehicles through the change from outdoors to cabin. |
| 7–10 · Approach, parking, crossing, nursery | The guide should announce the garden stop before the Lantana turn. Check sign visibility, tire contact, the door swing and whether the gate is visible from the crossing. |
| 11–12 · Aisle, recovery | Check yellow stock, fragment glow, spatial cue and one pickup. Confirm real save persistence with a regular launch. |
| 13–15 · Exit, reboarding, road | Interrupt the return and resume. Check door clearance, pause while it is open, and confirm there is no lurch back into traffic. |

The store is still a staged visit. A fade covers the unmapped retail turn. The van rolls into a fixed bay and leaves the road clock suspended. Reboarding restores the exact stopped pose. The return does not yet cover driving home or installing the component. The furnished route and nursery remain estimates pending reference comparison. No campaign identity or reward has been assigned.

## Verification on the development host

| Check | Evidence |
| --- | --- |
| Production C# with the .NET 8 host | 61 NUnit cases passed. Four journeys at 1, 3 and 6 fixed ticks per input frame, including one checkpoint reload. All stopped at 1,356.81–1,356.82 m with 64 traffic vehicles, 1,759 imported obstacle proxies, zero contacts and one find write through replay. |
| Return and vehicle motion | Tests cover takeover from either side, pause, exact door position, stationary reboarding, recovery and suspension response. A separate guided pose replay at 12–144 Hz measured peak pitch below 0.54° and roll below 0.70°. These readings describe simulation inputs to the view. |
| Road regression | 14 groups and 161,426 assertions passed against the existing reference fixtures. |
| Compilation | Four C# reference builds passed for Windows release, Windows development, Editor and WebGL symbols. They used UnityEngine 2021.3 references and substitutes for input and rear-view APIs. They cannot verify Unity 6 imports, GPU variants or player linking. |
| Rehearsal and gallery | A dry run of the sequence reached all 15 triggers. The PowerShell harness passed 36 simulated launcher cases, including the interactive open. Chromium checked the gallery at four sizes with fixture images, keyboard navigation, exact downloads and no network requests. |
| Native checks still required | 69 EditMode cases, 14 scene checks, the Windows playthrough, real PNGs and a manual listening and performance pass. This Linux host has no activated Editor or Windows player. The checkout has 216 unresolved Unity LFS pointers including 77 under Town Drive. |

Reproduce the managed checks from the repository root.

```sh
dotnet test tools/unity/town-journey-tests/TownJourneyTests.csproj --configuration Release
dotnet run --project tools/unity/town-drive-parity/TownDriveParity.csproj --configuration Release
```

Record the first visible or audible break with the build ID, stage, input and camera mode. Review the real player before tuning material brightness or increasing the scene's draw cost.
