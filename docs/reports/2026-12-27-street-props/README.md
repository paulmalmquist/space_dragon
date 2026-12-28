# Street props: the blind vote (TD-07)

December 27, 2026 · [master list TD-07](../../plans/MASTER_LIST.md#g3--town-drive) · [night shift](../../../tools/night_shift/README.md) · [votes](votes.json)

**VERIFIED** that two fresh reader sessions passed the calibration exam (10 of 10 each) and voted on the five street props in both orders. **NOT TESTED** in a Unity player. Programs and AI readers are not a playtest.

## How it ran

`ballots.py open`, then two separate agent sessions, each shown only its own folder of unlabeled pictures and the rubric, then `ballots.py close --model claude`. The exam scenes were rendered in the cloud sandbox with the `bpy` 5.3.1 module behind a small `blender` stand-in, so they are fresh pixels for this vote, not the December 24 ones. A deliberate decoy (the street-fence brief beside the garden-centre fence) was turned down by both readers.

## Result

| Slot | Verdict | Now in the game list |
| --- | --- | --- |
| street.mailbox | Won: both sessions agreed in both orders | version 1, on |
| street.bin | Won | version 1, on |
| street.pole | Won | version 1, on |
| garden.fence | Won | version 1, on |
| street.fence | Kept original: fit with the road was a tie ("both sit equally well along the road"); the new one looked more real | version 0 |

`shift.py on` switched the four winners on in `assets/game/night-shift/street.json`; `test_street.py`, `test_shift.py` and the street-props import tests (8) pass. They reach a player at the next Windows Town Drive build. `SpaceDragon.exe -oldStreetProps` shows today's shapes for a side-by-side, and `shift.py undo <slot>` takes any one back.

## Next

- Lenovo: build Town Drive, film the same street before and after (`-oldStreetProps`), and check that each prop stands on the ground at all three distances ([prompt 18](../../plans/astra/18-cloud-upgrades-on-the-lenovo.md), part B).
- street.fence: the reason gives the next try a direction: the new fence needs something that ties it to the road it stands by (dirt at the posts, a slight lean, grass at its feet).
