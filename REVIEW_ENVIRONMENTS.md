# Space Dragon review environments

[Production order](ORDER_OF_OPERATIONS.md#2-engine) · [Opening playtest](docs/reports/2026-12-18-first-contact.md) · [SD-103 request](ideas/INBOX.md#review-environment-cleanup-and-sync)

**December 18, 2026** · Inventory complete from source. Build alignment and retirement of stale copies are open.

## Which version should I open?

| Question | Start here | What the result tells us |
| --- | --- | --- |
| Can a child follow the signal and get home? | **First Contact** desktop HTML or the story at the browser root | The complete browser opening through the preschool map. The portable file contains only the opening and practice. |
| How does this feel on the family PC? | **First Contact for Windows** regenerated from the review revision | Native camera, lighting, controls, sound and performance. A reference compile cannot answer this. |
| Is an individual mechanic working? | **Walk around**, **Arena**, **Town Drive** or **Dogfight** | A practice result. It does not unlock story rewards. |
| How does the new city movement feel? | [**Relay Run · draft 38**](https://github.com/paulmalmquist/space_dragon/pull/38) | A separate experiment. Keep its branch, saves and evidence distinct. |

## Cleanup and sync checklist

The team owns the following work before the next cross-build review. Keep a working fallback until the new build opens and its save has been checked.

- [x] Catalogue the launchers, scenes, ports, outputs, owners of progress and comparison tools below.
- [ ] Pick one full Git SHA for the review. Record the branch, clean or dirty state, review date, platform and reviewer. Mark exceptions such as Relay Run by their own SHA.
- [ ] Inventory actual shortcuts, old local servers, build folders, offline exports and any hosted previews on the review machines. Match each to a receipt. Mark it **current**, **comparison**, **stale** or **unknown**. Unknown stays out of the current list.
- [ ] Rebuild the matching browser preview and portable file. Verify the file hash, then regenerate each applicable Unity scene and player on Windows, one at a time. Compare the selected scene, rig, asset versions, controls and checkpoint format. Record intentional differences.
- [ ] Check each address from a fresh profile. Run the same story trip with a previous save. Confirm labs cannot advance the campaign. Record save location and version without copying saves or wiping a family profile.
- [ ] Consolidate current launch links into one local review page with build stamp, last check and known differences. Point shortcuts to those exact builds. Separate archives, reference galleries and draft experiments.
- [ ] Keep a dated rollback copy and the last accepted evidence. After a replacement opens successfully, move superseded outputs out of the active shortcuts. Retain source, original footage, reference photos and saves.
- [ ] Reopen from the launcher on a clean start. Confirm every current entry shows the intended revision and scene. Link the evidence here and in the [asset checklist](ASSET_CHECKLIST.md) where relevant.

**Known drift to resolve first.** The checked-in Unity build settings select Launch Lab and Orbit Lab. Use the named build entry for the intended scene. First Contact needs setup again to attach the animated child. The browser includes a companion and five illustrated cards. Unity currently goes directly from the pod to the scanner. Different localhost ports and local files have separate save contexts. Sync the build versions and compare equivalent milestones without moving or combining the saves.

## Browser, offline and hosted builds

Run from the repository root with Node 24, the relevant Git LFS objects and `npm ci`. Local URLs below use `127.0.0.1`. Verify the actual printed address. End a server before reusing its port.

| Environment | Entry or rebuild | Role and evidence |
| --- | --- | --- |
| Local development | `npm start` or `Start Space Dragon.cmd` · [5173](http://127.0.0.1:5173/space-dragon/) | Root has First Contact and Walk around. Sibling paths are [arena](http://127.0.0.1:5173/space-dragon/arena/), [drive](http://127.0.0.1:5173/space-dragon/drive/) and [dogfight](http://127.0.0.1:5173/space-dragon/dogfight/). Real notebook writes to the inbox. |
| Built browser | `npm run build` then `npm run preview` · [4173](http://127.0.0.1:4173/space-dragon/) | Serves the four entries from `dist/`. Rebuild after edits. No notebook. |
| Desktop portable | `node tools/first-contact/build.mjs` then `node tools/first-contact/check.mjs --full` | Pair `artifacts/first-contact-offline/First-Contact.html` with its receipt and verification output. Open the downloaded file in the same desktop browser profile for subsequent play. |
| Test fixtures | `npm test` · 5175. After build, `npm run test:production` · 4177 | Isolated Playwright sessions. Test notebook goes to `artifacts/test-inbox.md`. Keep these out of the family launcher. |
| Relay Run draft | Separate checkout at `4062f16` · `npm run dev -- --port 5183` · `/space-dragon/relay/` | 5183 is a suggested spare port. The branch command `npm run relay:offline` produces `artifacts/relay/Space-Dragon-Relay-Run.html`. |
| Website | Planned route `paulmalmquist.com/space-dragon/` | No deployment or live verification in this pass. Preserve the existing homepage. |

## Unity players and previews

Use [the existing Unity project](unity/SpaceDragon/README.md) at 6000.6.7f1. Run one Editor or batch operation at a time. Script names below are relative to `tools/unity/`. Output paths start in `unity/SpaceDragon/Builds/`. Run each listed action separately. Inspect the generated build receipt. Clear unintended port or URL overrides before switching scenes.

| Review | Build and open | Verify |
| --- | --- | --- |
| First Contact | `run.ps1` actions setup, test, windows or web. `Windows/SpaceDragon.exe` or `serve.mjs` · [5194](http://127.0.0.1:5194/space-dragon-unity/) | Check `genericStandInAttached`, run `verify-browser.mjs` through the map and reload. `benchmark-windows.ps1` is a separate measurement. |
| Playground | `npm run unity:playground:verify` then the setup, test, windows and play commands in the [runbook](docs/engineering/UNITY_PLAYGROUND_HANDOFF.md) | `Playground/Windows/LukePlayground.exe`. Test steering, swing, recovery and doorway clearance. Optional Web export has no dedicated server. |
| Arena | `npm run unity:arena:verify` then its setup, windows and play commands | `Arena/Windows/LukeArena.exe`. Use the shared Playground tests and a separate sidekick playtest. |
| [Town Drive](docs/engineering/UNITY_TOWN_DRIVE_HANDOFF.md) | `run-town-drive-tests.ps1`, then `run-town-drive-scene.ps1` actions Setup, TestScene and BuildWindows or BuildWeb with `-ReviewBuild` for web review. `serve-town-drive.mjs` · [5208](http://127.0.0.1:5208/space-dragon-town-drive/) | `town-drive-build-receipt.json`, `verify-town-drive.mjs`, `verify-town-drive-focus.mjs`. Keep review hooks out of regular builds. |
| [Dogfight](docs/engineering/UNITY_DOGFIGHT_HANDOFF.md) | `npm run unity:dogfight:setup`, then its test and build commands. `npm run unity:dogfight` · [5207](http://127.0.0.1:5207/space-dragon-dogfight/) | `npm run unity:dogfight:verify` and `verify-combat-upgrades.mjs`. Verify the threat direction in the current player. |
| [Launch → Orbit](unity/SpaceDragon/LAUNCH_LAB.md) | `run-launch.ps1` actions setup, test, windows or web. `serve-launch.mjs` · [5195](http://127.0.0.1:5195/space-dragon-launch/) | `verify-launch-browser.mjs` and `verify-launch-focus.mjs`. Check live and video transitions separately. |
| Relay Run draft only | On its branch use `npm run unity:relay:verify` then its setup, windows and play commands. | `RelayRun/Windows/RelayRun.exe`. Confirm this is the draft player before comparing movement. |

## Reference and capture tools

- The [visual review procedure](docs/DEVELOPMENT.md#first-contact-visual-review--sd-061) uses 5191 and writes `artifacts/visual-foundation/index.html`. The Town Drive comparison script uses 5182 with local anchors. Record the camera, quality, device and revision for comparisons.
- The local [dragon inspector](http://127.0.0.1:5173/space-dragon/tools/dragon-inspector/index.html?asset=dragon-flight-v003.glb) selects an explicit model. Compare the asset name against the Unity Dogfight inspection build. Keep model, Blender and audio previews separate from gameplay approvals.
- Keep the private family gallery, source media and recorded route material local. The standalone [sound preview](tools/audio-preview.html) and generated galleries describe the files they were built from.

## Review log

| Date | Build | Evidence | Still open |
| --- | --- | --- | --- |
| 2026-12-18 | SD-102 opening | [Build hash, commands and checks](docs/reports/2026-12-18-first-contact.md) | Windows rebuild, real-device review, launcher consolidation and archived-copy check |
| 2026-12-18 | Relay Run · 4062f16 | [Draft 38](https://github.com/paulmalmquist/space_dragon/pull/38) | Separate experiment. Reconcile shared navigation and planning files if promoted. |
