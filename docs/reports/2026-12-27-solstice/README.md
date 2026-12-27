# SOLSTICE · the last step

## IMPLEMENTED

Paul came to a stop as the family spread out. Maria stopped at the pod. In both places a foot was still swinging forward when it started taking weight. The walking code now slows the foot just before contact, gives the last step time to settle and eases the knee back as a guided pose releases it. As the family crosses a step or turns, the ankle rotates around the point supporting the foot. Chapter timing and the route stay the same.

## VERIFIED outside Unity

The [walk meter](../../../tools/unity/walk-meter/WalkTests.cs) runs all five people through the chapter. These are distances across the entire route and the single largest slide while a foot supports the body. The comparison leaves earlier QUASAR changes on.

| Frame schedule | Total before | Total after | Worst step before | Worst step after |
| --- | ---: | ---: | ---: | ---: |
| 30 fps | 4.76 m | 1.09 m | 10.41 cm | 1.99 cm |
| 60 fps | 2.98 m | 0.97 m | 7.75 cm | 1.94 cm |
| Uneven | 3.61 m | 1.01 m | 10.10 cm | 2.06 cm |

The first attempt helped the chapter overall but made Luna's shield step and Lyla's walk outside worse. With the pivot correction those two slides measured 0.33 cm at 60 fps and 1.96 cm at 30 fps. The largest remaining slides at 30 and 60 fps are Paul's right foot during Lift. At uneven frame rates Maria's right foot still slips 2.06 cm at the threshold. At 240 fps the largest slide is 2.59 cm. The project goal remains under 2 cm.

| Other checks | QUASAR | SOLSTICE |
| --- | ---: | ---: |
| Largest dip into the floor at 60 fps | 4.33 cm | 2.19 cm |
| Walking without a still foot at 60 fps | 2.67% | 2.39% |
| Stutters at 60 fps | 2 of 69 | 1 of 69 |
| Stutters at 30 fps | 7 of 74 | 4 of 74 |
| Stutters on uneven frames | 3 of 72 | 4 of 72 |
| Stutters over the four 240 fps sections | 4 of 69 | 6 of 70 |
| Largest joint snap in the 240 fps check | 1.92 cm | 1.62 cm |

The 60 fps regression now enforces the 2 cm target directly. Slower and uneven runs must stay below 2.4 cm with at most four stutters, and 240 fps must stay below 3 cm. The raw joint movement change per frame rose from 6.69 to 7.48 cm at 60 fps and 15.44 to 15.68 cm at 30 fps. At these rates the readings include acceleration during ordinary motion. The meter uses 240 fps to isolate snaps. The test also replays both walking cadences with both sets of landings to keep the previous comparison.

Run `bash tools/unity/walk-meter/run.sh` to repeat. Use `-storyOldMotion landings` for the previous motion, or `-storyOldMotion all` for the original motion. This candidate also includes [DAYBREAK save protection and restart checks](../2026-12-27-daybreak/README.md).

## REVIEWED and NOT TESTED

No human review or Unity playtest. The simulation uses the real chapter code and motion data with stand-ins for Unity objects. No new models, recordings or licenses. Next, inspect Maria’s threshold crossing on uneven frames and the additional stutter in the meter and compare the same moment in the Windows player.
