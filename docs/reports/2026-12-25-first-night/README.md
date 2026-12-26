# The first night, played through

December 25, 2026 · SD-156 · [How it's built](../../engineering/THE_HUM.md) · [Decision](../../decisions/2026-12-25-just-make-the-game.md)

Chapter one, "The Hum", plays from the title to bed as one scene in Unity. It takes about five minutes when it plays itself, and about six with a person deciding when to press.

**IMPLEMENTED. VERIFIED** for the checks marked PASS below. **NOT REVIEWED** by a person. **NOT APPROVED FOR RELEASE.**

![Twelve moments: the countdown, Lyla's tower, walking out together, the first suit, the shield, Luke's silver limbs, Luna's puddle, the town map made of light, the first flight, the lake, the new map on the desk, and the house at night](the-first-night.jpg)

## What it ran on

The First Contact Windows player that Unity 6000.6.7f1 built on the Lenovo, with its game code replaced by this version (`SpaceDragon.FirstContact.dll`) and the chapter's files added. It ran on Linux under Wine, drawing without a graphics card, with no sound device. **Unity itself hasn't built this code yet.**

## Checks

| Check | Result | Evidence and limits |
| --- | --- | --- |
| Plays itself from the title to the last card | PASS | 317.9 seconds, no errors, eleven scenes in order |
| Nobody presses anything after the title | PASS | Every wait finishes by itself. 398.7 seconds |
| Goes back to the title and plays again | PASS | After a fix: the lamps had stayed off |
| Every scene looked at | PASS | Pictures and frame strips of all eleven scenes, read by Claude |
| No body part jumps | PASS | Sudden changes of speed in heads, hands, feet and hips happen at cuts and scene changes. A few small ones are left inside scenes |
| Runs the way a person runs it, start to finish and back to the title | PASS from `1870125` | No errors, and 256 pictures of the window itself. Before that commit it **FAILED: the screen stayed black** ([below](#the-black-screen)) |
| Real keyboard, scenes 0 to 4 | PASS | Start, pause, go on, walk out, lift the fence, raise the shield. About 10 frames a second here, so it says nothing about feel |
| Real keyboard, scenes 5 to 10 | NOT TESTED | Those scenes played themselves |
| Spoken lines come out clearly | PASS | A speech recognizer wrote down every line. Lines it misheard were made again. That isn't the same as listening |
| How it sounds: voices, music, balance, lips | NOT TESTED | No speakers |
| Frame rate | NOT TESTED | No graphics card |
| Controller | NOT TESTED | |
| A person playing it | NOT TESTED | |
| Compiles against Unity's reference modules | PASS | `tools/unity/story-compile`, and the checks for First Contact, the journey, the playground and the Dogfight still pass |
| Rule tests outside Unity | PASS | Contact 80, Dogfight 293, campaign 108, launch 12, town journey 122 |
| A fresh Unity build of this code | NOT TESTED | [The Lenovo's next job](../../plans/astra/12-play-the-first-night.md) |

## The black screen

The copy put on the Lenovo at 8:37 p.m. showed a black screen to anyone who opened it. The checks before it used `-storySnap` and `-storyFilm`, which step the clock themselves and also moved the fade. The normal game loop didn't. Only the log was read for the keyboard test, so nobody noticed. It was fixed and replaced by 9:10 p.m., and the game's own notes file shows nobody had opened it before then.

`-storyPeek <folder>` now saves what's on screen every three seconds while the game runs normally. **Every version is checked that way before it's copied anywhere.**

## Known rough edges

- The moon's shadow has blocky edges on the back wall of the house.
- Faint streaks in the dark hall behind the living room.
- Luke crosses the picture while Luna runs to the puddle.
- The people are generic, on purpose. Their faces are good at a distance and plain up close.

Fixed since the first version: the jagged crater, the broken palm trunk and spiky plants, a black wall beside the house from the air, and corners in the threads of light.

## Limits kept

No fail state, nothing that has to be read, nobody hurt, no family likeness, photos or voices. The voices are synthetic. The map's center, which is the family's address, isn't in the repository.
