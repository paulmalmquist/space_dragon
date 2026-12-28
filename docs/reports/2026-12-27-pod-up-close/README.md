# The Hum · up close at the pod

**VERIFIED** From “Everybody stay together” to the fence all 14 lines played with voices. All three live presses advanced the scene. Waiting worked too.

**IMPLEMENTED** In `f46a7c4d`, only camera eye and aim values changed in `UpClose()`. The first Editor pictures cropped Dad in the second look and Luke at the final pause. The wider views now include all five. The third camera moved 4 cm west and 4 cm north to keep the pod between the joined hands and Dad. The ring and curve sit against the near shell on the family side, in front of the fence. The seam sign stayed at `Landing + (-0.36, 0.52, -0.34)` m, displacement **0 cm**. The closing 0.8 s after Mom's line plus the 1.4 s group view still give Dad 2.2 s to settle. No change to the story, likeness, scene count, prompts, voices, saves or Day 2.

**REVIEWED** The first interactive Unity launch stopped at the software terms. I closed it without accepting. Unity 6000.6.7f1 then ran real scene 2 in Play Mode in a graphics-enabled batch Editor. The live `-storyPeek` samples read the scene camera offscreen because batch mode has no Game tab. This covers camera composition, not Game tab overlays. The editor search index reported an unrelated startup exception. No thrown gameplay errors stopped the three runs. The first virtual keyboard attempt timed out to automatic progression. Temporary input settings and a check against auto-finish made the rerun distinguish live presses from waiting. No settings were saved.

| Run | m04 | p03 | Span | Longest interval between line starts in the look |
| --- | ---: | ---: | ---: | ---: |
| Virtual keyboard, three Space presses | 9.98 | 47.39 | 37.41 s | 3.77 s |
| No input, including the spoken invitation | 20.18 | 72.19 | 52.01 s | 7.72 s |
| Automatic, 12 fps | 10.17 | 48.42 | 38.25 s | 3.83 s |

The last row uses `cues.txt` at `-storyAuto 1 -storyFilm 12 -storyFrom 20 -storyUntil 80`, 720 frames. Audio events were at 10.083 and 48.333 s. The longest silence between spoken takes during the look was 2.45 s (m13 to l16). Over the whole take the largest start-to-start gap was 9.25 s after the look, while Dad lifts the fence (7.16 s after the voice finishes). Zero jump entries, including outside cuts. Three 18 cm hand separation warnings during the earlier walk at 3.0, 7.5 and 8.0 s remain outside these camera edits.

Six views checked in both live runs. Local evidence is in `artifacts/lenovo-dec27/podC-{press,idle,film}`. 76/76 First Contact EditMode cases passed after replacing two EditMode SendMessage calls with direct invocation of the same focus and suspension callbacks. The engine-free walk meter passed 26/26 and the chapter suite passed 8/8. No human playtest or release approval is implied.

Tracking updates — HUM-13 meets the time target in Unity. Voice workshop `3dbfbf71`, run 52149945761, matched 13/14 verbatim. The recognizer heard “No, but” for p15 “No, bud”. The words are still proposed and untouched.

## The six views in Unity Play Mode

[Three presses](editor-press.jpg) · [No input](editor-idle.jpg)

**VERIFIED** The ring and curve are visible against the near side of the shell. Both runs show all five at the pause and reach the fence. The six views above are scene-camera samples. The second look has a dark cast across the faces. In the third, the joined hands sit near the left edge of the pod. The mark stays visible. Human readability is NOT REVIEWED.

The Lenovo repeated `dotnet test tools/unity/walk-meter --filter FullyQualifiedName~UpCloseTests -c Release` (5/5) and `dotnet test tools/unity/chapter-tests -c Release` (8/8) in an isolated source snapshot of `9c73c3aa`. The Editor's 12 fps diagnostic starts at scene time 20 s, after the first close look. The combined Windows player has yet to be built while the shared Editor is reserved. The full chapter film therefore remains pending. The earlier ECHO movie predates this change.

### STARDUST · first combined player

**VERIFIED** on Unity Windows at `29429360`, GUID `f0db68a54d97441dbca618294cab3e65`. The combined Story build succeeded. All three `-frontDoorRehearsal` launches passed on the same player, using the disposable rehearsal save. The local run is `20261228-010918-637-24440`. It includes the close look at the pod and predates the NOVA hand motion change.

**BELOW** the live timing target. The first 60.004 s of `-humTiming` had 11,044 frames, 8.30 ms p95, 10.61 ms p99 and 84.84 ms worst, with eight above 33 ms. The indoor sample had 16,648 frames, 8.11 ms p95, 97.48 ms worst and nine above 33 ms. The samples overlap. These intervals were measured without recording. The offline movie uses a separate clock.

## STARDUST · 60 fps Windows chapter

**New to watch** — [All three looks and all 14 voiced lines, from “Everybody stay together” to the fence](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-15-52-693Z-STARDUST-Unity-Windows-29429360f692-the-hum-60fps/STARDUST-Unity-Windows-29429360f692-the-hum-60fps.mp4). Start at 0:18 for the yard.

**VERIFIED** on the Lenovo with `python tools/clip/lenovo.py the-hum --revision 29429360f6929e2dc3f7e1c02925f60a810c4589 --out <fresh-folder> --width 960`. The stamped Windows player ran from the title to Day 2 in 20,236 fixed steps. The edit kept all 29 markers in order and 10,798 frames at 960 × 540, 60 fps, with matching stereo sound from Unity StoryVoice at 48 kHz. The yard and Dad’s suit are 2,900 frames apart in both the source and the cut (18.00–66.33 s in the film). The clip tool checked motion, audio, duration, build identity and hash. Timing in the Editor and frame pacing on hardware are separate measurements.

**REVIEWED** the recorded dialogue through the fence and sampled the six views. The bright ring and curve sit on the near shell. The third look places the glow beside the joined hands, with the pod beyond them. Some faces in the group shot remain dark. I heard “No, bud” in the film. The workshop still scores 13/14 because it transcribed “No, but”. No words were changed. The automatic camera and timing checks passed. Unity logged shared submesh index warnings during Story. No blocking error prevented the chapter from completing.

**NOT TESTED** with a human audience or the later NOVA gestures. No release approval.
