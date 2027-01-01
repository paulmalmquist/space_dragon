# Space Dragon asset checklist

January 1 · [SD-170](ideas/INBOX.md#december-27-2026--judge-every-new-clip-sd-170). [Every scene's newest film, judged again](docs/plans/quality-loop.md#scene-reviews). Rows marked **Asset** in those lists need a better model or picture, so they're for the search for real-looking assets (SD-198). Worst first in each scene: The Hum's skin and light strips, the Dogfight's racer and enemy ships, the helmets, the garden center's parked cars, the afternoon's people and ground, the Playground's dock and houses, and the launch pad. [Vote and measurements](docs/reports/2027-01-01-real-frames/README.md).

December 28 · [SD-170](ideas/INBOX.md#december-27-2026--judge-every-new-clip-sd-170) · N01–N05, N08, H06. [Every scene's newest film, judged](docs/plans/quality-loop.md#scene-reviews). Written and off: the garden center's traffic light lenses, sign letters and the back of its tall sign, and the yard's soft palm shade. Next for the street: trees, ground wear and better parked cars. [Measurements and votes](docs/reports/2026-12-28-clip-review/README.md).

December 28 · [SD-171](ideas/INBOX.md#december-28-2026--town-drive-graphics-defaults-sd-171) · N01–N05. [DAYSTAR Windows views](docs/reports/2026-12-28-town-drive-defaults.md) show clearer lane paint and shadows with scanned asphalt, turf, stucco and inset panes enabled. Recheck the wet gutter in the next residential pass.

December 27 · [SD-168](ideas/INBOX.md#december-27-2026--town-drive-surfaces-on-the-lenovo-sd-168) · N01–N05. The [SKYLIGHT review](docs/reports/2026-12-27-town-drive-surfaces.md) confirmed mapped road grain, turf, finished wall scans, nearby trim and the corrected original glass plane. Signal 03 exposed weak shadow contact on the wet road.

December 27 · SD-151 and SD-155 · [Vehicle comparison](tools/unity/cloud/README.md#compare-moving-vehicles). [All four BEACON views](docs/reports/2026-12-27-beacon/README.md) passed both orders of the blind vote in-game. Measure on the physical GPU before adoption.

December 26 · [Dogfight roll review](docs/reports/2026-12-26-vector/README.md) · SD-086 and SD-103. The reported clip showed the earlier Three.js flight model. Check both Oscar wing mounts in Unity during rolls and zoom before judging the current hull. No asset replacements.

**December 25 · [Asset groups and test routes](TEST_ENVIRONMENTS.md#asset-groups)** · [File index](tools/environments/README.md) · [Evidence](docs/reports/2026-12-25-environments/README.md). H01–H10 and N01–N09 retain their original IDs. Test N06 from the last outdoor footstep to the cabin door closing, then again on reboarding. Compare the [offline sound study](https://github.com/paulmalmquist/space_dragon/blob/cf8e87968decd341f1ca1a3a77f7032b8af082eb/docs/reports/2026-12-25-town-drive-audio/README.md) separately. No look, layout or player approval changed.

**Start with the view from the computer.** When the crash interrupts the SOS, can the player recognize home, find the backyard and get back inside without an arrow?

[Production priority 5](ORDER_OF_OPERATIONS.md#5-environment) · [Home walkthrough](docs/REFERENCE_HOME_VIDEO.md) · [Neighborhood map](docs/world/NEIGHBORHOOD_MAP.md) · [How to make and export assets](docs/ASSET_PIPELINE.md)

**December 18, 2026 · [SD-020 and SD-024](ideas/INBOX.md#home-and-neighborhood-asset-reviews-december-18-2026).** Modeling the house and neighborhood is confirmed. The review order below is proposed. We have footage and a separate Town Drive study. The [browser house tour](docs/reports/2026-12-18-house-tour.md) shows an estimated layout. H01–H07 await Paul’s layout, art and release review.

**December 21, 2026 · SD-148.** The owner requested private recordings from all eight Unity scenes. For H01–H07 and N06 the next evidence is the live house route, boarding, steering and recovery. See the [capture guide](tools/phase0/capture.md). No footage received and no change to asset approvals.

**December 24, 2026 · [SD-151](docs/decisions/2026-12-24-assets-without-review.md).** Paul handed over the look review for anything not on the protected list. [The asset night shift](docs/plans/ASSET_NIGHT_SHIFT.md) decides those, and their **Look** entry says "night shift" with a link to the pictures. Layout, the family and earlier choices stay protected. Paul subsequently delegated the dragon spaceship’s nightly appearance studies only. The playable dragon stays as chosen.

## First review to prepare

Show Paul the **same three views** as a reference frame, a rough model and a third-person game view. Use plain shapes first so moving a wall is cheap. Where the footage misses an angle, show the nearest view and mark what we guessed.

1. **From the desk.** Can you recognize the sectional, stairs and way out? Borrow the filmed workstation's details, keeping the computer downstairs for the story.
2. **From the patio door.** Do the posts, fan, pool fence and open grass line up? Can you see where the pod landed without the camera going through the door?
3. **Looking back from the yard.** Is the way in obvious? Walk back with a sidekick. Repeat after the first installation so the player can see what changed.

Paul can reply in one sentence, for example, *Keep the stairs, move the sofa back, and make the patio opening wider.* We record each decision against the affected items. Approval of the stairs leaves the sofa and opening under review. No form or full reshoot is needed.

## Review queue

Show one short clip and matched views per group. **Layout** records Paul’s judgment of proportions and placement. **Look** links to the night shift pictures for delegated art and records Paul's judgment for protected items. **Game** records a passed test in the connected Unity player. Replace each open entry with a dated link to the decision or test. List exceptions by ID.

| Group | What to show | Layout | Look | Game |
| --- | --- | --- | --- | --- |
| A · H01–H06 | [Computer → patio → pod → back inside](docs/reports/2026-12-18-home-light.md) | In review | Open | Browser walk tested · Unity pending |
| B · H07–H10 | [Kitchen, hall, garage, drive and front entry](docs/reports/2026-12-18-launch-and-street.md) | In review | Open | H07–H09 connected in browser · Unity player pending · H10 open |
| C · N01–N06 | Court, water view, gate and return home | Open | Open | Open |
| D · N08–N09 | Home Depot exterior, parking, crossing and aisle 55 | Source in Unity | Open | Review from the van and on foot |
| SD-086 · dragon spaceship, study only | [Before and after](https://github.com/paulmalmquist/space_dragon/tree/ship-gallery/ship) | Original anatomy and sockets | [Delegated study](docs/reports/2026-12-24-ship-lab/README.md) | Off · batch and verify in Unity |
| SD-151 · N01, N04–05 and N08–09 street props | [Five paired Blender views](docs/reports/2026-12-27-street-props/README.md#pictures) | Same places and sizes | [night shift](docs/reports/2026-12-27-street-props/README.md) | Mailbox, bin, street light and garden center fence on, white fence off · Unity pending |
| SD-151 · H02–03 furniture and stock traffic SUV | [Five paired Blender views](docs/reports/2026-12-24-night-shift/README.md#pictures) | Unchanged | [night shift](docs/reports/2026-12-24-night-shift/README.md) | Off · [game views judged](docs/reports/2026-12-27-beacon/README.md) · physical speed check pending |
| SD-151 · Dogfight enemy fighter, traffic sedan and van | [Three paired Blender views](docs/reports/2026-12-24-night-shift-two/README.md#pictures) | Same sizes | [night shift](docs/reports/2026-12-24-night-shift-two/README.md) · fighter design PROPOSED | Off · [game views judged](docs/reports/2026-12-27-beacon/README.md) · physical speed check pending |

### Group A checklist

- [x] [Derive two playable floors](docs/reports/2026-12-18-space-blocks.md) from the outline. Verify areas, all 16 destinations and both porch connections.
- [ ] Confirm the first-floor openings, the stair direction, the upstairs hall and the front roofline against the house before replacing the practice layout.
- [x] Identify the [walkthrough views](docs/REFERENCE_HOME_VIDEO.md) and [existing layout](src/game/drive/reference-house.json).
- [x] [Walk out and back in the browser story](docs/reports/2026-12-18-first-contact.md) and verify the saved scan survives a reload.
- [ ] Compare the three rough views with Paul. Record what to keep or change by ID.
- [ ] Finish the agreed shapes. Show the walk in both directions under story lighting.
- [ ] Record Paul’s visual decision and link the tested campaign build. Check the return after Continue.

## House register

Times refer to the [saved walkthrough](docs/REFERENCE_HOME_VIDEO.md). **Study** means the [estimated downstairs layout](src/game/drive/reference-house.json) or [Town Drive interior](unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Meshes/home-interior.glb) offers a starting point. **Opening** means a placeholder or interaction exists in [First Contact](unity/SpaceDragon/Assets/SpaceDragon/Editor/FirstContactProject.cs). **Reference** means a detail still needs a model or a match check.

| ID | Asset and source | What we have | Next check |
| --- | --- | --- | --- |
| H01 | Ground floor, walls and openings · 00:50–01:27 | [Full outline](docs/reports/2026-12-18-space-blocks.md) · measured perimeter, estimated openings | Align the floor, door heights and outside grade with a standing hero. Walk both routes before detailing. |
| H02 | Computer, desk and shelves · 00:17–00:25 | Opening · staged downstairs | Match the built-in desk silhouette. Keep the screen readable and the SOS interaction reachable. |
| H03 | Sectional, TV, stair rail and landing · 00:42, 01:13–01:16 | Browser model | Compare the sofa back against the stairs from seated and standing height. Leave a clear turn for the camera. |
| H04 | Patio opening, shade and sill · 01:23–01:27 | Opening and reference | Check the frame width and light change. Cross both ways without catching a foot or losing sight of the hero. |
| H05 | Covered patio, fan, posts and chairs · 01:27–01:38 | Browser model | Match the roof depth and post spacing. Keep the yard visible between them. |
| H06 | Lawn, pool, mesh fence, boundary, planting and pod site · 01:30–01:38 | Browser model and story placement | Keep a clear landing patch and path around the pool. Check the pod reveal, scan, return and changed dragon. |
| H07 | Dining area, kitchen and tile · 01:10–01:21 | Browser model · estimated opening | Compare the cabinets and chair backs with the video. Walk back through the door beside the TV. |
| H08 | Hall, threshold and garage · 00:50–01:04 | Browser model · estimated turn | Check the overhead sectional door, bicycles, shelves and clear path from kitchen to driveway. The side door stays closed. |
| H09 | Front elevation, porch, entry and drive · street study | Two-storey tour study · roof and facade estimated | Check the arch, open door swing and vehicle clearance from the street. Test the front walk in both directions. |
| H10 | Upstairs, stair turn and landing · 00:17–00:50 | [Walkable upper floor](docs/reports/2026-12-18-space-blocks.md) · 1,042 sq ft | Confirm the loft, baths and two front rooms, then the landing sightline and window. |

## Neighborhood register

Drive times come from the [original phone movie analysis](docs/reports/2026-11-01-town-drive-reference-road-assets.md), separate from the [saved driving clip](assets/reference/environments/car-driving/README.md). Use the [corrected route](docs/decisions/2026-10-31-town-drive-map-proportions.md) for turns and [map evidence](docs/reports/2026-10-31-town-drive-map-proportions.md) for proportions. The [Unity lab](unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Generated/TownDrive.unity) is a reuse candidate. Its prior Web tests cover that lab only.

| ID | Asset and source | What we have | Next check |
| --- | --- | --- | --- |
| N01 | Court, driveways, gutters and stop control · 00:10–00:20 | [Browser street study](docs/reports/2026-12-18-launch-and-street.md) and [separate driving model](unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Meshes/home-neighborhood.glb) | Check the white post, hydrant, boundary wall and curb. Verify both approaches before joining the driving route. |
| N02 | Neighboring roofs, stucco, beds and setbacks · 00:10–00:20 | [Surface study](docs/reports/2026-11-01-town-drive-surface-art.md) · house placements estimated | Vary rooflines and setbacks enough to spot home on the return trip. Keep the story neighbor fictional. |
| N03 | Lake edge, lawns, royal and fan palms, hedges · 00:35, 02:15, 04:15, 06:00 | Four mapped lakes and [editable plants](assets/source/town-drive/reference-v004/README.md) | Identify the recognizable water view. Check repeated dark crowns, shadows and distance changes in motion. |
| N04 | Collector, island, gate arms, posts, fence and markings · 00:35, 00:50–01:05 | [Gate approach and live guidance](docs/reports/2026-12-18-town-drive.md) | Leave the court, turn right, then left to the gate, then right onto the main road. Check paint begins at the proper junction. |
| N05 | Main road, dashed lanes, medians and sidewalk · 02:15–03:00 | [Road paint, broken rain film and gutters](docs/reports/2026-12-18-town-drive.md) | Keep turns legible at driving speed. Label the lab’s invented return connector as a design choice. |
| N06 | Family van, cabin and arrival point · H09 and N01 | [Two cockpit views](docs/world/REFERENCE_LOG.md#nr-11--minivan-cockpit) and [Unity cabin](docs/reports/2026-12-19-native-immersion.md#inside-the-minivan) | Compare the parked and powered dash, seat, driver sightline and wheel rotation on hardware. |
| N07 | School arrival kit · [NR-04 and NR-05](docs/world/REFERENCE_LOG.md) | Named destinations · exterior references pending | When selected, give the school one recognizable approach and an original playable interior. Test arrival and departure. |
| N08 | Storefronts and parking · [NR-02, NR-03 and NR-06–08](docs/world/REFERENCE_LOG.md) | Home Depot facade and parking bay in Unity | Check signage from Jog and the walking line across the lot. The turn-in is staged. |
| N09 | Home Depot nursery and covered aisle · [NR-10](docs/world/REFERENCE_LOG.md#nr-10--garden-center-walkthrough) | [Original C# geometry, audio and fragment](docs/reports/2026-12-18-unity-journey.md) | Compare shade, flowers, tank, trolley and yellow bags. Verify that a new player finds the shelf. |

## How an asset reaches the game

Copy this list into the working notes for each new asset or group. The team maintains it. An idea can start with a sentence or sketch. A video can inform many IDs. Keep one source for a repeated prop and record its uses.

- [ ] **Capture.** Record ID, purpose, owner wording or clip and timestamp, creator, usage rights and credits. Mark what was observed, estimated or invented for play. Link any existing model before making another.
- [ ] **Block out.** Save a versioned editable source in meters. Compare the shape in neutral light against the reference and a character. Show the approach and reverse view. Record Paul's layout decision and any exceptions.
- [ ] **Finish.** Add materials, moving parts and the few details visible from play. Compare daylight, shade and the intended story lighting. Export a fresh candidate for review, preserving the previous version.
- [ ] **Review in context.** Place the candidate in a Unity test scene. Show the reference beside the matching player view and a short uncut pass. Record Paul's exact keep, revise or defer decision for this revision. Give deferred work a reason and a return trigger.
- [ ] **Test the route.** In the [target Windows Unity player](docs/decisions/2026-11-15-unity-native-lukes-playground.md), check scale, collisions, camera, companion path, interaction, shadows and distant detail. Exercise the affected mission, save, quit and Continue. Compare frame time, memory and loading on the same device and route before and after. Link a [verification receipt](docs/templates/VERIFICATION_RECEIPT.md).
- [ ] **Promote and recheck.** Put the chosen revision and dependencies in the campaign, preserve Unity metadata, rebuild and repeat the route. Record the build, result and rollback revision. Only then mark **Game** as passed. A release decision is separate.

Use the [asset pipeline](docs/ASSET_PIPELINE.md) for storage. Keep raw video and frame boards outside Git and the player. Keep editable work in `assets/source/local/` and candidate exports in `assets/game/local/` until selected. Record both files and the import destination under `unity/SpaceDragon/Assets/SpaceDragon/` in the receipt. [SD-052](docs/decisions/2026-10-30-town-drive-detail-override.md) already permits the real estimated layout and derived assets in Town Drive reviews. These creative checks add no new permission step for that lab.

## Decisions and revisions

Append a row for each review. Cite a dated [inbox note](ideas/INBOX.md) or review record. Silence leaves a decision open. If something changes, preserve the previous verdict, reopen the affected checks and retest shared connections. Moving H04 affects H01 and H05 clearance. N03’s palm materials keep their decision.

| Date and IDs | Revision and evidence | Paul’s decision | Game result and next action |
| --- | --- | --- | --- |
| 2026-12-28 · SD-172 · TD-27, TD-28 | [10 houses and 5 street cars made in Tripo](tools/tripo/README.md), [old beside new](docs/reports/2026-12-28-tripo-town/README.md) | Request, December 28: "Houses and cars in tripio". Offline judge kept 5 houses and 1 car; no look verdict yet | Off. Lenovo: prompt 23, blind readers and frame times decide; `-oldHouses` and `-oldCars` keep the old side |
| 2026-12-28 · SD-169 · TD-25, TD-26 | [18 Florida street houses](assets/source/houses/v1/README.md) built from code, [old beside new on the real map](docs/reports/2026-12-28-town-realism/README.md) | Request, December 28: "Drive time houses don't look real". No look verdict yet | Off. Lenovo: prompt 19 parts G and H, blind readers and frame times decide; `-oldHouses` keeps the old side |
| 2026-12-24 · Dogfight enemy, traffic sedan, traffic van | [Three candidates](docs/reports/2026-12-24-night-shift-two/README.md) | [Delegated look review](docs/decisions/2026-12-24-assets-without-review.md) | All slots at zero. Measure many cars at once on the Lenovo, and watch the fighter in a real chase. |
| 2026-12-24 · H02, H03, traffic SUV | [Five static candidates](docs/reports/2026-12-24-night-shift/README.md) | [Delegated look review](docs/decisions/2026-12-24-assets-without-review.md) | All slots at zero. Verify motion, interaction and scene limits on the Lenovo. |
| 2026-12-19 · N06 | [SD-113 open driver door and center stack](docs/world/REFERENCE_LOG.md#nr-11--minivan-cockpit) | References supplied. Visual approval open. | Compare boarding, roll to a stop and reboarding in the same player. |
| 2026-12-19 · H09, N01–06, N08–09 | [SD-112 street, vegetation, materials, sunlight, vehicles and parking](docs/reports/2026-12-19-native-immersion.md) | Awaiting player capture | Check front step, median, pond edge, van and store approach against existing references in motion. Flag visible repetition or clipping by timestamp. |
| 2026-12-18 · H09, N01, N06–09 | [SD-111 light, vehicle motion, wildlife and reboarding](docs/reports/2026-12-18-unity-immersion.md) | Awaiting native review | Compare entry glazing, wheel contact, birds, cabin sound, fragment light and the return through the same door. |
| 2026-12-18 · H09 and N06–09 | [SD-110 native journey](docs/reports/2026-12-18-unity-journey.md) | Geometry and state checks only. No native art or release approval. |
| 2026-12-18 · H09, N01–06, N09 | [SD-108/109 departure and pickup](docs/reports/2026-12-18-drive-from-home.md) | Direction confirmed. Layout, timing, art and release await review. | Browser practice. Verify on the target machine. Review the garden entrance from the street next. |
| 2026-12-18 · A · H01–H06 | [Walkthrough cues](docs/REFERENCE_HOME_VIDEO.md) and study v1 | Awaiting first layout views | Untested in campaign. Prepare the three matched views. |
| 2026-12-18 · A · H01–H06 | [SD-102](ideas/INBOX.md#play-the-first-minute-while-paul-writes) · [walkable opening](docs/reports/2026-12-18-first-contact.md) | Proportions still estimated. Layout and art awaiting Paul. | Verify the Unity return and compare the three views with the walkthrough. The computer is downstairs for staging. |
| 2026-12-18 · A · H01–H06 | [SD-104 direction](ideas/INBOX.md#photorealistic-surroundings) · [Twilight build](docs/reports/2026-12-18-home-light.md) | Paul liked the earlier improvement and requested more realism. The new lighting, materials, garden and dimensions await review. | Both walks and map reload passed offline. Compare stair and patio proportions with the reference and check the Unity player. |
| 2026-12-18 · A and B · H01–H07 | [SD-104 follow-up](ideas/INBOX.md#another-pass-at-the-house) · [House tour](docs/reports/2026-12-18-house-tour.md) | Layout, art and release open. | Compare the nine views and kitchen return with the video. Check the hall turn before connecting H08. |
| 2026-12-18 · H01–H10 and N01–N06 | [House and Assembly](docs/reports/2026-12-18-space-blocks.md) · [Town Drive](docs/reports/2026-12-18-town-drive.md) | Layout, visual approval and release remain open. |
| 2026-12-18 · A, B and C · H01–H09 and N01 | [SD-105 request](ideas/INBOX.md#four-parallel-tracks-for-the-first-minute) · [opening and front walk](docs/reports/2026-12-18-launch-and-street.md) | Awaiting layout, art and release decisions. | Check the walk in a Unity player. H10 upstairs and the longer drive remain open. |

For a new asset, add a row to the register with the next stable ID. Attach a short receipt with **ID and uses**, **reference and rights**, **editable file and revision**, **export and Unity scene or prefab GUID**, **comparison views**, **dated feedback**, **build and checks**, **rollback** and **next action**. Leave unknowns explicit. For example, a new idea for a light pulsing at the desk belongs with H02 until it becomes a separate reusable effect.

## Morrow · SD-147 · December 28, 2026

Paul selected the [finale artwork](assets/reference/morrow/Morrow.webp). Use the [isolated reconstruction](assets/reference/morrow/Morrow.png) for a single textured Tripo model. The standing pose and completed wing are inferred. Check the barred Heartnote, torn wing panels, four separate limbs and continuous tail against the original before rigging. Record the model ID after generation.
