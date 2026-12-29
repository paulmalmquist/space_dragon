# QUICKSILVER on Windows

December 28, 2026 · SD-185 and SD-182 · [Prompt 26](../../plans/astra/26-rapid-laser-and-enemy-craft.md) · [Master list](../../plans/MASTER_LIST.md#g5--dogfight)

[Watch the mouse fight](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf/rapid-laser.mp4) · [Compare SPANNER and QUICKSILVER](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf/side-by-side.mp4) · [Watch Luke board the racer](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf/luke.mp4) · [Compare the five enemy hulls](craft/README.md)

**IMPLEMENTED** in [52b17a99](https://github.com/paulmalmquist/space_dragon/commit/52b17a99f08c8b329978eb9b70ac29a6c53f86f3) and [98c6fbf2](https://github.com/paulmalmquist/space_dragon/commit/98c6fbf2660ec1560b40db711d996889dc292bec), following the rapid laser, wing and rumble work on `build/together` at `9af3624d`. Use `-largeCraft -cleanHud` for the close boarding camera and compact instruments. Omit `-cleanHud` for the full instruments. Rumble starts at Full. The standard flight still uses the stock hulls.

## Luke on the racer

![Luke braces his gloves on the lower panel and rests his knees on the higher inlay](luke.jpg)

In the [previous flight](../2026-12-28-close-flight/README.md#wave-three-with-luke), Luke's legs intersected the racer and his hands floated above it. The raised inlay near the boots is about 7 cm higher than the panel under the gloves. Luke now folds his legs and reaches with two linked joints per limb, solving from his resting skeleton. The elbows move while the hands stay put. During final approach the visible suit eases into the hull's frame and stays there through the turn. The flight rules, latch spring, work duration and guided return are unchanged. The large craft retains its overhead pose.

**VERIFIED** in a separate instrumented copy of the same development player. A review pilot flew through two waves and used standard inputs to lock, deploy and work on wave three. The tether caught at 9.18 s and Luke landed at 10.83 s, closing at 2.25 m/s. He dismantled the racer once at 12.88 s and came back aboard. No automatic work help was used. The pilot steered this take.

For each of 123 work frames, the recorder baked the drawn suit's 36,146 vertices into the moving fighter's coordinates. The checker measured height over the top triangle of the stock drone beneath each vertex. The rules' latch gap reached 1.216 m while the visual contact held. The table gives the range of the closest point on each part over the whole work interval.

| Surface | Left, mm | Right, mm |
| --- | ---: | ---: |
| Shin clearance | 0.530 to 1.204 | 0.471 to 1.224 |
| Boot clearance | 1.712 to 2.050 | 2.260 to 2.637 |
| Glove contact depth | 0.042 to 0.198 | 0.004 to 0.237 |

Two vertices on each glove pressed just inside the panel. No shin or boot vertex crossed the surface. These are vertical distances and a vertex sample. A complete triangle intersection test, collision avoidance throughout approach, alternate suits and replacement hulls remain outside this check. The darker glove can be hard to see in shadow.

## Rapid fire

**VERIFIED** at 60 fixed simulation steps per second in an isolated copy using Unity Input System software devices. Each hold and tap test ran for 180 steps. Ten of the 20 presses arrived two frames early. Recovery held them until the next available shot.

| Input | Three-second hold | Three-second tap sequence | Result |
| --- | --- | --- | --- |
| Mouse left | 0 → 1 | 1 → 21 | 20 taps, 20 volleys |
| Virtual right trigger | 0 → 1 | 1 → 21 | 20 taps, 20 volleys |

Each volley fired two bolts. The tap sequences fired on frames 0, 9, 18 through 171, with no extra shot after release. The mouse reader now also catches a click that starts and ends between rendered frames. At 60 Hz, 0.14 s of recovery rounds up to nine steps. Faster presses can merge in the single pending slot. This check establishes 20 shots in three seconds.

**REVIEWED** in the [flight take](https://github.com/paulmalmquist/space_dragon/raw/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf/rapid-laser.mp4) and [twin bolt still](twin.png). There is a short bright flash followed by two moving streaks with clear gaps between volleys. At close range the flash can dominate. In the first burst around 5.75–6.22 s the streaks converge inside the moving fighter's brackets. The first hit counter advances 10 frames after firing. The hit uses the 5 m target sphere, with the impact offset carried along as that ship moves. No conspicuous repeated lead or trail stood out. Exact contact with rotating hull triangles and exact subframe timing remain unverified.

**Balance assessment.** At 12 damage for two unblocked wing contacts, the fighter takes 18 full hits, racer 5, grappler 15 and gunship 25. The fighter is a reasonable baseline. The racer is fragile if tracked well, with a much narrower assist cone. The grappler is hard to finish within one short stun. The gunship rewards flanking or breaking its front shield. The mixed-weapon runs do not isolate role balance. No damage or difficulty tuning changed.

## Burners

[Mirrored](mirrored.png) · [As authored](authored.png) · [Compact instruments](compact.png)

The snapshots used level wings, a straight chase view and the same flight times and poses. With the default right wing leading, 22 bone pairs were mirrored. No visible tearing at the left shoulder appeared in the sampled views. Keep the right-led default. The left-led mode passed its EditMode case and did not require a separate player comparison.

| Snapshot | Time | Default gap, m | Mirror off, m |
| --- | ---: | ---: | ---: |
| Cruise | 0.750 s | 0.000000119 | 0.670487 |
| Boost | 1.417 s | 0.000000119 | 0.670487 |
| Brake | 2.117 s | 0.000000119 | 0.670487 |

Peak corrected gap across all 127 sampled steps was 0.000000961 m, under the 0.02 m limit. The measured off value differs from the estimate in the prompt.

## Rumble

A controller could navigate to [row six](rumble.png) but its selection previously did nothing. The controller now calls the same action as the mouse. Motor updates also send the final transition to zero even after a very small pulse.

**VERIFIED** in software by observing the virtual pad's motor commands. Pause and keyboard takeover silenced the pad on the first sampled frame. Full, Half and Off all worked from row six. No lingering output appeared after the sampled ticks.

| Setting | Boost, low motor | Laser, high motor |
| --- | ---: | ---: |
| Full | 0.12 | 0.28 |
| Half | 0.06 | 0.14 |
| Off | 0 | 0 |

**NOT TESTED** on a physical controller. Windows and the player reported no connected pad. The two-minute PlayStation flight and three-minute tactile check remain open, including the hit, rock impact, missile double pulse, disabled jolt, strength and physical motor shutoff. Software amplitudes cannot establish feel.

## Screen and environment

![Optional compact chase view with the full flight lane visible](compact.png)

The experimental `-cleanHud` switch removes the permanent instructions, title, radar and repeated labels during normal flight. A small pair of instruments keeps hull, boost, speed, remaining opponents, missiles and the next charge letter visible. The reticle, warnings, work controls and repair or recovery prompts remain. Pause restores the full instruments. The compact view trades away radar and detailed system readings. Leave it optional pending player feedback.

**REVIEWED** selected passages of the [owner's reference](https://www.youtube.com/watch?v=yGSkCalsisU). At [2:05](https://www.youtube.com/watch?v=yGSkCalsisU&t=125s) pale rocks stand out against amber cloud. At [7:09](https://www.youtube.com/watch?v=yGSkCalsisU&t=429s) dark pockets make the bolts and short impacts easy to follow. At [9:27](https://www.youtube.com/watch?v=yGSkCalsisU&t=567s) a cool field and sharply lit rock edges surround a dark lane. At [11:46](https://www.youtube.com/watch?v=yGSkCalsisU&t=706s) an overhang, angled supports, platform lights and distant openings give a sense of speed. No footage or assets from the reference entered the project.

**PROPOSED** for DF-30. Use an original rock-mounted service outpost to frame a clear path. Let near rock edges move quickly across view, middle-distance structures provide scale and a distant cloud band set the course. Keep the stars visually distant. The [current generator](../../../unity/SpaceDragon/Assets/SpaceDragon/Editor/Dogfight/DogfightProject.cs) scatters 5,200 quads at 13–20 km, varying their size while sharing one bright unlit material. The field follows 96% of the dragon's translation. Use many faint points with a few bright anchors, subtle colour variation and stable subpixel filtering. Check for shimmer through a roll.

The [rock generator](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Dogfight/DogfightEncounter.cs) deforms one sphere mesh per rock, with one shared material and no distance tiers. The stock hull spans 9.95 m. At a 61° vertical field of view and 720p, that gives approximately 30 pixels at 200 m and 9 pixels at 650 m when centred and viewed across its full width. Make silhouettes and engine lights recognizable at distance, then spend texture and mesh detail near the camera. Compare the same passes at 650 m, 200 m and boarding distance, and measure frame times before changing defaults. The [planet setup](../../../unity/SpaceDragon/Assets/SpaceDragon/Editor/Dogfight/DogfightEnvironmentArt.cs) already uses separate 2K global and 4K regional textures. No sky, LOD or world asset changed in this build.

## Enemy review

| Hull | Target | Triangles | Three texture maps each | GLB nose | Editor judgment |
| --- | ---: | ---: | ---: | --- | --- |
| [Fighter](craft/e01.jpg) | 12 m | 39,448 | 2K | +X | Distinct swept wings, ripples in gold panels |
| [Racer](craft/e02.jpg) | 7 m | 29,058 | 2K | +X | Clearest outline, very little flat deck |
| [Grappler](craft/e03.jpg) | 10 m | 39,422 | 2K | +X | Fused-looking claw joints |
| [Gunship](craft/e04.jpg) | 18 m | 47,320 | 2K | +X | Legible pods, soft wing tips |
| [Large craft](craft/e05.jpg) | 90 m | 88,584 | 4K | +X | Detached 114-triangle piece, 12.1 m long |

The [four-view comparisons](craft/README.md) use the same lighting and reference drone. The stylized shapes are coherent overall. The grappler and large craft need geometry cleanup. glTFast maps these noses to −X, so a +90° yaw points them toward Unity +Z. The five files remained outside Assets.

## Windows evidence

**VERIFIED** on the Lenovo, Windows x64, AMD Radeon Graphics, D3D11, Ultra, 1280 × 720. Unity 6000.6.7f1 made one local development player, 382,087,990 bytes. The corner reads **QUICKSILVER · d124f64**. The warmed checkout at `d124f643afa29750af2c41f8b88c1eebbb7327d8` matched [98c6fbf2](https://github.com/paulmalmquist/space_dragon/commit/98c6fbf2660ec1560b40db711d996889dc292bec) for Dogfight runtime, tests and build notes. The newer SD-187 sound changes arrived separately and are outside this player. After merging with `1ade1e51`, the standalone compile check stayed clean and the expanded state suite passed 502 of 502. The films and measurements are on `lenovo/results` at `ff2b2d97`.

| Check | Result |
| --- | --- |
| `dotnet build tools/unity/dogfight-compile` | 0 errors, 0 warnings |
| `dotnet test tools/unity/dogfight-statetest` | 492 passed |
| `dotnet test tools/unity/buildstamp/tests` | 29 passed |
| `tools/unity/run-dogfight.ps1 -Action test` | 557 of 557 Dogfight EditMode cases passed, including laser, mirror, rumble, controller and skinned suit cases |
| `tools/unity/run-dogfight.ps1 -Action windows` | Succeeded once. Development settings restored. No cloud build |

The first Editor run passed 551 of 553. Two synthetic tests animated only the left wing and expected that motion to survive the new right-led default. The glide case now exercises left-led mirroring, the original flight rollback explicitly turns mirroring off, and three new checks exercise the corresponding socket and gap behaviour for all modes. A fourth check covers compact HUD visibility.

### Real-time pilots

The unchanged player ran each pilot once, without image capture. The table uses the active segment, excluding transitions. Both had zero intervals over 33 ms.

| Arguments | Outcome | Frames | Median / p95 / maximum, ms |
| --- | --- | ---: | ---: |
| `-phase0Probe -phase0Route dogfight` | Cleared 4 of 4 by 45.57 s, restarted, cleared wave 1 and disabled two ships in wave 2 by 64.05 s. 17 total disables | 3,832 | 16.665 / 17.230 / 31.360 |
| `-largeCraft -phase0Probe -phase0Route sabotage` | Lyla scanned. Luna landed at 7.19 s, opened the weak spot at 8.64 s and was back aboard at 15.28 s. Core at zero by 15.10 s, within 90 s. One sabotage, no expired window or automatic help | 1,024 | 16.675 / 17.133 / 22.989 |

### Recording method

The two-minute input session used the Windows game window in mouse aim mode. Initial mouse bursts came from direct computer controls. When local controls became active, automation yielded. There was no steering pilot on this take and no player identity was inferred. It logged 85 volleys, 152 individual wing contacts, six disables and wave three over 7,200 fixed steps. The recorded button state showed 111 press edges including bursts above the firing limit. The controlled 20-press runs above separately check the recovery buffer.

This run took 170.97 seconds of wall time. Saving the first 45 seconds took 95.88 seconds, with a 34.34 ms median frame. The next 75 seconds without readback measured 16.68 ms median and 17.61 ms p95. The films play at 60 fps. The recording run does not establish sustained real-time rendering at that rate.

The observer recorded original game frames and selected in-game controls only. Sound was off during the live take. A separate game-mixer replay reproduced those controls, including the two missile launches timed from the visible charge changes at frames 1119 and 1207. The first 2,580 frames matched frame by frame for pointer, buttons, aim, steering controls, speed, elapsed time, shots, wing contacts, damage events, wave and kills. The films end at 43 s, before speed diverged. They use the QUICKSILVER game mix. A private copy of SPANNER gameplay at `a644fb24` carries the warmed PALMETTO corner stamp. The 43-second comparison matched all 2,580 logged mouse and flight control frames. Both versions launched two missiles. QUICKSILVER registered 54 twin volleys and three disables. SPANNER registered 45 volleys and one disable. The active charge words differed, so treat this as a visual comparison.

The regular player was saved separately from the instrumented copies. The shared Unity checkout returned to its prior branch, DAYSTAR player, original Git status and all 1,534 saved file hashes. All three published movies passed full video and audio decode at 60 fps and 48 kHz stereo.

[Per-frame glove and shin measurements](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf/deck.csv) and [checksums and measurements](https://github.com/paulmalmquist/space_dragon/blob/lenovo/results/docs/reports/clips/2026-12-28-quicksilver-98c6fbf/measurements.json) accompany the clips. The measurement copies add local observation code to the existing development player. The clean player and repository contain no replay harness changes. These are engineering checks. Physical pad operation, browser, handheld devices, human balance review and release approval remain open.

## Tracking updates

Keep the ledger and idea inbox with their current writer. Route the December 28 owner wording below to SD-182 and SD-185. The contact correction is implemented for Luke on the stock hull. The cleaner layout is optional. The environment references are guidance for a later visual comparison.

> fix Luke's shins clipping into the deck and make sure his hands are actually touching the craft when he's sabotaging it

> watch this for visual reference on some of the ennvironnment too https://www.youtube.com/watch?v=yGSkCalsisU

> the screen is so much cleaner too

> the depth and brightness of the stars and LOD of the dogfight probably needs help right?

DF-27 through DF-29 remain planned. No cockpit, station puzzle, swarm timer or party rules changed.
