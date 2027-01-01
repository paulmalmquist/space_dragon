# SD-088 — Rebuild the filmed Town Drive neighborhood slice

November 1, 2026. **CONFIRMED direction / in progress.** The five owner statements are preserved verbatim in the [inbox](../../ideas/INBOX.md). This replaces route-wide cosmetic polishing as the current Town Drive scope. It builds on v004 at merged commit `5b86dda77d8c63cd05054f9c77a0ee7c319fd87b`.

## Fixed scope and permissions

Rebuild route S0–175, from Starpass Court through Green Island Boulevard to its Winston junction near S159, including both sides visible from the road. The filmed target is IMG_5754.MOV around00:10–00:45. Preserve route centerline, driving, checkpoints, traffic/pedestrian logic, saves and mapped road/lake positions. Outside-slice art is unchanged apart from an allowed global lighting/weather change.

Plants, fences, lawns, beds, sidewalks/aprons, signs, mailboxes, parked cars and props in the slice may move or be replaced. Houses stay on their lots; footage-informed shape/position adjustments must carry their collision. Tests pinning original plant positions must intentionally exempt only the documented slice changes and continue protecting everything outside it. Preserve old art for rollback.

[SD-052](2026-10-30-town-drive-detail-override.md) permits real house-derived textures and geometry. Prepare small local facade/hedge/pavement/tree-line derivatives; do not commit raw movies or full frames. Remove people/license plates and, where practical, rain/glare/cars/blur. Unusable houses reuse the nearest usable facade with explicit color/mirroring and provenance labels. Purchases and cloud uploads require asking; neither is currently needed.

## Staged acceptance

1. Inspect the footage afresh; select four reference frames with calibrated road position, viewing direction, height, horizon and field of view. Freeze the original v004 player plus a world-identical v004 rebuild adding only a separate Development review camera. Never change default player cameras. Every stage gets video / v004 / new columns from those same review poses.
2. Swappable filmed wet-weather profile: reference-sampled light/color, licensed sky, softer shadows/haze/grade, owned-renderer AO added after renderer copying, and bounded wet-road roughness/patches/gutters/puddles/tracks. Fresh frames show bright broken cloud/blue openings, so match diffuse bright wet conditions rather than infer a uniformly gloomy gray sky from the word “overcast.”
3. Hand-place road-edge planting, houses/backdrop layers and large canopy from the footage in per-span data; remove absent rail fencing and excess open lawn. Use footage-derived distant tree-line cards. **Stop and compare after this stage. If the new column is not obviously closer, explain why before proceeding to ground/facades.**
4. Rounded curbs/gutters, merged gray/pink driveway aprons, joints/borders/lawn variation and pavement stains; proportionate street signs.
5. Footage-derived real facades with matching massing, roof and garage placement; label every real/reused front.
6. Only if still needed, improve palm crown brightness/silhouette after steps2–5.

Measure each feature separately on the reported AMD integrated GPU,1280×720, chase/cabin, WebGPU/WebGL2. Target p95<33ms; remove/reduce or bake an expensive effect and record the loss. Timing checks do not establish visual match. Guarded Setup, TestScene, BuildWeb, ordinary player verification and full lap are separately reported. An independent reviewer who did not build the slice compares final images; owner approval and kids’ recognition are **NOT TESTED**.

## Coordination and delivery

Use the existing `C:/Projects/space_dragon/unity/SpaceDragon` with one guarded Editor owner. New branch `feat/town-drive-video-slice-v005`; review sources in the existing art worktree. Preserve the other channel's dirty files and shared interactive Blender. Main's next-ID pointer was87, but the live ledger and Luke work reserve87; open PRs28/15/13 introduce no later ID. This task takes88, next89.

Open a PR and **do not merge it**. This owner instruction overrides standing automatic merge authority for this increment. The [receipt](../reports/2026-11-01-town-drive-video-slice.md) owns actual results and failures; this decision does not claim implementation or visual acceptance.
