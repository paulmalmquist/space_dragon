# The family house: rooms in order

**December 29, 2026 · SD-190.** Paul: "the house layout is wrong but we can fix iteratively", "The rooms are incorrect", then a walkthrough and this note:

> I walk from the master bedroom to downstairs. The key difference is walking downstairs reveals the dining room which is connected open style to the main theater room with a big tv. The next is kitchen connected to kids playroom with a smaller tv on the wall which is in between the house playroom and yard

This page is the one record of how the real house is laid out, for every scene that draws it. Paul's words are the ground truth; the clips fill in the rest. Sizes are estimates inside the measured outline. No address or street name goes in this repository, and the clips and stills stay off it.

## Yard-facing playroom · December 29 reference correction

**CONFIRMED reference** for the seated family view is the local `IMG_5931.mov`. It supersedes `IMG_5938` for this room. Keep both recordings and stills off the repository and out of builds. The following details come from the room session’s review.

- 0–5 s. The dark blue sofa sits under a broad shaded window on the left. Use oversized pale checks and a patterned grey rug over tan tile. A pink toy kitchen sits directly below the small wall TV.
- 5–7 s and 14 s. The white-framed slider immediately to the TV’s right opens onto the covered patio and yard.
- 8–12 s. On the right the kitchen opens behind a navy half-wall with white trim, a light counter and toys at its base.

**December 29, 2026 · SD-190 / SD-194.** [The Hum review](../reports/2026-12-29-floorplan/first-flight.md) uses the seated playroom, revised Tripo performances and staged lift in a private Windows player. The shared LIFELIKE export remains unchanged. Check cast clearance, the working story screen, the route outside and lighting before integrating. LIFELIKE still shows the earlier room.

## Lawn and lake · December 29 correction

**CONFIRMED** by Paul. There is no treehouse. A white fence about six feet high borders the way to the lake. This supersedes the previous slide tower, ladder and playset staging in the family yard.

**PROPOSED details** in [SHORELINE](../reports/2026-12-29-floorplan/shoreline.md). The solid panels have capped posts, with an open 1.6 m passage aligned to the dock. Dad lifts one section in The Hum. Luke runs on the lawn toward the lights over the water and his suit catches him there. Keep ordinary access to the lake clear.

## Sources

| Source | What it settled | Kept where |
| --- | --- | --- |
| Paul's note above | Downstairs order: stairs, dining open to the theater room (big TV), kitchen, kids playroom (smaller wall TV), yard | Here |
| Paul's December 29 review of the floor plan | Bed directly behind the desk, small TV at the corner with the slider farther along the wall toward the kitchen, no kitchen table, three seats facing the large wall TV and the chaise beside the banister | Here |
| Five walkthrough clips sent in chat, December 29 (16, 22, 17, 18 and 24 s, recorded one after another from 14:25 UTC) | The whole route: upstairs, the stairs, the garage, the powder room, the dining, the theater room, the playroom, the kitchen and the yard, read from 1 fps stills. A sixth clip sent with them, recorded October 30, shows a public movie theater, not the house, and isn't used | Off the repo. Six longer originals are in Paul's Drive, too large for the connector to download |
| October 30 walkthrough ([cues](../REFERENCE_HOME_VIDEO.md)) | Stair silhouette, garage, dining, sectional and TV, kitchen palette, patio, pool | Off the repo |
| The outline in [`blueprint.ts`](../../src/game/home/blueprint.ts) (SD-106) | Both floors' outer walls, garage, porch and areas in square feet | In the code |

## Floor plan in words

**Upstairs**, from the back of the house toward the street:

1. **Primary bedroom** across the back. A work corner (desk, monitors, exercise bike) sits by the door, under a window. The bed is directly behind the person seated at the desk.
2. **Walk-in closet** between the bedroom and the bath. The walkthrough goes bath, closet, bedroom, so the bath is reached through the closet.
3. **Primary bath**: tub with a shower curtain, a double vanity with a big mirror, the toilet in its own small room.
4. **Hall** from the bedroom door toward the front, grey walls, doors on one side.
5. **Loft playroom**, open to the hall: a window, a rug, a dress-up rack and a built-in homework desk with shelves above.
6. **Kids' bath** off the loft: long and narrow, blue tile, the tub across the far end under a window, the vanity along one side.
7. **Laundry closet** with louvered bifold doors, beside the kids' bath.
8. **Girls' bedroom**, its door at the top of the stairs behind a baby gate (pink headboard, ceiling fan).
9. **A second bedroom** by the landing, dark in the clip; the game calls it Luke's room. It may be the girls' door seen again from another angle.
10. **Landing**: open to below, a tall window with a hanging chandelier, dark wood rail and iron balusters.

**Stairs**: wood treads, a turn at a landing by a tall shaded window, then tile at the bottom. From the stairs you look down on the sofa and across to the dining table.

