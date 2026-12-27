# Keep building Space Dragon

**Retired December 27 (master list D13).** For general work, start from the [master list](docs/plans/MASTER_LIST.md) and the [quality loop](docs/plans/quality-loop.md). The notes below are kept as history.

**On the Lenovo, first: [play the first night](docs/plans/astra/12-play-the-first-night.md).** Chapter one of the story now plays from the title to bed. A copy is already at `C:\Projects\sd-phase0\artifacts\first-night`. On December 25 Paul asked for the game itself instead of practice rooms ([SD-156](docs/decisions/2026-12-25-just-make-the-game.md)), so this comes before the separate scenes below.

**Start with the [test environments](TEST_ENVIRONMENTS.md).** Follow [the checklist workflow](tools/environments/README.md) for every improvement. Match the changed asset or level to its route, reproduce one problem, keep a small fix only after its regression and adjacent routes pass, and attach the tested revision and evidence. Reopen affected checks after a change. The first live check is First Contact through two reloads. The [December 25 receipt](docs/reports/2026-12-25-environments/README.md) records the new scene validation and current limits.

**Next playable goal** · Two jobs, and neither waits for the other. On the Lenovo, [build this version](docs/plans/astra/1-get-it-playable.md), Dogfight first. In the cloud, [one game with a front door](https://github.com/paulmalmquist/space_dragon/blob/main/docs/plans/astra/10-the-front-door.md) instead of seven separate ones. One nudge is enough. The agent handles the setup, retries, recordings and technical checks.

**December 25 · One build** · Every finished branch is joined on `build/together`, and [the receipt](docs/reports/2026-12-25-one-build/README.md) says what was checked. It also found that the Lenovo had already built six of the seven players on December 21 from `d51f877`, and that its autopilot had played them. **Stop polishing scenes nobody has played.** Fix a problem there only if it blocks the next build or the front door.

**December 25 · Getting out of the van** · [TownDrive-9](docs/reports/2026-12-25-parking-controls/README.md) keeps late driving input from starting a walk. Check the release hint, fresh movement and Q plus E together while parking and on foot. First run the desk and both First Contact reloads on integration, then use a player containing this change.

**December 25 · Interrupted saves** · [FirstContact-10 and TownDrive-8](docs/reports/2026-12-25-checkpoint-retries/README.md) cover a fitted block lost at suspension and a guide or pickup lost on the return from aisle 55. Start native work at the desk with both reloads on integration. Then test interrupted saves on disposable progress in a player containing the fix.

**December 25 · Drive navigator** · [TownDrive-7](docs/reports/2026-12-25-drive-navigator/README.md) keeps Pause clear of the street and signal, and separates reversing from the instructions to proceed. In a player with the change, check the first stop, reverse near a queue and park with a save warning at 320 × 180. Start native work at the desk with both First Contact reloads on integration.

**December 25 · Drive pause** · [TownDrive-6](docs/reports/2026-12-25-drive-pause/README.md) separates Resume from the road, garden and departure controls. Verify Route guide, Steady camera and canceling New drive on disposable progress. Check the live navigator separately at 320 × 180. Native work starts at the desk with both First Contact reloads on integration.

**December 25 · Garden follow** · [TownDrive-5](docs/reports/2026-12-25-garden-follow/README.md) covers walking to the shelf with W held when follow starts. Check release, manual takeover, pickup and replay with a player containing this fix. Start native work at the desk with both First Contact reloads.

**December 25 · Return to the bin** · [FirstContact-9](docs/reports/2026-12-25-bin-return/README.md) clears old walking directions when the puzzle opens. The reload rehearsal now also steps away from the bin, asks for directions and returns on foot. Check the first and second presses in a player containing the fix. Start native work with the desk and both reloads on integration.

**December 25 · House walk** · [FirstContact-8](docs/reports/2026-12-25-house-walk/README.md) keeps the floor and marker clear of the buttons and lets the view follow stair clicks while held movement stays blocked. Check both floors, focus return and the porch in a player containing this change. Start native work with both reloads on integration.

**December 25 · Short windows** · [FirstContact-7](docs/reports/2026-12-25-short-window/README.md) keeps Walk clear of the mission and the puzzle actions on screen at 320 × 180 in layout tests. In a player containing this revision, check the hints, scrolling and clicks through Archive. The first integration run still starts at the desk and includes both reloads.

**December 25 · Pod scanner** · [FirstContact-6](docs/reports/2026-12-25-pod-controls/README.md) keeps held steering out of scan choices and the walk back. A clean checkout passed 71 managed tests and 51 Phase 0 tests. Verify the scanner in a player containing this change. The first integration run still starts at the desk.

**December 25 · Orbit controls** · [LaunchLab-3 and OrbitLab-3](docs/reports/2026-12-25-orbit-controls/README.md) cover a smaller flight panel and a steering fix after a cut or pause. In a player containing this change, check visibility and partial releases during the shared launch and replay. The first integration run still starts at the desk.

**December 25 · First Contact rehearsal** · [Reload and house tour checks](docs/reports/2026-12-25-contact-rehearsal/README.md) now catch incomplete runs. Start on Windows with the portable helper and the integration player. Check both loads, all 15 views and a single installation and SOS note. Keep logs private.

**December 25 · Space Blocks** · [FirstContact-5](docs/reports/2026-12-25-space-blocks/README.md) covers a mismatch that animated the wrong block. Check pointer and directional retries, reduced motion and Archive in a player containing this change. The first integration run still starts at the desk.

**December 25 · Practice HUD** · [Narrow windows and mouse look](docs/reports/2026-12-25-practice-hud/README.md) cover the two shared layouts on this branch. Verify text and button input in the three traversal players when available. Keep the integration run separate.

**December 25 · Practice recovery** · [Playground, Arena and Relay checks](docs/reports/2026-12-25-practice-recovery/README.md) cover backup protection, reset, combined stars and rooftop recovery on this branch. The three new Windows checks stay open. Start native work with First Contact on integration.

**December 25 · Resume controls and side looks** · [FirstContact-4 and TownDrive-4](docs/reports/2026-12-25-controls/README.md) cover held controls after pause and the van in narrow windows. These changes are on this branch only. Keep the first live run on integration.

**December 25 · Town Drive camera** · [Matched bend and side-view checks](docs/reports/2026-12-25-drive-camera/README.md) cover a chase camera candidate on this branch. TownDrive-4 stays open for a Windows run. The first live route remains First Contact on integration.

**December 25 · Checkpoint recovery** · [First Contact](docs/reports/2026-12-25-contact-recovery/README.md) and [Town Drive](docs/reports/2026-12-25-drive-recovery/README.md) have engine-free save fixes on this branch only. The portable helper checks new [Dogfight recordings](docs/reports/2026-12-25-dogfight-capture/README.md) independently. Running the helper on integration leaves those player sources unchanged. Keep the native run tied to the exact revision built.

**Three branches, in order** · `build/together` holds finished work that passes every check without Unity. Start new branches there, and merge back when the checks pass. `integrate/story-to-build` is the last version Unity built on the Lenovo, and only a Lenovo run moves it forward. `main` holds the plans and prompts. Never force-push any of them.

## On each nudge

1. Fetch current heads. Read [the project rules](AGENTS.md), [the current milestone](docs/plans/CURRENT_MILESTONE.md), the newest integration receipt and the matching local build records when available. Preserve local edits. Check the current branches before acting on this snapshot. Never replay completed merges.
2. Choose the first unfinished, authorized step below. Execute it, fix first-run failures, and continue independent checks. Keep the work on its designated branch. Treat an old test result as historical when the tested sources change.
3. Leave one next action with the tested revision and evidence link in this handoff or the designated task receipt. Keep raw logs, recordings, family observations and machine identifiers off GitHub. Report what the player can actually do in fewer than 150 words.

## Pick up the game

| Where | Agent action | Evidence before moving on |
| --- | --- | --- |
| Lenovo with the pinned Editor | Follow the newest [Get it playable](https://github.com/paulmalmquist/space_dragon/blob/main/docs/plans/astra/1-get-it-playable.md) on integration. Use the [resume command](tools/phase0/README.md#resume-from-a-nudge) to run the unfinished work. Keep one Editor or player active. | Eight scenes in seven players, real test counts, timing and route checks. Launch and Orbit share a build. |
| Cloud without Unity | Build [the front door](https://github.com/paulmalmquist/space_dragon/blob/main/docs/plans/astra/10-the-front-door.md) from `build/together`. Run [the engine-free checks](tools/phase0/README.md#resume-from-a-nudge) before merging back. | C# checks can prove state, saves and that the code compiles. They cannot establish pictures, controls or frame rate. |
| Unity Build Automation already configured by the owner | Follow [the cloud build plan](docs/plans/astra/9-unity-in-the-cloud.md) on its own branch. Start with First Contact and verify that a browser can draw it. | Require the existing setup and free allowance, and follow the [cloud build budget](docs/plans/quality-loop.md#cloud-build-budget): one build per milestone, compile errors fixed before the cloud. Never send keys to chat or install the Editor on cloud runners. |

After the native run, verify [both Dogfight browser paths](tools/phase0/dogfight.md), inspect each capture and check the three launch paths from a closed desktop. Return the exact playable files in order. Mark automated input explicitly. Stop at the [first family play](docs/plans/STORY_AND_LEVEL_TESTS.md#4-how-to-test-an-idea-before-building-it) before extending the scenes. A routine nudge cannot supply play observations.

## Sound design in parallel

[Sound design](https://github.com/paulmalmquist/space_dragon/blob/audio/sound-design/tools/sound-design/README.md) has its own branch, `audio/sound-design`. On a sound request or when a build nudge is waiting on Unity, check that queue and complete the next offline pass. Keep the playable work first. Send a short matched WAV when there is something new to hear. A nudge does not switch sounds in the game.

## What comes after that

- **Continue the story.** Reconcile the [existing campaign memory work](https://github.com/paulmalmquist/space_dragon/tree/build/campaign-memory) before writing more save code. Prove in the player that one recovery survives a restart, with no duplicate reward. Follow the [phase order](docs/plans/STORY_TO_BUILD_HANDOFF.md).
- **Improve Oscar in Unity.** As of December 26, make and test ship improvements directly in the development game. Use the [gallery](https://github.com/paulmalmquist/space_dragon/tree/ship-gallery/ship) as a reference. Keep making reversible changes while native checks are pending. The current engines use 2,368 triangles together. The [braking jet fix](docs/reports/2026-12-26-oscar-brake-jets/README.md) is ready for a chase-view check on the next Dogfight build. Preserve the original rig and fallback.
- **Stay focused.** Leave later labs, sites, deployment and paid compute alone unless specifically requested. Continue existing art studies under their own rules. No art signoff is needed from Paul.
