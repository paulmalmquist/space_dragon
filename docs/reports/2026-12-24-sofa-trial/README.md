# One sofa through the workflow: a trial

December 24, 2026 · [SD-151](../../../ideas/INBOX.md#december-24-2026--better-3d-assets-without-paul-sd-151) · [the workflow it tested](../../plans/ASSET_NIGHT_SHIFT.md)

**The question:** can a script take something in the game, make a realistic version that's still light enough for the Lenovo, and do it without a person?

![The living-room sofa as the game draws it today, above the realistic version made by script. Same corner, same colors, same light.](before-after.jpg)

*Top: the sofa as `Runtime/ContactHome.cs` draws it. Bottom: the second try. Both rendered in Blender, not in the game.*

| | Today | New |
| --- | ---: | ---: |
| Triangles, up close | 3,972 | 6,848 |
| Triangles, across the room / far away | same | 3,078 / 1,094 |
| Texture maps | none, solid colors | 2 at 2K, plus one small fabric close-up that other furniture can share |
| Cost | | $0 |
| Time for the script, on two processor cores | | about 4 minutes |

## What it taught

1. **Flat surfaces are the main problem.** Six of the game's models went under the same plain light. The traffic SUV and the enemy drone have no texture maps at all, and the rescue pod has one, 256 pixels wide. The royal palm and the pedestrian have real ones, and look far better for it.
2. **Free scanned models are realistic, and often the wrong thing.** Poly Haven has 522 free models. Its sofas are mostly Victorian and gothic, and none is a modern sectional. A workflow that only asks "is it prettier?" would put a mansion sofa in a Florida living room.
3. **Building the right shape and dressing it in scanned material worked.** The new sofa keeps the old one's footprint and colors. The fabric is a CC0 scan, [poly_wool_herringbone](https://polyhaven.com/a/poly_wool_herringbone), by colormass and Rico Cilliers.
4. **The first try failed for a reason a picture shows and a number doesn't.** Its wrinkles repeated like corduroy, and the cushion tops were too arched. It passed every size and weight check. The second try was told exactly that, and fixed it.

## To repeat it

`fetch.py` gets the fabric and writes its license record. `sofa.py` makes both versions. A second run from this folder matched the first one exactly. Blender 5.3.1, from `pip install bpy`.

## What it doesn't prove

- It was rendered in Blender. Unity will light it differently, and nothing has been measured on the Lenovo.
- The same AI made it and looked it over. In the workflow, the maker never judges.
- One sofa isn't a car or a creature. Cars need clean curved panels, which are harder to build by script.

**Status:** VERIFIED that the script repeats and stays within the limits above. In Unity, on the Lenovo, and by a person: NOT TESTED. The sofa isn't in the game.
