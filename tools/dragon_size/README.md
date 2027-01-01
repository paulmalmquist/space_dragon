# Dragon size check (SD-174)

An engine-free check of the dragon's story size: the [PROPOSED spec](spec.json) from the [December 28 decision](../../docs/decisions/2026-12-28-the-dragon-family-size-and-freedom.md#the-size-proposed-numbers-confirmed-requirement), and how far the game is from it today.

```sh
python3 tools/dragon_size/check.py          # report in Markdown
python3 tools/dragon_size/check.py --json   # the same as JSON
python3 -m unittest tests.test_dragon_size  # the spec passes, and broken cabins fail
```

**What the spec has to pass (33 checks):** the cabin and the sleeping dragon stack inside the chest; the cabin fits the chest's width and the body's length; a grown-up in suit and helmet standing in the aisle leaves room for a high camera; five seats, each inside the cabin, clear of the others, with 1.5 m clear ahead and a camera spot 1.2 m from the face; a walk from the hatch to every seat, the Core, the planning panel and the galley with a body's clearance and full standing headroom; one wide shot from the front window that holds all five seats; the living dragon fits curled under the cabin floor (rough cylinders), is smaller than the ship, and has a saddle for two behind the neck.

**What it reads from the game:** the Oscar export's wingspan (`oscar-export-receipt-v001.json`), the collision radius, the chase camera's distance and height, and the boarding hatch offset from the Dogfight source, and whether any cabin script exists. Those are reported against master list rows DR-01 to DR-04. The game being short of the spec is the gap the master list tracks; only a failing spec makes the command exit 1.

**Limits:** it's a floor plan with heights, not a model. It doesn't check sight lines through people, a seat's own shape, or how the cabin looks, and it doesn't measure a built interior. Once a cabin is modelled, its measured layout can replace the spec's seat and furniture positions here. Nothing in the game uses these numbers yet.

## The built cabin (DR-02)

```sh
python3 tools/dragon_size/cabin_blockout.py                                         # build the grey-box model, measure it, draw the plan
python3 tools/dragon_size/check.py --layout assets/game/dragon_cabin/v1/cabin-layout.json   # the same 33 checks on the built cabin
python3 -m unittest tests.test_dragon_cabin_blockout
```

[`cabin_blockout.py`](cabin_blockout.py) builds a grey-box glTF of the cabin from `spec.json`: the floor with a real hole for the hatch, side walls, the sloped roof, the brow window, five seats with backs, the Core on its stand, the planning panel and the galley counter, 16 named parts and 1,944 vertices, no textures. It then measures the cabin back from the model's own vertices (wall to wall, window to back wall, the roof's underside over the aisle and at the walls, each part's bounding box) into [`cabin-layout.json`](../../assets/game/dragon_cabin/v1/cabin-layout.json), and draws [`cabin-plan.svg`](../../assets/game/dragon_cabin/v1/cabin-plan.svg). `check.py --layout` swaps the spec's cabin for that measured one, so a part modelled in the wrong place fails from its geometry. Where people stand and their eye heights stay the spec's. The model is standard library Python, rebuilt byte for byte, so Git keeps only the layout and the plan; run the script to get the `.glb`. It is not in Unity yet.
