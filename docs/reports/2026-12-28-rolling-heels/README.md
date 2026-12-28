# Heels that roll, instead of hips that sink

December 28, 2026, code word GRAVITY. For smooth, lifelike motion ([quality loop](../../plans/quality-loop.md#motion)), part HUM-04 of the [master list](../../plans/MASTER_LIST.md#g1--chapter-one-the-hum). It follows the [walking meter's first report](../2026-12-27-walking-meter/README.md).

![Maria's back foot as she turns out of the door, five moments within a third of a second. Before, the heel stays low and the boot drags. Now the heel comes up, the toes stay flat on the floor and the foot lifts.](boots.jpg)

*Maria's back foot as she turns out of the door, 65.85 to 66.12 seconds in. Drawn by the walking meter, not Unity.*

## What was wrong

One step was still over the 2 cm target: Maria's in the doorway. The first report said her foot pivots just before it lifts. **That was wrong.** She turns 48° while her left foot stays put. Her hip ends up as much as 62 cm to the side of her toes, and her leg is up to 4% too short to reach. So the game lowered her whole body by 16 cm, and the foot still missed by 3 cm and slid.

It happened to everybody, at least 13 times by 5 cm or more. The meter never looked at hips, so nobody knew. Now it does.

| Deepest dip on level ground, for a grown-up's size | Before | Now |
| --- | ---: | ---: |
| Luna, on the way to bed | 15.7 cm | 7.7 cm |
| Maria, in the doorway | 15.6 cm | 9.1 cm |
| Lyla, at the puddle | 15.2 cm | 6.7 cm |
| Luke, as the pod opens | 8.7 cm | 3.9 cm at most anywhere |
| Paul, at the puddle | 6.0 cm | 1.6 cm at most anywhere |

## What changed

- **The heel comes up.** A leg that is left behind rolls onto the ball of its foot, as anybody's does, by as much as the leg needs and never past 60°. The toes stay flat on the floor.
- **The foot leaves sooner.** If the heel alone isn't enough, the foot takes its own step as soon as the other one is on the ground.
- **A foot in the air no longer pulls the body down.**
- **A step keeps its speed when the walk takes over.** The meter caught this one on the way: at 240 frames a second a foot jumped 2 cm there. Now nothing jumps more than 1.1 cm from the title to the fence.

It's on, because the meter proves it. `SpaceDragon.exe -storyOldMotion heels` brings back the old way.

Two dips are natural and stay: everybody steps down off the threshold, and Paul stands with one foot lower than the other from the shield to the puddle.

## Before and now

All of chapter one, five people. "Before" is today's code with `-storyOldMotion heels`.

**Correction, later that day:** the 240 row comes from a check that plays the chapter in parts. Played in one go, one foot slides 3.2 cm at 240 (3.3 before), Maria's as the puddle scene begins ([PENDULUM's report](../2026-12-28-easy-arms/README.md#before-and-now)).

| Frames a second | Planted feet that slid over 2 cm | Longest slide | All sliding | Deepest dip | Time dipped over 3 cm |
| --- | --- | --- | --- | --- | --- |
| 30 | 0 of 239 → 0 of 237 | 1.99 → 1.99 cm | 1.1 → 0.9 m | 15.8 → 12.5 cm | 11.3 → 1.3 s |
| 60 | 0 of 222 → 0 of 219 | 1.95 → 1.95 cm | 1.0 → 0.7 m | 15.7 → 9.1 cm | 9.7 → 0.9 s |
| 240 | 1 of 236 → **0 of 235** | 2.22 → 1.86 cm | 1.0 → 0.8 m | 15.8 → 9.0 cm | 8.6 → 0.7 s |
| Long and short in turn | 1 of 220 → **0 of 218** | 2.09 → 1.87 cm | 1.0 → 0.8 m | 15.8 → 11.9 cm | 10.6 → 1.0 s |

### At the rates in between

The 2 cm target isn't met at every rate. A real player runs at all of them, so these were measured too:

| Frames a second | Slid over 2 cm, before → now | Longest now | Deepest dip now |
| --- | --- | --- | --- |
| 45 | 5 of 222 → 4 of 221 | 2.6 cm | 10.0 cm |
| 75 | 1 of 227 → 1 of 223 | 2.4 cm | 8.9 cm |
| 100 | 2 of 227 → 3 of 224 | 2.4 cm | 9.9 cm |
| 144 | 2 of 232 → 2 of 230 | 2.4 cm | 9.7 cm |

Most of what's left is Luna, who gets up from the puddle and turns 55° in a quarter of a second, and Maria pushing off at the goodnight. Rolling the heel further, stepping sooner and looking a few hundredths of a second ahead were tried at four to seven rates. None was better at every rate, so none is in.

The meter now runs 144 on every change too, and its limits came down to match the better walking.

## Checks

| Check | Result |
| --- | --- |
| `tools/unity/walk-meter/run.sh` | PASS, 54 of 54. New: hips on level ground, the old hips caught, and 144 frames a second |
| Hands, held hands, blocks and camera with the new heels | PASS. Guided hands reach 2.25 m/s at most (2.37 before) |
| The recorded film of chapter one still ends, with new and old movement | PASS |
| Every other step of the `foundation` and `unity-csharp` jobs | In the pull request |
| **In Unity: how it looks, frame rate, any player** | **NOT TESTED** |
| A person watching or playing, or a blind vote | NOT TESTED |

## Limits

- The meter can say that feet hold and hips stay up. It can't say that a walk looks natural. In sketches it did, to the one who made it.
- Luke in the Playground and the older First Contact are moved by other code. Nothing measures their hips.
- No outside files, no build, no Unity minutes. The code is original to this project.
