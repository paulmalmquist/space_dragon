# Asset workshop

It builds new 3D models and photographs the ones already in the game, on GitHub's own computers. No laptop has to be on. It's free, because this repository is public.

**[See the latest pictures](https://github.com/paulmalmquist/space_dragon/tree/asset-workshop)** · [Why it's set up this way](../../docs/decisions/2026-12-24-cloud-not-laptop.md) · [The night shift it works for](../../docs/plans/ASSET_NIGHT_SHIFT.md)

## What happens

Push a change to this folder, or open **Actions → Asset workshop → Run workflow** on GitHub. Then:

1. One machine photographs every model listed under `look` in [jobs.json](jobs.json), all in the same plain light, and counts triangles and textures.
2. Another builds every model listed under `make` from its script. It checks the triangles, the texture sizes and the license of every material.
3. The results replace the page on the `asset-workshop` branch. Everything a script made is also kept with the run for 14 days.

A model that breaks a limit is turned down, and the page says why.

## Add a model

1. Write a script in `tools/asset-workshop/recipes/`. It's called twice, as `script before|after REPO MATERIALS OUT`. Each time it saves `before.png` or `after.png`, and a `.json` of the same name with at least `triangles`. Anything else it saves in `OUT` is kept too, so put the model itself there.
2. Add it under `make` in [jobs.json](jobs.json). `materials` are [Poly Haven](https://polyhaven.com/) names. They're downloaded with a license record.
3. Try it first, with Python 3.13, from the top of the repository:

```sh
pip install -r tools/asset-workshop/requirements.txt pillow
python tools/asset-workshop/make.py artifacts/workshop/make sofa
python tools/asset-workshop/look.py artifacts/workshop/look drone
python tools/asset-workshop/sheet.py artifacts/workshop/look artifacts/workshop/make artifacts/workshop/page
```

The [sofa](../../docs/reports/2026-12-24-sofa-trial/sofa.py) is the example to copy from.

## What it can't do

- **Say whether something looks good.** That's the night shift's judge.
- **Open Unity.** Unity's free license isn't allowed on rented machines, except Unity's own. So nothing here is in the game yet, and furniture that Unity draws in code can't be photographed.
- **Run an AI 3D generator.** These machines have no graphics card.
- **Tell how fast the game runs on the family laptop.**

## Rules

- Nothing on [Paul's protected list](../../docs/decisions/2026-12-24-assets-without-review.md#what-it-doesnt-change) goes in `jobs.json`. A test checks the file names.
- No keys, passwords or private photos. Every run, picture and log here is public.
- Only the last step can write to the repository, and it writes only to the `asset-workshop` branch.
