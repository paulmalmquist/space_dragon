# December 28 · Lenovo results

Local Windows builds only. The [timing report](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-lenovo-pacing/README.md) gives the per-run statistics, graphics comparisons and reproduction steps. The [family review](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/2026-12-28-tripo-family/README.md) includes the separate import checks and matched views.

| Player | Movie | Outcome |
| --- | --- | --- |
| DAYSTAR review `c030fc92` | [Five Story and five Tripo figures](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-family-figures-c030fc9/review.mp4) | All five Humanoid avatars were valid. Enforce T-Pose corrected Maria. The Story recordings drive idle and walk in place. The figures remain disabled. |
| RIPPLE `7ada7ec9` | [Garden center](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T18-59-57-696Z-RIPPLE-Unity-Windows-7ada7ec950d4-town-drive-60fps/RIPPLE-Unity-Windows-7ada7ec950d4-town-drive-60fps.mp4) | Worst arrival interval fell from 85.52 to 13.28 ms. No interval over 33 ms on the complete drive. |
| RIPPLE `7ada7ec9` | [Afternoon](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T19-10-58-637Z-RIPPLE-Unity-Windows-7ada7ec950d4-town-afternoon-60fps/RIPPLE-Unity-Windows-7ada7ec950d4-town-afternoon-60fps.mp4) | Both errands and pickups reached home. The driving minute had p95 7.32 ms and no interval over 33 ms. |
| LAGOON `3df10fe7` | [The Hum to Day 2](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T19-47-23-028Z-LAGOON-Unity-Windows-3df10fe707d5-the-hum-60fps/LAGOON-Unity-Windows-3df10fe707d5-the-hum-60fps.mp4) | Two three-launch checks passed. Frames over 33 ms across the chapter went from 15 on DAYSTAR to five on the first LAGOON run and zero on repeat. First-run consistency remains open. |

The review-only generator lives on [quality/tripo-family](https://github.com/paulmalmquist/space_dragon/tree/c030fc9259cdb104f6df38b5a15f6b450e2882ec/unity/SpaceDragon/Assets/SpaceDragon/Characters/TripoV1). The five figures came from written descriptions. They have no speech or blink shapes. No photo or review scene entered either game player.

The LAGOON Story executable loaded Town Drive with the default ground, facades and lighting. All seven standard camera captures matched the RIPPLE standalone views to within 0.001 mean absolute channel levels over rows 0–709, excluding build labels. The captures use the standard street cameras. The garden and afternoon timing runs used RIPPLE.

The two Town films and the Story chapter include game audio. The family review has no sound. The Story film uses 832 × 468 to fit local disk space. All live timing comparisons used 1366 × 768. Playback at 60 fps does not establish live performance.

**Limits** · The first LAGOON run still missed the frame-time goal. Shared-submesh warnings appeared during the existing suit reveal. Keyboard and gamepad play by a person, approval of likenesses and release approval remain separate.
