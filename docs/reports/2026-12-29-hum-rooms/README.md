# The Hum's rooms in the real order: reference pictures (SD-190, FC-11)

December 29, 2026. Chapter one's room set rebuilt from [the house layout](../../plans/HOUSE_LAYOUT.md) in `tools/story/set_room.py` and rebaked with Poly Haven scans (40 samples, 5 bounces; 12.5 minutes on four cores). Each picture is the baked set drawn the way the game draws it: only the baked light, no family, no moving lamps, no screen picture, from the views in [`hum-room-shots.txt`](../../../tools/story/cfg/hum-room-shots.txt). On the Lenovo, `SpaceDragon.exe -storyShots hum-room-shots.txt` takes the same views in Unity ([prompt 29](../../plans/astra/29-house-rooms-on-the-lenovo.md#the-hum-in-the-new-rooms)).

**December 31:** the playroom corrected from stills of Paul's clip of the real room, and every picture here retaken from the new bake with [`view_set.py`](../../../tools/story/view_set.py) (`blender -b -P view_set.py -- room hum-room-shots.txt <folder> 3`): big pale grey and white squares on the TV wall, the pink play kitchen under the TV (kept below its bottom edge so the long-lens shots see the whole screen), toy cars on the baseboard, a red toy rocket, the TV's loose cables, light grey walls and a faded grey-blue rug. Dad's laptop is on the play table and the small lamp on the left toy shelf. The TV and every view are where they were. 11.5 minutes to bake on four cores; `room.sds` 7.6 MB.

| View | What it shows |
| --- | --- |
| [title-end](title-end.jpg) | From the glass door: the playroom, the kitchen through the wide opening, the dining room's chandelier beyond |
| [countdown-all](countdown-all.jpg) | The countdown's wide shot: sofa, rug, Dad's chair, the play table |
| [countdown-seven](countdown-seven.jpg) | The TV on the wall of grey and white squares, the pink play kitchen and toy cars under it, toy shelves, the moving boxes |
| [signal-tv](signal-tv.jpg) | The signal's long-lens shot of the TV |
| [faces-in-its-light](faces-in-its-light.jpg) | From the TV toward the sofa |
| [crash-turn](crash-turn.jpg) | The room turning toward the yard |
| [home-map](home-map.jpg) | The map scene's close shot of the TV |
| [home-from-sofa](home-from-sofa.jpg) | The map scene from behind the sofa |
| [kitchen](kitchen.jpg) | The island, copper pendants, navy and white cabinets, fridge and pantry |
| [theater-and-stairs](theater-and-stairs.jpg) | The sectional, the stairs behind it with the iron rail, the dining chairs |

## Measured outside Unity

- Story compile check (`tools/unity/story-compile`): 0 errors.
- Walk meter (`tools/unity/walk-meter/run.sh`): every group passes, including the shots that keep faces in frame and the guided hands (Dad now points the remote instead of reaching for a keyboard).
- Managed Unity tests (`tools/unity/contact-statetest`): 120 of 120. Blueprint tests: pass. Repository foundation and 135 Python tests: pass. `tests/story-data.test.mjs`: 3 of 3.
- `room.sds` 6.9 MB (was 4.5), 225,000 triangles in four pieces.

NOT SEEN in Unity, on any screen, or by Paul.
