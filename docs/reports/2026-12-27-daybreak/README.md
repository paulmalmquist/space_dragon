# DAYBREAK · protecting the family save

## IMPLEMENTED

A missing or unreadable scene checkpoint could consume the sunrise before opening the map. An invalid slot could start an empty chapter that would never be allowed to save. The title now verifies the required scene before acknowledging the day, leaves incompatible files untouched and lets the player retry. A transient write failure still keeps the live scene. A new family can start in an empty slot.

The story releases physics control after the tower falls and on an early exit. It restores quality settings and keeps the title's music out of room setup. A resumed flight, homecoming or bedtime cannot grant another pod or scan. The browser uses its filesystem's rename operation to replace the verified scene checkpoint.

If the final Space Blocks installation fails to save, the title retries from live state before it advances the campaign. The disposable Windows rehearsal keeps both Day 2 launches running when the window loses focus. The first launch has 21 minutes to finish on a software renderer. The two map checks have three minutes each.

## VERIFIED outside Unity

| Check | Before | After |
| --- | --- | --- |
| First Contact state | 117 cases | 120 passed, including a transient failure at the last installation |
| Town and file-backed scene saves | 129 cases | 138 passed |
| Chapter simulation | 3 cases | 8 passed, including an exit during the fall and re-entry from beats 8, 9 and 10 |
| WebGL publisher | No accepted chapter shots | Eight exact views accepted in order in a test fixture, with the player's code word, engine and commit |

The browser rehearsal now also closes the player during flight, reopens before Goodnight and checks that a second Day 2 restart bypasses the sunrise. Removing the Windows guard from the mirror reproduces CS0103 in the player preflight.

The isolated Chromium fixture for [save persistence](../../../tools/unity/test-player-save.mjs) passed with real IndexedDB and simulated Unity files. It rejected a pending write, a stale scene, a stale campaign copy and a missing copy. It also read the Town Drive preference file. The browser check now waits for the scene checkpoint and all three campaign copies to match stored bytes before each of three reloads. It never requests a sync. Only counts, completion state and elapsed wait are recorded.

All 48 cloud runner tests passed. The WebGL preflight checked 14 player assemblies and 215 source files, plus the Windows and Dogfight test profiles. The three new Unity EditMode cases for the component callbacks still need the Editor.

The [live timing procedure](../2026-12-27-hum-timing/README.md) and the [offline movie checks](../../../tools/clip/README.md) serve different purposes. The last verified bedroom-to-map film remains in the [results library](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips).

## REVIEWED and NOT TESTED

No human play review. The simulations use managed stand-ins for Unity objects. No measured laptop frame rates or real player results are implied here. The next checks are the WebGL reload and the three Windows launches from a pinned export. No new assets, licenses, accounts or services.
