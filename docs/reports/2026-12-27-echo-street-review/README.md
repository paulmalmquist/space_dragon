# ECHO street review

The [original ECHO review](https://github.com/paulmalmquist/space_dragon/blob/defc97d5bc6f5ba9a5dc8b15c5b43ff558cb3adc/docs/reports/2026-12-27-echo-street-review/README.md) ranks the faults in the old movie.

## Lenovo

**IMPLEMENTED** The route, sign plan, dashboard and pickup sequence are integrated locally at `29930e7f`. Standalone v002 uses the mapped afternoon. `SD_TOWN_MAP=v001` selects the original. Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) under ODbL. Raw data and the working layout stayed outside Git. No Google imagery or personal reference material was used.

**VERIFIED** All 11 layout checks passed. Exporting twice produced identical bytes. The layout has 2,932 roads over 543.32 km, 87 traffic signals, 279 stops and 19,086 buildings, of which 44 have a mapped height. Speed data covers 19.8% of roads and lane data covers 21.2%. Other values use estimates. All 18 education sites were filtered out. The nearest separation from either generic placeholder is 1,205.9 m. Neither addresses nor school features survived the filter. No private deny list was provided.

All five legs connected. The initial mapped path was 22,306.8 m with a 1,314.62 s estimate at mapped or default speeds. The rounded v002 drive measures 22,296.86 m over 26 spans. All 26 met the 3 m target. Invented distance fell from 37.16% to **0 m**.

| Street | v001 p95, m | Worst v002 span p95, m |
| --- | ---: | ---: |
| Jog | 620.35 | 1.06 |
| Lantana | 1,388.79 | Not traversed on the new route |
| Hagen Ranch | 1,134.33 | 0.63 |
| Hypoluxo | about 8 | 1.54 |
| Worst v002 span, an access lane | — | 2.75 |

The OSM suite passed 20 cases, Town state 26 and Town Journey 144. A continuous engine-free drive exposed a tie at a lane merge. Both drivers stopped forever after errand two. Giving one driver priority at an exact tie let the trip finish all five arrivals in 1,563.7 simulated seconds with no shortcuts and three automatic buckles. A separate replay used three manual buckles and four optional skips. The tests use disposable progress.

**NOT TESTED** Family play and release readiness.

### Local EditMode rerun

**VERIFIED** All 172 Town Drive EditMode cases passed in Unity 6000.6.7f1 on Windows at `adf7c18d`, using `tools/unity/run-town-drive-tests.ps1 -EditorPath <pinned Editor>`. At `9b6c6687`, 171 passed and the traffic paint check failed on an exact color comparison after a material property block round trip. The rerun checks each channel to within 0.000001, including alpha, at all three levels of detail. Rendering code was unchanged. The shared checkout had separate Story edits and generated Editor changes. This check covers the Town Drive assemblies only.

I regenerated v002 from the same local December 27 download and matched the complete JSON data. The 20 Python tests and 26 state tests passed again. In the first isolated journey rerun, 82 cases could not find the fixture tree under the temporary folder. Putting the test output under the checkout resolved those setup failures and all 144 passed. Player timing and the two movies remain separate.

### TD-18 · Sources by street

