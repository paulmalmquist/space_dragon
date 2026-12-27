# The Hum · live Windows frame times

The first Phase 0 story launch now records a wall-clock interval for each frame after the chapter starts. This lets us find long frames in a specific part of the night even when the game slows time to help a player. Previously the rehearsal reported only three pass or fail results.

## IMPLEMENTED

The [FrontDoor runner](../../../tools/phase0/windows.md) uses one disposable save. After all three launches pass, the report records all eleven beats, the indoor group (Countdown, Home and Goodnight), the first uninterrupted minute and the worst frame with its beat. It keeps scene cuts. The recorder takes a timestamp in LateUpdate and defers disk writes until the scene is disabled. Loading before the first beat and the return to the title are outside the sample.

The hardware targets are indoor p95 below 16.7 ms, p99 below 25 ms and no frame over 33 ms in the first minute of play at 1366 × 768. The report shows any reduction in render scale. Software and smaller windows are reference runs. Live intervals measure Unity frame cadence. They cannot prove when the monitor presented each picture.

## VERIFIED outside Unity

- Six new Node cases test the arithmetic, exact cutoffs, a hitch crossing the minute boundary, wrong build, missing beats, frame gaps, software renderer, downscaling, private raw files and three-process ordering. The input intervals are fixtures.
- The Windows reference compile and the WebGL assembly check pass. The meter compiles only for the Windows player.
- The [cloud rehearsal](../../../tools/unity/cloud/README.md#recheck-a-completed-windows-export) can exercise an existing player without a new build. The runner requires one matching build stamp and three matching launch logs.

## VERIFIED in DAYBREAK on the Windows software renderer

The [Windows rehearsal](https://github.com/paulmalmquist/space_dragon/actions/runs/52059117056) recorded 6,178 live intervals over 342.73 seconds at 512 × 288. Render scale fell to 52%. The route averaged 18.03 fps. Indoors, p95 was 53.68 ms. The largest gap was 417.45 ms at frame 1,285 during Walk out. Software timing cannot establish which work caused a stall or how fast a laptop GPU will run.

| Beat | Intervals | p95 ms | Worst ms |
| --- | ---: | ---: | ---: |
| Arrival | 250 | 96.67 | 170.37 |
| Countdown | 927 | 54.73 | 104.79 |
| Walk out | 211 | 65.71 | 417.45 |
| Lift | 269 | 58.03 | 69.83 |
| Shield | 165 | 72.08 | 87.74 |
| Climb | 508 | 71.31 | 93.94 |
| Puddle | 199 | 93.23 | 103.85 |
| Unfold | 619 | 101.06 | 118.17 |
| Flight | 1691 | 90.66 | 167.20 |
| Home | 390 | 55.32 | 416.60 |
| Goodnight | 949 | 52.26 | 404.40 |

## REVIEWED and NOT TESTED

No human play review or measured Lenovo result yet. The gap remains 9. The next physical FrontDoor run writes `Logs/<runId>/FrontDoor/hum-timing.json`. Neither the 60 fps movies nor a software renderer establish performance on the Lenovo.
