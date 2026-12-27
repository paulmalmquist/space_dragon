# SOLSTICE · the last step

## IMPLEMENTED

Paul came to a stop as the family spread out. Maria stopped at the pod. In both places a foot was still swinging forward when it started taking weight. The walking code now slows the foot just before contact, gives the last step time to settle and eases the knee back as a guided pose releases it. Chapter timing and the route stay the same.

## VERIFIED outside Unity

The [walk meter](../../../tools/unity/walk-meter/WalkTests.cs) runs all five people through the chapter. These are distances across the entire route and the single largest slide while a foot supports the body. The comparison leaves earlier QUASAR changes on.

| Frame schedule | Total before | Total after | Worst step before | Worst step after |
| --- | ---: | ---: | ---: | ---: |
| 30 fps | 4.8 m | 2.1 m | 10.4 cm | 7.1 cm |
| 60 fps | 3.0 m | 1.7 m | 7.7 cm | 3.7 cm |
| Uneven | 3.6 m | 1.8 m | 10.1 cm | 5.4 cm |

In the two places that originally stood out, Paul's slide as the family spreads out fell from 7.7 to 2.9 cm at 60 fps. Maria's step at the pod fell from 10.4 to 3.8 cm at 30 fps. The worst remaining slides were Luna at the shield, Lyla leaving the room and Luna at the puddle, respectively at 60, 30 and uneven frame rates.

At 60 fps the deepest dip below the floor fell from 4.3 to 2.6 cm. A comparison with the old walking cadence also improved from 5.6 to 2.6 cm. The test replays all four combinations to isolate the two changes.

At 60 fps the fraction of walking time with neither foot still fell from 2.7% to 2.5%. Both runs counted two stutters. The new regression checks the improvement directly and rejects any increase in those two measures. The single-step limit in the test went from 8 cm to 4.5 cm at 60 fps. The project goal remains under 2 cm.

Run `bash tools/unity/walk-meter/run.sh` to repeat. Use `-storyOldMotion landings` for the previous motion, or `-storyOldMotion all` for the original motion. This candidate also includes [DAYBREAK save protection and restart checks](../2026-12-27-daybreak/README.md).

## REVIEWED and NOT TESTED

No human review or Unity playtest. The simulation uses the real chapter code and motion data with stand-ins for Unity objects. No new models, recordings or licenses. Next, inspect Lyla’s last step as she leaves the room at 30 fps in the meter and compare the same moment in the Windows player.
