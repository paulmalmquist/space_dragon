# LaunchLab

[Phase 0 receipt · December 21, 2026](README.md) · `LaunchLab/Generated/LaunchLab.unity`

**VERIFIED outside Unity** · 8/8 existing LaunchSessionTests passed using the new standalone project. They cover readiness, skipping, video fallback, pause, stale callbacks, delayed completion and handoff. The two presentation tests require Unity.

**Unity NOT TESTED** · 0 tests executed, 0 frame samples, p50/p95/p99 unavailable. No player, capture or human review.

## Next run

Use `tools/unity/run-launch.ps1 -Action setup`, then `test`, then `windows`. Separate the LaunchLab and repeated First Contact results in the XML. Start `Builds/LaunchWindows/SpaceDragonLaunch.exe`. Compare live Timeline and the Blender insert, normal playback, early skip, pause, late callbacks and replay. Sample launch, video and handoff separately. Continue into [OrbitLab](OrbitLab.md) in this player.
