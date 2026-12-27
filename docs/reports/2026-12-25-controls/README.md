# First Contact and Town Drive · Resume controls and side looks

December 25, 2026 · [Source and rollback](https://github.com/paulmalmquist/space_dragon/tree/85225e6fc480f4e851442a8211bc2ffca304f1b4) · [Open checks](../../../TEST_ENVIRONMENTS.md#native-routes) · SD-148

## IMPLEMENTED

**FirstContact-4** · Opposite keys could look neutral after resume. In Space Blocks, releasing only A while holding A and D could select another block. Look input also depended on the frame duration when testing for release. The new per-frame [motion sample](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/ContactMotion.cs) records keys and processed stick positions before adding directions or scaling rotation by time. The [device reader](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/FirstContactExperience.cs) also checks the mouse look button. The scripted journey still uses its semantic vectors. No checkpoint changes.

**TownDrive-4** · The [first chase pass](../2026-12-25-drive-camera/README.md) kept the van in the frame in landscape, but a side look in a tall window cut off its rear. The camera aims nearer the van as the side comes into view below 4:3. Below 7:8 it also moves back by up to 3.18 m with the orbit. Releasing look or widening the window clears this extra distance, including during pause. No changes to the field of view, driving model, forward view, cabin or steady mode.

## VERIFIED

Linux, .NET SDK 8.0.408 and Node 24.24.0. The base above plus the source changes in this commit were tested in a scratch workspace.

- An isolated harness used the production control reader, suppression block and board direction code with synthetic device values and vector operations. Seven of 13 assertions failed before the change. All 13 passed afterward, including W/S, A/D, Q/E, mixed key and stick, Space and a 20% look stick at 60 and 240 Hz. A separate held mouse test blocked motion until release and a fresh drag. Another 16,384 combinations produced identical ordinary movement and look components before and after.
- At the same simulated right turn and 1.22 radian side look, two 612×1088 Blender stills used the same meshes, lighting, field of view and pose. The rear was outside the baseline view. Both ends of the van were visible in the new one. The source pose was sample 6,274 of the prior 60 Hz trip. These are camera studies with no HUD or traffic.
- The original 9:16 projection at rest began clipping near 11.35°. The updated projection kept the van inside the frame across 2,961 sampled look angles from −1.48 to +1.48 radians. At 9:16 the minimum side gap with sampled body and wheel extremes was 2.61% at rest and 4.19% at 8 m/s. The compiled target and distance matched the geometric model for 17,766 samples over six aspect ratios. The 4:3, 1.4 and 16:9 active projections stayed unchanged.
- The five C# suites passed 483 checks with zero skipped. First Contact 66, Town Drive 92, traversal 36, Dogfight 281 and launch 8. Traversal and Town Drive parity passed 35,996 and 161,426 assertions. Node unit tests passed 478/478.
- Windows and WebGL reference compilations passed for First Contact. Town Drive compiled for Windows, development and WebGL symbols and a separate 20-file subset. These checks use older UnityEngine reference assemblies. The wider compilations include stand-ins for the input and rendering signatures they need.

Run the added regression cases from the repository root.

```sh
dotnet test tools/unity/contact-statetest -c Release
dotnet test tools/unity/town-journey-tests -c Release
node tools/environments/board.mjs --check --list
```

## REVIEWED and next test

Agent comparison of matched stills and automated checks only. No native play, human review or release approval. Very tall windows beyond 9:16, scenery between camera and van, physical controller noise and real pause UI remain unverified.

On the authorized Windows candidate after the integration baseline, repeat both First Contact reloads. Hold opposite directions through resume and puzzle entry. Release just one key, then both and press again. Confirm no stray walk, yaw or piece change. Check Town Drive through a window resize while paused and inspect the curb, poles and sightline at the tightest turn. Keep both checks open until measured in the player.
