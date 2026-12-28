# ECHO Town Drive: signs and street realism

**Reviewed:** December 27, 2026 · **Clip:** [ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-27T08-28-31-433Z-ECHO-Unity-Windows-e8cb95c454fa-town-drive-60fps) (Unity Windows, commit e8cb95c, 10,646 frames at 60 fps, SHA-256 `abeffe08…` matched) · **Asked by:** Paul, December 27 ([decision](../../decisions/2026-12-27-prologue-drive.md)) · **Tracked as:** TD-23, TD-24

**Method.** I read 21 frames of the video itself, from the hall to the return home, and measured the sign geometry in the scene's source (`src/game/drive/world.ts`, `neighborhood-world.ts`, exported to the Unity GLBs). The comparison is against the [MUTCD](https://mutcd.fhwa.dot.gov/) and FDOT practice for urban Florida streets, and against the OpenStreetMap layout from [the town map pipeline](../../../tools/osm_town/README.md). One reviewer, an agent: this is a list of faults to fix, not a playtest or a vote.

## What looks wrong, worst first

| # | Fault | Seen at | Real South Florida street | Fix | Where |
| ---: | --- | --- | --- | --- | --- |
| 1 | **Street name signs are two to three times real size.** The court's blades are 0.48 m tall and 2.24 to 2.62 m long at 2.9 m. At each checkpoint a 0.94 × 5 m sign stands on both sides of the road at 7.75 m | [1300](frame-1300.jpg), [1420](frame-1420.jpg), [2700](frame-2700.jpg) | Post-mounted blades are 6 in (4 in letters, 25 mph streets) to 10 in tall, about 1 to 1.5 m long with the suffix abbreviated (Ct, Blvd). At signals the name hangs from the mast arm, 18 in tall, over the lanes, once per approach | `DriveSignage.Plan` sizes and places every blade. On the real route: 21 signs and bars, blades 6 to 18 in | Rules done outside Unity. Lenovo swaps the meshes |
| 2 | **No stop sign in view where the guide says "Stop sign".** The court's plate is 0.89 m across, with its bottom about 1.6 m up. The stop line is 0.30 m | [1420](frame-1420.jpg) | R1-1 is 30 in on a one-lane approach, bottom at 7 ft where people walk, at least 2 ft behind the curb. FDOT stop bars are 24 in, 4 ft before the crossing | The plan puts an R1-1, a 24 in stop bar and the cross street's blade on one post. The smaller street stops, and OpenStreetMap stop nodes (279 in the area) can override | Same |
| 3 | **The map isn't the real map.** The four arterial legs are each 515 m, shrunk to 55%, and the way home is an invented road. The dashboard map is a generic grid | [2200](frame-2200.jpg), every frame | Jog, Lantana and Hagen Ranch Road sit 620 m, 1,389 m and 1,134 m (95th percentile) from where the drive puts them. Residential streets already match within 2 to 4 m | Map pipeline built; the Lenovo rebuilds the legs from the mapped streets, and the dashboard draws them | TD-17. Pipeline done, geometry on the Lenovo |
| 4 | **No speed limit signs, and arterial traffic crawls.** The van reads 17 to 32 mph on Hypoluxo and Jog | [2200](frame-2200.jpg) | Speed limit signs after each turn onto a new road; traffic on a 45 mph arterial moves near 45 | The plan adds an R2-1 after each turn. Mapped limits win over the proposed defaults (25 neighborhood, 45 arterial); the map agrees on Hypoluxo, Jog and Hagen Ranch (45) and Green Island Boulevard (25) | Rules done. Traffic speed on the Lenovo |
| 5 | **Arterial edges are unfinished.** Grass meets asphalt with no curb, gutter or sidewalk, and there's no right edge line | [2200](frame-2200.jpg), [10100](frame-10100.jpg) | Curbed, raised medians with planting, curb and gutter at the edges, a sidewalk behind a grass strip, 6 in solid white edge lines and 6 in skip lane lines | Section data already carries curb and sidewalk widths; build them in the road chunks | Lenovo |
| 6 | **Bright white wires.** Overhead lines draw as glowing white strokes against the sky | [2700](frame-2700.jpg), [9620](frame-9620.jpg) | Power and phone lines read as thin dark lines | Darken the line material; fade them with distance | Lenovo |
| 7 | **Signal heads have no back plates.** Five heads hang from one long arm | [2700](frame-2700.jpg) | FDOT signal heads carry back plates with a yellow reflective border, on mast arms | Back plates on the signal model | Lenovo |
| 8 | **Wrong trees and flat lawns.** Wind-bent, savanna-like trees; uniform bright green grass with no beds or edges | [2200](frame-2200.jpg), [10100](frame-10100.jpg) | Sabal, royal and queen palms, live oaks, clipped hedges, mulch beds and St. Augustine lawns with irrigation wear | Swap the canopy library; a lawn material with variation | Lenovo, night shift (TD-16) |
| 9 | **Box cars and a blank billboard.** Parked cars in the lots are low-detail boxes; the billboard is a black panel | [9620](frame-9620.jpg) | — | Switch on the preferred traffic models after their game-view vote (TD-08); put a plain invented ad on the board | Lenovo |
| 10 | **Barricades on the grass.** Orange and white barricades stand on a shoulder with no work zone | [2200](frame-2200.jpg), [9620](frame-9620.jpg) | Barricades only where a closure is signed | Keep them only where a closure needs them | Lenovo |
| 11 | **Sky and haze.** Deep saturated blue with crisp clouds, hard even light and a flat white wall of fog at the end of Jog | [2200](frame-2200.jpg) | A paler, hazier sky near the horizon on a humid afternoon; distance fades gradually | A scanned sky (TD-14) and height fog instead of the wall | Lenovo |
| 12 | **Houses all alike.** One-storey pale stucco with orange gable roofs | [1300](frame-1300.jpg) | Hip roofs in barrel or flat tile, a mix of one and two storeys, screened patios, coach lights | House variants | Later, after signs and streets |

