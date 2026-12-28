# December 28 · DAYSTAR on the Lenovo

Windows development players on the Lenovo, Unity 6000.6.7f1, built locally. Each movie below uses its own source stamp. The prompt 13 offline recorder checks route order, motion, duration, sound and the picture and audio clocks. Fixed-step recordings are separate from live timings.

## [Town Drive · garden center](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T14-09-55-716Z-DAYSTAR-Unity-Windows-7f781ed92531-town-drive-60fps/DAYSTAR-Unity-Windows-7f781ed92531-town-drive-60fps.mp4)

**VERIFIED** on `7f781ed92531`, player `85ced65df5a64eceaad1840f03183399`. The shared ReviewBuild passed 191/191 Town EditMode and 16/16 scene checks. Both 295-second v001 journeys passed. This take uses the new graphics defaults and stock houses. It contains 10,646 frames at 60 fps with the game mix. Checked the hall, cabin, driving, garden center, dragon piece pickup and return. See [the street comparison](../2026-12-27-meteor/README.md).

## [The afternoon · mapped route](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T14-15-39-681Z-DAYSTAR-Unity-Windows-7f781ed92531-town-afternoon-60fps/DAYSTAR-Unity-Windows-7f781ed92531-town-afternoon-60fps.mp4)

**VERIFIED** on the same DAYSTAR player. The v002 take shows the three pickups and ends at home. All 9,919 frames passed at 60 fps with game sound. No graphics flags were used. The separate graphics pass recorded 84 matched stills and two 330-second runs. The default driving minute measured 7.35 ms p95 against 7.66 ms for the control, with no frames over 33 ms.

## [The Hum · 20-second opening only](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-countdown-1340023/review.mp4)

**BLOCKED** at Day 2 on `1340023a604e`, Story GUID `6c8f8c1840c040f2ab2867f1626dd933`. At frame 20,148 the scene unload called StoryLook.Restore after the key light was destroyed. Writing Light.cookie raised NullReferenceException and the recorder correctly rejected the take with exit 3. The excerpt ends after the tower, well before the error. Verified 1,200 decoded frames at 60 fps and 20 seconds of stereo AAC. This excerpt does not replace the full chapter.

**VERIFIED** 100/100 Unity EditMode tests, all three normal launches, 54/54 movement and camera tests, and the seven street shots through the Story executable. The log showed ground, facades and roadLighting enabled. Excluding the bottom 45 pixels with the build label, the seven images differed from the standalone default views by at most 0.0002 per channel on average out of 255. Both this take and SKYLIGHT log Unity warnings for shared submesh indices. The affected frames I sampled showed no obvious missing surfaces.

## [Dogfight · SUNBEAM and DAYSTAR](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-sunbeam-to-daystar/side-by-side.mp4)

**VERIFIED** on `3bbf18f7bd82`, player `948c88643612491aae167b884eea423b`. All 492 Dogfight EditMode tests passed. The first GRAVITY run had one early read of a zero-width breakup flash. Test fix `8c82113d` waits one simulation tick and checks that the lines are visible before measuring them. The standard prompt 13 path `9f9d1e7e` ran for 30 seconds with no restarts or player errors. Verified 900 H.264 frames and AAC sound. Same input sequence on each side, with differences in the resulting flight path.

## [Boarding · two flights](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-boarding-3bbf18f/boarding.mp4) and [matched returns](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-boarding-3bbf18f/side-by-side.mp4)

**VERIFIED** on `3bbf18f7bd82`. Two departures, one dismantle, one kill and both returns completed. No projected suit positions fell outside the picture across 1,516 capped, 6,529 uncapped and 1,522 recorded samples. The live minutes measured 17.124 and 4.895 ms p95 with zero frames over 33 ms. The camera ratio was 1.024, within the test limit. The dragon briefly obscures the suit as it enters. Projection does not test occlusion.

