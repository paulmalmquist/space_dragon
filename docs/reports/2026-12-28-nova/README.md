# The Hum · slower reaches, missed grips

**VERIFIED** build and speed checks. **CONTACT CHECK FAILED.** Lyla moves her arm more gently, but several blocks reach the tower before her hand does. Check the green sixth block at 0:09.3 in the new recording. No animation, cue timing or speech was changed during review.

[SKYLIGHT 92ee2230](https://github.com/paulmalmquist/space_dragon/commit/92ee223002a9026cf8196e3e9520bb9f4b9e68e1) · Windows x64 · Unity 6000.6.7f1 · December 27 local evening, December 28 UTC

[Watch The Hum with game sound](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps/SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps.mp4) · 10,757 frames, 60 fps. The yard begins at 0:29.32. All 2,900 frames through Dad’s suit are present. Watch the lift at 1:13–1:16.

## Local checks

- 76/76 First Contact EditMode tests in `editmode-results-20261228-040023-957.xml`. The separate .NET 8 walk meter passed 28/28 including `HandsDontFlingOut` at its proposed 2.4 m/s limit. Neither suite checks that the fingertips follow a moving block all the way.
- The combined Story build and three fresh launches passed on GUID `4c4674e8626148dab173aaeb0e3e7614`. Only FrontDoor was selected in that Phase 0 invocation. The older full-project C# receipt refers to a different source tree. These results do not certify the whole project.
- Reproduce with `tools/unity/run.ps1` actions setup and test, `dotnet test tools/unity/walk-meter/WalkMeter.csproj`, and `tools/phase0/run-windows.ps1 -Scenes FrontDoor`. Use `tools/clip/lenovo.py the-hum` with the full build commit and an empty output folder, then repeat with `--compare-old hands` and a new folder.

## Tower

Three cubes are in place at the start. Each new cube moves during its corresponding count and lands before the next count. The voice cue starts before the placement. The camera cuts away from the middle of the stack. The figures below describe the simulated poses even when the camera faces another character.

| Spoken number | Cube on tower | Peak gap, cm | Gap at placement, cm | Time of peak in new clip |
| ---: | ---: | ---: | ---: | ---: |
| 10 | 4 | 18.7 | 10.2 | 0:05.18 |
| 9 | 5 | 14.9 | 3.6 | 0:07.08 |
| 8 | 6 | 26.8 | 17.9 | 0:09.30 |
| 7 | 7 | 22.5 | 12.7 | 0:11.28 |
| 6 | 8 | 16.6 | 9.7 | 0:13.22 |
| 5 | 9 | 32.5 | 23.5 | 0:15.43 |
| 4 | 10 | 25.6 | 11.8 | 0:17.33 |

These are **estimates from a separate, engine-free replay**, not distances inferred from the screen. An extra local probe played the walk meter’s `Chapter(0, true)` at 60 Hz. It skinned the right-hand and finger vertices using the rig’s four bone weights and rest transforms. Each moving frame used the smallest distance from those vertices to a 68 mm oriented cube around the current block, through the frame when the built count changed. Rounding at the corners and the distance between vertices limit precision. The 120-frame title is included in the times. The old setting also misses some pickups. Its largest estimate is 17.0 cm on cube 9.

## Walk and fence

The family join hands and some grips open briefly as they move across the yard. Sampling the nearest hand vertices every fourth frame after the first second of reaching gave peak separations of roughly 9.8 cm for Dad and Luke, 7.5 cm for Dad and Lyla, and 17.9 cm for Mom and Luna. They come back together. Review the wide outdoor shot just after the yard marker.

Dad’s hands appear to follow the rising fence throughout the lift. In the replay the nearest hand vertices stayed within 1.6 cm of the line through the authored grip points during the rise. The bright suit effect obscures fine contact near the top. Luke still gestures at the desk in the opening wide shot around 0:03–0:05. Review his `m.excited` recording separately.

The next animation pass should test the distance between the carrying hand and each moving cube, alongside the existing speed limit. Human feel and release approval remain open.

## Matched countdown

[Compare 16 seconds of the countdown](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps/hands-comparison.mp4) or watch [the original hand motion through Day 2](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T04-21-57-220Z-SKYLIGHT-Unity-Windows-92ee223002a9-the-hum-60fps/hands-original.mp4). The left side uses `-storyOldMotion hands`. The right side uses the default. Both runs use the same SKYLIGHT executable, start the comparison at frame 120, and keep the normal playback rate. The two full movies run at 60 fps. The comparison is 480 frames at 30 fps with game sound. Look at the sixth block around 0:07 in the comparison and the top block at 0:15. The slower reach misses the block in both views of the new motion.