## What was fixed outside Unity

- `DriveSignage.cs` (engine-free) plans every sign and stop bar from the route data: stop signs where the smaller street meets the larger one, overhead names at signals, speed limits after each turn, MUTCD sizes and mounting heights, abbreviated suffixes. Six Editor tests and one on the real route pass outside Unity.
- The [town map pipeline](../../../tools/osm_town/README.md) measures fault 3 and will supply the real streets, mapped speed limits and stop signs.

Everything else in the table needs the Unity scene and goes to the Lenovo in [prompt 15](../../plans/astra/15-prologue-drive.md).

## Limits

The source measurements are of the Babylon geometry the Unity scene imports; a Unity-side change made since ECHO would not show here. Frame reading is by eye at 960 × 540. Real-street descriptions are standard practice for urban Florida roads, not a survey of these particular streets; OpenStreetMap tags and Paul's own references decide where they differ.

## Lenovo

### Map and driving rules, December 27

**VERIFIED** on Windows against the Town Drive sources in `29930e7f`, unchanged in `9b6c6687`. The local OpenStreetMap snapshot was taken at 22:47:51 UTC. Rebuilding the filtered layout from the same raw download and exporting again produced the same v002 data. The raw download and layout stayed outside Git.

- All 11 checks passed. No address tags or school features remained. The two fictional stops were at least 1,205.9 m from the 18 excluded sites. No additional private deny list was supplied.
- The 2,932 roads cover 543.32 km, with 87 traffic signals and 279 stops. Of 19,086 buildings, 44 have a mapped height. Limits cover 19.8% and lane counts 21.2% of the full road network by length.
- The five connected legs measured 22,306.8 m before corner rounding, an estimated 1,314.62 s of travel. The playable route is 22,296.86 m. All 26 spans met the 3 m target. The worst p95 was 2.75 m on an access lane. Jog measured 1.06 m, Hagen Ranch 0.63 m and Hypoluxo 1.54 m at worst. The new route skips Lantana. Invented road fell from 37.16% to 0 m.
- Python 3.14 ran 20 OSM tests. The .NET 8 runner passed 26 state and smoothness cases and 144 journey cases, including both pickups and all three manual buckles. The first journey run outside the checkout could not find fixtures. Moving its test output under `artifacts/` resolved all 82 setup failures. These counts exclude the Unity Editor.

