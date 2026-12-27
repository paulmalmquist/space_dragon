# Town Drive · Seeing into a bend

December 25, 2026 · [TownDrive-4](../../../TEST_ENVIRONMENTS.md#2--town-drive) · [Source and rollback](https://github.com/paulmalmquist/space_dragon/tree/bb60cd40df369f8d03b09c4c0e6bfeeb9bf25bf5) · Candidate on build/keep-building only

## IMPLEMENTED

The old chase view cut off the tip of the inside curb on a left bend. Above 2 m/s the view rises, reaching an extra 0.85 m at 8 m/s. The aim follows the sprung body's signed roll up to 1.20 m toward the bend. The camera stays level across the horizon. Distance and field of view retain their speed curves. Reverse and stops ease back to normal. Cabin, departure, garden and steady mode skip the new framing.

The first manual-look experiment lost all turn assistance on one 60 Hz keypress. The chase orbit now moves at most 4 radians/s and eases into its stop. By 0.25 radians, Q and E have full control. The side target moves closer on narrow screens. Resetting from pause discards the previous turn, speed and body lean. No model, steering, save format or mission changes.

## VERIFIED

The same van, five road chunks, vegetation, terrain and lighting were used for two 1280×720 Blender Cycles stills. Ten GLBs and 36 textures matched their source records. Reversed coplanar road faces were culled in memory for both stills to prevent false shadows. Route distance 2,533 m, speed 10 m/s, yaw rate −0.4 rad/s, roll −0.68°, chase arm 8.76 m, vertical field of view 52.254°. Static scene with synthetic lighting, stationary wheels, no traffic or HUD.

| Observation | Before | Candidate |
| --- | --- | --- |
| Inside curb and lane beyond the bend | Tip out of frame | Tip and more lane visible |
| Projected van left edge at 16:9 | 535 px | 612 px |
| Clearance below van | 160 px | 130 px |
| Minimum 4:3 side clearance at rest | 1.52% clipped | 1.90% clear |

The view trades some sky and rear clearance for road visibility. Projection checks used the minivan mesh hull without the shadow plane and interior detail. Sampled 2,961 angles per sweep between ±1.48 radians. At 8 m/s the close-target correction raised minimum 4:3 side clearance from 5.06% to 7.96% with the new chase view. At 16:9 it leaves the target unchanged. A 9:16 window can still crop the van beyond about 11° of manual look at rest. No portrait acceptance.

### Repeatable checks

- Linux, .NET 8.0.408. Run `dotnet test tools/unity/town-journey-tests -c Release`. Town Drive passed 90/90 including eight added checks for direction, low speed, pause, reset, manual look, narrow framing, hitches and 30/60/120 Hz response. First Contact 56, traversal 36, Dogfight 281 and launch 8 passed. Total 471, zero skipped.
- Traversal and Town Drive parity passed 35,996 and 161,426 assertions respectively. Node 24 unit tests passed 478/478. Run `node tools/environments/board.mjs --check --list` from the committed tree. The four changed Unity files map to Town Drive.
- A local C# 9 reference compilation used .NET Standard 2.1 and UnityEngine.Modules 2021.3.33. A 20-source camera and save subset compiled without stand-ins. A wider 65-source check under Windows, development and WebGL symbols used signature stand-ins for Input System and render APIs. Zero warnings or errors. This checks types only.

Tested source SHA-256, relative to `unity/SpaceDragon/Assets/SpaceDragon/TownDrive`

    403bd6f3824ad150205ba7242e335d0ff8f1e11cdab0cb678b008adaf0cf5d49  Core/DrivePresentation.cs
    f36e0003acd477a5ee54c9d6d6866e73e58194d8532bdb4fcdd423e00c562b70  Runtime/TownDriveCameraFrame.cs
    79d2db38e9e58c993b5d2d1f4d6fbf5b0b4360dbb5be3dbecf2a720d2a69bc96  Runtime/TownDriveExperience.cs
    97b8e72709a14b29501beb385edce7a66a82f3b320a2577e90302deb6312f292  Tests/Runtime/TownDriveRideTests.cs

## Guided trip at [571dde1](https://github.com/paulmalmquist/space_dragon/commit/571dde10b9e76e00112a8ceffcfa83e77dd8db2c)

Two fresh TownDriveSession instances used the tracked town-drive-v001 data, built-in traffic and closure obstacles, with no extra scene obstacles. Starting at the road spawn, enable the journey guide and apply full throttle except while WaitingForRelease. Advance both sessions by 1 / Hz until arrival. Feed only the first session’s interpolated pose to DriveRide and DriveChase after each advance, with no manual orbit. Compare the complete DriveState including visited checkpoints after every pair of advances.

| Sampling | Compared states | Peak extra horizontal aim | Largest aim change per sample |
| --- | ---: | ---: | ---: |
| 30 Hz | 4,161 | 6.189° | 0.144° |
| 60 Hz | 8,322 | 6.183° | 0.072° |
| 120 Hz | 16,644 | 6.183° | 0.036° |

All three runs stopped at route distance 1,356.80 m after 8,322 simulation ticks, on leg 2 with the store visit available. Zero state differences. These are sampling rates in a Linux test harness. They say nothing about real-time rendering performance.

Project the detailed van body and four moving wheel hulls using the filtered camera orientation, pullback and vertical field of view. Exclude the shadow plane and interior detail. Across 29,127 poses, the minimum side margin was 36.20% of width at 16:9 and 31.60% at 4:3. Minimum bottom clearance was 17.48% of height. No clipping in these forward projections.

For the right turn at the intersection, compare 101–108 seconds of the road run. The closest horizontal gap between the projected ground bounds of the van and the two median meshes including edging was about 0.13 m at the exit. Check that edge in the player. Bounds do not test contact physics. The matched private Blender replay samples every third pose of the 60 Hz trace, omitting other traffic and the HUD. It is separate from the left-bend stills above.

## Reference studies

| Creator demo | Source inspected | Use |
| --- | --- | --- |
| [Kenney racing kit on Reddit](https://www.reddit.com/r/godot/comments/1rqqh0j/ive_just_released_a_new_racing_starter_kit_for/) | [Camera script](https://github.com/KenneyNL/Starter-Kit-Racing/blob/2f2e5f2646dda89cb21d4e8539bab60c6e955dc8/scripts/view.gd) | Separate the camera response from steering. The van uses original C# with independent height and turn damping. |
| [Tailfin on Reddit](https://www.reddit.com/r/threejs/comments/1yn61i4/i_built_an_opensource_realearth_flight_simulator/) | [Rendering notes](https://github.com/felixpy/tailfin/blob/c9e70a3bd53fd0f06afbad8f0e4ed0d7c41c0b9d/docs/architecture.md) | Flight reference only. Check for cloud trails crossing a moving silhouette in later captures. No flight edits. |

No code, media or assets imported from either project.

## REVIEWED and next test

Agent comparison of Blender stills and numeric checks only. **NOT TESTED** in Unity or a Windows player. Motion comfort, real controls, HUD clearance, windshield and street occlusion, player performance and reset from the pause menu stay open. No family play or release approval.

Run the designated integration baseline first. When a separate Windows candidate is available, repeat the same approach in both directions in 16:9 and 4:3, look away, stop, reset from pause and compare steady mode and the cabin. Record the first obstruction and time against the exact build. Keep TownDrive-4 open until that evidence exists.
