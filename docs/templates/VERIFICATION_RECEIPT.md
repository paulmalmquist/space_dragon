# Verification receipt template

Copy to a task-appropriate report path; replace placeholders, not historical receipts. Keep private data out of evidence. A report can be complete while individual checks are NOT TESTED.

## Scope

- Task / milestone / authorization:
- Base and tested commit (or artifact SHA-256 and dirty-tree description):
- Changed paths:
- Environment / tool versions / actual device:

## Checks

| Check or exact command | Result: PASS / FAIL / BLOCKED / NOT TESTED | Evidence and limitation |
| --- | --- | --- |
| Replace with a real check | NOT TESTED | No execution evidence yet |

## Graphics and performance, when affected

Use [SD-167](../engineering/GRAPHICS_AND_PERFORMANCE.md). Mark unavailable measurements explicitly.

- Visible problem, one change, old/new artifact IDs, switch and rollback
- Matched views and motion clip, route and time window, GPU/API, player or browser, output and render scale, quality, cap and warmup
- LOD and silhouette, shader and mask channels, lighting and probe mode, readability and visual verdict

| Run and interval source | Frames / seconds | Median / p95 / p99 ms | Slowest 1% mean / worst ms | Count >33 ms | Load and transition spikes |
| --- | --- | --- | --- | --- | --- |
| Baseline | | | | | |
| Candidate | | | | | |

- Draws, triangles, texture and lightmap allocation, build bytes, CPU/GPU time where measured
- Route result, absolute goal, regressions, blind review and decision to enable or hold

## Review and release

- Implemented outcome:
- Browser/Blender/device and agent-behavior coverage not performed:
- Human review: NOT REVIEWED unless named evidence exists.
- Publication/deployment approval: NOT GRANTED unless linked to the actual authorization.
- Remaining failures / recovery or rollback:
- Remote verification: branch, commit, changed-file inventory and CI result if a push occurred.

Do not replace observed failures with intended behavior. Keep the user-facing summary to outcome, verification, commit and blockers; details belong here.
