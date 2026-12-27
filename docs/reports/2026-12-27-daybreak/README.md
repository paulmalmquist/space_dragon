# DAYBREAK · protecting the family save

## IMPLEMENTED

A missing or unreadable scene checkpoint could consume the sunrise before opening the map. An invalid slot could start an empty chapter that would never be allowed to save. The title now verifies the required scene before acknowledging the day, leaves incompatible files untouched and lets the player retry. A transient write failure still keeps the live scene. A new family can start in an empty slot.

The story releases physics control after the tower falls and on an early exit. It restores quality settings and keeps the title's music out of room setup. A resumed flight, homecoming or bedtime cannot grant another pod or scan. The browser uses its filesystem's rename operation to replace the verified scene checkpoint.

## VERIFIED outside Unity

| Check | Before | After |
| --- | --- | --- |
| First Contact state | 117 cases | 119 passed |
| Town and file-backed scene saves | 129 cases | 138 passed |
| Chapter simulation | 3 cases | 8 passed, including an exit during the fall and re-entry from beats 8, 9 and 10 |
| WebGL publisher | No accepted chapter shots | Eight exact views accepted in order in a test fixture, with the player's code word, engine and commit |

The browser rehearsal now also closes the player during flight, reopens before Goodnight and checks that a second Day 2 restart bypasses the sunrise. Removing the Windows guard from the mirror reproduces CS0103 in the player preflight.

The [live timing procedure](../2026-12-27-hum-timing/README.md) and the [offline movie checks](../../../tools/clip/README.md) serve different purposes. The last verified bedroom-to-map film remains in the [results library](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips).

## REVIEWED and NOT TESTED

No human play review. The simulations use managed stand-ins for Unity objects. No measured laptop frame rates or real player results are implied here. The next checks are the WebGL reload and the three Windows launches from a pinned export. No new assets, licenses, accounts or services.
