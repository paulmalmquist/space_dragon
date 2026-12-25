# Space Dragon · Environment checklist and route validation

December 25, 2026 · [Checklist](../../../TEST_ENVIRONMENTS.md) · [Workflow](../../../tools/environments/README.md) · [Playable handoff](../../../KEEP_BUILDING.md)

**Next action** · Run First Contact on the Windows integration checkout with Unity 6000.6.7f1 using the [portable resume instructions](../../../tools/phase0/README.md). Test the desk, map, cubby and completed installation, including both reloads. Continue unaffected routes if one breaks. Do not extend an unplayed scene.

## IMPLEMENTED

The checklist connects the eight Phase 0 scenes to seven player paths and 32 file groups. It tracks 19 house and neighborhood IDs, 24 review questions, 51 campaign and travel scenarios including 25 off-Earth slots, 32 practice scenarios and six completion checks. Nineteen native route checks bring the total to 183. Future rehearsals, mixed proposals and unresolved decisions remain distinct from existing routes.

The [portable helper](../../../tools/phase0/next.mjs) now checks event order and scene identity. Previously a passing Town Drive route could satisfy a First Contact measurement, sharing the same generic success text. The new checks require milestones between a single start and finish. The three movement labs have different milestones. Launch and Orbit use the same log but require different evidence.

No Unity files, IDs, layouts, gameplay, voices or player saves changed. The [van audio comparison](https://github.com/paulmalmquist/space_dragon/blob/cf8e87968decd341f1ca1a3a77f7032b8af082eb/docs/reports/2026-12-25-town-drive-audio/README.md) is an isolated sound study.

## VERIFIED

- Compared [helper source bdfd3ae](https://github.com/paulmalmquist/space_dragon/tree/bdfd3aeae6c1095d89e00e609e639bd38397ac6f) with [integration d51f877](https://github.com/paulmalmquist/space_dragon/tree/d51f8770eba5b2c101d60ae87ea249e021400772). All 5,833 tracked Unity blob paths and IDs matched. No new Unity code on main at cf69c29. This is a Git inventory check.
- The index covered 2,857 Unity files excluding metadata and 113 comparison, export and source files. Every indexed file had a retest assignment. The three setup-generated traversal scenes were checked against their source generators. No direct game asset was moved.
- Linux, Node 24.24.0 · `node --test tests/phase0-*.test.mjs` passed 40 tests, zero skipped. The existing 27 passed before the change. Six new negative cases failed against the old helper and passed after the fix. Seven index tests cover scene targets, sidecars, privacy boundaries, change routing, campaign slots and stale evidence.
- Generated the offline viewer and checked its tabs, file filters, return to scene, checkmarks, paging, Market Moon and Gold Arena in headless Chromium at 390 and 1240 pixels wide. The viewer tests exercise a checklist, not a game player.

## REVIEWED

No new human game or listening review. No release approval. Earlier engine-free results remain in the [December 24 record](../2026-12-24-keep-building/README.md).

## NOT TESTED

Windows startup, Editor import and setup, native captures, controls, frame times, physical sound playback, browser combat parity, actual save reloads and family play. Path assignments do not prove runtime dependencies. The five-suit checkpoint is missing in the current native opening. Keep the garden stop separate from the first story mission.

## Tracking updates

Owner request, December 25, 2026

> Can you please organize the assets in the game and levels into implied test environments. Make a checklist for everything and just continually improve until the game is done

Keep SD-148 first. Use this checklist for the SD-103 review menu and SD-020 / SD-024 asset registers. Reconcile the [campaign core](https://github.com/paulmalmquist/space_dragon/tree/build/campaign-memory) and [Arena simulation](https://github.com/paulmalmquist/space_dragon/tree/test/pretend-players) as separate work before integration. Keep story, tracking ledgers and protected branches unchanged.