For the December 27 snapshot, I checked the 548 directed edges from `drive.itinerary` against all 56 exported sections. **Tag** uses the mapped road segment. **Street** uses the speed covering the longest tagged distance under that street name. **Default** uses the December 27 [road class table](https://github.com/paulmalmquist/space_dragon/blob/build/together/tools/osm_town/osm_town.py). Lane counts are for the direction of travel. The [exporter](https://github.com/paulmalmquist/space_dragon/blob/build/together/tools/osm_town/drive.py) halves the count on two-way roads, rounds down and keeps at least one lane. Different sections of one street can have different values. These values describe the simulation. Actual posted limits have not been surveyed.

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

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL. To reproduce, follow [Export and compare the playable route](https://github.com/paulmalmquist/space_dragon/blob/build/together/tools/osm_town/README.md), then run `python -m unittest discover -s tests -p test_osm_town.py`, `dotnet test tools/unity/town-drive-statetest -c Release` and `dotnet test tools/unity/town-journey-tests -c Release` from the checkout.

**Windows films pending at 19:16 ET.** After the 172/172 pass, the shared Unity project was reserved for another local recording queue. No second Editor was started. The [street evidence and test correction](https://github.com/paulmalmquist/space_dragon/commit/41eec346) are on `build/together`. The ECHO route, mapped afternoon, cabin views and uncaptured Phase 0 timings still need the Town Drive Windows build. No cloud run.

### METEOR · first Windows afternoon

**Mom made it home after both errands, both pickups and three unassisted buckle clicks.** The regular player drove the first leg and used its approach shortcut on later legs. This was an automated rehearsal with a disposable save. It did not drive all 22 km continuously. The guide, stops and belt interlock ran in the same session. The last stop was home at 325.24 s. The driver logged PASS at 329.24 s.

Windows Unity 6000.6.7f1, `90d79efe`, build GUID `49a3a7631acf4f2498d0d9db845ce84d`, 1366 × 768. Local run `v002-pass1` used `-phase0Probe -phase0Journey`, `SD_TOWN_MAP=v002`, `SD_TOWN_SIGNS=1`, `SD_TOWN_FIXES=0`. Both measurements below are live, with recording off.

| Sample | Frames | p95 ms | Worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: |
| Standard minute | 8,918 | 9.886 | 24.221 | 0 |
| All measured gameplay | 61,074 | 7.946 | 130.755 | 10 |

The long frames all occurred during driving. The three above 50 ms were 101.313, 130.755 and 57.195 ms. The longest three are worth tracing during a repeat. The build log lists the mailbox, bin, street light and garden fence. This verifies import, not placement or the cost of the props.

**REVIEWED** Seven fixed cabin views from the same player with 33 planned signs and markings. At 9 m the stop face, blade and stop bar fit the approach. The 45 mph plate at 14 m is readable at player size, and the street name at 22 m fits under the signal. The optional road treatments below were on for the picture only. The darker wire is visible against the sky. Repeated angular tree crowns are still conspicuous. No vote is inferred.

![Stop, speed limit, overhead name, road edges, wires, street trees and distance haze](meteor-fixed-views.jpg)

Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright). The fixed views and timed route are separate from the two 60 fps movies.

### Mapped street timing and blind review

**VERIFIED** in the same METEOR `90d79efe` Windows player at 1,366 × 768. GUID `49a3a7631acf4f2498d0d9db845ce84d`, Unity 6000.6.7f1, `-phase0Probe -phase0Journey`, `SD_TOWN_MAP=v002` and `SD_TOWN_SIGNS=1`. Both rehearsals reached all five stops, clicked all three belts without help and returned home. After the first leg, the pilot used the available shortcuts to approach the remaining stops. The full no-shortcut journey was checked separately in simulation. These were automated runs. No scene recording ran during timing.

| First continuous driving minute | Frames | p95 ms | Slowest 1% mean ms | Worst ms | Over 33 ms |
| --- | ---: | ---: | ---: | ---: | ---: |
| Signs only | 9,228 | 9.69 | 16.43 | 40.27 | 6 |
| Signs, edges and wires | 9,687 | 8.70 | 12.38 | 20.15 | 0 |

This minute begins at the first driving sample, 22.33 s into the journey. The standard minute including the walk missed the baseline's cluster of six long frames at 76.26–76.54 s. Four more came around 100 s. On the repeat the standard minute peaked at 28.08 ms. Across 57,928 measured gameplay intervals the repeat peaked at 31.90 ms, p95 8.33 ms. A focus pause was logged later at the girls' pickup. The timed minute was over by then. The repeat met TD-01. One repeat cannot establish that the two visual changes caused the difference.

**REVIEWED** with two independent AI readers. Each scored 10 of 10 in the calibration and passed both controls. Both saw all pairs in both orders. The fixed camera and sign settings were identical on each side. The combined changes won five of seven cabin views. In isolation, road edges including the curbs, gutters and sidewalks won at view 4, and dark wires won at view 5. The signal plates, vegetation and height fog did not win. The closure treatment won one of two comparisons. Those four stay off. This measures changes on v002, not a direct preference for the whole afternoon over the original ECHO movie.

**IMPLEMENTED** in STARDUST `29429360`. Signs default on. Only v002 defaults to `SD_TOWN_FIXES=edges,wires`. Use `SD_TOWN_FIXES=0` for the baseline or `SD_TOWN_SIGNS=0` to disable the replacement signs. The original street and stop plates remain in the source. Baseline and vote telemetry are local under `artifacts/lenovo-quality/v002-pass1` and `v002-vote`. Ballots and images are under `artifacts/lenovo-dec27`.

**NOT TESTED** by human players. Family reaction, physical controller comfort and long-term performance remain open. Tracking updates cover TD-01 and TD-17 through TD-24.

### STARDUST · original Town Drive

**[Watch the 30-second v001 preview](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-stardust-2942936-town-preview/town-drive.mp4)** · Walk out to the van, drive to the garden centre, recover the piece and get back on the road. [Source frames and build](../clips/2026-12-28-stardust-2942936-town-preview/town-teaser.json)

The Windows player at `29429360` passed 172/172 Town Drive EditMode cases, 15/15 scene checks and the full original trip. Both checkpoints fired and the piece was awarded once. The preview uses the prompt 13 clip encoder with ten three-second excerpts from the 8,341 native rehearsal frames and matching stereo game sound at 30 fps. This is separate from the longer 60 fps offline route. Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Microsoft Rocketbox](https://github.com/paulmalmquist/space_dragon/blob/29429360/unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Imported/Sources~/pedestrians/LICENSE-Microsoft-Rocketbox.txt) · [Poly Haven](https://github.com/paulmalmquist/space_dragon/blob/29429360/unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Art/v002/LICENSE.txt).

### STARDUST · both 60 fps Windows films

**New to play** — Mom can run both errands, pick up the girls and Luke, buckle all three children and return home. Choose **9** in `Play Space Dragon.cmd -All`. This is a separate rehearsal save. Space or F latches the belt at the glow.

| Windows film | Duration | What to watch |
| --- | ---: | --- |
| [ECHO trip on v001](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-22-15-962Z-STARDUST-Unity-Windows-29429360f692-town-drive-60fps/STARDUST-Unity-Windows-29429360f692-town-drive-60fps.mp4) | 177.43 s | Street at 23.17 s, store at 49.42, aisle pickup at 106.07 and back to the road at 175.92 |
| [Mom’s afternoon on v002](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T02-26-56-373Z-STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps/STARDUST-Unity-Windows-29429360f692-town-afternoon-60fps.mp4) | 165.32 s | Groceries at 43.77 s, soil at 72.27, first pickup at 98.82, second at 131.10 and home at 161.30 |

**VERIFIED** on Unity 6000.6.7f1 with `tools/phase0/run-windows.ps1 -Scenes FrontDoor,TownDrive,LukeArena,Dogfight`. STARDUST `29429360f6929e2dc3f7e1c02925f60a810c4589` passed 172 Town Drive EditMode tests and 15 scene acceptance cases. The native Windows journey passed separately, with 8,341 frames at 30 fps. Use `python tools/clip/lenovo.py <route> --revision 29429360f6929e2dc3f7e1c02925f60a810c4589 --out <fresh-folder> --width 960` once with `town-drive` and once with `town-afternoon`. No sign or street overrides. The recordings have 10,646 and 9,919 frames respectively, 960 × 540 with stereo Unity GameVoices at 48 kHz. Both passed the build, motion, sound and clock checks. The published LFS hashes match the local movies. The movies omit long road sections. The afternoon driver used the approach shortcuts and completed the five stops, all three unassisted buckle actions and the return without writing the story save. The live frame times above were measured separately.

**REVIEWED** the 15 planned signs and markings on v001 and 33 on v002 by log count, with sampled road and pickup views. The legacy trip keeps the dragon part in the aisle. In the afternoon the garden errand is ordinary. The two pickup sites use generic icons and stand-ins. The recorded guide explains the glow, and three clicks and chimes match the reactions at 106.87, 110.47 and 139.15 s. The final cue confirms arrival home. Map data © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL.

**NOT TESTED** by a human player or in a blind comparison of the entire trip against ECHO. The long recordings are fixed-step captures. The later SUNBEAM surface trial is outside this build.
