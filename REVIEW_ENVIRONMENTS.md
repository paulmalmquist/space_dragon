# Space Dragon review environments

**December 27 · The [master list](docs/plans/MASTER_LIST.md) is the one list of play and review environments, with their standards and gaps.** Paul retired the overlapping registers (D10): this page keeps only its commands and hand checks. Also retired on December 27: the proposed review menu below (D9) and keeping the browser builds in step with Unity (D4, D6). The browser builds stay as frozen references and rollback.

**December 25 · [Current checklist](TEST_ENVIRONMENTS.md)** · [Search files by scene](tools/environments/README.md). The review menu below includes earlier prototype routes. Use the current story order for campaign rehearsal. The Passenger precedes Space Blocks. The garden center is an extra stop.

[Production order](ORDER_OF_OPERATIONS.md#2-engine) · [Opening playtest](docs/reports/2026-12-18-first-contact.md) · [SD-103 request](ideas/INBOX.md#review-environment-cleanup-and-sync)

**December 18, 2026** · Inventory complete from source. Build alignment and retirement of stale copies are open.

**[Local review status](#local-review-status)** · [Proposed complete menu](#proposed-review-menu) · [Cleanup checklist](#cleanup-and-sync-checklist) · [Browser builds](#browser-offline-and-hosted-builds) · [Unity players](#unity-players-and-previews)

## Which version should I open?

[**Watch Unity clips by scene**](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) · [VECTOR roll and build checks](docs/reports/2026-12-26-vector/README.md)

| What you want to check | Where to start | Identity and limits |
| --- | --- | --- |
| The Unity Dogfight roll | `Play Space Dragon.cmd -All` → 4 for diagnostics. The default shortcut opens Story. | Check **Dogfight · VECTOR** and the revision containing the fix, or a later build containing it. A launch date alone cannot identify the player. |
| Lighting, materials or frame time | The matching Unity Windows player on the target GPU | Measure during live play with capture off. Offline recording fixes the simulation step. |
| Web screenshots, web clips and the family site | An actual Unity WebGL export with a matching build stamp | The configured cloud scene is First Contact. Its existing movies are silent. New automated web checks currently take stills. Web delivery does not establish Windows performance. |
| Windows movies | [First Contact and The Hum](docs/reports/2026-12-27-offline-capture/README.md) | First Contact follows the bedroom route to the map. The Hum opens in the living room and reaches Day 2. Both use 60 fixed steps per second with game sound. |
| Historical mechanics | Browser development and preview servers, standalone HTML | Dogfight uses Three.js. First Contact, Town Drive, Arena and Relay Run use Babylon.js. The persistent **Reference** label identifies these labs. Each origin or offline copy may have a separate save. |

Match **scene, engine, code word and revision** before treating any two results as the same build. F2 displays the change list in Unity. **SAME SHA** compares the installed revision to the local checkout only. **OTHER SHA** flags a different revision. **ARCHIVE** means a saved player from the shelf. **UNSTAMPED** and **NO GIT** leave a comparison unverified. No local menu label proves a build is the newest on GitHub. Existing copies need a rebuild to display new labels.

The earlier inventory below describes the old entry points and remaining device checks.

**Phase 0 · SD-148.** [Windows runner and offline dashboard](tools/phase0/README.md) for the eight integrated Unity scenes. [Scene receipts](docs/reports/2026-12-21-phase-0/README.md) distinguish engine-free test counts, player tests, frame times and footage. The Windows run remains pending.

**Production review · SD-112.** [Record Space Dragon.cmd](Record%20Space%20Dragon.cmd) builds the [Unity Windows journey](docs/reports/2026-12-19-native-immersion.md), runs the rehearsal with a dedicated save and opens the private gallery and movies folder. [Review Space Dragon.cmd](Review%20Space%20Dragon.cmd) runs just the 17-view rehearsal. Both use the same player target. Keep older browser comparisons separate.

| Question | Start here | What the result tells us |
| --- | --- | --- |
| Can a child follow the signal and get home? | Unity First Contact for the current game. Desktop HTML or the browser root for the historical reference | [Story through Assembly](docs/reports/2026-12-18-space-blocks.md), one restored note and a saved installation. |
| Does the house feel familiar? | **Explore home** for both floors, **House tour** for the 15 close-ups, **Walk around** for practice | Confirm the measured footprint before revising the older practice geometry. |
| Can I walk from inside to the driver’s seat? | [Windows Town Drive](docs/reports/2026-12-18-unity-journey.md) via `Start Space Dragon.cmd` | Fresh start in the hall. Open the door, round the van, board and release W. |
| Can I find the piece at Home Depot? | Same Unity session, hold W with the guide and press F at the stop near Jog and Lantana | Check the assisted parking, crossing, plant tables, aisle 55, pickup and return to the van. |
| Can I see where to turn? | [**Town Drive**](docs/reports/2026-12-18-town-drive.md) or **Quick drive** in the current standalone build | Start at home, compare chase and cabin, check the collector and gate, then reload a stop. Drive saves are separate. |
| How does this feel on the family PC? | **First Contact for Windows** regenerated from the review revision | Native camera, lighting, controls, sound and performance. A reference compile cannot answer this. |
| Is an individual mechanic working? | **Walk around**, **Arena**, **Town Drive** or **Dogfight** | A practice result. It does not unlock story rewards. |
| How does the new city movement feel? | [**Relay Run**](docs/reports/2026-12-17-relay-run.md) | Review the same revision as Playground. Keep its practice save and play notes separate. |

## Proposed review menu

**Retired December 27 (master list D9).** Paul asked for one program (SD-156), so this menu won't be built. Kept as history.

**One launcher, six sections and 24 review options.** Each option opens a specific scene, camera, encounter, test or save. Reuse the same game code and assets. Keep a normal **Play** button for the family. A separate **Review** button opens this menu with a disposable profile. The menu is a proposal under [SD-103](ideas/INBOX.md#proposed-review-menu), and the [current commands](#browser-offline-and-hosted-builds) remain the way to open each existing build.

### First rollout

1. **Make the opening repeatable.** Show the branch, revision, platform and save scope. Pin First Contact, the 15 house views, movement and camera, the audio mix and a checkpoint before the return walk. A reviewer should be able to compare two versions in the same place.
2. **Prove the first two recoveries.** Add a mission picker with pre-pickup, carrying, installed and next-day states. Test Luke and Maria first, then Luna and Lyla. Keep the player's first trip at Space Blocks. Use presets for both missions instead of duplicating whole builds.
3. **Expand when the mechanics are ready.** Add the same review controls to the assembled dragon, travel, combat and each new planet. Rehearse Tunnel Run after both flight models work. Add headset review only if the [VR prototype](docs/engineering/VR_READINESS.md) is commissioned.

### Where each review runs

| Review setting | Use it for | Keep separate |
| --- | --- | --- |
| Local workshop | Blender sources, asset comparisons, audio stems, Unity Editor and fast browser iterations | Private references and editing tools |
| Windows candidate | Primary visual, input, lighting and performance decisions on the family PC | Debug builds and real player saves |
| Browser preview | Fast comparisons across the five existing entries and device layouts | Development notebook and real campaign rewards |
| Portable playtest | A known offline file for the family with a verified hash | File-specific progress and any experimental lab |
| Automated checks | Repeatable state tests, screenshots and simulated input on isolated profiles | Manual art decisions and physical device acceptance |
| Private release rehearsal, when needed | Test installation, hosting paths, clean start, update and rollback on a release candidate | Live website and production saves. No new hosting is required now. |

### How to read the list

**Playable** means an existing route can answer the main question. **Partial** means useful pieces exist but the full exercise needs more work. **Planned** means the end-to-end exercise is missing. These are review capabilities, independent of art and release approval. **Now** uses the opening and existing labs, **Next** supports the first two recoveries and **Later** depends on the expanded campaign. Numbers refer to the [16 production priorities](ORDER_OF_OPERATIONS.md#the-16-production-priorities).

### Play the story

Can a new player follow the story and return tomorrow?

| Option | Availability | When | Priorities | Start from | What to check |
| --- | --- | --- | --- | --- | --- |
| First Contact | Playable | Now | 1, 4, 6 | Browser story and offline file | Start at the computer, find the pod, meet the five suits and carry the scan back. The child can point out the next destination with sound off. |
| Map and travel | Partial | Next | 5, 6, 7 | Story map plus Town Drive | Pick a pictured destination, leave home, arrive and return. The family, objective and route must stay consistent across the changes of scene. |
| Mission rehearsal | Planned | Next | 6, 7, 8, 9 | Two reusable mission presets | Start at a chosen mission checkpoint. Build Rooftop Stars first. Then play Space Blocks first and check that both parts remain installed after a restart. |
| Full campaign | Planned | Later | 1, 6, 15 | Campaign saves by act and planet | Play Earth in order. Finish one five-mission planet, then a different mission on the next world. Check all 25 off-Earth slots and the decision to stay on Viera. |

### World and family

Does the place feel familiar at the scale a player sees?

| Option | Availability | When | Priorities | Start from | What to check |
| --- | --- | --- | --- | --- | --- |
| Family and suits | Partial | Now | 3, 4, 8 | Generic rigs and five concept cards | Turn each character in daylight and room light. Switch clothes, armor and poses. Check eyes, hands, proportions and whether a power reads from across the room. |
| House and backyard | Playable | Now | 3, 4, 5 | First Contact → House tour | Review H01–H09. Compare the kitchen, hall, garage, porch and yard with the walkthrough. Check the story route in both directions and the new rooms in Walk around. |
| Neighborhood and van | Partial | Next | 4, 5, 6 | Town Drive and street study | Walk and drive N01–N06 from the court to the gate. Check turn direction, lake, palms, passengers and traffic. Stop at the curb and resume on foot. |
| Destinations and planets | Planned | Later | 5, 7, 15 | Destination scene presets | Use one arrival route to compare school and shop entrances, N07–N08. Reuse it to test alien terrain, landmarks and sightlines from ground and air. |

### Movement and teamwork

Can the player act immediately and get help without getting stuck?

| Option | Availability | When | Priorities | Start from | What to check |
| --- | --- | --- | --- | --- | --- |
| Movement and camera | Playable | Now | 2, 4, 16 | Walk around and Playground | Run, brake, pivot, jump, swing, release, climb and land. Test a missed grab, a low rail and the patio door with keyboard, controller and reduced motion. |
| Suit powers | Partial | Next | 3, 4, 8 | Arena and individual ability tests | Try Paul’s flight, Maria’s healing, Luke’s tether, Luna’s goo and Lyla’s scan on one obstacle course. Check aim, feedback and recovery for each power. |
| Family teamwork | Partial | Next | 7, 8, 11 | Arena sidekick and home companion | Control one leader. Ask a partner for help, outrun them, miss a jump and try again. The companion should catch up, clear the door and contribute to the goal. |
| Ground encounters | Partial | Next | 8, 11, 12 | Luke’s Arena | Try stealth, warnings, dodge, a proposed parry, paired moves and a safe retry. A player who misses every timing cue should still have a way through. |

### Dragon and flight

Does every new part matter, from the first clue to flight?

| Option | Availability | When | Priorities | Start from | What to check |
| --- | --- | --- | --- | --- | --- |
| Dragon workshop | Partial | Next | 3, 6, 9, 13 | Inspector and assembly checkpoints | Compare the projected design with the selected hull at family scale. Check cockpit access, wings and sockets. Install one part, reload and hear its new note once. |
| Flight and landing | Partial | Later | 4, 9, 10, 14 | Launch, Orbit and flight labs | Use an assembled practice save. Board, take off, enter orbit, bank, roll, boost, land and exit on foot. Check the horizon, heading and single active camera. |
| Space combat and repair | Playable | Later | 10, 11, 12 | Dogfight lab and combat presets | Lock a missile, fire lasers and breath, spot incoming fire, collect salvage and repair. Compare cues with the HUD reduced. Test live spelling while steering. |
| Tunnel Run | Planned | Later | 4, 10, 11, 14 | Dedicated handoff preset | After both flight modes work, rehearse Dad rolling out at speed and taking control in the tunnel. Preserve direction, momentum and targets throughout the switch. |

### Story, sound and learning

Can the player understand the moment by seeing, hearing or doing?

| Option | Availability | When | Priorities | Start from | What to check |
| --- | --- | --- | --- | --- | --- |
| Story and dialogue | Partial | Now | 1, 3, 14, 15 | Opening and scene drafts | Replay a scene with temporary lines, silent captions or no dialogue. Look for where the player understands the SOS and chooses to help. Keep story drafts editable. |
| Cinematic transitions | Partial | Later | 6, 10, 14 | Launch to Orbit rehearsal | Compare watching, skipping, pausing and resuming the same launch. End with identical pose, speed, music, objective and control. Compare live and video versions. |
| Music and sound | Partial | Now | 9, 13, 14 | Opening audio and Ableton review | Solo the SOS, footsteps, ambience and dialogue. Compare the broken phrase, each new part and the answer. Follow each character’s instrument as it becomes a synth. |
| Learning and assistance | Partial | Next | 6, 7, 12, 16 | Scanner help and spelling practice | Use two learner profiles. Try shapes, letters, reading and arithmetic with repeat, hints and guided completion. Keep the same reward and record independent mastery separately. |

### Quality and release

Could the family trust this exact build with a real save?

| Option | Availability | When | Priorities | Start from | What to check |
| --- | --- | --- | --- | --- | --- |
| Save and recovery | Partial | Now | 6, 7, 15, 16 | Checkpoint tests and offline reload | Use disposable saves before pickup, while carrying, during install and after the reveal. Try damaged and unavailable storage. Verify one reward, the right objective and no practice leakage. |
| Art and asset approval | Partial | Now | 3, 5, 9, 16 | Asset checklist and inspectors | Compare authorized reference, rough model, Blender export and game view. Record scale, collision, rights, version and approval separately for layout, look and gameplay. |
| Device and comfort | Partial | Now | 2, 4, 12, 16 | Native build and browser comparison | Repeat one route on the family PC with keyboard and a physical PlayStation controller. Test disconnect, captions, contrast, input remapping and motion. Track frame times and coaching separately. |
| Build and release | Partial | Now | 2, 6, 16 | Review register and automated checks | Show revision, scene, platform, receipt and last check. Test clean install, upgrade, long play, rollback, credits and private asset exclusions. Retire stale shortcuts only after replacement checks. |

### What a review should leave behind

Keep a single record for the scene and build. Include the start state, platform, input, expected outcome, observed outcome and a screenshot or short clip when useful. Mark each decision **keep**, **change** or **defer**. Record who owns the next change and how to retest it. Keep family playtest notes anonymous. Only approved game assets migrate from the private workshop.

### What breaks the illusion?

Run this check on every environment, including transitions. Keep it on the same route as the gameplay test. Start with [the court, the gate and the arterial](docs/reports/2026-12-18-town-drive.md).

1. **Find the place.** Walk or drive for a minute without consulting guidance. Can you recognize home, tell which way to turn and say what was here before you arrived? Check the reverse approach. Note where buildings repeat or the horizon goes empty.
2. **Look from the player's height.** Compare the first frame that feels wrong to a relevant reference. Try the child's view, the parked driver's seat or the landing approach. Inspect feet, wheels, stairs, curbs, reflections, window depth, light leaks and objects cutting the camera.
3. **Follow the cause.** Let a vehicle pass, back up, open a door, cross the threshold or leave the ground. A sound should change with distance and enclosure. A reflection, shadow or instrument should follow its source. Wait ten seconds. Look for synchronized loops, frozen traffic and life that disappears when you turn around.
4. **Leave a trace of use.** Choose a detail that belongs in this spot and has a reason. A damp strip leading to a drain tells you where water runs. A worn path tells you which door people use. Keep the exit clear and check the new detail at speed, at rest and in poor light.
5. **Keep evidence.** Record the build, input, location, direction, first visible or audible break and a repeatable check. Separate **blocked** (cannot get through), **distracting** (contradicts the place) and **opportunity** (could tell us more). Check the same angle after the fix, listen again, then check frame time and memory on the intended hardware. Log what remains untested. A still image alone cannot close a motion or sound issue.

## Local review status

Run `npm run review:status` at the repository root with Node 24. It reports the checkout, the five-entry browser build, the portable file and seven pairs of Unity players. It reads local files without opening a server, launching a game or inspecting saves.

| Task | Command |
| --- | --- |
| Record full hashes, revision, working tree state, build times and launch paths | `npm run --silent review:status -- --json` |
| Require both browser outputs to be current | `npm run review:status -- --check-browser` exits with code 1 if either needs attention. Unity is assessed separately. |
| Rebuild the standard browser preview | `npm run build` stamps `artifacts/review/browser.json` outside the published `dist/` folder. |
| Rebuild and check the portable file | Run `node tools/first-contact/build.mjs`, then `node tools/first-contact/check.mjs --full`. The receipt and check stay beside the HTML. |
| Make a local launch page after building | `node tools/review/status.mjs --html > artifacts/review.html` in Bash or Command Prompt. In Windows PowerShell use `node tools/review/status.mjs --html \| Set-Content -Encoding utf8 artifacts/review.html`. |

Open `artifacts/review.html` directly. The page only links builds marked **current** when it was generated. Regenerate after edits or rebuilds. Start `npm run preview` in this same checkout and confirm port 4173 before using the five browser links. The offline link works without a server. Keep this page and the JSON local. Use a separate test profile when opening a game.

- **Current** means the runtime inputs matched before and after the build, still match now and the output bytes agree with their receipt. The offline file also needs a full check on that exact hash through both walks and a map reload. A dirty checkout can match locally. Record its edits before comparing machines.
- **Unchecked** means run the full offline check. **Stale** means the inputs changed. **Mismatch** means a receipt disagrees with the files or target. **Missing** means a game entry is absent. **Unknown** means there is insufficient evidence, including builds made before stamping.
- **Unity** reports the Windows and Web entries, receipt target, output, pinned editor and build result. A newer project file or player can flag a stale receipt. Successful receipts still lack a full source revision, so verify on the build machine. Shortcuts, active servers, hosted copies, hardware and save compatibility require separate checks.

## Cleanup and sync checklist

The team owns the following work before the next cross-build review. Keep a working fallback until the new build opens and its save has been checked.

- [x] Catalogue the launchers, scenes, ports, outputs, owners of progress and comparison tools below.
- [x] Add a read-only [local inventory and launch page](#local-review-status) for stamped browser builds and Unity receipt checks.
- [ ] Pick one full Git SHA for the review. Record the branch, clean or dirty state, review date, platform and reviewer. Record a different SHA for any older build used for comparison.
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
| Local development | `npm start` or `"Start Space Dragon.cmd" --browser` · [5173](http://127.0.0.1:5173/space-dragon/) | Root has First Contact and Walk around. Sibling paths are [arena](http://127.0.0.1:5173/space-dragon/arena/), [drive](http://127.0.0.1:5173/space-dragon/drive/) and [dogfight](http://127.0.0.1:5173/space-dragon/dogfight/). Real notebook writes to the inbox. |
| Built browser | `npm run build` then `npm run preview` · [4173](http://127.0.0.1:4173/space-dragon/) | Serves the five entries from `dist/`. Rebuild after edits. No notebook. |
| Desktop portable | `node tools/first-contact/build.mjs` then `node tools/first-contact/check.mjs --full` | Pair `artifacts/first-contact-offline/First-Contact.html` with its receipt and verification output. Open the downloaded file in the same desktop browser profile for subsequent play. |
| Test fixtures | `npm test` · 5175. After build, `npm run test:production` · 4177 | Isolated Playwright sessions. Test notebook goes to `artifacts/test-inbox.md`. Keep these out of the family launcher. |
| Relay Run | Same checkout · `npm start` · [relay](http://127.0.0.1:5173/space-dragon/relay/) | `npm run relay:offline` produces `artifacts/relay/Space-Dragon-Relay-Run.html`. |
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
| Relay Run | Use `npm run unity:relay:verify` then its setup, windows and play commands. | `RelayRun/Windows/RelayRun.exe`. Use the shared Playground tests and verify the player revision before comparing movement. |

## Reference and capture tools

- The [visual review procedure](docs/DEVELOPMENT.md#first-contact-visual-review--sd-061) uses 5191 and writes `artifacts/visual-foundation/index.html`. The Town Drive comparison script uses 5182 with local anchors. Record the camera, quality, device and revision for comparisons.
- The local [dragon inspector](http://127.0.0.1:5173/space-dragon/tools/dragon-inspector/index.html?asset=dragon-flight-v003.glb) selects an explicit model. Compare the asset name against the Unity Dogfight inspection build. Keep model, Blender and audio previews separate from gameplay approvals.
- Keep the private family gallery, source media and recorded route material local. The standalone [sound preview](tools/audio-preview.html) and generated galleries describe the files they were built from.

## Review log

**December 18 · SD-108 and SD-109.** Use a single Town Drive build for departure, Quick drive and the garden visit. The offline builder keeps its usual internal filename. The review copy is Drive-From-Home.html. The older Town-Drive.html handoff predates the hall and garden. Rebuild from this revision before comparing. Reload the same local file to check persistence. Separate local file paths may use different browser storage. Unity TownDrive has a departure implementation awaiting Editor review. The garden visit is browser-only.

| Date | Build | Evidence | Still open |
| --- | --- | --- | --- |
| 2026-12-18 | SD-105 · Launch night | [Portable build 0c829e0c and 15 views](docs/reports/2026-12-18-launch-and-street.md) | Compare the opening and front loop in the Windows player. Confirm story saves and controller behavior on hardware. |
| 2026-12-18 | [b56475b](https://github.com/paulmalmquist/space_dragon/commit/b56475b50851caad9226d402419312dc028306d6) | [Controller checks passed](https://github.com/paulmalmquist/space_dragon/actions/runs/50388202492). [Foundation and game checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50388202455) timed out reading practice state during startup. | SD-105 waits for scene readiness and keeps the collision assertions. Verify hosted runners on the new revision. |
| 2026-12-18 | SD-104 · House tour | [Portable build ed227ca1 and nine views](docs/reports/2026-12-18-house-tour.md) | H01–H07 layout review, kitchen return and garage connection. Unity coverage remains partial. |
| 2026-12-18 | [9edc93a](https://github.com/paulmalmquist/space_dragon/commit/9edc93a3012bd47aedb5f61e551cd3bcccd2b79f) · Twilight | [Foundation and game checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50369926430) and [controller checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50369926439) passed. | Previous comparison build. |
| 2026-12-18 | SD-104 · First Contact at twilight | [Portable build d71710ff, checks and camera views](docs/reports/2026-12-18-home-light.md) | Match the Unity player, measure on hardware and review house proportions. |
| 2026-12-18 | [dfb3dc1](https://github.com/paulmalmquist/space_dragon/commit/dfb3dc145c769597f1c1205d072bd19d0d20590e) | [Foundation and game checks](https://github.com/paulmalmquist/space_dragon/actions/runs/50361509748) and [simulated controller](https://github.com/paulmalmquist/space_dragon/actions/runs/50361509795) passed. | Unity player and physical device review remain open. |
| 2026-12-18 | SD-102 opening | [Build hash, commands and checks](docs/reports/2026-12-18-first-contact.md) | Windows rebuild, real-device review, launcher consolidation and archived-copy check |
| 2026-12-18 | Relay Run · 4062f16 | [Draft 38](https://github.com/paulmalmquist/space_dragon/pull/38) | Separate experiment. Reconcile shared navigation and planning files if promoted. |
