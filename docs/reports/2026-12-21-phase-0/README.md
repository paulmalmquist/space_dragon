# Phase 0 · Scene receipts

December 21, 2026 · [SD-148 handoff](../../plans/STORY_TO_BUILD_HANDOFF.md) · [Review environments](../../../REVIEW_ENVIRONMENTS.md)

**Blocked before the first Unity run.** This machine runs Debian 13 on x86-64. It has no Unity Editor, active Windows session or connection to the Lenovo. No Editor started. The project pins Unity 6000.6.7f1 (b22767f04f04) and URP 17.6.0. No player was built or profiled. No one played this revision.

| Scene receipt | Engine-free C# passed | Unity tests run | Frames sampled | p95 ms |
| --- | ---: | ---: | ---: | --- |
| [First Contact](FirstContact.md) | 49 | 0 | 0 | N/A |
| [Town Drive](TownDrive.md) | 71 | 0 | 0 | N/A |
| [Luke’s Playground](LukePlayground.md) | 10 | 0 | 0 | N/A |
| [Luke’s Arena](LukeArena.md) | 9 | 0 | 0 | N/A |
| [Relay Run](RelayRun.md) | 5 | 0 | 0 | N/A |
| [Dogfight](Dogfight.md) | 281 | 0 | 0 | N/A |
| [LaunchLab](LaunchLab.md) | 8 | 0 | 0 | N/A |
| [OrbitLab](OrbitLab.md) | Shared with LaunchLab | 0 | 0 | N/A |
| Shared traversal rules | 12 | — | — | — |
| **Distinct tests** | **445** | **0** | **0** | **N/A** |

Zero means no execution. Each receipt inherits the environment, source identity and review limits on this page. The 36 traversal tests include 12 shared tests. OrbitLab loads additively and has no independent test suite. First Contact’s house, launch night and Space Blocks are routes in one scene. The 17 Town Drive views are one rehearsal.

## Source and scope

- Base `main@44b31e6`, then `codex/first-contact-journey@cf24d5b`, then `codex/relay-run@4062f16`. Target branch `integrate/story-to-build`. The tested Git subtree for `unity/` is `9522ee4980d9101ce918d40d0808014f6d1c9c15`. Compare with `git rev-parse HEAD:unity`.
- All 49 story files match main. The engineering directory matches the journey branch. All 81 earlier report files and all 149 ledger IDs are retained. The Playground data was regenerated from both inputs, retaining the desk height and stride change. The editor generator keeps both the First Contact stand-in and the Relay district.
- Integration changes outside Unity cover navigation, offline link removal, review inventory, tracking documents and a standalone test project for the existing LaunchSession rules. No new gameplay, failure condition or family media. The December 21 instruction bars family likeness, photos and voices from the game regardless of older permissions. The separate reference inventory check does not inspect a player.
- The Passenger remains the first story mission. The garden center stays an extra place with its piece unassigned. No new campaign layer, Dojo, vault or presentation work.

## Checks performed

From the repository root with .NET SDK 8.0.428, Node 24.24.0 and Python 3.12.16, run each listed project with `dotnet test <project> -c Release --nologo`. Counts come from test results, not static attributes.

| Project under tools/unity | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| `contact-statetest/ContactStateTests.csproj` | 49 | 0 | 0 |
| `town-journey-tests/TownJourneyTests.csproj` | 71 | 0 | 0 |
| `traversal-parity/editmode/TraversalEditModeTests.csproj` | 36 | 0 | 0 |
| `dogfight-statetest/DogfightStateTests.csproj` | 281 | 0 | 0 |
| `launch-statetest/LaunchStateTests.csproj` | 8 | 0 | 0 |

| Command | Result |
| --- | --- |
| `dotnet run --project tools/unity/traversal-parity/harness/TraversalParity.csproj -c Release` | PASS · 16 scenarios, 10,329 steps, 35,996 assertions |
| `dotnet run --project tools/unity/town-drive-parity/TownDriveParity.csproj -c Release` | PASS · 14 groups, 161,426 assertions |
| `npm run unity:traversal:verify`, `npm run unity:playground:verify`, `npm run unity:relay:verify` | PASS · exported rules and data, hero provenance and metadata |
| `npm ci --ignore-scripts`, `npm run typecheck`, `npm run test:unit` | PASS · 436 tests after restoring LFS data and correcting the new missing-file fixture |
| `python3 tools/check_foundation.py`, `python3 -m unittest discover -s tests -p 'test_*.py' -v`, `python3 tools/verify_family_references.py` | PASS · structure, 51 tests and 18 reference inventory entries |

The first Node run had ten failures from Git LFS pointers and one incorrect test expectation for an already modified offline file. The rerun used all 239 LFS paths verified against their expected sizes and SHA-256 digests. No thresholds were lowered. No Editor, player, browser play, Blender, physical input, audio, packaging or device performance was verified.

## Next run on the Lenovo

1. Record the clean commit, GPU, driver, screen resolution, quality tier, power mode and input. Pull Git LFS content. Use one Editor at a time, waiting for each command to finish. Close each player before changing scenes. Preserve setup logs, XML counts by assembly, player receipts and the first error from any blocked scene.
2. Use each scene’s steps below its result. Time real play separately from fixed-rate recordings. Record the build ID, route, sample window, frame count, median, p95 and p99 milliseconds. Separate loading and transitions from sustained play. Combat requires p95 below 33 ms. Never substitute test durations, a recording frame rate or prior builds.
3. First capture to bring back is the continuous Town Drive turn off Jog Road, parking and aisle recovery in `03-Home-Depot.mp4`. There is no capture from this run.
4. **Owner gate remains open.** Paul and the kids play the journey, the Arena with Dad, and Dogfight. Record what they try first, where they stop or ask for help, and what they choose to repeat. Keep media private. No observations have been supplied.

**IMPLEMENTED** in the candidate tree. **VERIFIED** only for the checks listed above. **REVIEWED** — no human play. **APPROVED FOR RELEASE** — no. Keep the source branches intact for rollback. No deployment.
