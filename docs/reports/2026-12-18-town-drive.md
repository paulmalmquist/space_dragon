# Town Drive after rain

December 18, 2026 · [SD-107](../../ideas/INBOX.md#driving-after-the-house) · [Immersion review](../../REVIEW_ENVIRONMENTS.md#what-breaks-the-illusion)

## Drive the same route twice

Open the Town Drive review or its offline HTML in desktop Chromium. Start at the court. Take the first right, left toward the gate, then right onto the divided road. Use WASD or arrows, V to switch between the cabin and the outside view, C to cycle cameras, Q and E to look, M for the full map, R to reset and Escape to pause. Turn on engine and route sounds at the start.

First, pick turns from signs, roofs and water. Repeat from inside the van and use the navigation screen. Stop before the gate. Let traffic pass, reverse, then take the bend slowly. Listen for the difference between revving, accelerating, coasting and returning to the cabin. Check that the navigation arrow, traffic and reflected view follow the van. Make one more pass in reduced motion.

The private drive recording informs materials, planting and spacing. The first minute, particularly 00:12–00:57, shows the change between residential and main roads. Compare later frames around 02:15, 03:11, 04:06, 05:02 and 05:57 for broken paint, wet edges, tree cover and sky. The recording stays outside the game. The mapped exit, compressed main roads and invented return have different levels of geographic fidelity. The neighboring lots and lighting are art direction.

## First breaks found

| Where | What pulled attention away | Change and repeat check |
| --- | --- | --- |
| Court exit | Grass interrupted the road. A post cut through a street name. | Fill the apron and move the blade mount. Stop before the white line and read both street names. |
| Front yards | Repeated roofs and empty grass made distances hard to judge. | Give home an upper floor, vary the planting, group shade trees, hedges and palms, and leave gaps for drives and sightlines. Identify home on the way back. |
| Wet street | Uniform sheen and continuous lines made every road feel the same. | Vary the clear coat and water at the gutter. Leave residential pavement unstriped. Follow the reflections and check for tiling through a turn. |
| Gate | Six fence posts reached into the opposing lane. Paint cut through the bend. | Move the rails clear of both approaches. End the center marking before the fork. Check both lanes on the way in and out. |
| Van | The roof hid the road while reversing. The map and mirror looked disconnected from the world. | Move the chase camera with direction and speed. Use the route on the console, render a rear camera only in the cabin and keep the mirror exposure neutral. Check with passing traffic. |
| Sound | A constant motor tone gave little sense of load. | Drive pitch and level from speed and pedal input, layer tire and wind sound, and filter the cabin. Compare lifting the pedal against applying the brake at the same speed. |

## Evidence and limits

- Run `npm run test:unit` for route paint, wet edges, vegetation clearance, approaches, traffic, camera and audio response. The geometry and simulation tests cannot judge the picture.
- Run `node tools/town-drive-offline/build.mjs` then `node tools/town-drive-offline/check.mjs --full`. The check uses a fresh offline profile, opens attribution, drives with W, checks map movement, changes cameras, pauses, resets and reloads a saved setting. Keep the receipt with the exact HTML tested.
- The Unity simulation completed all five checkpoints in 17,500 ticks with zero contact ticks. The native review includes guidance and wet-road work. The richer browser streetscape and live rear display still need a native visual comparison. Reference builds and headless tests cannot verify Unity lighting, frame time or a physical controller.
- Town Drive has its own save and entry point. The story [homecoming](2026-12-18-space-blocks.md) is playable separately. Next, match the front walk and driveway between the two. Preserve the parked pose, time of day and sound across getting into the van. Review nearby garage interiors, neighborhood activity, distant scenery and foliage transitions at speed before expanding the route.