#### TD-18 · Sources by street

For the December 27 snapshot, I checked the 548 directed edges from `drive.itinerary` against all 56 exported sections. **Tag** uses the mapped road segment. **Street** uses the speed covering the longest tagged distance under that street name. **Default** uses the December 27 [road class table](../../../tools/osm_town/osm_town.py). Lane counts are for the direction of travel. The exporter in `tools/osm_town/drive.py` halves the count on two-way roads, rounds down and keeps at least one lane. Different sections of one street can have different values. These values describe the simulation. Actual posted limits have not been surveyed.

| Street | Speed in mph and source | Lanes and source |
| --- | --- | --- |
| Access lanes | 15 or 35 default | 1 default |
| Adonis Drive | 25 default | 1 default |
| Cairnwell Drive | 25 default | 1 default |
| Green Island Boulevard | 25 tag | 1 default |
| Green Island Terrace | 25 default | 1 default |
| Hagen Ranch Road | 45 tag or street | 1 tag |
| Hypoluxo Road | 45 tag or street | 3 or 4 tag |
| Jog Road | 45 tag or street | 2 default or 3–5 tag |
| Le Chalet Boulevard | 30 or 40 tag, 40 street | 1–3 tag |
| Starpass Court | 25 default | 1 default |
| Theresa Road | 30 tag | 1 tag |
| Thornhill Boulevard | 25 default | 1 default |

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL. To reproduce, follow [Export and compare the playable route](../../../tools/osm_town/README.md), then run `python -m unittest discover -s tests -p test_osm_town.py`, `dotnet test tools/unity/town-drive-statetest -c Release` and `dotnet test tools/unity/town-journey-tests -c Release` from the checkout.

### Unity on the Lenovo

**IMPLEMENTED** in STARDUST `29429360`. The mapped afternoon has its own save, a dashboard drawn from the route, voice and picture cues, two errands, two fictional schools and three belts. `SD_TOWN_MAP=v001` keeps the ECHO trip. Replacement signs are on by default. Only v002 defaults to `SD_TOWN_FIXES=edges,wires`. Use `SD_TOWN_FIXES=0` and `SD_TOWN_SIGNS=0` for the baseline.

