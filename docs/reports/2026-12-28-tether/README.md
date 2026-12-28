# TETHER on the Lenovo

[ad375231](https://github.com/paulmalmquist/space_dragon/commit/ad37523156f788439e2b1dcb42ff976e4906629a) · Windows x64 · Unity 6000.6.7f1 · December 27 local evening, December 28 UTC

## Luke’s Playground

[Watch the minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/playground.mp4) · [Compare the arms](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/side-by-side.mp4) · The old loops are on the left, the new arms on the right. Both takes use the same build, the same virtual pad route and the same 30 fps clock. Audio comes from the new take.

**VERIFIED** 101/101 Traversal EditMode tests including all nine arm tests in `playground-editmode-20261228-044037-200-19636.xml`. The nine .NET arm checks also passed. The sprint swing measured 74.3° at 60 Hz outside Unity. Setup and the Windows build passed. Both films reached the dock after the two swings. Both recorded zero grip gap. The clip tool verified 1,800 frames per movie and the soundtracks.

**REVIEWED** Watch 0:04–0:06. The hands swing forward with bent elbows, closer to the body. The arm opposite the forward leg now comes forward clearly. There is a small follow-through into the stop beside the trampoline. No obvious body penetration or wrist flip in the sampled frames. The rope and crouch still play, though the landing is dark and partly obscured by a tree. This is a visual check and a fixed-step film. Human play and separate live sprint timing remain open.

Reproduce with `tools/unity/run-playground.ps1` actions setup, test and windows, then `-phase0Probe -phase0Luke -playgroundMotion on -phase0Film` in a visible 1280 × 720 player. Repeat with `-oldArms`. Use separate empty folders for `SD_PHASE0_OUTPUT`. Player GUID `b4fee0f556594206a352c66595b78eed`.

## Boarding

[Watch the chapter-one suit](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-boarding-ad37523/boarding.mp4) · [Compare the capsule on the left with Luke on the right](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-boarding-ad37523/side-by-side.mp4) · 60 fps with game sound. Watch the crouch at 0:14–0:16 and the first return at 0:21–0:23. The second launch at 0:24 ends with a recall.

![Matched close views of the old capsule above and the chapter-one suit below](boarding-poses.png)

These enlarged centre crops come from frames 503, 822, 923, 1086 and 1318 of each take. The lower row shows separate blue arm and leg plates, a bent posture on the hull and the placeholder helmet. The flight view is too small and dark to judge fine panel relief or clearly pick out the orange light. The aiming reticle covers the middle of the suit. There is no evidence here to confirm a stripped shader variant. The artwork and camera are unchanged by the review.

**VERIFIED** 466/466 Unity EditMode tests in `dogfight-editmode-20261228-044640-731-15024.xml` and 3/3 suit file tests in Python. The Windows build passed. All five suits, four skeletons and six textures in StreamingAssets/Story matched the original StoryData file hashes. No fallback message in the four logs. The capsule is deliberately selected only for the left film. Both films used the same GUID, `e15618321cd04dfe8f4711fda3b472ff`. All 13 phase markers aligned, with the first and second returns aboard on frames 1,359 and 2,046. Both trips finished unaided.

| Live minute | fps | p95 ms | Worst ms | Above 33 ms | Off screen / outside |
| --- | ---: | ---: | ---: | ---: | ---: |
| [PERIGEE capped](../2026-12-28-perigee/README.md) | 59.99 | 16.963 | 19.616 | 0 | 0 / 1,852 |
| TETHER capped | 59.99 | 17.034 | 17.977 | 0 | 0 / 1,854 |
| PERIGEE uncapped | 236.74 | 5.259 | 12.353 | 0 | 0 / 7,598 |
| TETHER uncapped | 243.67 | 5.079 | 11.595 | 0 | 0 / 7,774 |

TETHER’s fixed-step film had zero off-screen suit centres in 1,857 outside samples. The uncapped to capped peak camera acceleration ratio was 1.063, within the 1.25 bound. Keeping the suit centred does not guarantee every incoming fighter stays visible.

Reproduce with `tools/unity/run-dogfight.ps1` setup, test and windows. Run the Windows player at 1280 × 720, Direct3D 11 Ultra with `-phase0Probe -phase0Route boarding`. Use a fresh `SD_PHASE0_OUTPUT` folder each time. Repeat with `-boardingUncapped`, then `-phase0Film`, then `-phase0Film -boardingCapsule`. Run `node tools/phase0/boarding.mjs` on the first three folders. The comparison uses the new mix and original-speed frames.

[Audio and asset credits](../2026-12-28-perigee/README.md) · [Gallery](../clips/README.md). These are local rehearsals, with no human release approval.
