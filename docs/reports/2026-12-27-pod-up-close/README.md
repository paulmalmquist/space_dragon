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

## STARDUST · 60 fps Windows chapter

**New to watch** — [All three looks and all 14 voiced lines, from “Everybody stay together” to the fence](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-15-52-693Z-STARDUST-Unity-Windows-29429360f692-the-hum-60fps/STARDUST-Unity-Windows-29429360f692-the-hum-60fps.mp4). Start at 0:18 for the yard.

**VERIFIED** on the Lenovo with `python tools/clip/lenovo.py the-hum --revision 29429360f6929e2dc3f7e1c02925f60a810c4589 --out <fresh-folder> --width 960`. The stamped Windows player ran from the title to Day 2 in 20,236 fixed steps. The edit kept all 29 markers in order and 10,798 frames at 960 × 540, 60 fps, with matching stereo sound from Unity StoryVoice at 48 kHz. The yard and Dad’s suit are 2,900 frames apart in both the source and the cut (18.00–66.33 s in the film). The clip tool checked motion, audio, duration, build identity and hash. Timing in the Editor and frame pacing on hardware are separate measurements.

**REVIEWED** the recorded dialogue through the fence and sampled the six views. The bright ring and curve sit on the near shell. The third look places the glow beside the joined hands, with the pod beyond them. Some faces in the group shot remain dark. I heard “No, bud” in the film. The workshop still scores 13/14 because it transcribed “No, but”. No words were changed. The automatic camera and timing checks passed. Unity logged shared submesh index warnings during Story. No blocking error prevented the chapter from completing.

**NOT TESTED** with a human audience or the later NOVA gestures. No release approval.

The [Lenovo receipt](https://github.com/paulmalmquist/space_dragon/blob/7c7d7db5/docs/reports/2026-12-27-pod-up-close/README.md) also covers three successful Story boots and the remaining timing miss. Indoor p95 was 8.11 ms at 1366 × 768. Eight frames in the first minute exceeded 33 ms, worst 84.84 ms during Countdown.
