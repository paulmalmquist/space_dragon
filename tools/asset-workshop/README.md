# Asset workshop

It rebuilds the [asset night shift](../../docs/plans/ASSET_NIGHT_SHIFT.md)'s new 3D models and photographs the ones already in the game, on GitHub's own computers. No laptop has to be on. It's free, because this repository is public.

**[See the latest pictures](https://github.com/paulmalmquist/space_dragon/tree/asset-workshop)** · [Why it's set up this way](../../docs/decisions/2026-12-24-cloud-not-laptop.md)

## What happens

It starts when somebody pushes a change to the night shift's models or tools, to this folder, or to the [family's website](../family-site/README.md). To start it by hand on GitHub: **Actions → Asset workshop → Run workflow**.

1. **Rebuild.** One machine for each new model on `art/night-shift`, or on the branch itself when its name starts with `art/`. It runs the night shift's own command, `tools/night_shift/shift.py job <name> --make build`, with nothing left over from earlier runs. Then [rebuild.py](rebuild.py) compares every model file with the saved one.
2. **Photograph.** Another machine takes a picture of each model in [models.json](models.json), all in the same plain light, and counts triangles and textures. That shows what looks least real.
3. **Show.** The results replace the page on the `asset-workshop` branch, and the family's website shows each new model beside today's. `titles` in [models.json](models.json) sets their names and order, newest first. Only a run from `main` changes those pages. A run from any other branch keeps its pages, models and pictures with the run for 14 days.

How models are made, checked and judged belongs to the night shift's tools. This folder only runs them somewhere else.

## First Contact, Town Drive and Dogfight in the branch preview

Branch runs also read the furniture comparisons already published on [lenovo/results](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips). The page links to the original and candidate for the sofa, TV, desk and shelves, all from one Unity WebGL build. The pictures stay on that branch. The workshop only checks out the comparison PNGs and their [capture manifests](../clip/web-capture.mjs).

The [Windows photo run](../unity/cloud/README.md#compare-moving-vehicles) adds the moving sedan, SUV, van and first enemy. Each vehicle pair comes from a single player with a matching subject and camera. Each engine keeps its newest complete set. A missing file, wrong build label, changed hash, identical pair or symlink makes the workshop skip that entire set. When none qualify, the regular Blender page still works. Only branch previews include these links. The family's site and publication steps stay unchanged.

## Run it on a Linux computer

```sh
export BLENDER="$(bash tools/asset-workshop/get-blender.sh)/blender"
"$BLENDER" -b --factory-startup --python-exit-code 1 -P tools/asset-workshop/look.py -- artifacts/workshop/look drone
python3 tools/asset-workshop/rebuild.py <a checkout of art/night-shift> home.tv artifacts/workshop/make
python3 tools/asset-workshop/sheet.py artifacts/workshop/look artifacts/workshop/make artifacts/workshop/page ../sd-results
```

The last argument is optional and points to a local checkout of `lenovo/results`.

## Optional local blind review

Use a checkout of the build's source revision, Blender and an existing [night shift reader](../night_shift/README.md#blind-readers) authorized to assess gameplay screenshots at no extra cost. Only run this separately with a known reader and model. The workflow never starts a reader.

```sh
python3 tools/asset-workshop/review.py ../sd-results --commit "$(git rev-parse HEAD)" --reader "$READER" --model "$MODEL"
```

The command reviews WebGL furniture by default. Append `--vehicles` for the four Windows pairs. The newest complete comparison for that engine must match the full source revision. Two independent readers take the night shift exam and then see the existing neutral Blender views alongside the real in-game PNGs, anonymously in both orders. The command prints a separate JSON receipt with build identity, image fingerprints and decisions. Temporary packets are removed on exit. The Blender votes and in-game defaults stay unchanged.

## What it can't do

- **Judge automatically.** The page repeats only the recorded Blender votes for the pictures those judges saw.
- **Open Unity.** Unity's free license isn't allowed on rented machines, except Unity's own. The workshop relies on existing player captures.
- **Run an AI 3D generator.** These machines have no graphics card.
- **Tell how fast the game runs on the family laptop.**

## Rules

- Nothing on [Paul's protected list](../../docs/decisions/2026-12-24-assets-without-review.md#what-it-doesnt-change) goes in `models.json`. A test checks the file names.
- No keys, passwords or private photos. Every run, picture and log here is public.
- Only the last step can write to the repository, and it writes only to the `asset-workshop` and `family-site` branches.
