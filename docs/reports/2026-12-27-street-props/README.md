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

## A second vote

The session that built the models had already held a vote of its own, the same way, with two other fresh reader sessions and its own exam renders. It wasn't merged before this one ran. [Its ballots](second-votes.json) agree on the mailbox, bin, street light and garden center fence: 10 of 10 on the exam, the decoy turned down, and a win in both orders.

They disagree on the white fence. All four readers in the two votes said the new one looks more real. The two in the second vote also said it fits better ("a thin line of dirt at the foot of each post, so it sits in the grass"). The two in the first called fit a tie. One vote isn't a clear win, so **the white fence stays off**.

## Pictures

Blender renders, with the same camera and light in each pair. They aren't pictures of the game.

| Before | New | What changed |
| --- | --- | --- |
| ![The mailbox before](views/mailbox/before.jpg) | ![The new mailbox](views/mailbox/after.jpg) | **Mailbox.** A rolled steel box with a pressed door, a flag on a pivot, and a post with a curved brace |
| ![The bin before](views/bin/before.jpg) | ![The new bin](views/bin/after.jpg) | **Bin.** A molded cart that tapers, with a lift bar and round tires |
| ![The street light before](views/pole/before.jpg) | ![The new street light](views/pole/after.jpg) | **Street light.** A round galvanized pole, bolted to a stained footing |
| ![The garden center fence before](views/pickets/before.jpg) | ![The new garden center fence](views/pickets/after.jpg) | **Garden center fence.** Thin pointed bars at a real spacing, a doubled middle rail and bolted feet |
| ![The white fence before](views/fence/before.jpg) | ![The new white fence](views/fence/after.jpg) | **White gate fence, off.** Pointed caps, brushed paint with a few chips, and dirt where each post meets the grass |

## Measured

| | Up close | Middle | Far | Before | In the game |
| --- | ---: | ---: | ---: | ---: | --- |
| [street.mailbox](../../../assets/game/night-shift/v1/mailbox/license.json) | 3,242 | 1,720 | 964 | 208 | 8 along the road |
| [street.bin](../../../assets/game/night-shift/v1/bin/license.json) | 3,808 | 1,888 | 892 | 180 | 5 on collection day |
| [street.pole](../../../assets/game/night-shift/v1/pole/license.json) | 3,924 | 1,930 | 1,092 | 148 | 9 along the road |
| [garden.fence](../../../assets/game/night-shift/v1/pickets/license.json) | 4,196 | 2,076 | 1,764 | 96 | 10 bays |
| [street.fence](../../../assets/game/night-shift/v1/fence/license.json), off | 808 | 380 | 144 | 48 | 32 bays at the gate |

Triangles. Each prop has three texture sheets, for color, surface and normal. **They're heavier than the old shapes.** If every one that's on stood right in front of the camera at once, they'd come to about 122,000 triangles. But they're spread over 1.2 km and hidden past 205 m. The Lenovo has to measure the real cost.

All five were [rebuilt on GitHub's machines](https://github.com/paulmalmquist/space_dragon/actions/runs/52049546680) and every rebuild passed. Nothing was bought or downloaded. The parking lot's lights keep the old shape.

## Next

- Lenovo: build Town Drive, film the same street before and after (`-oldStreetProps`), and check that each prop stands on the ground at all three distances ([prompt 18](../../plans/astra/18-cloud-upgrades-on-the-lenovo.md), part B).
- street.fence: the reason gives the next try a direction: the new fence needs something that ties it to the road it stands by (dirt at the posts, a slight lean, grass at its feet).
