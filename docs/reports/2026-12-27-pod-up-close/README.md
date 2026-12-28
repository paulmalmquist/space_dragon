# The Hum · The pod before the fence

All 14 voice cues played between “Everybody stay together” and the fence. The family gets there with three presses or by waiting.

**IMPLEMENTED** The Lenovo candidate at `f46a7c4d` widened the second look and the side view, and moved the third camera 4 cm west and 4 cm north. The sign stayed at `Landing + (-0.36, 0.52, -0.34)` m. The camera sees the ring and curve on the family side ahead of the fence. The group settles for 2.2 s before Dad moves. The eleven scenes, script, save and Day 2 handoff remain unchanged.

**VERIFIED** in graphical batch Play Mode with Unity 6000.6.7f1. The [six camera views for each live run](https://github.com/paulmalmquist/space_dragon/blob/edca2323/docs/reports/2026-12-27-pod-up-close/README.md) show the seam, family, pod between Lyla and Dad, both adults in turn and the group. The second view leaves some faces in shadow. The offscreen camera excludes Game tab overlays.

| Scene 2 run | m04 | p03 | Elapsed | Longest interval between lines in the look |
| --- | ---: | ---: | ---: | ---: |
| Three virtual Space presses | 9.98 s | 47.39 s | 37.41 s | 3.77 s |
| Wait for all prompts | 20.18 s | 72.19 s | 52.01 s | 7.72 s |
| Autoplay at 12 fps | 10.17 s | 48.42 s | 38.25 s | 3.83 s |

Use `-executeMethod SpaceDragon.FirstContact.StoryPlayReview.Run -storyBeat 2` with `-storyReview press` or `-storyReview idle` and `-storyPeek <new-folder>`. Measure with `-storyReview film -storyAuto 1 -storyFilm 12 -storyFrom 20 -storyUntil 80 -storyOut <new-folder>`. The 720-frame diagnostic starts after the first look. Its cue log has zero jumps. The longest silence within the look was 2.45 s. The largest gap in the whole take occurred during the fence lift, 9.25 s between starts and 7.16 s of silence. Three earlier hand gaps of 18 cm remain outside this camera pass.

The voice workshop at `3dbfbf71` flagged p15. The recognizer heard “No, but” for “No, bud”. No lines changed. First Contact passed 76/76 EditMode cases. The integrated sources at `9c73c3aa` passed all five `UpCloseTests` and eight chapter tests on .NET 8.

**NOT TESTED** in this pass was a complete stamped Windows chapter recording. The shared project was occupied after the Play Mode checks. Human clarity and suitability are **NOT REVIEWED**. No release approval.
