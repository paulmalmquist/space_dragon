# Space Dragon · Maintaining the test environments

[Checklist](../../TEST_ENVIRONMENTS.md) · [Build handoff](../../KEEP_BUILDING.md) · [Windows evidence](../phase0/README.md) · [Scope and first results](../../docs/reports/2026-12-25-environments/README.md)

## Pick the next change

1. Fetch and read the current milestone, project rules, handoff, open defects and latest receipts. Keep one Unity Editor or player active. Respect the active branch and owner gates.
2. Put a broken route, unsafe save or blocked control first. Otherwise use the earliest unproved route the current machine can exercise. Start with First Contact and its two reloads. If Unity is unavailable, work on a reproducible engine-free issue or the next authorized offline check. Do not repeatedly claim an unchanged green suite as progress.
3. Reproduce the issue. Keep the before case. Change one cause. Run its test and every affected route, including shared inputs and both sides of a transition. For visual or sound changes use the same view or action at matched levels. Keep unresolved or regressed items open. Preserve the rollback revision.
4. Write a short receipt, record only evidence that exists, and leave one next action. Stop on a real dependency for the affected item. The checklist is a set of test targets. It neither approves story drafts nor authorizes scene expansion or release.

## Generate the index

Use Node 24 at the root of a clean checkout of this branch. The default inventory reads the committed Git tree. Local edits and untracked files are outside it. Use the same revision of the runner, registers and inventory when recording evidence.

~~~sh
node tools/environments/board.mjs --check --html
node --test tests/phase0-*.test.mjs
~~~

Open `artifacts/environments/Space-Dragon-Tests.html` locally. Select a scene and its **See files** button, or search **Files** by name, type or path. A scene button on a file returns to its retest route. The checkboxes save local working notes where storage is available. They never change Git or count as test evidence. The source links open GitHub. No game or server launches.

| Option | Use |
| --- | --- |
| `--since <full-commit-id>` | Compare those committed inputs with HEAD, including deletes, renames and metadata. Report the affected scenes. A changed common runner, global setting or folder sidecar triggers all eight. |
| `--tree <local-json>` | Use an untruncated GitHub recursive tree from a pinned revision in a sparse workspace. The input must match the source being checked. No downloads occur. |
| `--list` | Show every check ID, state and input fingerprint. |
| `--write` | Regenerate the Markdown checklist after reviewing changes to the source registers, routes, evidence or campaign tests. |
| `--check` | Reject an out-of-date Markdown checklist, unknown scene or missing route source, missing Unity sidecar, missing required slot or invalid evidence link. |

## Scope and maintenance

- [routes.mjs](routes.mjs) assigns each tracked file under the Unity Assets folder, `public/assets`, `assets/game` and `assets/source` to one retest group. A group may point to several scenes. Source and browser files are comparisons. Generators, tests, licenses and code are included alongside renderable assets. The mapping is by file path and purpose. It does not inspect the serialized Unity dependency graph, LFS payload or live bindings.
- Unity metadata stays alongside the files. The index includes the sidecar hashes in change detection. Private references, recordings, saved games, generated local builds, web services and gallery outputs stay outside this inventory. Never publish the generated file index or raw player evidence to a website.
- The [asset register](../../ASSET_CHECKLIST.md) and [review menu](../../REVIEW_ENVIRONMENTS.md) remain source lists. The working checklist corrects older prototype directions for the campaign opener, suit roles and missing native introductions. N07 needs a separate future arrival rehearsal.
- [campaign.json](campaign.json) provides acceptance scenarios and links back to the story and build plans. Update these when a decision changes. Mixed means the row combines confirmed direction with draft details. The Spires climb has five test segments. The Forge sequence still needs a decision. Viera’s landfall and outfitting share one slot. The secret act and its endings are draft tests.
- [evidence.json](evidence.json) is keyed by the exact ID from `--list`. Only after a check passes, record its current `fingerprint`, the full tested `revision` and a tracked, public-safe `receipt` path under `docs/reports/`. The receipt must name the build, scope, inputs and observed result. A file link or fingerprint alone cannot establish a pass. Leave the entry absent while untested. A changed route signature or test body makes its linked check due for retest. The snapshot and revision in the receipt should identify the tested game even when the helper lives on another branch.
- Keep play observations private and separate from automated behavior. A complete playthrough, persistent rewards, all applicable quality checks and the owner’s required play gates determine completion. Optional drafts never become required just because a row exists.
