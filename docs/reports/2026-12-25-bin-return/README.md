# Space Blocks · Return to the bin

December 25, 2026 · FirstContact-9 remains open. Compare `0026bd316dbdc11669b971e58526ca307f4d8577` with the commit adding this receipt on `build/keep-building`.

## What happened

Put the puzzle away. Outside the bin's reach, ask for directions once and walk back manually. Reopen the puzzle, put it away and step back. The old invitation to go together survived opening the board. Near the bin it could cover the puzzle title. Away from the bin the next press could move the player immediately, even after the hint had faded.

Opening the board now clears the walking invitation and its timer. Puzzle hints and fitted pieces are stored separately. After stepping away again the first press faces the bin and the second asks for assisted travel. The Windows reload rehearsal exercises a manual return before the first fit. The timing and film paths skip the added trip.

## Evidence without Unity

- Two temporary .NET checks ran extracted project methods with simulated positions, a placement recorder and memory storage. Both the visible and expired invitation cases changed from one press to two. Fitted pieces, earned assistance and the pending hint survived reopening and checkpoint restore. Closing, reopening and finishing Archive left every checkpoint field unchanged and made no additional writes.
- The new rehearsal sequence detected the stale invitation on the parent logic in 154 of 154 simulated trips. The candidate passed all 154. The simulation varied seven starting distances, 11 update rates from 20 to 240 Hz and steady versus alternating frame times. It used straight-line movement with the player's acceleration and braking values. It did not exercise Unity collisions or measure performance.
- All 75 First Contact managed tests and 51 Phase 0 tests passed. Windows and WebGL reference compiles had zero warnings and errors. Run `dotnet test tools/unity/contact-statetest`, `node --test tests/phase0-*.test.mjs` and `dotnet build tools/unity/contact-compile`. Repeat the build with `-p:DefineConstants=UNITY_WEBGL`.

## Next native check

Start integration at the desk and verify both reloads. In a player containing the fix, run [FirstContact-9](../../../TEST_ENVIRONMENTS.md) and the reload rehearsal. Check a partially solved board and a fresh approach after returning on foot, then finish the installation and confirm one discovery, installation and note. Unity input, real storage and collision remain unverified.
