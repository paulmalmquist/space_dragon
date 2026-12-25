# One build, and the Unity run nobody heard about

December 25, 2026 · [SD-154](../../project/IDEA_LEDGER.md) · follows [Phase 0](../2026-12-21-phase-0/README.md)

**In one line:** six of the seven Windows games were already built and played by their autopilot on the Lenovo on Monday, and everything finished since then is now joined on `build/together`, ready for the next run there.

## 1. What Monday left on the Lenovo

Every record on GitHub says no Unity run happened. One did. On Monday, December 21, between 3 and 6 p.m., Astra's Windows session built and rehearsed the game in `C:\Projects\sd-phase0`. It stopped before its report was committed. Paul gave Claude read-only access to that folder on December 25, and this is what the files there say.

| Game | Unity tests passed | Built from | Autopilot, on Monday | Frame rate in the final build |
| --- | ---: | --- | --- | --- |
| Pod in the backyard (First Contact) | 46 of 46 | `d51f877` | Whole journey, two reloads, 15 house views | NOT TESTED |
| Home, van and garden center (Town Drive) | 87 of 87, and 14 of 14 in the scene | about `2d520b7`, before the last fixes | Whole trip, 17 views | NOT TESTED |
| Luke's Playground | 37 of 37, shared | `d51f877` | Swing, miss, rooftop and back | 263 a second, 95% of frames within 6.0 ms |
| Luke's Arena | the same 37 | `d51f877` | Course, ring with Dad, stealth yard | 352 a second, 95% within 3.4 ms |
| Relay Run | the same 37 | `d51f877` | Three signals, rooftop, flight home | 226 a second, 95% within 5.7 ms |
| Liftoff and orbit | 10 of 10 | `d51f877` | Both launches, skip, orbit, replay | NOT TESTED |
| Dogfight | none | never built there | none | NOT TESTED |

- **The code there is exactly `d51f877`.** All 6,774 tracked files match that commit, and nothing on the laptop is waiting to be saved.
- The frame rates are from a small 1280 × 720 window and count game updates, not what the screen shows. They're far above the 60 a second the screen can show.
- The first-run problems found on Monday were fixed and pushed that day. The biggest was that the three Luke games opened to an error, because their graphics settings were left out of the build.
- Watching its own recordings, the autopilot's notes flag abrupt road edges at the turn into Home Depot, a P that stays lit on the dashboard while driving, a small dark dragon that's hard to see in orbit, and a visible color shift where the launch video cuts in.
- Pictures, recordings and logs stay on the laptop.

**No person has played any of it.** An autopilot finishing a route says the game runs. It doesn't say the game is fun or clear.

## 2. What's joined

`build/together` holds every finished branch, merged with its history. No branch was changed or deleted.

| Branch | What it adds | On in the game? |
| --- | --- | --- |
| `build/keep-building`, through `714cd2a` | This week's fixes to saves, held keys, the van camera, small windows and Space Blocks, plus the [test checklist](../../../TEST_ENVIRONMENTS.md) | Yes |
| `build/campaign-memory` | The story's memory: days, missions, rewards, choices | Not yet. The front door will use it |
| `test/pretend-players` | Three experiments with the Arena | Off |
| `test/story-checker`, `test/toybox-1` | The story checker and Little Lights | Separate from the game |
| `audio/sound-design` | Five sound sketches | No. Nobody has listened yet |
| `art/night-shift`, `art/ship-lab` | Eight new models, and the dragon paint studies | Off |

**VERIFIED here, without Unity:**

- 118 Town Drive, 80 First Contact, 64 movement and arena, 281 Dogfight, 12 launch and 78 campaign tests, all passing
- 494 Node tests, with the real models downloaded
- the C# and browser movement rules still agree, step for step
- the foundation, Python and family-photo checks
- every game script compiled against the engine and package files copied from Monday's own build, for the game and for the Editor. Nothing new broke compared with the version Unity really built on Monday.
- every model, sound and generated-code check that the Windows scripts run before they open Unity, for all seven games, the Dogfight included

**On GitHub, too.** Every check passed on `70c002e`: [the game and code checks](https://github.com/paulmalmquist/space_dragon/actions/runs/51811656679), which play the five browser games start to finish as a visitor would get them, and [the controller checks](https://github.com/paulmalmquist/space_dragon/actions/runs/51811656691).

**The Lenovo's steps were rehearsed on Linux,** up to the moment Unity opens: take the new version, set the last games aside, plan all seven builds, and open an old game from the menu in the meantime.

**NOT TESTED:** opening this version in Unity, building it, or playing it.

## 3. What would have stopped the next run

Rehearsing the Lenovo's scripts against Monday's real files turned up two dead stops. Both are fixed here.

1. **A number written down by hand.** The Windows runner insisted on exactly 87 Town Drive tests. This build has 134, so a perfect run would have been reported as a failure. The expected number is now [counted from the tests themselves](../../../tools/unity/Get-TownDriveCases.ps1). Checked against Monday's results: it accepts them with Monday's tests, and refuses them with today's, naming the two groups that are short.
2. **No way to start over.** The helper refuses to build over a finished game or another version's evidence, so it would have refused all six. `node tools/phase0/next.mjs --fresh` now moves both to `Space Dragon players` beside the checkout. Nothing is deleted.

Also new:

- **[Play Space Dragon.cmd](../../../Play%20Space%20Dragon.cmd)** lists every finished game and opens the newest one. While new ones build, it opens the last ones. The menu was tried with PowerShell 7 on Linux. The double-click on Windows is NOT TESTED.
- **[A compile check](../../../tools/unity/journey-compile/JourneyCompile.csproj) for Town Drive and the launch.** The other three checks left those out, though they're the scenes changing most. GitHub runs it on every push.
- **GitHub reads every Windows script** and checks the test count and the play menu.
- **GitHub's controller tests get 20 seconds a step instead of 5.** 17 of the last 44 browser runs had failed, nearly always the same five tests, because the machines draw slowly. With one shared processor core here, the old limit failed three of the five and the new one passed all five.
- `toys/Play Toys.cmd` no longer shows up as edited in a fresh copy, which had been blocking merges.

## 4. Next

1. On the Lenovo: [prompt 1](https://github.com/paulmalmquist/space_dragon/blob/main/docs/plans/astra/1-get-it-playable.md) builds this version, starting with the Dogfight.
2. In the cloud: [prompt 10](https://github.com/paulmalmquist/space_dragon/blob/main/docs/plans/astra/10-the-front-door.md) turns seven separate games into one.
3. Paul and the kids play. That's still the gate for building on top of any scene.
