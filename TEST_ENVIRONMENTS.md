# Space Dragon · Test environments

**Oscar Cockpit · SD-197.** In a current Windows build use the diagnostic menu (`-All`, item 11), F8 at the title, or `-oscarCockpit`. Trial unlocks the chart without granting rewards. Check the [helm actions](docs/plans/OSCAR_ACTIONS.md) and compare against [player evidence](docs/reports/2026-12-29-oscar/README.md).

**December 27 · The [master list](docs/plans/MASTER_LIST.md) is the one list of play and review environments, with their standards and gaps.** Paul retired the overlapping registers (D10): this page keeps only its commands and hand checks.

**Identify the player** · [Unity video gallery by scene](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips) · [Build and save guide](REVIEW_ENVIRONMENTS.md). Match scene, platform, code word and revision. Three.js and Babylon.js are references. Use Unity WebGL for web media and Unity Windows on hardware for lighting, materials and frame timing.

**First run** · Launch Space Dragon Story with Play Space Dragon.cmd. The -All menu is for diagnostics. Start from the picture, follow the signal and return home. Close and reopen the game. Continue after sunrise and check the saved map. Quit mid-scene and resume without a second reward. [Runbook](tools/phase0/README.md) · [How to update this list](tools/environments/README.md)

The combined Story player has a generated title and all eight scenes. Seven standalone Windows programs keep their own checks. Setup generates the three traversal scenes. Every box below is a test to perform. The [evidence log](docs/reports/2026-12-25-environments/README.md) keeps source checks separate from live play.

