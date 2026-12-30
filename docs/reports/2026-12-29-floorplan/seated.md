# SD-190 · Seated playroom review, December 29

Paul confirmed IMG_5931 as the reference and requested the update and a view facing the yard. See the room handoff in HOUSE_LAYOUT on the shared-cast line. Only generated assets enter the player. The phone footage stays local.

**Implemented on lenovo/seated over 2308aa38.** The TV keeps its story position. A pink play kitchen replaces the low console. The laptop sits alongside. Large pale checks turn the corner toward the shaded window and navy chaise. The gray patterned rug, toys, right-hand counter and white door frame replace the old sightline past cartons. The covered patio and yard are existing art. The separate kitchen stays in the adjoining set. Its connection to the counter and the far-side window are approximate. The original actor seating remains for continuity.

**Reproduce** in a clean worktree with Blender 5.2.1, Python, NumPy and Pillow. Save the original SDT1 from 2308aa38 as artifacts/seated/base.sds using binary-safe redirection (PowerShell 7.4+). The packer checks its hash. The two commands that generate data belong together.

    blender -b --factory-startup --python-exit-code 1 -P tools/story/pack_playroom.py -- artifacts/seated/base.sds
    python tools/story/paint_playroom.py
    blender -b -t 4 --factory-startup --python-exit-code 1 -P tools/story/seated.py -- base 850 3
    blender -b -t 4 --factory-startup --python-exit-code 1 -P tools/story/seated.py -- yard 1440 12
    blender -b -t 4 --factory-startup --python-exit-code 1 -P tools/story/seated.py -- sofa 1360 8
    python -m unittest discover -s tests -p test_playroom.py
    node --test tests/story-data.test.mjs

**Verified locally.** The packed room decreased from 6,421,725 to 5,536,758 bytes. Two new 1024-square JPEGs total 868,859 bytes. The new part has 9,130 vertices and 8,260 triangles in two material groups. All five data checks passed. The daylight renders under artifacts/seated use the packed room and yard with approximate chapter trim and lake fence. The base and yard views share an eye at (-4.48, 1.24, .45) and a 59 degree vertical field. The sofa view uses (-3.98, 1.21, 2.04). Cycles took 43.7 seconds for the yard still on four threads. This is offline rendering time.

**Pending.** The new light page uses a tint until the next full story bake. Check the screen projection, moving cast, chaise clearance, opening into the kitchen, route outside, native frame timing and shot continuity on the combined Windows player. No Unity Editor, player, browser, live input or release check in this worktree. No publication.
