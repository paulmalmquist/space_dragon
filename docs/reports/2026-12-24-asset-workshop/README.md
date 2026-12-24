# Five models rebuilt with no laptop on

December 24, 2026 · SD-152 · [The decision](../../decisions/2026-12-24-cloud-not-laptop.md) · [The workshop](../../../tools/asset-workshop/README.md)

**It works.** GitHub's computers rebuilt the [night shift's](../../plans/ASSET_NIGHT_SHIFT.md) five new models from nothing, and photographed twelve models that are already in the game. The [page of pictures](https://github.com/paulmalmquist/space_dragon/tree/asset-workshop) updates itself after every run.

| Check | Result | What happened |
| --- | --- | --- |
| Rebuild all five from nothing | PASS | [This run](https://github.com/paulmalmquist/space_dragon/actions/runs/51679487921) took about three minutes, one machine each. The TV, desk, shelves and SUV match Astra's files exactly. The sofa's shape matches exactly, and its texture is packed differently. |
| Get the same answer twice | PASS | Two GitHub runs and a third computer made identical sofas. Only Astra's differs, possibly because of its Blender build. |
| Astra's own checks on a clean machine | PASS | `tools/night_shift/shift.py job all`: 5 of 5. |
| Photograph twelve of today's models | PASS | About four minutes. |
| Update the page | PASS | It writes only to the `asset-workshop` branch. |
| Cope when Blender's site refuses | FAIL, then fixed | [One machine of six](https://github.com/paulmalmquist/space_dragon/actions/runs/51679246334) was turned away. There's a mirror now, and the file's fingerprint is checked wherever it comes from. |
| The game's existing checks, with saved downloads | PASS | [Foundation and game](https://github.com/paulmalmquist/space_dragon/actions/runs/51677389629), [controller](https://github.com/paulmalmquist/space_dragon/actions/runs/51679868387). |

## What it cost

Nothing. It also turned up a cost nobody had noticed. A full set of the game's models is 282 MB, and every push downloaded it six times. That's about 112 GB so far in December, and GitHub's [free allowance](https://docs.github.com/en/billing/concepts/product-billing/git-lfs) is 10 GB a month. Beyond that it either bills the account or stops the downloads, depending on the account's settings. The checks now keep a copy between runs. Each branch gets that fix when it merges `main`.

## What the photographs show

- The three traffic cars and the enemy drone are flat colors with no textures. The SUV already has a new version waiting.
- The family minivan has 137,276 triangles, and the shade tree has 44,809. The plan's starting limit is 25,000.

## What it doesn't prove

- Nothing here is in the game. Unity hasn't opened any of it.
- The "today" pictures of the furniture and the SUV are copies rebuilt in Blender from the game's code, not screenshots.
- The judges were two AI sessions. No person has reviewed the models.
- Nothing was measured on the Lenovo.
- Unity in the cloud is NOT TESTED. No account was opened.

**Status:** IMPLEMENTED, and VERIFIED on GitHub's computers. Not REVIEWED. To turn it off, delete `.github/workflows/asset-workshop.yml`.