The original 1,844-frame movie plays straight through at 60 fps. In the comparison the previous motion and sound play on the left. The current suit begins dismantling on frame 472 versus 821. A labeled 349-frame hold at the dock on the right keeps both later returns aligned. Both sides use the same player.

## [Dogfight · Earth light](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-earth-3bbf18f/review.mp4)

**REVIEWED** on path `9f9d1e7e` with and without `-dogfightNewLooks earth` in `3bbf18f7bd82`. The right half shows a brighter atmospheric edge and more detail under the dragon, especially near 2 seconds. The dark sky still reads dark. Verified 900 frames, AAC, zero restarts and no logged player errors. Kept opt-in.

## [Dogfight · movement over Earth](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-travel-3bbf18f/review.mp4)

**REVIEWED** the same 30-second path with `-dogfightNewLooks travel` on the right. Changes are subtle from this angle. Several banks point the camera away from the planet. Verified 900 frames and AAC, with no restarts or player errors. No default change.

## [Dogfight · breakup in combat](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-breakup-3bbf18f/review.mp4)

**REVIEWED** two 30-second excerpts from the reactive pilot on the same player. The standard path scored no kills, so these use `-phase0Route dogfight`. The control reached six kills near 30 seconds and the thin-sparks preview reached five. The timing diverges. This is a gameplay comparison, unsuitable for a pixel-by-pixel verdict on spark width. Both runs completed with no logged player errors. Kept opt-in.

## [Oscar · boost to braking and back](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-thrust-3bbf18f/review.mp4)

**VERIFIED** 900 frames at 30 fps with audio, zero restarts and no player errors. The [input sequence](../clips/2026-12-28-daystar-thrust-3bbf18f/boost.csv) on `3bbf18f7bd82` accelerates at 1 second, brakes at 3 and returns to boost at 4. The second cycle starts at 16 seconds. Both wing trails respond. The log shows boost on at 20 seconds and off at 25 despite continued input through 26. This checks the visual handoff and loss of thrust, not a human audio review.

## [The Hum · complete through Day 2](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28T15-21-20-571Z-DAYSTAR-Unity-Windows-3bbf18f7bd82-the-hum-60fps/DAYSTAR-Unity-Windows-3bbf18f7bd82-the-hum-60fps.mp4)

**VERIFIED after repair** on `3bbf18f7bd82`, player `a6afac5e358747b3aa210cdff83f87c5`. StoryLook.Restore now skips clearing a destroyed key light, while still restoring the pipeline and disposing of the effects. Rebuilt locally, 100/100 Unity checks and three of three Story rehearsals passed. The new capture crossed frame 20,148 into Day 2 without a player exception. All 29 markers verified in the chapter edit, with 10,749 frames at 60 fps and game sound.

Sampled the tower, joined hands, door, pod, suit shots, flight and next-day screen. The hand close-up shows contact and the tower tracks the hand in the shots reviewed. No obvious missing surfaces in those samples. The shared submesh index warnings remain. The earlier chapter failure is resolved.

## [The Hum · movement and framing comparison](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-contact-3bbf18f/review.mp4)

The left side restores `-storyOldMotion touch,heels -storyOldShots heads`. The right side uses the new settings and supplies the sound. Both takes completed through Day 2 on the same fixed player. The tower marker moved from frame 1,099 to 1,151, a measured difference of 0.87 seconds. Six excerpts start from their own scene markers. Verified 1,380 frames and 46 seconds of sound.

The right-hand view shows Lyla reaching down with the block, the group holding hands outside and more headroom during the scan. These samples do not establish uninterrupted fingertip contact in every frame.

## [Luke’s Playground · regular night](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-playground-3bbf18f7bd82/playground.mp4)

