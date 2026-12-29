# The family house: rooms in order

**December 29, 2026 · SD-190.** Paul: "the house layout is wrong but we can fix iteratively", "The rooms are incorrect", then a walkthrough and this note:

> I walk from the master bedroom to downstairs. The key difference is walking downstairs reveals the dining room which is connected open style to the main theater room with a big tv. The next is kitchen connected to kids playroom with a smaller tv on the wall which is in between the house playroom and yard

This page is the one record of how the real house is laid out, for every scene that draws it. Paul's words are the ground truth; the clips fill in the rest. Sizes are estimates inside the measured outline. No address or street name goes in this repository, and the clips and stills stay off it.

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
5. **Kids playroom**, open to the kitchen, with a smaller TV on the wall, a grey checked accent wall, a rug and a window. It sits between the house and the yard; the glass door out back is here.
6. **Yard**: a long covered patio with white posts and ceiling fans (wicker chairs, a folding table), a curved pool with a rock waterfall behind a black mesh safety fence, lawn, a hoop and tall tropical planting by a white wall, and a white lattice fence at the back with open grass and houses beyond. No water shows past the fence in these stills; the October notes say water.

## What each scene draws

| Scene | Now | Status |
| --- | --- | --- |
| Two-floor plan (`blueprint.ts` → `ContactPlan.json`): the First Contact house walk with `-storyOff`, the offline house film, the browser walk | Rebuilt December 29 to the order above. Yard door moved from the kitchen to the playroom; Breakfast, Living and Half bath renamed Kids playroom, Theater room and Powder room, with a wall TV in the playroom; upstairs gained the closet between bedroom and bath, the hall, the kids' bath with its tub at the far end, the laundry closet and the girls' door at the top of the stairs | IMPLEMENTED, tested outside Unity. NOT SEEN in Unity: [prompt 29](astra/29-house-rooms-on-the-lenovo.md) |
| The Hum (default Day 1): `ContactHousePlan` and the baked room set (`tools/story/set_room.py`) | One floor in a line: a living room with a desk, sofa and bookcases opening on the yard, then dining and kitchen, then the entry and garage. The stairs are in the yard-side room | NOT CHANGED. Next: the room by the yard becomes the kids playroom with its smaller TV; the big screen and sectional move to a theater room beside the dining; the stairs, powder room and garage door go together at the front. Every shot in the chapter is placed in that room, and the set's light is baked with scans this sandbox can't download, so it's a separate pass |

## Still unknown

- The front door and the entry aren't in the clips.
- Which way the back of the house faces, and where the front door is relative to the stairs.
- Real sizes. Everything inside the outline is a guess at proportion.
- Whether the dark room by the landing is a third bedroom.

## The Hum pass, ready to start

What a session needs: `api.polyhaven.com` and `dl.polyhaven.org` reachable (Paul allowed Poly Haven on December 29; a session started before that still has the files refused), Blender 4.3 (`python3.11 -m pip install bpy==4.3.0 "numpy<2"`), and the [story workshop](../../tools/story/README.md) set up in its working folder.

1. **The room by the yard becomes the kids playroom.** In `tools/story/set_room.py`: drop the desk, monitor, keyboard and bookcases; put a smaller TV on the north wall at the same height, with toy shelves, the play table, the rug and a grey checked accent wall. The yard door and its two windows stay. Keep the screen's material name (`Story.screen`) so the stream, the signal and the map still play on it; move `Screen0` in `StoryNight.Room.cs` to the wall and re-aim every view that looks at it with `OnScreen`.
2. **The room past the TV partition becomes kitchen, then dining and theater.** Today `ContactHousePlan` puts dining and kitchen there and the entry hall beyond. The real order from the yard is playroom, kitchen, dining open to the theater room (big TV, sectional, stairs behind the sofa), then the powder room and garage door at the foot of the stairs. Move the big TV and the sectional into the theater room, and the stairs beside it.
3. **The room's pieces from the house model** (`Front_rooms_and_doorways`, `Kitchen_and_dining`, `Stair_and_rails`) come from a dump of the Unity house (`house.obj`) that isn't in the repository. Build the new rooms in `set_room.py` itself, as the playroom walls already are.
4. Rebake with `bakeall.sh` and `compose.py cfg/room.json 1.05`, take the set's stills with `shoot`, and add a Hum section to [prompt 29](astra/29-house-rooms-on-the-lenovo.md) so the Lenovo checks every Hum shot in the room.

