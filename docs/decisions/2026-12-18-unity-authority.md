# SD-110 · Unity and C# own production gameplay

December 18, 2026 · **CONFIRMED** · [Owner request](../../ideas/INBOX.md#unity-and-c-as-the-source-of-truth) · [Implementation and evidence](../reports/2026-12-18-unity-journey.md)

Paul chose Unity and C# for production. This strengthens [SD-072](2026-10-31-unity-channel-alignment.md) and supersedes instructions to extend the TypeScript prototype first, including the earlier choice to make the garden a browser-only visit. Use the existing project at `unity/SpaceDragon`. Do not maintain two gameplay implementations in lockstep.

1. Change the C# model, tests and Unity presentation together. For Town Drive, `Core` owns the route simulation, steering, arrival, proximity and pickup rules. `Runtime/TownDriveSession.cs` owns the current activity. The scene, audio, HUD and cameras observe that state. The Unity player sets the visual and control standard.
2. Use the checked-in Town Drive route, imported scene manifest and licensed assets directly. They began as exports and are now versioned Unity inputs. Loading or building the journey requires no Babylon server, npm, Python runtime or browser save. Keep reference comparisons read-only by default. A deliberate legacy reimport requires `--import-browser-reference` and review of the changed files.
3. Keep browser labs available for comparison, older saves, the Idea notebook and features awaiting migration. Keep Blender automation, validation scripts and other production tooling in the languages that suit them. Product changes and fixes start in Unity. The full campaign, flight and other scenes have separate migration and verification histories.
4. Treat managed simulation checks, Unity Editor tests, player evidence and human feedback as distinct results. Capture new gameplay footage in the Unity player. A test compiled against reference assemblies does not establish visual quality or performance.

## This trip

A fresh native session begins in the downstairs hall. The driver can follow the route guide or take over. A short fade covers the unmodeled driveway off Jog. The van rolls into the bay, the driver steps out, and control returns for the walk through the garden center. Esc returns to the van at the road position held during the visit. Mapping the intervening driveway for manual driving remains open.

The low bay, signal, automatic parking and appearance of the piece are implementation choices. [SD-109](2026-12-18-drive-from-home.md) confirms the location. Keep one local recovery marker and permit replays. Which part the family takes home, its purpose and where it belongs in Assembly remain open. Do not grant a second campaign component or overwrite learning progress.
