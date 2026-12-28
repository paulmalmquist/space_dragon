# The family's walking, measured and fixed

December 27, 2026. For smooth, lifelike motion ([quality loop](../../plans/quality-loop.md#motion)), parts HUM-03 and HUM-04 of the [master list](../../plans/MASTER_LIST.md#g1--chapter-one-the-hum).

![Where every foot stood while it carried weight on the walk out to the yard, seen from above. Before, the prints smear wherever somebody slows down or turns. Now they're clean.](footprints.jpg)

*Where every foot stood while it carried weight on the walk out to the yard, seen from above. A smear is a foot that slid.*

## What was wrong

The [walking meter](../../../tools/unity/walk-meter/README.md) plays all of chapter one outside Unity with the game's own scripts, bodies and recorded movement. It found five things:

- **Feet slid.** Nothing held a foot that carried weight, so it skated whenever the body slowed down, sped up or turned.
- **Turns started and stopped dead.** Everybody turned at one fixed speed, reached in a single frame.
- **Walks changed out of step.** One walk was mixed into the next wherever each happened to be in its stride.
- **Hands jumped.** Gestures, hands, nods and crouches changed in one frame.
- **Shoulders wandered.** Turning the head pulled a collarbone out of place.

## Before and now

All of chapter one at 60 frames a second, five people, 64.5 metres of walking. Both columns run on the same code. "Before" uses `-storyOldMotion all`.

| | Before | Now |
| --- | --- | --- |
| Planted feet that moved more than 2 cm | 170 of 181 | **0 of 220** |
| Sliding, all feet together | 34.5 m | **1.0 m** |
| Longest single slide | 73 cm | **1.9 cm** |
| Walking with no foot standing still | 34% | **2%** |
| Sharpest start or stop of a turn, in one frame | 520° a second | **110° a second** |
| Biggest change in a joint's movement, in one frame | 92 cm | **7 cm** |
| Soles under the floor | 21 cm | **2 cm** |
| Collarbone out of place | 19 cm | **3 cm** |

The first round of fixes left 17 of 219 feet moving and a longest slide of 8 cm. [SOLSTICE](../2026-12-27-solstice/README.md) then eased each foot in before it lands, which took both down to the numbers above.

At other frame rates:

| Frames a second | Feet over 2 cm | Longest slide | Half steps |
| --- | --- | --- | --- |
| 30 | 0 of 241 | 2.0 cm | 3 of 73 |
| 60 | 0 of 220 | 1.9 cm | 1 of 69 |
| 240 | 1 of 236 | 2.6 cm | 6 of 70 |
| Long and short in turn | 1 of 220 | 2.1 cm | 4 of 72 |

At 240, quick movement shrinks and only a real snap stays big. The biggest one left there is 1.6 cm. The one foot over 2 cm is Maria's left foot in the doorway at 11 seconds: she turns 45° on it and it pivots just before it lifts.

**Corrected December 28.** That wasn't the cause. Her leg was too short to reach the foot, so the game lowered her hips by 16 cm and the foot still dragged. [Heels that roll](../2026-12-28-rolling-heels/README.md) fixes it, and no foot is over 2 cm at these four rates now.

## Switches

Each fix has its own switch in `StoryMoves`, on by default. `SpaceDragon.exe -storyOldMotion all` plays the old movement, or name some. The meter turns each one off by itself and has to catch what comes back.

| Switched off alone | What comes back |
| --- | --- |
| `feet` | 10.2 m of sliding on the walk out, 87 of 88 feet over 2 cm, soles 10 cm under the floor |
| `turns` | Turns that start or stop by 248° a second in one frame |
| `changes` | A hand that jumps 89 cm |
| `shoulders` | A collarbone 19 cm out of place |
| `steps` | 7 of 228 feet over 2 cm, the longest 4 cm, and 6 half steps instead of 1 |
| `landings` | SOLSTICE's part, in [its own receipt](../2026-12-27-solstice/README.md) |

`all` comes close to the movement from before December 27. The two haven't been compared frame by frame on today's code, so don't call them identical.

## Checks

| Check | Result |
| --- | --- |
| `tools/unity/walk-meter/run.sh` | PASS, 26 tests. It's in the `unity-csharp` job on GitHub |
| The recorded film of chapter one still ends, with new and old movement | PASS |
| **In Unity: how it looks, frame rate, the Windows player** | **NOT TESTED** |
| A person watching or playing | NOT TESTED |

## Limits

- Chapter one only ships in the Windows player. The last recorded build is ECHO, which has the fixes but nobody has compared its film with `-storyOldMotion all`.
- Luke in the Playground and the older First Contact are moved by other code (`PersonAvatar`). Their camera and body path has [its own meter](../../plans/MASTER_LIST.md#g6--lukes-playground), but nothing measures their feet.
- No outside files. The code is original to this project.
