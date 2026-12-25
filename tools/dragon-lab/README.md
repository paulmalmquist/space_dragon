# Nightly ship study

[See the latest before and after on a phone](https://github.com/paulmalmquist/space_dragon/tree/ship-gallery/ship) · [First run](../../docs/reports/2026-12-24-ship-lab/README.md) · [Photographic sources](sources.json) · [Artist and modifications](CREDIT.md)

A cloud task runs this comparison. It needs an agent with isolated readers and the GitHub connection. A computer at home does not participate. The renderer has no deployment step, Railway key or paid model API. It cannot change gameplay. A win changes the next study’s starting point only.

## Run a study

Use a fresh cloud scratch folder with Python 3.10+, curl, xz, bash and Blender’s Linux x64 runtime libraries. Use the immutable lab commit and the current ship-gallery commit. Download tools/dragon-lab/fetch.py from the lab commit, then run the following. A full checkout already has the tools and only needs the gallery’s ship/state.json and ship/review.json in the working directory.

~~~sh
python3 fetch.py "$LAB_SHA" "$GALLERY_SHA"
(cd tools/dragon-lab && python3 -m unittest -v test_loop)
python3 tools/dragon-lab/loop.py prepare work --state state.json
~~~

Preparation checks the two source GLBs against their LFS hashes, uses the project's checksum-pinned Blender 4.3.2 with denoising and renders three matching views per design. It reads only Oscar’s published models. The optional BLENDER environment variable must point to an equivalent build. Turn off inherited quick-render overrides. Keep outputs and any rejected models in private scratch. If a source, check or download fails, retain the winner.

The agent reads the previous critique, studies the reference photos and picks a small change. For instance, add `--tune '{"rough":0.381}'` to prepare to broaden the reflection without changing the shape. The default proposal targets the issue in state.json and varies a bounded parameter. The engine uses 12, 14, 16, 18 or 20 vanes. Sweep and pitch control the panel grid, gap the joint width, rough, grain and metal the finish, stripe and trim the paint. See rules.py for ranges. Leave the engine anchors, lights, camera, silhouette and anatomy fixed. Repeated trials are refused.

## Independent readers

1. Give two fresh isolated readers one folder each, work/one or work/two. Reveal only exam1/input.json and the named image pairs. Have each save answers.json there as an object keyed by the exact tokens with values L, R or tie. Then reveal exam2 the same way. Use the image pixels. No file analysis, answer keys, history or contact with the maker.
2. Run `python3 tools/dragon-lab/loop.py qualify work --state state.json --model "$MODEL"` naming the actual common reader model. Both must score at least nine out of ten in both orders. Only then will the look packets exist.
3. Use the same two sessions for look1, then look2. The input.json names the camera triplets and rubric. Each answers.json maps each token to an array of identity (both, neither, L or R), realism (L, R or tie), fit (L, R or tie) and one concise visual reason. Never infer votes. If either reader is unavailable, hold.
4. Run `python3 tools/dragon-lab/loop.py score work --state state.json --model "$MODEL"`. Only two agreeing votes in both orders for realism and fit can advance the study. A tie, order flip or identity failure keeps the prior recipe. An invalid or changed packet stops the job.
5. Run `python3 tools/dragon-lab/loop.py finish work --state state.json --model "$MODEL" --summary "$SUMMARY" --next "$NEXT"` with public, ship-only observations. Describe what changed and the verdict, then one visible problem for the next pass. The finish step independently recalculates the verdict.

## Persistence and recovery

Use the authenticated GitHub connection. Refresh ship-gallery and compare to the recorded head. On a race, discard stale work. Commit exactly the nine files in work/ship to ship/ on ship-gallery using one new tree, one parent, an expected head and a non-force update. Check the Git blob IDs and the published state against local outputs. Keep the interactive HTML in the private reply. Never copy the inputs, reference photographs or family content to the gallery.

Only the study recipe and render evidence need to travel. To recreate a winner, save the current object from ship/state.json as winner.json. Use the verified GLBs from the cache's oscar folder. With the same Blender build run the command below. The optional packed file includes the source art and notices must accompany any permitted transfer. Keep it in scratch.

~~~sh
SAVE_SOURCE=yes SAMPLES=16 WIDTH=1200 ANGLES=flight,orbit,detail "$BLENDER" -b --factory-startup --disable-autoexec -t 6 --python-exit-code 1 -P tools/dragon-lab/render.py -- "$CACHE/oscar" winner.json "$OUT"
~~~

To pause, disable the scheduled task or set enabled to false in ship/state.json. To undo, use a new gallery commit restoring the nine files at the desired earlier revision and keep the study paused until resumed. Never force-push. No Unity data is involved.
