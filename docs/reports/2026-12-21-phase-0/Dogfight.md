# Dogfight · SD-095

[Phase 0 receipt · December 21, 2026](README.md) · `Dogfight/Generated/Dogfight.unity` · expected build `combat-feel-v001`

**VERIFIED outside Unity** · 281/281 state tests passed with the math shim. No scene adapter, shader, visual comparison or player input was exercised.

**Unity NOT TESTED** · 0 tests executed. 0 frame samples, p50/p95/p99 unavailable. No player, capture or human review. Both technical exit criteria remain open.

## Next run

1. Follow the [first-run procedure](../2026-11-20-dogfight-presentation-continuation.md) with Oscar and BC7. Run `npm run unity:dogfight:setup`, `npm run unity:dogfight:test` and `npm run unity:dogfight:build` in order. Save XML, tuning and build receipts. This target is a Unity Web build. Record its backend separately from native Windows players.
2. Serve with `npm run unity:dogfight`. Run `node tools/unity/verify-combat-upgrades.mjs` and the 11-case `npm run unity:dogfight:verify` with `SPACE_DRAGON_DOGFIGHT_BASELINE=1` for the latter. Repeat on WebGL2 with `SPACE_DRAGON_DOGFIGHT_WEBGL2=1`. Clear baseline mode between suites. Confirm the actual backend. Sample sustained combat against the 33 ms p95 target.
3. Compare matched encounters to `combat-upgrades-v002`. The baseline fixture calls `upgrades:off`, which also disables nine earlier combat features. Start with those upgrades on, send `feel:off` through the QA fixture and verify `feelFlags` for impact camera, kill sequence, hit confirmation and HUD clarity are all false while `combatFlags` remain unchanged. Compare the same input sequence and framing, then restore the effects.

**Owner gate** · Ask what signaled a hit and where the target became hard to follow. Existing lab checks include loss and restart. That inherited behavior is outside the no-loss campaign contract. No new loss path was added.
