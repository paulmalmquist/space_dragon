# The arm meter

Checks Luke's arms in the Playground and the Arena, outside Unity. It plays his own baked legs and judges the arms an eye would: each arm swings opposite its leg, by more as he speeds up, comes in front of the chest at a run, stays close to the body, bends at the elbow by the right amount, never snaps, and carries on a little when he stops short or lands before it settles. It has to fail the old baked arms too.

```sh
dotnet test tools/unity/traversal-parity/editmode/TraversalEditModeTests.csproj --filter "FullyQualifiedName~ArmSwing" --logger "console;verbosity=detailed"
```

GitHub runs it with the other traversal rules in the `unity-csharp` job.

| What | Old baked arms (Rocketbox run and sprint) | Limit |
| --- | --- | --- |
| Opposite the leg | run correlation -0.58 | -0.85 or lower |
| Swing at a run | 14° and 33° | 40° to 70° |
| In front of the chest at a run | never: at most -18° | at least 10° |
| Out to the side | up to 38° | 15° at a run, 16° sprinting |
| Elbow while sprinting | 33° to 130° | 60° to 115° |

- [`reference.py`](reference.py) measures the four loops from `Playground/Imported/Characters/playground-kid.gltf` and writes `Traversal/Tests/EditMode/ArmSwingReference.cs`. It needs numpy. Run it again if the stand-in or its loops change.
- The arms come from [`ArmSwing`](../../../unity/SpaceDragon/Assets/SpaceDragon/Traversal/Core/ArmSwing.cs); [`PersonAvatar`](../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PersonAvatar.cs) aims the bones. `SpaceDragon.exe -oldArms` brings back the baked arms to compare.

It measures angles, not pictures. How the arms look still takes a Windows film.
