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

## Report

Receipt in `docs/reports/2026-12-27-meteor/README.md` with the commit, the numbers and the clip links. Update PG-03 in the [master list](../MASTER_LIST.md#g6--lukes-playground). Tell Paul in one line which clip shows something new.
