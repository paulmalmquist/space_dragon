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
