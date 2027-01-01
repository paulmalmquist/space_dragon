# The family house: rooms in order

**December 29, 2026 · SD-190.** Paul: "the house layout is wrong but we can fix iteratively", "The rooms are incorrect", then a walkthrough and this note:

> I walk from the master bedroom to downstairs. The key difference is walking downstairs reveals the dining room which is connected open style to the main theater room with a big tv. The next is kitchen connected to kids playroom with a smaller tv on the wall which is in between the house playroom and yard

This page is the one record of how the real house is laid out, for every scene that draws it. Paul's words are the ground truth; the clips fill in the rest. Sizes are estimates inside the measured outline. No address or street name goes in this repository, and the clips and stills stay off it.

Paul is now giving a fuller inventory, [one room at a time](#pauls-inventory-room-by-room). Where it differs from anything else here, it wins. **What this page calls built or missing is as of December 29, from GitHub only.** His Lenovo is further along, so none of it is work to do until `docs/reports/LENOVO_STATE.md` (branch `lenovo/state`) has been checked.

## Sources

| Source | What it settled | Kept where |
| --- | --- | --- |
| Paul's note above | Downstairs order: stairs, dining open to the theater room (big TV), kitchen, kids playroom (smaller wall TV), yard | Here |
| Five walkthrough clips sent in chat, December 29 (16, 22, 17, 18 and 24 s, recorded one after another from 14:25 UTC) | The whole route: upstairs, the stairs, the garage, the powder room, the dining, the theater room, the playroom, the kitchen and the yard, read from 1 fps stills. A sixth clip sent with them, recorded October 30, shows a public movie theater, not the house, and isn't used | Off the repo. Six longer originals are in Paul's Drive, too large for the connector to download |
| October 30 walkthrough ([cues](../REFERENCE_HOME_VIDEO.md)) | Stair silhouette, garage, dining, sectional and TV, kitchen palette, patio, pool | Off the repo |
| The outline in [`blueprint.ts`](../../src/game/home/blueprint.ts) (SD-106) | Both floors' outer walls, garage, porch and areas in square feet | In the code |

## Floor plan in words

**Upstairs**, from the back of the house toward the street:

1. **Primary bedroom** across the back. A work corner (desk, monitors, exercise bike) sits by the door, under a window.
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
3. **Theater room**: the big TV on the wall over a console, the grey sectional facing it, the stairs rising behind the sofa, and tall curtained glass to the patio with a small kids' table beside it.
4. **Kitchen** next: white upper cabinets, navy lower cabinets with brass pulls, granite counters, an island on a navy base, two copper pendants, a steel fridge, a range with the microwave above, and a tall pantry cabinet. Tile floor throughout downstairs.
5. **Kids playroom**, open to the kitchen, with a smaller TV on the wall, a grey checked accent wall, a rug and a window. Paul's clip of this room, sent the evening of December 29, ("the room we are sitting in that faces the yard") shows big painted squares, pale grey and white, about 0.4 m each, on both walls of the TV corner; the TV hung with its cables loose below it; the girls' pink play kitchen under the TV, not a console; toy cars lined along the baseboard; a red toy rocket; a faded grey-blue rug; beige tile; and a window with a white curtain beside the corner. It sits between the house and the yard; the glass door out back is here.
6. **Yard**: a long covered patio with white posts and ceiling fans (wicker chairs, a folding table), a curved pool with a rock waterfall behind a black mesh safety fence, lawn, a hoop and tall tropical planting by a white wall, and a white lattice fence at the back with open grass and houses beyond. No water shows past the fence in these stills; the October notes say water.

## Who can see what (January 1)

Paul, placing the first night in the house:

> The stairs are near dining room and theater room

> you are in the kitchen when this happens, which is connected to the playroom

> they are watching tv in the playroom. There is a tv in the play room

> Where they are situated in the couch, they are facing the tv and the glass door revealing the yard.  From dads perspective you can’t see the crash

| From | You can see | You can't see |
| --- | --- | --- |
| The playroom sofa | The small TV and the glass door to the yard, both ahead | |
| The kitchen, at the fridge | INFERRED: one end of the sofa and the wall behind it | The glass door, and the yard |
| The corner where the kitchen meets the playroom | INFERRED: the whole playroom | |

**What doesn't match yet in The Hum's set (`set_room.py`, read January 1, not seen in Unity):** the opening from the kitchen looks straight at the glass door, so a landing would show from the fridge. The sofa faces only the TV wall, with the glass door off to its side. Both wait until Paul has read the story.

## What each scene draws

| Scene | Now | Status |
| --- | --- | --- |
| Two-floor plan (`blueprint.ts` → `ContactPlan.json`): the First Contact house walk with `-storyOff`, the offline house film, the browser walk | Rebuilt December 29 to the order above. Yard door moved from the kitchen to the playroom; Breakfast, Living and Half bath renamed Kids playroom, Theater room and Powder room, with a wall TV in the playroom; upstairs gained the closet between bedroom and bath, the hall, the kids' bath with its tub at the far end, the laundry closet and the girls' door at the top of the stairs | IMPLEMENTED, tested outside Unity. NOT SEEN in Unity: [prompt 29](astra/29-house-rooms-on-the-lenovo.md) |
| The Hum (default Day 1): the baked room set (`tools/story/set_room.py`) and the shots in `Runtime/Story` | Rebuilt December 29 in the real order, from the yard in: the **kids playroom** (the smaller TV on an accent wall of big pale grey and white squares, the pink play kitchen under it, toy cars along the baseboard and a red toy rocket, toy cube shelves either side, a play table with Dad's laptop, the faded grey-blue rug and the sofa, the glass door and its two windows; corrected December 31 from Paul's clip of the room), the **kitchen** through a wide opening (navy lowers, white uppers, granite, range under the microwave, steel fridge, tall pantry, the island with a sink, three stools and two copper pendants), then the **dining room** (table for six under a chandelier) open to the **theater room** (big TV on its console, grey sectional, tall curtained front window) with the **stairs** behind the sofa, the powder room door and the garage door at their foot. Light rebaked with Poly Haven scans. The stream, signal and map play on the playroom TV; the views that look at it were re-aimed | IMPLEMENTED, baked and photographed outside Unity. NOT SEEN in Unity: [prompt 29](astra/29-house-rooms-on-the-lenovo.md#the-hum-in-the-new-rooms) |

## Still unknown

- The front door and the entry aren't in the clips.
- Which way the back of the house faces, and where the front door is relative to the stairs.
- Real sizes. Everything inside the outline is a guess at proportion.
- Whether the dark room by the landing is a third bedroom.
- In The Hum's set, the kitchen's south wall, the theater room's front window and the stairs' direction are guesses: the stairs rise toward the kitchen end so that their foot, the powder room door and the garage door sit together at the front.

## The Hum pass (done December 29)

How to redo it: allow `api.polyhaven.com` and `dl.polyhaven.org`, install Blender 4.3 (`python3.11 -m pip install bpy==4.3.0 "numpy<2" xatlas opencv-python-headless scipy pillow`), and set up the [story workshop](../../tools/story/README.md) folder. Then `python3 fetch.py` for the scans named in `set_room.py`, `python3 paint_room.py`, `blender -b -P set_room.py -- 4`, `python3 bake.py cfg/room.json` and `python3 compose.py cfg/room.json 1.05`. About 40 minutes on four cores. `STORY_DRAFT=1` lays the set out with flat colors and grey boxes when the scans aren't there, for checking places and shots without a bake.

- **The room no longer needs the Unity house dump.** Every wall, cabinet, stair and fitting is built in `set_room.py`; the old `house.obj` pieces are gone from this set (the yard set still uses them).
- **The TV** is on the playroom's north wall at the old monitor's height (`Screen0` and `OnScreen` in `Runtime/Story`). Dad's laptop on the play table is plugged into it (on the console until December 31), so the voiced lines about "the computer" still fit. Dad points the remote to turn it off where he used to reach for the keyboard.
- **The reference pictures** from Blender are in [the report folder](../reports/2026-12-29-hum-rooms/README.md), with the same camera list that `-storyShots` reads on the Lenovo.

## Paul's inventory, room by room

**Started January 1, 2027 (SD-199).** Paul:

> Yeah I have to give a more complete inventory of the house and yard to fit this vision. We will step through it incrementally

Bookmarked for now. He said a lot of the progress is only on his Lenovo, "so I am just bookmarking what we need to do". It starts from what the Lenovo's report says is there.

**No room is rebuilt before he has given its part.** His words go in each room's first line, quoted and dated. His photos and clips stay off the repo. The rooms are in the order the opening visits them, which he hasn't confirmed.

### Kitchen

**His inventory:** not given yet.

- **He has said so far:** Connected to the kids playroom. The fridge is here, and the yard's glass door can't be seen from it.
- **The December clips showed:** White uppers, navy lowers with brass pulls, granite, an island on a navy base, two copper pendants, steel fridge, range with the microwave above, tall pantry, tile floor.
- **Still a guess:** Which wall each thing is on, the south wall, and how the wall hides the glass door.

### Garage

**His inventory:** not given yet.

- **He has said so far:** Maria leaves through it, walking from the kitchen.
- **The December clips showed:** A door with coat hooks at the foot of the stairs. Inside: a fridge, shelving and bikes.
- **Still a guess:** Its size, where the van stands, and the way there from the kitchen.

### Upstairs desk

**His inventory:** not given yet.

- **He has said so far:** Dad works at the computer upstairs, then walks down.
- **The December clips showed:** Desk, monitors and an exercise bike by the primary bedroom door, under a window.
- **Still a guess:** That this is the desk he means.

### Stairs

**His inventory:** not given yet.

- **He has said so far:** They're near the dining room and the theater room.
- **The December clips showed:** Wood treads, dark rail with iron balusters, a turn by a tall shaded window, tile at the bottom.
- **Still a guess:** Which way they rise.

### Dining and theater rooms

**His inventory:** not given yet.

- **He has said so far:** Coming downstairs reveals the dining room, open to the main theater room with the big TV.
- **The December clips showed:** Big TV over a console, grey sectional facing it, tall curtained glass to the patio, a small kids' table.
- **Still a guess:** The dining table and its chandelier, and the front window.

### Playroom

**His inventory:** not given yet.

- **He has said so far:** Between the house and the yard, with a smaller TV on the wall. The couch faces the TV and the glass door to the yard.
- **The December clips showed:** Big grey and white painted squares, a pink play kitchen under the TV, toy cars along the baseboard, a red toy rocket, a faded grey-blue rug, a curtained window.
- **Still a guess:** The couch itself, its color and its place, and where the door is from the TV.

### Yard

**His inventory:** not given yet.

- **He has said so far:** The thing lands here, in view of the couch.
- **The December clips showed:** Covered patio with white posts and fans, a curved pool with a rock waterfall behind a mesh fence, lawn, a hoop, tropical planting, a white lattice fence at the back.
- **Still a guess:** What's past the fence. The October notes say water, and these clips show open grass and houses.
