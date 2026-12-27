# The Hum · live Windows frame times

The first Phase 0 story launch now records a wall-clock interval for each frame after the chapter starts. This lets us find long frames in a specific part of the night even when the game slows time to help a player. Previously the rehearsal reported only three pass or fail results.

## IMPLEMENTED

The [FrontDoor runner](../../../tools/phase0/windows.md) uses one disposable save. After all three launches pass, the report records all eleven beats, the indoor group (Countdown, Home and Goodnight), the first uninterrupted minute and the worst frame with its beat. It keeps scene cuts. The recorder takes a timestamp in LateUpdate and defers disk writes until the scene is disabled. Loading before the first beat and the return to the title are outside the sample.

The hardware targets are indoor p95 below 16.7 ms, p99 below 25 ms and no frame over 33 ms in the first minute of play at 1366 × 768. The report shows any reduction in render scale. Software and smaller windows are reference runs. Live intervals measure Unity frame cadence. They cannot prove when the monitor presented each picture.

## VERIFIED outside Unity

- Six new Node cases test the arithmetic, exact cutoffs, a hitch crossing the minute boundary, wrong build, missing beats, frame gaps, software renderer, downscaling, private raw files and three-process ordering. The input intervals are fixtures.
- The Windows reference compile and the WebGL assembly check pass. The meter compiles only for the Windows player.
- The [cloud rehearsal](../../../tools/unity/cloud/README.md#recheck-a-completed-windows-export) can exercise an existing player without a new build. The runner requires one matching build stamp and three matching launch logs.

## REVIEWED and NOT TESTED

No human play review or measured Lenovo result yet. The gap remains 9. The next physical FrontDoor run writes `Logs/<runId>/FrontDoor/hum-timing.json`. Neither the 60 fps movies nor a software renderer establish performance on the Lenovo.
