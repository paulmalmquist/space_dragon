# Prompt 18: tonight's cloud upgrades, on the Lenovo

**Tracking:** SD-155 quality loop · written December 27, 2026 · the Lenovo, **Local** · start from `build/together`

**Paste:** `Read docs/plans/astra/18-cloud-upgrades-on-the-lenovo.md on build/together and do it.`

Paul asked on December 27 to keep upgrading the game and to get him videos tonight. The cloud finished the parts below outside Unity; this is the Unity half: build, look, measure, film. Run it after prompts 15, 16 and 17 have saved their results, in the same thread. All rules from [this folder's README](README.md#rules-every-prompt-shares) hold. No cloud build: the December budget is spent.

The code word for these changes is **METEOR**. Check the corner of the screen before you film.

## Parts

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
