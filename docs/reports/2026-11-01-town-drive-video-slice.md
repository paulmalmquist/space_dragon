# Town Drive filmed neighborhood slice — SD-088

November 1, 2026. **IN PROGRESS.** [Scope and staged stop gate](../decisions/2026-11-01-town-drive-video-slice.md). Branch `feat/town-drive-video-slice-v005`, baseline main `5b86dda77d8c63cd05054f9c77a0ee7c319fd87b`.

Original v004 Web player is frozen locally under `artifacts/unity-town-drive-slice-v005/baseline-original/player`, data SHA256 `1c1d0dbb9b0a958749956d7c3b504e5bbf1ac341a9b9340b333fe5d1c1d7c215`. A separate baseline build adds a review-only camera while preserving v004 world art. No new appearance/build/performance result is inferred from the preserved artifact.

Fresh00:10–00:45 footage inspection uses half-second samples and full-resolution target views. Raw footage/full-frame extracts remain ignored local evidence. Recorded interpretation correction: pavement is wet, while sky is bright broken cloud with blue openings, rather than uniform dark overcast. Target poses, crop calibration, provenance, each stage gallery, feature costs and actual checks will be recorded here.

Owner approval: **NOT TESTED**. Kids’ recognition: **NOT TESTED**. Final independent visual comparison: **NOT TESTED**. PR must remain unmerged pending the owner's look.

## Reference and frozen comparison

The independent reviewer inspected70 half-second samples from10–45s and full-resolution target crops. Corrections to v004's interpretation: double yellow appears after the Starpass right turn at26.5/28s; the35s splitter is viewed from roughlyS82, notS145; the31.5s frontage genuinely has a broad right lawn. The bright broken-cloud sky and wet asphalt require different treatment from a uniformly gray sky.

| Target | Film time | Estimated routeS | Evidence / limitations |
|---|---:|---:|---|
| Court fronts |10.5s|0|Two-story gray/dark-roof front beside cream/red-roof house. Camera location LOW confidence; roof/garage massing clearly differs from v004.|
| Court left planting |12.5s|8|Close round-leaf hedge and pale trunk hide the background. Wet glass limits texture detail.|
| Green Island frontage |31.5s|45|Right lawn, low cream fronts and canopy. Strong defocus: composition only, not usable sharp facade source.|
| Planted splitter |35s|82|Rosette at tip, feather palms, stop sign and wet patches. RouteS estimated from filmed navigation countdown.|

Tracked `Art/v005/review-targets.json` records the frozen poses/crops. All use1.45m estimated camera height. FOV is derived from an uncalibrated phone-lens assumption; this is a consistent comparison, not surveyed recovery. After one independent framing revision, the reviewer froze the setup and specifically rejected further camera tuning to hide geometry differences.

Review-camera v004 player: `baseline-review/player`, dataSHA256 `a1450fae17f68fa86cb963f6d2013fc807bd4c02f4c16ab832c8fc81b3a1996f`. Capture: `baseline-final/runs/2026-11-01T23-38-56-820Z`. Gallery: `artifacts/unity/town-drive-slice-v005-step1-final-registration-review.html`. Four no-cabin/no-HUD captures and exact restore of paused simulation/default-camera state passed; no player errors. The Unity Development watermark remains engine instrumentation.

## Performance baseline

Installed hardware browser,1280×720, normal chase and cabin atS110,240 warmup frames and240 sampled frames. These are a denser view than the earlier v004 home samples; the earlier22–25ms mean/25–29ms p95 cannot be assumed along the whole slice.

| v004 backend | Chase mean /p95 | Cabin mean /p95 | Validity |
|---|---:|---:|---|
|WebGPU|40.31 /57ms|46.88 /77ms|No competing build/browser job observed by isolation monitor; already OVER BUDGET.|
|WebGL2|41.72 /55ms|38.92 /63ms|INVALID isolated timing: another channel's Unity job overlapped. Repeat required.|

The new effects must be measured separately and the existing slice cost reduced. No passing performance claim yet.

## Stage evidence in progress

- Stage2 guarded Setup: PASS, `Setup-20261101-234456-301.log`. Offline C# check also passed, but it does not establish Unity shader/player correctness.
- Stage2 TestScene /BuildWeb /player comparison /feature ablation: pending.
- Stage3 planting is explicit per-span data. Existing roots remain recoverable and only approved source positions may be inactive/EditorOnly. A45m lateral lot/backdrop envelope includes the visible deep canopy; theS175 end-tangent cap prevents the nearest-point query from consuming later-route plants.
- Far canopy cards: two1024×512 RGBA derivatives,1.44MB total, from inspected14.5s footage; local processing only, with crop/hash provenance. Baked wet-window light, softness and reused source shapes remain. These are distant backing, never close hero trees.
- Splitter width constraint: unchanged opposing traffic lanes lie at±1.75m. A decorative bed is limited to1.04m outer width to keep them clear. The filmed island is visibly wider. That mismatch is explicit; no traffic/collision paths are moved to conceal it.

Step3 independent visual gate: **NOT TESTED**. Ground/facade work has not started; no real-facade integration claim.