**VERIFIED** in Unity 6000.6.7f1 on Windows. Run `tools/unity/run-town-drive-tests.ps1 -EditorPath <pinned Editor>`. The first run on `9b6c6687` passed 171 of 172 cases. The paint test expected exact equality after a material property block round trip. The test now checks all four channels to 0.000001 at all three levels of detail. The second run on `adf7c18d` [passed all 172](https://github.com/paulmalmquist/space_dragon/blob/145b6f7f/docs/reports/2026-12-27-echo-street-review/README.md). Neither run changed paint or shaders. Separate Story edits and generated Editor changes were present.

**VERIFIED** in the Windows player at `90d79efe`. [Mom drove home after both errands, both pickups and three unassisted buckle clicks](https://github.com/paulmalmquist/space_dragon/blob/f1f4c905/docs/reports/2026-12-27-echo-street-review/README.md). The driver covered the first leg, then used the approach shortcut on later legs. In the first minute including the walk p95 was 9.886 ms, worst 24.221 ms and none exceeded 33 ms. Over all 61,074 measured gameplay frames there were ten such hitches in driving, worst 130.755 ms. The long trip still needs investigation.

**REVIEWED** in seven fixed cabin views on the mapped route with `SD_TOWN_SIGNS=1`. The stop face and bar fit the approach at 9 m, the 45 mph plate is legible at 14 m and the overhead name fits below the signal at 22 m. All four new street props imported. Human play and release approval remain outstanding.

**VERIFIED** on a repeat with the same METEOR player. For TD-01, start the clock at the first moving vehicle sample, 22.33 s into the rehearsal. The signs-only minute had six frames over 33 ms, worst 40.27 ms. With the two winning changes the repeat had p95 8.70 ms, slowest 1% mean 12.38 ms and worst 20.15 ms. Across 57,928 measured intervals the repeat peaked at 31.90 ms. There was a later focus pause at a pickup. The result varies between runs. The difference does not establish a speedup from the art.

**REVIEWED** in [blind pairs on v002](https://github.com/paulmalmquist/space_dragon/blob/483107a5/docs/reports/2026-12-27-echo-street-review/README.md#mapped-street-timing-and-blind-review). Both AI readers scored 10/10 on calibration and passed the controls. The full set won five of seven views. Road edges and dark wires won separately. Plates, planting, closure barriers and fog stay off. This leaves a direct vote against the ECHO film open.

**New to play** — Mom can now leave home, run both errands, pick everyone up and buckle all three children before driving home. Run `Play Space Dragon.cmd -All` and choose 9. Use Space or F when the tongue reaches the glow. This rehearsal has its own save.

**NOT TESTED** by a human player. The automated Windows trips used approach shortcuts. The uninterrupted route passed in simulation in 1,563.7 s.

### STARDUST · both 60 fps Windows films

| Windows film | Duration | What to watch |
| --- | ---: | --- |
| [ECHO trip on v001](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/STARDUST-Unity-Windows-29429360f692-town-drive-60fps.mp4) | 177.43 s | Street at 23.17 s, store at 49.42, aisle pickup at 106.07 and back to the road at 175.92 |
| [Mom’s afternoon on v002](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-26-56-373Z-STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps/STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps.mp4) | 165.32 s | Groceries at 43.77 s, soil at 72.27, first pickup at 98.82, second at 131.10 and home at 161.30 |

**VERIFIED** on Unity 6000.6.7f1 with `tools/phase0/run-windows.ps1 -Scenes FrontDoor,TownDrive,LukeArena,Dogfight`. STARDUST `29429360f6929e2dc3f7e1c02925f60a810c4589` passed 172 Town Drive EditMode tests and 15 scene acceptance cases. The native Windows journey passed separately, with 8,341 frames at 30 fps. Use `python tools/clip/lenovo.py <route> --revision 29429360f6929e2dc3f7e1c02925f60a810c4589 --out <fresh-folder> --width 960` once with `town-drive` and once with `town-afternoon`. No sign or street overrides. The recordings have 10,646 and 9,919 frames respectively, 960 × 540 with stereo Unity GameVoices at 48 kHz. Both passed the build, motion, sound and clock checks. The published LFS hashes match the local movies. The movies omit long road sections. The afternoon driver used the approach shortcuts and completed the five stops, all three unassisted buckle actions and the return without writing the story save. The live frame times above were measured separately.

**REVIEWED** the 15 planned signs and markings on v001 and 33 on v002 by log count, with sampled road and pickup views. The legacy trip keeps the dragon part in the aisle. In the afternoon the garden errand is ordinary. The two pickup sites use generic icons and stand-ins. The recorded guide explains the glow, and three clicks and chimes match the reactions at 106.87, 110.47 and 139.15 s. The final cue confirms arrival home. Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL.

**NOT TESTED** by a human player or in a blind comparison of the entire trip against ECHO. The long recordings are fixed-step captures. The later SUNBEAM surface trial is outside this build.

See the [Lenovo evidence](https://github.com/paulmalmquist/space_dragon/blob/265f9f6d/docs/reports/2026-12-27-echo-street-review/README.md) for the two measured minutes and the [30-second street preview](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-stardust-2942936-town-preview/town-drive.mp4).
