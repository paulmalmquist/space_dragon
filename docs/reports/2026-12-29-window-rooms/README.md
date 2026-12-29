# Rooms behind the windows (VIS-05) · December 29, 2026

The Florida street houses (SD-169, switched off until prompt 19 part G) had every window looking into one dark card 1.6 m behind tinted glass. Now 157 of their 180 near-level windows look into a real room, and the other 23, whose blinds are drawn right down, keep the card.

![Before and after, same camera](c0-before-after.jpg)

Two steps apart, the sofa and picture move against the window frame the way a real room does. A painted window can't do this:

![Two steps apart](c0-two-steps.jpg)

## What's in a room

- **The shell:** floor, ceiling, back wall 2.7 m in, two side walls 0.75 m past the window, a skirting board. If that doesn't fit inside the house's own walls, it tries 1.6 m and 1.1 m deep, then keeps the card.
- **Ground floor, one of six:** a living room (sofa with cushions, a picture, a side table and lamp, a coffee table), a bedroom, a dining table with chairs and a pendant light, a study with a bookcase, or a kitchen run. Living rooms and bedrooms may have a ceiling fan. **Upstairs:** a wardrobe or a bed and picture, kept light because the street mostly sees the ceiling.
- **Blinds:** three in five of the windows whose blinds were drawn right down now have them part way, so the room shows.
- **Glass:** near windows use clear glass that lets about two thirds of the light through (`house.glass-clear`, alpha 0.34). The far level and the door and garage glass keep the old glass.
- **One material a house:** every room surface is on `room.interior` with a drawn 64 × 96 px colour palette (`textures/room-palette.png`), so 83 houses add 83 draw calls, not about 1,700.

## Numbers

| | Before | After |
| --- | ---: | ---: |
| Near level, triangles | 3,870 to 14,726 | 5,284 to 16,454 |
| Most added to one house | | 2,480 |
| Far level | unchanged | unchanged |
| Materials in the file | 386 | 418 |
| `houses.bin` | 11.5 MB | 12.9 MB |

Everything else in each house builds exactly as before: the rooms draw their random numbers from where each window is, not from the house's own sequence. Compared part by part with the old source, only the blinds, the card and the lamp material (which now also lights some rooms) changed.

## Checks

- `tools/houses/rooms_check.py`: 18 of 18 houses. No room vertex outside its floor's walls (2 cm in) or above its ceiling; every window has a room or a card; at least half show a room; near level under 17,000 triangles. Its first runs found rooms coming out through the next wall round a corner, beside the entry alcoves and past a side table, all fixed.
- The house tests (8 of 8), the importer and kit compile, the foundation check and the 121 repository tests.
- The house workshop on GitHub doesn't run the rooms check yet: the two workflow steps (rooms check, close-up window photos of c0, c6 and s0) were held back when this merged and wait for a separate yes.

## Not tested

- In Unity or a player: the rooms, the clearer glass and frame time. Cycles closes a sealed room off darker than Unity does, so the window pictures light each room with a 25 W point light 1.4 m in, the same for the old card. In the game the rooms take the street's ambient light.
- The screenshot judge's old-against-new street views (they need the Git LFS street model, which this machine can't download).

Source: original procedural geometry and a drawn palette in `assets/source/houses/v1/houses.py`; no download, no new licence.
