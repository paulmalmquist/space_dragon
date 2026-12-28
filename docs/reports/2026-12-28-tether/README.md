# TETHER on the Lenovo

[ad375231](https://github.com/paulmalmquist/space_dragon/commit/ad37523156f788439e2b1dcb42ff976e4906629a) · Windows x64 · Unity 6000.6.7f1 · December 27 local evening, December 28 UTC

## Luke’s Playground

[Watch the minute](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/playground.mp4) · [Compare the arms](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523/side-by-side.mp4) · The old loops are on the left, the new arms on the right. Both takes use the same build, the same virtual pad route and the same 30 fps clock. Audio comes from the new take.

**VERIFIED** 101/101 Traversal EditMode tests including all nine arm tests in `playground-editmode-20261228-044037-200-19636.xml`. The nine .NET arm checks also passed. The sprint swing measured 74.3° at 60 Hz outside Unity. Setup and the Windows build passed. Both films reached the dock after the two swings. Both recorded zero grip gap. The clip tool verified 1,800 frames per movie and the soundtracks.

**REVIEWED** Watch 0:04–0:06. The hands swing forward with bent elbows, closer to the body. The arm opposite the forward leg now comes forward clearly. There is a small follow-through into the stop beside the trampoline. No obvious body penetration or wrist flip in the sampled frames. The rope and crouch still play, though the landing is dark and partly obscured by a tree. This is a visual check and a fixed-step film. Human play and separate live sprint timing remain open.

Reproduce with `tools/unity/run-playground.ps1` actions setup, test and windows, then `-phase0Probe -phase0Luke -playgroundMotion on -phase0Film` in a visible 1280 × 720 player. Repeat with `-oldArms`. Use separate empty folders for `SD_PHASE0_OUTPUT`. Player GUID `b4fee0f556594206a352c66595b78eed`.
