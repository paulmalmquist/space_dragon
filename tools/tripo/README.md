# Tripo workshop

SD-172. Houses and cars made in Paul's Tripo Studio account (Paul, December 28: "Houses and cars in tripio"), brought into the game switched off. [Receipt](../../docs/reports/2026-12-28-tripo-town/README.md) · [Lenovo prompt 23](../../docs/plans/astra/23-tripo-houses-and-cars.md).

## Getting files out of Tripo

A cloud session makes and exports models with the Tripo MCP, but can't reach Tripo's download host. The [relay](relay/) fetches them on GitHub's machine (Paul chose this on December 28):

1. Push `tools/tripo/relay/request.json` with a new `nonce` to `claude/tripo-inbox`. [tripo-relay.yml](../../.github/workflows/tripo-relay.yml) starts, makes an RSA key pair, and pushes `relay/key/<nonce>.pub.pem`. It waits up to an hour.
2. Write `name<TAB>download link` lines to a file **outside the repo**, then `python3 tools/tripo/relay/seal.py <nonce> <file>`, delete the file, and push `relay/sealed/`. Only the job's private key opens them, and it never leaves GitHub's machine.
3. The job downloads each link (Tripo's own host only), checks it is glTF, deletes the sealed files and pushes the models as `relay/inbox/<nonce>/<name>.tripo` (plain GLB, renamed so Git LFS leaves it alone).

Never put a download link, a signed URL or anything else from Tripo's account in the repository or a log in the clear.

## From download to game

Blender 4.3 (`python3.11 -m pip install bpy==4.3.0 "numpy<2"` works on Linux) and `npx @gltf-transform/cli` to undo Tripo's meshopt compression and quantisation:

```sh
gltf-transform copy raw/h01.glb dec/h01.glb && gltf-transform dequantize dec/h01.glb dec/h01.glb
python3.11 tools/tripo/turn.py dec turns          # four views each, to find the front
python3.11 tools/tripo/process.py dec work tools/tripo/plan.json
python3.11 tools/tripo/export.py work houses assets/game/houses/tripo-v1 tripo-
python3.11 tools/tripo/export.py work cars assets/game/cars/tripo-v1 tripo-
python3.11 tools/tripo/compare_houses.py '[["h01","c0"], ...]' judge/houses
python3 tools/tripo/facts.py work/report.json     # houses.json, cars.json, PROVENANCE.json, off from judged.json
```

[plan.json](plan.json) holds each model's turn, size and far-level budget. [made.json](made.json) has the prompts and Tripo model IDs, so a model can be exported again. [judged.json](judged.json) is the screenshot judge's verdicts; a model with a LOSES view is `off`.

## Rules the models keep

- Houses: street side at -Z, garage at +X, origin at the footprint centre on the ground, compact 15.65 × 12.25 m or standard 18.5 × 14 m, so `DriveHouses` can stretch them onto lots like the v1 kit.
- Cars: nose at +Z, wheels on the ground, real size, no logos or plate text asked for.
- The player's minivan, the family's house and anything protected in [the night shift rules](../night_shift/README.md) are never replaced from here.