**VERIFIED** on `3bbf18f7bd82`, player `f79aa7b9f8e449fbaab0c84f3a640e87`. All 11 Playground checks passed. The live route and separate fixed-step take completed jump, attach, release and landing with no driver failures. The first live minute measured 4.037 ms p95, worst 12.986 ms and zero frames over 33 ms across 19,271 Unity intervals. The film has 1,800 frames at 30 fps with game audio. The shoreline and far side of the dock are dark in the regular version.

## [Playground · default and brighter night](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-night-3bbf18f/review.mp4)

**REVIEWED** identical routes on `3bbf18f7bd82` with `-playgroundNewLooks night` on the right. The grass, shoreline, reflected sky and dock edges are easier to distinguish. Both runs passed the movement and camera checks. The separate preview minute measured 4.052 ms p95 versus 4.037 ms in the regular take, worst 8.954 ms and zero frames over 33 ms. The comparison has 1,800 frames and 60 seconds of audio. The setting remains opt-in.

## [Launch Lab · takeoff and video transition](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-launch-3bbf18f/review.mp4)

**VERIFIED** 19/19 Launch checks on `3bbf18f7bd82`, Windows player `fb6d3171031a449e9499ca152142650e`. The Phase 0 live and recording runs passed the launch, sound and handoff checks with the new defaults. Decoded 760 frames at 30 fps with game audio. The opening pad is dark. This film includes the live takeoff and the video transition.

## [Orbit Lab · above Earth](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-orbit-3bbf18f/review.mp4)

**VERIFIED** the shared Launch player handed off into orbit. This separate film includes the two-second lead-in and 62 seconds of flight, 1,920 frames at 30 fps with AAC. The live orbit run measured 3.010 ms p95 over 27,830 Unity intervals. The dragon remains visible against the black sky as the Earth leaves the picture. No separate Orbit build.

## [Garden center · lights and lettering](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-street-signs-7f781ed/review.mp4)

Both full v001 takes on `7f781ed92531` verified 10,646 frames each and completed the return. The right side adds `SD_TOWN_FIXES=lenses,signs,wires`. The comparison uses the street, store and walk-back markers and contains 1,260 frames with 42 seconds of audio. The differences are small at driving distance. The optional changes remain off.

## [Town Drive · Florida houses and street cars](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-houses-cars-a7df2e7/review.mp4)

**VERIFIED preview** on `a7df2e7e508a`, GUID `bb577cad40244f8186e5fcc7af954e09`. The Editor used `SD_TOWN_HOUSES=1`, `SD_TOWN_HOUSE_SOURCES=v1,tripo-v1` and `SD_TOWN_CARS=1`. Receipts confirm 83 houses from 23 variants, one traffic template and 56 parked vehicles. The control on the left used `-oldHouses -oldCars` in that same player. Both v001 takes passed all 10,646 frames. The six matched excerpts include leaving home and crossing the parking lot. The family vehicle remains unchanged.

Eight standalone house tests and 191 Unity Town tests passed. The original scene checks counted preview geometry against the stock inventory and missed retained material references. The revised tests in `b7b1ae9a` check both sets without changing the player. All 17 passed. The different façades are most visible around 15 seconds. Many vehicles retain their original bodies. No all-model trial, per-lot approval or promotion to defaults.

## [The Hum · moonlight, puddle and boot flames](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-daystar-story-looks-3bbf18f/review.mp4)

**VERIFIED** on the repaired `3bbf18f7bd82` Story player. Both regular and `-storyNewLooks all` movies reached Day 2 at 960 × 540, with 10,749 frames in each chapter edit. The first preview attempt stopped at the recorder’s 1 GiB free-space guard after goodnight. After clearing duplicate intermediate files, the fresh full-size take passed the same guard, route and sound checks. The 33-second comparison decoded 990 frames with audio. The smoother puddle rim is most apparent around 15 seconds. The light and flame changes are subtler. All three remain opt-in.

The Town model receipt above counts loaded variants. Of the 23 loaded, 16 designs appeared on the 83 lots. Four Tripo designs covered 23 of those lots.
