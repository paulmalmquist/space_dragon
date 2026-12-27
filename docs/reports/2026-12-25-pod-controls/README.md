# First Contact · From walking to scanning and back

December 25, 2026 · [FirstContact-6](../../../TEST_ENVIRONMENTS.md#1--first-contact) is open. The parent is `991ddfac8bff3d697c82180cc8bad281d3bd9bf0` on `build/keep-building`.

## What happened

Hold D while opening the pod. On the next frame the scanner advanced from Bar to Diamond without a new press. Holding A selected Wave instead. Keeping right down through confirmation fed the same direction into walking on frame 67 at 60 Hz, or frame 1 with Less motion. A small stick deflection could count as released and still send camera motion.

The input reader now waits for release on both transitions, including inputs pressed while the view turns home. A stick inside the release tolerance sends zero on its own axes. The scan choices have fixed hit areas, an underline and brackets for selection. The retry hint fits above the buttons. The scan choices, answer, help timing, checkpoint and rewards stay the same.

## Evidence from the cloud trial

| Check | Parent | Candidate |
| --- | ---: | ---: |
| Keyboard, stick and mixed input at 30, 60 and 120 Hz | 84/258 | 258/258 |
| Scanner part of the revised rehearsal at seven update rates and both motion settings | 0/14 | 14/14 |

The local harness compiled the input and scanner logic against simulated devices, proximity, movement and storage. It checked partial releases, re-engaging during the turn, fresh presses, two misses, timed help and stick drift. The scripted segment exercised opening, a wrong scan, confirming Diamond and starting back. It did not run the entire route.

- 71 First Contact tests passed. The [motion and layout regressions](../../../tools/unity/contact-statetest/ContactMotionTests.cs) run with `dotnet test tools/unity/contact-statetest -c Release`.
- Windows and WebGL conditional paths compiled against the project reference libraries with zero warnings or errors. No Unity build or player ran.
- The panel fit 128 size and measurement combinations with two local substitute fonts. At 320 × 180 with measurements on, the panel starts at y=50 below the session controls. Each choice is 85 × 32.
- 487 Node tests passed, including 51 Phase 0 checks. The generated inventory counted 2,977 files in 32 groups and 195 open checks.

The Linux workspace disconnected after testing. The commit was reconstructed from the parent and recorded edits. SHA-256 matched the tested FirstContactExperience.cs and ContactMotion.cs. The available short digest for the rehearsal and the project file's Git object ID also matched. Full original hashes were unavailable for the other edits. The recovered layout bounds and inventory totals were checked separately. The test counts above describe the pre-disconnect run. Rerun the managed suite and checklist on the committed tree when the workspace returns.

## Next check

Use the [Windows rehearsal](../../../tools/phase0/README.md) on a build containing this change. Verify opposite directions and fresh presses, stick centering, all three pointer targets, retry copy and a single discovery after reload. Check the actual font and movement with both motion settings. Keep recordings private.

Separate layout defect at 320 × 180 from source geometry. The mission panel can cover the still-active Walk through home button. The Space Blocks help and put-away buttons can also fall below that short viewport. Both need an independent fix and player verification.
