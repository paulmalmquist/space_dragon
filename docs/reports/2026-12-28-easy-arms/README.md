# Arms that hang, and hands that lie still

December 28, 2026, code word PENDULUM. For smooth, lifelike motion ([quality loop](../../plans/quality-loop.md#motion)), parts HUM-04 and HUM-14 of the [master list](../../plans/MASTER_LIST.md#g1--chapter-one-the-hum). Paul said about ORBIT's film that the family was "spazzing their arms out". NOVA slowed the hands the scene guides. This is about all the others. It follows [GRAVITY's heels](../2026-12-28-rolling-heels/README.md).

![Lyla on the walk out, five moments within half a second, from the shoulders down. Before, her free elbow sticks out like a wing. Now the arm hangs and swings.](arms.jpg)

*Lyla on the walk out, 62.0 to 62.5 seconds in. Drawn by the walking meter, not Unity.*

## What was wrong

- **The girls ran with their elbows out.** On the whole walk out, Luna and Lyla played a recording called "funny run" at a walking pace. Their elbows were up to 23 cm out, for a grown-up's size. [ECHO's film](../2026-12-27-cloud-films/README.md) shows it from 0:26 to 0:32. The game made them run from 1.0 m/s, because it scaled that speed with the length of their legs. In life it goes with the [square root of it](https://en.wikipedia.org/wiki/Transition_from_walking_to_running), so now they run from 1.5 m/s.
- **Hands whipped across when somebody changed pace.** The arms went over from one recording to the next as fast as the legs did.
- **Hands trembled.** At 60 frames a second and slower, a hand that was held or resting shook by about a millimeter on nearly every frame. The calmer hands of NOVA and ECLIPSE did that: they braked a little too hard on each frame, and joined hands were placed by where the shoulders had been a frame earlier. The movement before NOVA trembled about as long.
- **Feet hung over edges.** On the doorstep and the curb, a foot turned on a point of its sole that touched nothing.

## What changed

- **Everybody walks as their own legs would.** The girls play the ordinary walk, and run only when they're fast enough. Children take shorter, quicker steps than grown-ups. Luna keeps her funny walk for a slow stroll, and Luke his funny run to the dragon.
- **Arms take their time.** They need 0.7 seconds to go over to another pace. Legs still need 0.2 to 0.3.
- **Hands lie still.** Nothing brakes too hard any more, and joined hands go where both shoulders are in the same frame.
- **A foot rests and turns on the part of its sole that touches.**

| Steps on the walk out | Before | Now |
| --- | --- | --- |
| Luna and Lyla, at 1.0 to 1.2 m/s | 180 a minute, 36 cm each | 162 a minute, 40 cm each |
| Luke, at 1.0 m/s | 122 a minute, 53 cm each | 136 a minute, 48 cm each |

It's all on, because the meter proves it. `SpaceDragon.exe -storyOldMotion arms,gaits,pivots` brings back the old arms, walks and footing. The trembling comes back with `hands`, `touch` and `pivots`.

## Before and now

All of chapter one, five people. "Before" is DAYSTAR. Times add up everybody.

| Frames a second | Elbow over 12 cm out | Something trembles | Fastest free hand | Feet that slid over 2 cm | Longest slide | Half steps |
| --- | --- | --- | --- | --- | --- | --- |
| 30 | 14.2 → 0 s | 43.2 → 0 s | 3.3 → 2.6 m/s | 0 of 237 → 0 of 230 | 1.99 → 2.00 cm | 4 of 71 → 1 of 110 |
| 45 | 14.2 → 0 s | 43.2 → 0 s | 3.4 → 2.5 m/s | 4 of 221 → 3 of 216 | 2.6 → 2.6 cm | 3 of 67 → 1 of 106 |
| 60 | 14.3 → 0 s | 27.4 → 0 s | 3.4 → 2.7 m/s | 0 of 219 → 0 of 215 | 1.95 → **1.36** cm | 1 of 68 → 0 of 106 |
| 75 | 14.4 → 0 s | 0.5 → 0 s | 3.5 → 2.7 m/s | 1 of 223 → 1 of 223 | 2.4 → 2.4 cm | 1 of 69 → 3 of 107 |
| 100 | 14.3 → 0 s | 0 → 0 s | 3.5 → 2.7 m/s | 3 of 224 → 2 of 222 | 2.4 → 2.4 cm | 1 of 68 → 4 of 109 |
| 144 | 14.4 → 0 s | 0 → 0 s | 3.5 → 2.7 m/s | 2 of 230 → 2 of 224 | 2.4 → 2.4 cm | 1 of 68 → 3 of 108 |
| 240 | 14.3 → 0 s | 0 → 0 s | 3.6 → 2.7 m/s | 1 of 231 → 1 of 225 | 3.2 → 3.2 cm | 5 of 69 → 4 of 109 |
| Long and short in turn | 14.3 → 0 s | 48.2 → 0 s | 3.6 → 2.7 m/s | 0 of 218 → 0 of 211 | 1.87 → 1.84 cm | 2 of 71 → 3 of 109 |

There are more steps now because the meter only counts them while somebody walks, and the girls ran before. All sliding together went from 0.7 to 0.5 m at 60. Every scene ends within a tenth of a second of where it did.

**Not better everywhere.** Half steps rose a little at 75, 100 and 144 and on uneven frames. Guided hands go slightly faster at 75, 100 and 240, 2.52 m/s at most. Both stay inside the limits.

**A correction.** GRAVITY's report says no foot moves over 2 cm at 240. That came from the check, which plays 240 in parts. Played in one go, one foot slides 3.2 cm there, Maria's as the puddle scene begins. It was 3.3 cm before GRAVITY.

## Checks

| Check | Result |
| --- | --- |
| `tools/unity/walk-meter/run.sh` | PASS, 65 of 65. New: elbows, free hands, trembling, and proof that the meter catches each old fault |
| Blocks, held hands and camera | PASS. Joined hands never part. They sink 4.6 mm into each other typically, 15.5 at most (18 allowed) |
| The recorded film of chapter one still ends, with new and old movement | PASS |
| Every other step of the `foundation` and `unity-csharp` jobs | In the pull request |
| **In Unity: how it looks, frame rate, any player** | **NOT TESTED** |
| A person watching or playing, or a blind vote | NOT TESTED |

## Limits

- **Next:** the walk that Maria and now the girls play isn't even. The body speeds up and slows down between 68% and 131% of its average on every step, and jumps by 0.45 m/s once every two steps, where the recording starts over. A man's walk here stays between 85% and 118%.
- The meter can say that elbows stay in and hands lie still. It can't say that a walk looks natural. In sketches it did, to the one who made it.
- Lyla's cheer still moves a hand at 3.3 m/s. It's a gesture in the recording itself, not a walk, so the check leaves it out.
- No outside files, no build, no Unity minutes. The code is original to this project.
