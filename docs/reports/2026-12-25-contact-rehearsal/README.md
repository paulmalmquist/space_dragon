# First Contact · Can a partial rehearsal pass?

December 25, 2026 · FirstContact-1 through FirstContact-3 remain open. The tested helper and regression cases are in the commit adding this receipt on `build/keep-building`. The player and its assets are unchanged.

## What slipped through

At `2cc600c2ed3a73a989baba681feaadb053110ce4`, the planner advanced 10 of 16 broken synthetic examples to filming. Repeating a saved-state message could stand in for a load. A missing tour could still produce a green result. The First Contact build receipt can also omit a player GUID.

The helper now checks the raw timed route, matches the player GUID on reload and film and requires the journey to finish after resume. The reload rehearsal must show the transition and a later restore at both Map and Complete. All 15 views must occur in order with time to display each one. Ready and launch preparation can share a frame. The branch launcher checks before encoding and the branch report rechecks cached reload results.

## Evidence in Linux

| Synthetic route checks | Valid accepted | Faulty rejected |
| --- | ---: | ---: |
| Parent planner | 3/3 | 6/16 |
| Updated planner | 3/3 | 16/16 |
| Portable helper with integration modules | 3/3 | 16/16 |

The controls covered a normal run, a receipt without a GUID and valid events on the same frame. Faults included missing transitions, restores, views or pause and resume, invalid clocks, player changes, incomplete journeys, a failure marker and an engine error. The portable check used the launcher, measurement and media modules from `integrate/story-to-build` at `d51f8770eba5b2c101d60ae87ea249e021400772`. That checkout was unchanged. Its older launcher can already have written a film when the helper reports a failure.

The same journey, probe, tour and build scripts were present at both revisions. With simulated movement, clock, storage and scene switches, the C# rehearsal produced 43 timing events and 47 reload events. Both sequences passed. A timing sequence quantized to 30 Hz also passed as simulated film input. Dropping or duplicating each event separately produced 266 rejections in 266 trials.

Run `node --test tests/phase0-*.test.mjs` for the 49 Phase 0 tests, including [the route, recording and cached result cases](../../../tests/phase0-next.test.mjs). All 49 passed as part of 485 passing tests in `npm run test:unit`. The extra synthetic comparisons were scratch experiments. No run logs or recordings are included.

## Next native check

Use the [Windows runbook](../../../tools/phase0/README.md) on the integration player with the portable helper. Start at the desk, try the interrupted and complete openings, check the map after reload, then finish Assembly and check one discovery, one installation and one SOS note after the second reload. Check the house tour, both floors, door clearances and patio light in motion. Verify persistence after quitting and launching again. Keep logs and recordings private.

The event trace cannot establish disk persistence, actual scene loads, visibility, controls or frame rate. No Unity Editor, Windows player, capture or human play session ran here.