[Native routes](#native-routes) · [Asset groups](#asset-groups) · [Home and town](#home-and-town) · [Campaign](#campaign) · [Practice](#practice) · [Cross-scene checks](#cross-scene-checks) · [Completion](#completion)

## Native routes

Use disposable saves. Run a clean build and check the actual Unity test count, the timed route and a separate private capture for every scene. Check controls, camera, collision and sound at player height. Keep practice rewards isolated.

### 1 · First Contact

[House · yard · Assembly](unity/SpaceDragon/Assets/SpaceDragon/Generated/FirstContact.unity) · [Route receipt](docs/reports/2026-12-21-phase-0/FirstContact.md) · 423 assigned files

Player target under `unity/SpaceDragon/Builds/` · `Windows/SpaceDragon.exe`

- [ ] Start at the desk, interrupt launch night, then take the full sequence. Reach the patio and pod from both starts without clipping or an arrow.
- [ ] Scan once and return inside. Reload the map, then complete Space Blocks. Quit and reload again. Expect one discovery, one installation and one note.
- [ ] Walk the house tour and both floors in both directions. Check furniture clearance, camera and the light change at the patio. Record the missing five-suit checkpoint separately.
- [ ] Hold W and S through resume. Release just S and check that the player stays still. Repeat with A and D when Space Blocks opens, then oppose a key with the stick. Only a fresh press after release should move or select.
- [ ] In Space Blocks, choose the circle and try the triangle outline. Only the circle should float back. Correct it immediately and check the hint clears. Repeat with keys, Less motion and Archive. Replay must leave the installation and note counts unchanged.
- [ ] Open the pod while holding a direction. Release, miss once and aim at Diamond. Hold right through the answer. Check the return walk waits for a fresh press. Repeat with Less motion and a controller. At 320 × 180, read the retry hint and click each choice with measurements enabled.
- [ ] At 320 × 180 and 640 × 240, read the opening and return hints. Toggle F3 before and after installation. Open Walk and return. Check that the title never opens Walk, that Pause scrolls to the last setting, and that Help, Lift together and Put away are reachable in Space Blocks and Archive. Repeat at 1280 × 720.
- [ ] Hold W while opening Walk. Use the stairs and switch views before releasing. The floor and marker must follow the buttons without drifting, including after switching windows. Turn both floors in Overview at 320 × 180, 390 × 844 and 1280 × 720. Keep the whole floor above the controls. At the porch, check the return from Pause and from installation.
- [ ] Put Space Blocks away. Step back and ask for directions once. Walk back manually, reopen and put away again. Step away. One press should face the bin and the next should move together. Keep fitted blocks and hints across a reload. Check Archive replay separately.
- [ ] In a disposable test profile, interrupt a Space Blocks save. Restore storage between focus loss and suspension, then reload before a normal quit. Repeat in the opposite order. Keep the fitted block and hint without a second pod reward.
- [ ] Play chapter one from the title to bed, once by itself and once by hand (docs/plans/astra/12-play-the-first-night.md). Listen to every voice. Note the frame rate of each scene. The older checks above run with -storyOff.

### 2 · Town Drive

[Front door · van · aisle 55](unity/SpaceDragon/Assets/SpaceDragon/TownDrive/Generated/TownDrive.unity) · [Route receipt](docs/reports/2026-12-21-phase-0/TownDrive.md) · 2435 assigned files

Player target under `unity/SpaceDragon/Builds/` · `TownDriveWindows/TownDrive.exe`

- [ ] Run all 17 views from the hall. Board, wake the dash, steer and brake. The wheel clears the sightline, mirrors move correctly and road noise changes inside.
- [ ] Take the court, gate and main road in chase and cabin views. Check the turn, lake, traffic, curb contact and parking at driving speed.
- [ ] Cross to the garden center, find aisle 55 by sight, collect once and reboard. Return to Jog Road. Verify traffic resumes and the piece does not duplicate. No install here.
- [ ] In chase view at 16:9 and 4:3, turn both ways and look out with Q and E. Keep the lane and van visible. Stop, check each side, then reset mid-turn while paused. Compare steady mode (M) and cabin view. In square and 9:16 windows, check both sides for clipping and recenter while paused.
- [ ] Hold W and press Space to follow the path to aisle 55. Release and check the walk continues. Try F and the pointer too. A fresh W press takes over, and Stop holds still. Collect only at the shelf. Pause on the return, reboard and replay without a second find.
- [ ] Pause at home, on the road and in the garden at 320 × 180, 390 × 844 and 1280 × 720. Check the save notice and Steady camera. Route guide or Assist must toggle without resuming. Select New drive, repeat at the same spot and cancel. Keep the original progress.
- [ ] Drive at 320 × 180, 640 × 240 and 1280 × 720. Check the street and signal beside Pause, the stop sign before the first turn, the gap in traffic and the parking prompt. Toggle F away from the store. Reverse near stopped traffic and check the heading when guidance returns. Read a temporary-save warning alongside a prompt. Repeat in the cabin.
- [ ] On a disposable trip, interrupt the aisle pickup or road save. Restore storage before pausing or quitting after reboarding. Reload at the same checkpoint with one piece and the guide off. A newer save or backup must stay untouched.
- [ ] Hold W during the last second of parking. Stay at the van until release. Try A and D together, release one, then both. Check that a new press moves immediately, Q and E together give no turn, and Space starts follow. Repeat after pausing and on the return to the road.

### 3 · Luke’s Playground

[Playset · swing · rooftop](unity/SpaceDragon/Assets/SpaceDragon/Playground/Editor/LukePlaygroundScene.cs) · [Route receipt](docs/reports/2026-12-21-phase-0/LukePlayground.md) · 82 assigned files

Player target under `unity/SpaceDragon/Builds/` · `Playground/Windows/LukePlayground.exe`

- [ ] Sprint past the desk, grab, swing and release. The landing stays visible and momentum carries through release.
- [ ] Miss a tether on purpose, recover and land on the house roof. Return with sparks. Compare the same jump in Relay Run. Use Arena for the climbable wall.
- [ ] Reload with sparks after a broken primary. Try a reset with a newer backup. Keep both copies, show the warning and leave the current sparks alone.
- [ ] Resize from widescreen to square and tall windows. Click below the panel to look. Pause mid-swing and read the controls, then cancel a reset.

### 4 · Luke’s Arena

[Ability course · ring · stealth yard](unity/SpaceDragon/Assets/SpaceDragon/Playground/Editor/LukeArenaScene.cs) · [Route receipt](docs/reports/2026-12-21-phase-0/LukeArena.md) · 91 assigned files

Player target under `unity/SpaceDragon/Builds/` · `Arena/Windows/LukeArena.exe`

- [ ] Climb and recover from a miss. In the ring, press T near Dad for a throw and farther away for a stun. Check that the two cues are distinct.
- [ ] Enter the stealth yard. Dad stops at the gate. Confirm quiet takedown, warning, safe retry and pickup. Keep the vault as a future station.
- [ ] Combine two visits with all five pickups. Reload with a course star and no invented time. Clear the stars, save from the older visit and verify the clear survives.
- [ ] At 16:9 and 9:16 check the longest wave cue with Dad nearby. Click the view to look, then pause. Keep the controls and both clear options inside the window.

### 5 · Relay Run

[District · bridge · return flight](unity/SpaceDragon/Assets/SpaceDragon/Playground/Editor/RelayRunScene.cs) · [Route receipt](docs/reports/2026-12-21-phase-0/RelayRun.md) · 91 assigned files

Player target under `unity/SpaceDragon/Builds/` · `RelayRun/Windows/RelayRun.exe`

- [ ] Collect three signals and swing under the bridge. Climb to the summit, pause and reload. All signals persist in practice only.
- [ ] Board the dragon and fly home missing every ring. Check that the goal stays visible across the camera switch and the practice save never grants a campaign reward.
- [ ] Reload a rooftop save with a missing signal. Recover an intact backup or keep only the real signals. Flight and gate scores require all three signals and the receiver.
- [ ] In a narrow window, click the play view, release the mouse, then board from the rooftop button. Check the flight prompt wraps without losing the boost cue.

### 6 · Dogfight

[Oscar · weapons · repair](unity/SpaceDragon/Assets/SpaceDragon/Dogfight/Generated/Dogfight.unity) · [Route receipt](docs/reports/2026-12-21-phase-0/Dogfight.md) · 581 assigned files

Player target under `unity/SpaceDragon/Builds/` · `DogfightWindows/SpaceDragonDogfight.exe`

- [ ] Check the selected hull and two wing mounts from chase and cockpit views. Roll, dodge, hit with both lasers, charge breath, take damage and repair while steering.
- [ ] Spell under live flight control. Verify target, hit and repair cues with a reduced HUD and no autopilot. Check sustained combat p95 below 33 ms outside capture.
- [ ] Run SD-095 separately on WebGPU and WebGL2. Compare the 11-case baseline, 20 selected cases and four event checkpoints against the matching backend. Check framing separately.
- [ ] Check the Unity Dogfight stamp first. Tap Q then E separately in chase view, steer through each roll and repeat with zoom engaged mid-roll. Watch the wing and travel turn the same way with a level horizon and a clean exit. Repeat with the controller, reduced motion and after a pause.

### 7 · Launch Lab

[Pad · flight sequence · skip](unity/SpaceDragon/Assets/SpaceDragon/LaunchLab/Generated/LaunchLab.unity) · [Route receipt](docs/reports/2026-12-21-phase-0/LaunchLab.md) · 85 assigned files

Player target under `unity/SpaceDragon/Builds/` · `LaunchWindows/SpaceDragonLaunch.exe`

- [ ] Watch the insert and live Timeline. Try early skip, pause, resume and replay. Test missing video. The live fallback reaches the handoff without losing input.
- [ ] Compare launch pose, speed and sound at the transition. Measure handoff cost separately from steady flight.
- [ ] Use reduced motion at 640 × 360 and 800 × 600. Keep the dragon in view with and without stats. Pause before and after a skip. Skip should disappear during handoff and stay hidden in flight.

### 8 · Orbit Lab

[Additive scene · steering · replay](unity/SpaceDragon/Assets/SpaceDragon/LaunchLab/Generated/OrbitLab.unity) · [Route receipt](docs/reports/2026-12-21-phase-0/OrbitLab.md) · 70 assigned files

Player target under `unity/SpaceDragon/Builds/` · `LaunchWindows/SpaceDragonLaunch.exe`

- [ ] Enter from Launch Lab by watching and skipping. Wait for readiness, then assert one control transfer with continuous velocity, pose and camera.
- [ ] Steer, boost, pause and replay. Confirm orbit is visible in its own take, with a separate timing sample and the same build ID as launch.
- [ ] Hold A and D through the cut or resume. Release just one, then repeat with W and S and a key against the stick. Fly straight until all are released. Check the prompt clears and a fresh turn and boost work after replay.

## Asset groups

3339 unique tracked files in 43 groups. Counts include scripts, settings, source records and comparison assets. Shared files appear once here. Scene assignments identify where to retest a change. They do not establish runtime use. The [offline index](tools/environments/README.md) lists individual files.

For each affected group, check rights and source, scale, pivots, collisions, material and sound at player distance, reverse travel, performance and rollback. Preserve metadata. Respect [protected items](docs/decisions/2026-12-24-assets-without-review.md).

- [ ] **Assembly & travel sound** · 2 · FirstContact, LaunchLab
- [ ] **Build stamp & what’s new** · 6 · FirstContact, TownDrive, LukePlayground, LukeArena, RelayRun, Dogfight, LaunchLab, OrbitLab
- [ ] **Campaign memory** · 6 · FirstContact, TownDrive, RelayRun
- [ ] **Chapter one, The Hum** · 152 · FirstContact
- [ ] **Cloud export** · 1 · FirstContact, TownDrive, Dogfight
- [ ] **Combat sound** · 18 · Dogfight
- [ ] **Combat, HUD & hazards** · 114 · Dogfight
- [ ] **District & signals** · 6 · RelayRun
- [ ] **Export index** · 3 · FirstContact, TownDrive, LukePlayground, LukeArena, RelayRun, Dogfight, LaunchLab, OrbitLab
- [ ] **Flight models & wings** · 29 · Dogfight
- [ ] **Flight reference** · 14 · Dogfight
- [ ] **Flight sound bank** · 13 · Dogfight, LaunchLab
- [ ] **Garden center & pickup** · 128 · TownDrive
- [ ] **Houses & departure** · 427 · TownDrive
- [ ] **Launch & playback** · 30 · LaunchLab, OrbitLab
- [ ] **Launch inserts** · 4 · LaunchLab, OrbitLab
- [ ] **Night-shift fighter, off** · 11 · Dogfight
- [ ] **Night-shift furniture, off** · 35 · FirstContact
- [ ] **Night-shift switches** · 61 · FirstContact, TownDrive, Dogfight
- [ ] **Night-shift traffic, off** · 29 · TownDrive
- [ ] **Opening & house** · 76 · FirstContact
- [ ] **Orbit handoff** · 4 · LaunchLab, OrbitLab
- [ ] **Orbit scenery** · 32 · Dogfight
- [ ] **Oscar hull & equipment** · 252 · Dogfight
- [ ] **Planting & wildlife** · 122 · TownDrive
- [ ] **Playset & movement** · 5 · LukePlayground, RelayRun
- [ ] **Pod comparison** · 16 · FirstContact
- [ ] **Pod, SOS & projection** · 7 · FirstContact
- [ ] **Roads & crossings** · 104 · TownDrive
- [ ] **Shared movement & avatar** · 35 · LukePlayground, LukeArena, RelayRun
- [ ] **Shared renderer & instrumentation** · 6 · FirstContact, TownDrive, LukePlayground, LukeArena, RelayRun, Dogfight, LaunchLab, OrbitLab
- [ ] **Signal & suit sound bank** · 24 · FirstContact
- [ ] **Stealth & assistance** · 8 · LukeArena
- [ ] **Story title, saves & scene changes** · 17 · FirstContact, TownDrive, LukePlayground, LukeArena, RelayRun, Dogfight, LaunchLab, OrbitLab
- [ ] **Suit sound bank** · 6 · FirstContact, LukeArena
- [ ] **Surfaces & lighting** · 1317 · TownDrive
- [ ] **Town comparison** · 36 · TownDrive
- [ ] **Town scene & journey** · 61 · TownDrive
- [ ] **Traffic & pedestrians** · 45 · TownDrive
- [ ] **Traversal comparison** · 10 · LukePlayground, LukeArena, RelayRun
- [ ] **Van & cockpit** · 62 · TownDrive
- [ ] **WebGL chapter files** · 1 · FirstContact
- [ ] **Windows gameplay recording** · 4 · FirstContact, TownDrive, Dogfight

## Home and town

- [ ] **H01 · Ground floor, walls and openings** · FirstContact — Align the floor, door heights and outside grade with a standing hero. Walk both routes before detailing.
- [ ] **H02 · Computer, desk and shelves** · FirstContact — Match the built-in desk silhouette. Keep the screen readable and the SOS interaction reachable.
- [ ] **H03 · Sectional, TV, stair rail and landing** · FirstContact — Compare the sofa back against the stairs from seated and standing height. Leave a clear turn for the camera.
- [ ] **H04 · Patio opening, shade and sill** · FirstContact — Check the frame width and light change. Cross both ways without catching a foot or losing sight of the hero.
- [ ] **H05 · Covered patio, fan, posts and chairs** · FirstContact — Match the roof depth and post spacing. Keep the yard visible between them.
- [ ] **H06 · Lawn, pool, mesh fence, boundary, planting and pod site** · FirstContact — Keep a clear landing patch and path around the pool. Check the pod reveal, scan, return and changed dragon.
- [ ] **H07 · Dining area, kitchen and tile** · FirstContact / TownDrive — Compare the cabinets and chair backs with the video. Walk back through the door beside the TV.
- [ ] **H08 · Hall, threshold and garage** · FirstContact / TownDrive — Check the overhead sectional door, bicycles, shelves and clear path from kitchen to driveway. The side door stays closed.
- [ ] **H09 · Front elevation, porch, entry and drive** · FirstContact / TownDrive — Check the arch, open door swing and vehicle clearance from the street. Test the front walk in both directions.
- [ ] **H10 · Upstairs, stair turn and landing** · FirstContact — Confirm the loft, baths and two front rooms, then the landing sightline and window.
- [ ] **N01 · Court, driveways, gutters and stop control** · TownDrive — Check the white post, hydrant, boundary wall and curb. Verify both approaches before joining the driving route.
- [ ] **N02 · Neighboring roofs, stucco, beds and setbacks** · TownDrive — Vary rooflines and setbacks enough to spot home on the return trip. Keep the story neighbor fictional.
- [ ] **N03 · Lake edge, lawns, royal and fan palms, hedges** · TownDrive — Identify the recognizable water view. Check repeated dark crowns, shadows and distance changes in motion.
- [ ] **N04 · Collector, island, gate arms, posts, fence and markings** · TownDrive — Leave the court, turn right, then left to the gate, then right onto the main road. Check paint begins at the proper junction.
- [ ] **N05 · Main road, dashed lanes, medians and sidewalk** · TownDrive — Keep turns legible at driving speed. Label the lab’s invented return connector as a design choice.
- [ ] **N06 · Family van, cabin and arrival point** · TownDrive — Compare the parked and powered dash, seat, driver sightline and wheel rotation on hardware.
- [ ] **N07 · School arrival kit** · Future arrival rehearsal — When selected, give the school one recognizable approach and an original playable interior. Test arrival and departure.
- [ ] **N08 · Storefronts and parking** · TownDrive — Check signage from Jog and the walking line across the lot. The turn-in is staged.
- [ ] **N09 · Home Depot nursery and covered aisle** · TownDrive — Compare shade, flowers, tank, trolley and yellow bags. Verify that a new player finds the shelf.

## Campaign

The Passenger comes first. The garden center remains extra. Five off-Earth worlds have five slots each. Mission names, parties, later sequence and secret outcomes are test scenarios wherever the source is still open. A test slot does not authorize a story change.

### Earth

- [ ] **[CH01](docs/story/storybook/README.md) · The Hum** · mixed · First Contact · house and yard — Follow the signal from the living-room computer to the pod. Check five suit reveals and distinct first flights without requiring five simultaneous players.
- [ ] **[CH02](docs/story/storybook/README.md) · The Passenger** · mixed · Mission rehearsal · grocery — Find the bread-aisle hiding spot, soothe the passenger and hear the SOS answered. Return home and verify translation survives reload.
- [ ] **[CH03](docs/story/storybook/README.md) · Space Blocks** · mixed · Mission rehearsal · preschool — Distinguish the familiar blocks, gum up a built robot and Unplug it. Replug it without creating a rescue or duplicating the Builder Bugs.
- [ ] **[CH04](docs/story/storybook/README.md) · Rooftop Stars** · proposed · Mission rehearsal · school roof — Tether to the familiar skylight, wait for the shield and return with the star map. Check that the ledge allows a safe retry.
- [ ] **[CH05](docs/story/storybook/README.md) · Heavy Haul** · proposed · Mission rehearsal · warehouse — Brace the pod with planted boots and guide it down the rolling stairs. Release and recover the grip without losing the pod.
- [ ] **[CH06](docs/story/storybook/README.md) · Parking Lot Chase** · proposed · Mission rehearsal · parking lot — Use the cart-return roof cue to steer toward the wings. Resume the chase after a wrong turn and install the wings only once.
- [ ] **[CH07](docs/story/storybook/README.md) · Countdown** · proposed · Mission rehearsal · fictional test site — Climb with flight restricted, follow the gauge cues and get to shelter. Check that missing the first cue leaves a safe path to the engine.
- [ ] **[CH08](docs/story/storybook/README.md) · Across the Street** · proposed · Mission rehearsal · garden — Use Splat on the built alligator. Recover the Bridge without an alley-oop and check its installation on return.
- [ ] **[EARTH-GC](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Garden-center recovery** · mixed · Town Drive · van and garden center — Drive from the house, recover the piece and return. Keep its role and position open so the rehearsal cannot replace the grocery opener.
- [ ] **[CH09](docs/plans/STORY_TO_BUILD_HANDOFF.md) · The Answer** · mixed · Dragon Hangar → Dogfight Lab — Complete assembly, fly the Builder Bug rings and enter the street encounter. Only the pilot steers and the crossing waits for the SOS decision.
### Travel

- [ ] **[CH10](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Crossing** · mixed · Quiet Room · Lantern Rock — Compare ordinary boost with universe crossing. Check the color inversion, frozen clock and sound restoring color without advancing another mission.
- [ ] **[LANE-P1](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Gravel Run** · proposed · Dogfight Lab · asteroid field — Track the Sweeper by roar and release a star-swift from a gold fighter. Enter the bazaar with all five Market Moon slots intact.
- [ ] **[LANE-P2](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Fog** · proposed · Dogfight Lab · nebula — Follow the roar echo through fog. Check the awakened wingmate responds to a turn and the passenger recognizes the destination.
- [ ] **[LANE-P3](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Hatchlings and the Shardstorm** · proposed · Dogfight Lab · escort — Dislodge a grappling drone, see its captive fly clear and clip a crystal. The sound should signal contact without ending the run.
- [ ] **[LANE-P4](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Sweeper Picket** · proposed · Dogfight Lab · squadron — Break through the fighters to the shielded gunship. Check three wingmates fly in support and the freed creatures leave safely.
- [ ] **[LANE-V1A](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Temptation** · proposed · Mission rehearsal · Forge beacon — Complete the beacon without five active characters. Resume after the Bridge is taken and check the crossing is unavailable while the Viera lane stays open.
- [ ] **[LANE-V1B](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The long lane** · proposed · Dogfight Lab · net — Cut four anchors, revisit one and confirm the net opens once. Keep the encounter outside Viera’s five mission slots.
- [ ] **[LANE-V1C](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Waystation and Drift** · proposed · Mission rehearsal · convoy — Wake the band, dock with a drifting ship and free its pilot. Reload and check the rescued ship joins the tow only once.
- [ ] **[LANE-V1D](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Battle of the Mooring Ring** · proposed · Dogfight Lab · Barge — Break the grapple arms and watch the convoy separate safely. Confirm the route into Farport opens without an extra planet.
### Market Moon

- [ ] **[P1-M1](docs/story/worlds/P1_MARKET_MOON.md) · Bells in the Gold** · proposed · Mission rehearsal · outer bazaar — Launch the visor scout, replay and rebuild a stall, then Ask a stand-in. Reload with one bell keepsake. Require the family play gate before M2.
- [ ] **[P1-M2](docs/story/worlds/P1_MARKET_MOON.md) · The Lantern** · proposed · Arena vault → docks — Shield the stealth route, reverse a hold and tip both pans. Check the sorting crab emerges, the vault stays open and the wand wakes one merchant.
- [ ] **[P1-M3](docs/story/worlds/P1_MARKET_MOON.md) · The Canal Gates** · proposed · Twin link course → sluices — Separate the twins at a gate, share sight and swap banks. Turn all three wheels and revisit to find the ship afloat.
- [ ] **[P1-M4](docs/story/worlds/P1_MARKET_MOON.md) · The Escort** · proposed · Gold Arena → cart route — Let the Collector grab the cart. Free it with Water Rope and shield, then complete the race with every blanket intact.
- [ ] **[P1-M5](docs/story/worlds/P1_MARKET_MOON.md) · The Handshake** · proposed · Mission rehearsal · Great Scale — Free the bell mechanism, give the bell away and check the tide returns. Persist the first stamp and new suit effect through reload.
### Hatchery

- [ ] **[P2-M1](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Cold Nests** · proposed · Gold Arena · nest tree — Scan a nest-sitter and an egg. Wake the bound bird while the cold egg remains unbound.
- [ ] **[P2-M2](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Warm Hands** · proposed · Family Training Grounds · nest — Build a sticky nest and float each rolling egg into it. Verify the helpers become warm-bees and settle at the nest.
- [ ] **[P2-M3](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Hatching Schedule** · proposed · Visor lookout · nesting ring — Compare heartbeat recordings and rebuild the ring. Check the schedule boards go dark and ready nests remain distinguishable.
- [ ] **[P2-M4](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Passenger’s Way** · proposed · Mission rehearsal · nesting cliffs — Follow the familiar song away from the signposted route. Wake the parent and verify the passenger remains with the nest on departure.
- [ ] **[P2-M5](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Listen** · proposed · Quiet Room · Great Gauge — Replay the heartbeats, shelter the nests and wait for the first hatch. Verify warmth returns and Bloom changes the existing ability effects.
### Climbing Spires

- [ ] **[P3-M1](ORDER_OF_OPERATIONS.md) · Silent lift** · proposed · Mission rehearsal · lift shaft — Spot the repeating lift and record its occupant. Check the climb remains available while the rescue is unresolved.
- [ ] **[P3-M2](ORDER_OF_OPERATIONS.md) · Wind ascent** · proposed · Playground · exposed climb — Chain climbing, vault and tether above an updraft. Miss a ledge and recover without losing the last safe perch.
- [ ] **[P3-M3](ORDER_OF_OPERATIONS.md) · Tower echo** · proposed · Quiet Room · resonators — Compare a saved pattern to the tower, then strike the resonators in order. Confirm the gust returns and frees a sky-ray.
- [ ] **[P3-M4](ORDER_OF_OPERATIONS.md) · Rescue line** · proposed · Playground · high ledges — Anchor the rescue line and have the partner cross. Interrupt the approach and confirm both can rejoin from a safe ledge.
- [ ] **[P3-M5](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Great Turbine** · proposed · Mission rehearsal · summit — Pause at the overlook without penalty, then ring the last pattern. Verify the winds return and Gale enables a glide.
### Forge Ring

- [ ] **[P4-M1](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Gold Hands** · proposed · Gold Arena · workshop — Scan the gold hands and release a shipwright. Reload the workshop and check the freed helper is available only once.
- [ ] **[P4-M2](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · By Hand** · proposed · Mission rehearsal · foundry — Work the bellows manually at uneven intervals. Check the salamanders emerge unharmed and the forge warms.
- [ ] **[P4-M3](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Blueprints** · proposed · Visor lookout · shipwrights’ hall — Reveal the familiar design and wake the shipwright. Verify Song-breath restores color without committing to a dragon origin.
- [ ] **[P4-M4](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Strike Run** · open · Dogfight Lab · trench — Follow turn calls and free the fire-sprites in the draft trench route. Confirm the last sentry opens access to the fire.
- [ ] **[P4-M5](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The First Fire** · proposed · Gold Arena · Certainty Engine — Use the tether, shield and goo to release the chains. Confirm the fourth dragon wakes and Ember changes effects on the same controls.
### Viera

- [ ] **[V1-M1](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Landfall and Outfitters’ Row** · proposed · Mission rehearsal · Farport — Land with the dragon asleep and Ask the outfitters about their craft. Check their answers differ and travel through the Quiet opens.
- [ ] **[V1-M2](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Departure Halls** · proposed · Mission rehearsal · terminal — Question the stalled board and help travelers finish their goodbyes. Verify the terminal changes without mandatory reading.
- [ ] **[V1-M3](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Rest Garden** · proposed · Quiet Room · Heartnote — Listen beneath the note, shelter the Hush, then sing and rest. Verify the Bridge returns and the dragon wakes without a microphone requirement.
- [ ] **[V1-M4](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Great Launch and Last Hold** · proposed · Dogfight Lab → Gold Arena — Free ships held at launch, then locate the living scale. Verify only gold takes hits and the Heartnote can be released.
- [ ] **[V1-M5](docs/story/CAMPAIGN_STRUCTURE.md) · Final Landing** · confirmed · Mission rehearsal · new home — Finish Viera’s fifth slot. Save, exit and continue in the new home with 25 off-Earth missions complete and no sixth planet.
### Earth · secret act

- [ ] **[E2-M1](docs/story/CAMPAIGN_STRUCTURE.md) · The last frame** · mixed · Campaign Harness · postcredits — Keep the return off the normal map before the credits. In a separately unlocked save, revisit the SOS and reveal Earth in the final frame.
- [ ] **[E2-M2](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Steer by him** · proposed · Dogfight Lab · return lane — Follow the Lodestar through the drones and descend toward the familiar street. Preserve Viera as home.
- [ ] **[E2-M3](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The same day** · proposed · Mission rehearsal · changed street — Compare the familiar dusk with the changed street, free a neighbor and revisit. Verify the rescued state persists without a fixed elapsed-year requirement.
- [ ] **[E2-M4](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The neighbor’s garden** · proposed · Mission rehearsal · garden reprise — Approach the garden again and verify the built robots now help. Use the Hush’s rest to reach home safely.
- [ ] **[E2-M5](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Let time pass** · mixed · Mission rehearsal · living room — Wait at the choice without a timer. Release the hold, replay only earned keepsakes and verify the path to both endings without personal likeness assets.
- [ ] **[END-A](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · Let Them Grow** · proposed · Campaign Harness · ending replay — Choose the grown ending and return to Viera. Reload and check the archive retains the result and the other ending can still be reached.
- [ ] **[END-B](docs/story/SPACE_DRAGON_FRONT_TO_BACK.md) · The Long Way** · proposed · Campaign Harness · ending replay — Choose the restored childhood and check that time moves. Replay both paths and verify neither ending overwrites the other.
## Practice

- [ ] **[LAB-CORE](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Campaign Harness** · proposed · Campaign Harness — Seed a mission, change days, interrupt the save and replay a reward. Ensure the last valid save loads and the reward exists once.
- [ ] **[LAB-FRONT](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Continue and practice** · proposed · Campaign Harness · front door — Start from the title, select a mission and quit mid-objective. Continue at the correct point and leave practice with story rewards unchanged.
- [ ] **[LAB-PARTY](docs/story/CAMPAIGN_STRUCTURE.md) · Party limits** · mixed · Campaign Harness · roster — Test a leader with one sidekick and an optional support member. A fourth member must stay outside the active party and only one character receives direct control.
- [ ] **[LAB-RECALL](docs/plans/astra/5-story-memory.md) · Campaign memory** · proposed · Campaign Harness · saved facts — Load an older save and compare synthetic histories. Ensure help never becomes an Offer, keepsake dates persist and clock rollback cannot duplicate a reward.
- [ ] **[LAB-DOJO-1](docs/plans/DADS_DOJO_BRIEF.md) · Move Theater** · proposed · Dad’s Dojo — After separate approval, replay each move at normal and slow speed. Check the planted foot, contact pose and return to ready.
- [ ] **[LAB-DOJO-2](docs/plans/DADS_DOJO_BRIEF.md) · Sparring Ring** · proposed · Dad’s Dojo — Replay a scripted feint and defense twice. Compare window timing and confirm only the gold shell receives contact.
- [ ] **[LAB-DOJO-3](docs/plans/DADS_DOJO_BRIEF.md) · Standoff Line** · proposed · Dad’s Dojo — Hold through a feint, release on the real attack and compare with early release. Only the correct timing should add to the chain.
- [ ] **[LAB-DOJO-4](docs/plans/DADS_DOJO_BRIEF.md) · Hallway Advance** · proposed · Dad’s Dojo — Advance through six turrets and return a deflection. Review the shot path, walking pace and target power-down.
- [ ] **[LAB-DOJO-5](docs/plans/DADS_DOJO_BRIEF.md) · Gauntlet** · proposed · Dad’s Dojo — Alternate Push, Pull and a planted Grip in a mixed encounter. Check that an interrupted chain always returns control.
- [ ] **[LAB-VAULT](docs/plans/STORY_TO_BUILD_HANDOFF.md) · The vault** · proposed · Luke’s Arena — After the play gate, enter through the vent. Compare visible and shielded approaches to a vision cone and recover after detection.
- [ ] **[LAB-SHIELD](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Shield and bubble** · proposed · Family Training Grounds · Maria’s range — Shield a moving partner, carry a passenger in the bubble and release one held dummy with the wand. Verify the second stays held.
- [ ] **[LAB-GOO](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Goo and Unplug** · proposed · Family Training Grounds · Luna’s sandbox — Compare slippery and sticky stripes on the same prop. Splat a built robot, unplug and reconnect it with no rescue credit.
- [ ] **[LAB-VISOR](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Scan, Ask and Rebuild** · proposed · Family Training Grounds · Lyla’s lookout — Compare a built robot with a bound one. Check the sleeper is visible only in gold and a replay ghost guides a single rebuild.
- [ ] **[LAB-TWINS](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Twin link** · proposed · Family Training Grounds · separated gates — Separate the twins, share sight, swap within the area and slip a hold. Check swapping cannot bypass an area boundary.
- [ ] **[LAB-FLIGHT](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Suit flight and holds** · proposed · Family Training Grounds · flight course — Try all five flight styles on the same route. Trigger sidekick help and free a held partner by touch. Keep launches out of Earth missions.
- [ ] **[LAB-LEARNING](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Learning Stop Bench** · proposed · Learning Stop Bench — Try each letter and number stop independently and with hints. Both paths should progress once and only unaided solutions may count toward mastery.
- [ ] **[LAB-DRAGON](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Assembly and wake** · proposed · Dragon Hangar · LaunchLab — Install each piece twice. Check a single new note and light change, then wake the dragon and fly the school rings.
- [ ] **[LAB-PLATES](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Plate transition** · open · Dragon Hangar · LaunchLab — Sweep the armor slider both ways under matched views. Check rig, pivots and propulsion stay aligned at the endpoints and halfway.
- [ ] **[LAB-SONAR](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Feeding and roar** · proposed · Dragon Hangar · LaunchLab — Feed one treat and test roar against a hidden obstacle. Check one inventory change and an echo that reveals its direction.
- [ ] **[LAB-GOLD-1](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Tidy-bot** · proposed · Gold Arena — Do the tidying by hand and verify a canal otter emerges. Reload and confirm the same rescue cannot be counted twice.
- [ ] **[LAB-GOLD-2](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Scales** · proposed · Gold Arena — Escape the hold, tip both pans and verify the sorting crab leaves the shell unharmed.
- [ ] **[LAB-GOLD-3](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Prompter** · proposed · Gold Arena — Ignore the route cue and check that a valid alternate path remains. Inspect the shell after the encounter and verify the release persists.
- [ ] **[LAB-GOLD-4](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Lock-keeper** · proposed · Gold Arena — Listen for the tick, block the slam and free a held partner. Revisit the gate and check the rescue persists.
- [ ] **[LAB-GOLD-5](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Collector** · proposed · Gold Arena — Wait for the claw sweep, allow a grab and break the hold. Confirm cargo never disappears while the cart is stopped.
- [ ] **[LAB-GOLD-6](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Stand-in** · proposed · Gold Arena — Use Ask and compare a stand-in with a long-bound merchant. Check that ending the imitation does not falsely count the merchant as awake.
- [ ] **[LAB-QUIET](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Sound and color** · proposed · Quiet Room — Compare silence, boost and roar in one area. Watch moths scatter, reload restored color and measure frame time while the effect runs.
- [ ] **[LAB-SONG](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Family chord** · proposed · Quiet Room — Use button input to play the chord and rest. Check that unhurried input works with the microphone off.
- [ ] **[LAB-GALLEY](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Walk, cook and share** · proposed · The Galley — Gather without combat, follow a picture recipe and hand off an item from the bag. Reload and verify ingredients and item were each consumed once.
- [ ] **[LAB-REHEARSE](docs/plans/STORY_TO_BUILD_HANDOFF.md) · One complete recovery** · proposed · Mission rehearsal — Leave home, follow a familiar clue, solve the obstacle, retrieve and install the piece. Revisit and verify one Core word and one keepsake.
- [ ] **[LAB-LADDER](docs/plans/STORY_TO_BUILD_HANDOFF.md) · World progression** · proposed · Campaign Harness · world ladder — Complete five slots, revisit a changed location and resume the next lane. Verify one stamp, one power change and no extra slot for travel.
- [ ] **[LAB-REPLAY](docs/plans/STORY_TO_BUILD_HANDOFF.md) · Home replay** · proposed · Campaign Harness · archive — Enter and leave the remembered living room. Confirm the real save is unchanged and the flip-book contains only earned cards.
- [ ] **[LAB-NIGHT](docs/plans/STORY_AND_LEVEL_TESTS.md) · Night Watch** · proposed · Mission rehearsal · Farport — Only after its separate play and approval gates, compare walking and running, then check freed visitors join the watch instead of disappearing.

## Cross-scene checks

These are the 24 review questions, linked to current test targets or comparison routes. The [original menu](REVIEW_ENVIRONMENTS.md) includes older prototypes. The current campaign order above takes precedence.

- [ ] **R01 · First Contact** · Browser story and offline file — Follow the signal to the pod, return with the scan and find the next destination with sound off. Track the five suit introductions separately in the browser prototype.
- [ ] **R02 · Map and travel** · Story map plus Town Drive — Pick a pictured destination, leave home, arrive and return. The family, objective and route must stay consistent across the changes of scene.
- [ ] **R03 · Mission rehearsal** · Two reusable mission presets — Start before pickup, carrying, installed and next day. Play The Passenger first. Keep prototype recovery presets separate and verify one reward per installation.
- [ ] **R04 · Full campaign** · Campaign saves by act and planet — Play Earth in order. Finish one five-mission planet, then a different mission on the next world. Check all 25 off-Earth slots and the decision to stay on Viera.
- [ ] **R05 · Family and suits** · Generic rigs and five concept cards — Turn each character in daylight and room light. Switch clothes, armor and poses. Check eyes, hands, proportions and whether a power reads from across the room.
- [ ] **R06 · House and backyard** · First Contact → House tour — Review H01–H09. Compare the kitchen, hall, garage, porch and yard with the walkthrough. Check the story route in both directions and the new rooms in Walk around.
- [ ] **R07 · Neighborhood and van** · Town Drive and street study — Walk and drive N01–N06 from the court to the gate. Check turn direction, lake, palms, passengers and traffic. Stop at the curb and resume on foot.
- [ ] **R08 · Destinations and planets** · Destination scene presets — Use one arrival route to compare school and shop entrances, N07–N08. Reuse it to test alien terrain, landmarks and sightlines from ground and air.
- [ ] **R09 · Movement and camera** · Walk around and Playground — Run, brake, pivot, jump, swing, release, climb and land. Test a missed grab, a low rail and the patio door with keyboard, controller and reduced motion.
- [ ] **R10 · Suit powers** · Arena and individual ability tests — Test rocket flight, shield, tether, goo and scan against the same obstacle. Confirm aim, feedback and recovery.
- [ ] **R11 · Family teamwork** · Arena sidekick and home companion — Control one leader. Ask a partner for help, outrun them, miss a jump and try again. The companion should catch up, clear the door and contribute to the goal.
- [ ] **R12 · Ground encounters** · Luke’s Arena — Try stealth, warnings, dodge, a proposed parry, paired moves and a safe retry. A player who misses every timing cue should still have a way through.
- [ ] **R13 · Dragon workshop** · Inspector and assembly checkpoints — Compare the projected design with the selected hull at family scale. Check cockpit access, wings and sockets. Install one part, reload and hear its new note once.
- [ ] **R14 · Flight and landing** · Launch, Orbit and flight labs — Use an assembled practice save. Board, take off, enter orbit, bank, roll, boost, land and exit on foot. Check the horizon, heading and single active camera.
- [ ] **R15 · Space combat and repair** · Dogfight lab and combat presets — Lock a missile, fire lasers and breath, spot incoming fire, collect salvage and repair. Compare cues with the HUD reduced. Test live spelling while steering.
- [ ] **R16 · Tunnel Run** · Dedicated handoff preset — After both flight modes work, rehearse Dad rolling out at speed and taking control in the tunnel. Preserve direction, momentum and targets throughout the switch.
- [ ] **R17 · Story and dialogue** · Opening and scene drafts — Replay a scene with temporary lines, silent captions or no dialogue. Look for where the player understands the SOS and chooses to help. Keep story drafts editable.
- [ ] **R18 · Cinematic transitions** · Launch to Orbit rehearsal — Compare watching, skipping, pausing and resuming the same launch. End with identical pose, speed, music, objective and control. Compare live and video versions.
- [ ] **R19 · Music and sound** · Opening audio and Ableton review — Solo the SOS, footsteps, ambience and dialogue. Compare the broken phrase, each new part and the answer. Follow each character’s instrument as it becomes a synth.
- [ ] **R20 · Learning and assistance** · Scanner help and spelling practice — Use two learner profiles. Try shapes, letters, reading and arithmetic with repeat, hints and guided completion. Keep the same reward and record independent mastery separately.
- [ ] **R21 · Save and recovery** · Checkpoint tests and offline reload — Use disposable saves before pickup, while carrying, during install and after the reveal. Try damaged and unavailable storage. Verify one reward, the right objective and no practice leakage.
- [ ] **R22 · Art and asset approval** · Asset checklist and inspectors — Compare authorized reference, rough model, Blender export and game view. Record scale, collision, rights, version and approval separately for layout, look and gameplay.
- [ ] **R23 · Device and comfort** · Native build and browser comparison — Repeat one route on the family PC with keyboard and a physical PlayStation controller. Test disconnect, captions, contrast, input remapping and motion. Track frame times and coaching separately.
- [ ] **R24 · Build and release** · Review register and automated checks — Show revision, scene, platform, receipt and last check. Test clean install, upgrade, long play, rollback, credits and private asset exclusions. Retire stale shortcuts only after replacement checks.

## Completion

- [ ] **Native evidence** — Run the three-launch Story rehearsal, build and boot the seven standalone players serially, time all eight routes, inspect all eight separate captures and finish both Dogfight browser paths.
- [ ] **First family play** — Open journey, Arena with Dad and Dogfight from a closed desktop. Keep actual observations private. Fix first-run problems before adding presentation.
- [ ] **Continue** — Resume the correct mission after restart, interrupted save and upgrade. Repeat pickup, installation and assistance without duplicate progress, practice leakage or false mastery.
- [ ] **Campaign** — Exercise the approved route from the opening through Viera. Play Market Moon M1 before M2. Revisit rescued machines and confirm persistent changes. Resolve draft content before treating it as required.
- [ ] **Quality** — Check no forced reading, no fail state, safe assistance, controls, accessibility, sound parity, stable frame times, collision, camera and licensed content in the candidate.
- [ ] **Release readiness** — Rehearse clean install, upgrade, recovery and rollback privately. Resolve blocking defects and record evidence for the exact build. Release authority stays separate.
