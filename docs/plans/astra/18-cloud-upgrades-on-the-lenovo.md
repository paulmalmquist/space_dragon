# Prompt 18: tonight's cloud upgrades, on the Lenovo

**Tracking:** SD-155 quality loop · written December 27, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/18-cloud-upgrades-on-the-lenovo.md on build/together and do it.`

Paul asked on December 27 to keep upgrading the game and to get him videos tonight. The cloud finished the parts below outside Unity; this is the Unity half: build, look, measure, film. Run it after prompts 15, 16 and 17 have saved their results, in the same thread. Do Part 0 first: it pushes code that only exists on the Lenovo. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. No cloud build: the December budget is spent.

The code word for these changes is **METEOR**. Check the corner of the screen before you film.

## Parts

### Part 0 · Push the prompt 11 code first (it exists only on the Lenovo)

The [photoreal receipt](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-25-photoreal/README.md) names code commits that no branch on GitHub contains, checked December 27: `03deb0e` (SD_HOUSE_LOOK / SD_TOWN_LOOK), `26f0cfa` and `6c04856` (NightShiftSlots trials, SD_NIGHT_MODELS), `3f1c8ce` (SD_TOWN_FIXES, SD_LAUNCH_FIXES), `83c16f7` (SD_HOUSE_MOTION, SD_TOWN_MOTION), `88f021c`, `06e8530`. None of `SD_HOUSE_LOOK`, `SD_TOWN_LOOK`, `SD_TOWN_FIXES`, `SD_LAUNCH_FIXES`, `SD_HOUSE_MOTION` or `SD_TOWN_MOTION` appears on `build/together` or `integrate/story-to-build`. Master list rows FC-03, TD-06, FC-04, TD-01 and LO-03/LO-04 all wait on this code, and the cloud can't work on any of it until it's on GitHub.

1. In the Lenovo checkout, find those commits (`git log --all --oneline | findstr "03deb0e 26f0cfa 6c04856 3f1c8ce 83c16f7 88f021c 06e8530"`, or `git reflog`). If a commit is gone, say which, and carry on with the rest.
   Include any other trial code that is only local, such as the `SD_TOWN_SIGNS` sign meshes and the `SD_TOWN_FIXES` street treatments from prompt 15 (`git branch --no-merged origin/build/together` and `git log origin/build/together..HEAD` show it).
2. Put them on a new branch from `origin/build/together`: `git switch -c lenovo/prompt-11-code origin/build/together`, then `git cherry-pick` them in their original order. Resolve conflicts in favour of `build/together` for anything another session changed since December 25, and keep every switch off by default.
3. Run the Unity EditMode tests for the scenes they touch, and `python3 tools/check_foundation.py`. Push the branch. If everything passes, merge it into `build/together` and push. Never force.
4. **Launch fixes on by default (LO-03, LO-04).** Both won 4 of 4 blind sequences in both orders on December 26. In the same branch, make `SD_LAUNCH_FIXES` default on, keep `SD_LAUNCH_FIXES=0` as the way back, and say so in the build notes (`SpaceDragonBuildNotes.txt`: one line, "Launch: a softer cut from the video and a closer, brighter view of the dragon in orbit"). Leave every other switch as it is.

### Part A · Luke's Playground: smooth drawn path and kerb glide (PG-03)

**What changed:** `PlaygroundSession.Shown` draws Luke along the same three-step drawn path as the Arena (HALO), and a grounded height change over 12 cm in one fixed step (the kerb south of the house) is drawn as a 0.2-second glide. Rules, saves and anchors don't change. Switches: `PlaygroundSession.SmoothShown` and `PlaygroundSession.SmoothSteps`, both on.

**Measured outside Unity:** `tools/unity/traversal-parity/editmode` (`PlaygroundSmoothnessTests`). One scripted run (sprint, jump, two swings, landing) peaks at 1,055 m/s² at 240 Hz, 1.07× the 144 Hz value. Both switches off: 9,792 m/s², 1.67×.

1. Rebuild Luke's Playground (`tools/phase0/run-windows.ps1 -Scenes Playground`) and run the Traversal EditMode tests. All must pass.
2. Play from the spawn to the lawn south of the house and run across the raised edge both ways. Luke must not pop up or down, and his feet must not visibly sink or float for more than a moment. If they do, lower `StepStiffness` from 22 toward 16 or raise it toward 30, and say which.
3. Swing from the south oak to the far south palm. The rope must stay attached to Luke's grip while he's drawn half a step behind.
4. Phase 0 timing, one minute, with both switches on and both off. Record p95, worst frame and frames over 33 ms.
5. Film one minute of the same route with the [clip tool](../../../tools/clip/README.md) and push it to `lenovo/results` under `docs/reports/clips`.

### Part B · Town Drive: four street props that won their blind vote (TD-07)

**What changed:** the mailbox, bin, street light and garden-centre fence won the [blind vote](../../reports/2026-12-27-street-props/README.md) and are switched on in `assets/game/night-shift/street.json` (version 1). The white post-and-rail fence stays at today's shape. `TownDriveStreetPropsImport.cs` brings in whatever is on when the scene is set up.

1. Set up and rebuild the Town Drive. The build log must name all four props as imported. If one won't import, the game draws today's shape and the log says why; put that line in the receipt.
2. At the first mailbox, bin and street light on the route, and at the garden centre, look from the road at about 3, 10 and 30 m. Each must stand on the ground (no gap under the post, no wheels in the grass), face the road and swap level of detail without a pop.
3. Phase 0 Town Drive timing, one minute, with the props and with `-oldStreetProps`. Record p95, worst frame and frames over 33 ms. If p95 is more than 0.3 ms worse, say so; don't undo anything yourself.
4. Film the same stretch of the trip with and without `-oldStreetProps` and make one side by side with the clip tool. Push to `lenovo/results` under `docs/reports/clips`.

## Report

Receipt in `docs/reports/2026-12-27-meteor/README.md` with the commit, the numbers and the clip links. Update PG-03 in the [master list](../MASTER_LIST.md#g6--lukes-playground). Tell Paul in one line which clip shows something new.
