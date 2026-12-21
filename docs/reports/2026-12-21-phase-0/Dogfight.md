# Dogfight · SD-095

[Phase 0 receipt · December 21, 2026](README.md) · `Dogfight/Generated/Dogfight.unity` · expected build `combat-feel-v001`

**VERIFIED outside Unity** · [TRX rerun on `b757ec2`](managed.json) matched `80ccdcc`. 281/281 state tests passed with the math shim. No scene adapter, shader, visual comparison or player input was exercised.

**Unity NOT TESTED** · 0 tests executed. No player run or video. 0 frame samples, FPS and p50/p95/p99 unavailable. No human review.

## Next run

[Windows commands](../../../tools/phase0/README.md) · Planned video `06-Dogfight.mp4`

1. Build Oscar with BC7 and keep the [SD-095 checks](../2026-11-20-dogfight-presentation-continuation.md) separate from the Windows recording. Check lasers, breath, dodging, repair and spelling. Measure sustained combat against the p95 target below 33 ms.
2. On WebGPU and WebGL2, run the combat suite and the 11-case baseline. The baseline disables all nine earlier upgrades as well as the four effects.
3. Use the [SD-095 comparison](../../../tools/phase0/feel.mjs) with an original `combat-upgrades-v002` report for the same backend. Check all nine combat upgrades stay on with the four effects off. Compare the 20 selected cases and four event checkpoints. Review the framing separately. Both technical exit criteria remain open.

**Owner gate** · Ask what signaled a hit and where the target became hard to follow. Loss and restart are inherited lab checks. No campaign loss condition was added.