**Downstairs**, from the front toward the yard:

1. **Foot of the stairs**: the powder room door straight ahead (round mirror, marble vanity), the garage door (with coat hooks) beside it, tile floor. The garage holds a fridge, shelving and bikes.
2. **Dining room**, revealed as you come down, open to
3. **Theater room** with a grey L-shaped sectional. Three seats face the big wall-mounted TV over a console. The chaise extends toward the screen from the end beside the stair banister. Tall curtained glass looks out to the patio.
4. **Kitchen** next, with white upper cabinets, navy lower cabinets with brass pulls, granite counters, an island on a navy base, two copper pendants, a steel fridge, a range with the microwave above, and a tall pantry cabinet. There is no kitchen table. The dining table is in the dining room. Tile floor throughout downstairs.
5. **Kids playroom**, open to the kitchen, with a grey checked accent wall, a rug and a window. The smaller TV hangs near the corner of the wall along the yard. Follow that wall toward the kitchen to the sliding glass door outside.
6. **Yard**: a long covered patio with white posts and ceiling fans (wicker chairs, a folding table), a curved pool with a rock waterfall behind a black mesh safety fence, lawn, a hoop and tall tropical planting by a white wall, and a white lattice fence at the back with open grass and houses beyond. No water shows past the fence in these stills; the October notes say water.

## What each scene draws

| Scene | Now | Status |
| --- | --- | --- |
| Two-floor plan (`blueprint.ts` → `ContactPlan.json`) for the First Contact walk with `-storyOff`, the offline house film and the browser walk | The December 29 follow-up aligns the bed and desk, puts the small TV and slider on the same wall, removes the extra two-seat table and turns the three-seat sectional toward the big wall TV with the chaise by the stairs. The kitchen island and dining table remain. | VERIFIED in the [updated Windows replay](../reports/2026-12-29-floorplan/updates.md). |
| The Hum (default Day 1): the baked room set (`tools/story/set_room.py`) and the shots in `Runtime/Story` | Rebuilt December 29 in the real order, from the yard in: the **kids playroom** (the smaller TV on a grey checked accent wall over a low console with Dad's laptop, toy cube shelves either side, a play table, the rug and the sofa, the glass door and its two windows), the **kitchen** through a wide opening (navy lowers, white uppers, granite, range under the microwave, steel fridge, tall pantry, the island with a sink, three stools and two copper pendants), then the **dining room** (table for six under a chandelier) open to the **theater room** (big TV on its console, grey sectional, tall curtained front window) with the **stairs** behind the sofa, the powder room door and the garage door at their foot. Light rebaked with Poly Haven scans. The stream, signal and map play on the playroom TV; the views that look at it were re-aimed | VERIFIED in the [automatic Windows replay](../reports/2026-12-29-floorplan/updates.md) with the handheld remote and kitchen opening. The baked story furniture remains separate from the cutaway. |

## Still unknown

- The front door and the entry aren't in the clips.
- Which way the back of the house faces, and where the front door is relative to the stairs.
- Real sizes. Everything inside the outline is a guess at proportion.
- Whether the dark room by the landing is a third bedroom.
- In The Hum's set, the kitchen's south wall, the theater room's front window and the stairs' direction are guesses: the stairs rise toward the kitchen end so that their foot, the powder room door and the garage door sit together at the front.

## The Hum pass (done December 29)

How to redo it: allow `api.polyhaven.com` and `dl.polyhaven.org`, install Blender 4.3 (`python3.11 -m pip install bpy==4.3.0 "numpy<2" xatlas opencv-python-headless scipy pillow`), and set up the [story workshop](../../tools/story/README.md) folder. Then `python3 fetch.py` for the scans named in `set_room.py`, `python3 paint_room.py`, `blender -b -P set_room.py -- 4`, `python3 bake.py cfg/room.json` and `python3 compose.py cfg/room.json 1.05`. About 40 minutes on four cores. `STORY_DRAFT=1` lays the set out with flat colors and grey boxes when the scans aren't there, for checking places and shots without a bake.

- **Room sources**. The Blender workshop builds the ground floor. The chapter adds the open slider, corner timberwork, wall lining and trim in `StoryNight.Room.cs`. The furnished bedroom is in `StoryNight.Bedroom.cs`. These are filmed sets, so there is no continuous playable staircase between them. The yard retains its exterior shell with the kitchen opening cleared.
- **The playroom TV** sits at the corner by the slider. The laptop is still connected to the set. The screen, interaction target, signal and map share the same orientation. The older centered TV and its references are superseded by [HOMECOMING](../reports/2026-12-29-floorplan/homecoming.md). The timberwork and wall finishes are proposed.
- **The original reference pictures** from Blender are in [the report folder](../reports/2026-12-29-hum-rooms/README.md), from before the corner TV move. Use the new player films for the current staging.
