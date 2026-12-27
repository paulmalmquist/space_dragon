# Retire what doesn't serve the story

December 27, 2026 · SD-156 follow-up · [Master list, candidates for deprecation](../plans/MASTER_LIST.md#candidates-for-deprecation)

## What Paul asked for (CONFIRMED)

> Then bring the list up with candidates for deprecation so we avoid this confusion and I can start to see legitimate progress

The channel listed 14 candidates and suggested retiring all except 7 (the older dragon versions) and 14 (the code-made flight sound), "since you'd lose rollback on the dragon and nobody has heard the new recordings yet". Paul answered:

> Ok go with your gut

## What it changes

Retired means no longer offered, built or kept in step. Code and history stay in Git. The table says what was done on `build/together` and what is still open.

| # | Retired | Done December 27 | Still open |
| --- | --- | --- | --- |
| D1 | The older First Contact opening as the way into Day 1 | Recorded here and on the master list | The title and the cloud web build still open it until HUM-11 connects The Hum. That's the top gap |
| D2 | The desktop menu of separate scene programs | `Play Space Dragon.cmd` opens Space Dragon Story directly. `-All` shows the old menu for diagnosis. If Story isn't built, the menu comes up so the shortcut still opens something | Nothing |
| D3 | Practice games and toys | The title's Practice button is gone (`DoorMenu`, with a test). Prompt 6 is marked never to run | The live family website still shows Little Lights. Taking it off means updating the site, which is Paul's |
| D4, D6 | Keeping the browser builds in step with Unity | Marked frozen in REVIEW_ENVIRONMENTS. They stay as references and rollback, and their checks still run | Removing their tests from GitHub's checks, later, if they get in the way |
| D5 | Relay Run as its own program | Gone from the title (it was in Practice) and from the default shortcut | Folding its district and bridge swing into the Playground or chapter 4 |
| D8 | Separate ability labs that were never built | Marked in the handoff and the Dojo brief. The Campaign Harness stays | Nothing |
| D9 | The proposed 24-option review menu | Marked in REVIEW_ENVIRONMENTS | Nothing |
| D10 | Three overlapping scene lists | The master list is the one list. REVIEW_ENVIRONMENTS and TEST_ENVIRONMENTS say so at the top and keep their commands and hand checks | TEST_ENVIRONMENTS can't be regenerated until a file added on December 27 gets a scene in `tools/environments/routes.mjs` |
| D11, D12 | Merged and old side branches | 24 branches checked and listed | GitHub refused the deletion from this session. `feat/town-drive-lab` is kept: two of its files exist nowhere else |
| D13 | Finished prompts and "keep building" | Prompts 2 to 6 and KEEP_BUILDING.md say retired at the top; AGENTS.md points general work at the master list | Kept in place, not moved, because the generated checklist links prompt 5 |

**Kept, as suggested:** D7, the older dragon versions (rollback), and D14, the code-made flight sound (fallback until the recordings are heard).

## What doesn't change

AGENTS.md, the quality loop and every protected item hold. Nothing was deleted from the repository.
