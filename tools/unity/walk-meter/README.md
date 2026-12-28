# The walking meter

Plays all of chapter one outside Unity, with the game's own scripts, bodies and recorded movement, and measures what an eye would catch: feet that slide while they carry weight, bodies that jump from one frame to the next, and turns that start or stop dead. It needs .NET 8 and nothing else.

```sh
tools/unity/walk-meter/run.sh          # everything, in under a minute
```

GitHub runs it in the `unity-csharp` job. It can't show how the light, the camera or a real frame rate look. That still takes a build.

## What it checks

| Check | Limit | Where |
| --- | --- | --- |
| Feet stay where they're put | Under 1.4 m of sliding in the whole chapter and no slide of 2 cm | 60 frames a second |
| Somebody who walks has a foot on the ground | No foot standing still for under 5% of the time | 60 frames a second |
| Nobody stutters | At most 3 half steps, out of more than 50. At other rates 4 | 60 frames a second |
| Feet stay on the floor, shoulders stay on the body | 3.5 cm under, 4 cm out | 60 frames a second |
| Hands don't fling out | A hand the scene guides goes under 2.4 m/s for a grown-up's size, seen from the chest | 60 frames a second |
| Nothing snaps | No joint jumps 2 cm in one frame, no turn starts or stops by 60° a second, no slide of 3 cm | 240 frames a second, where only a real snap is that big |
| The same on every computer | Under 1.5 m of sliding, no slide of 2.4 cm, and everyone ends each scene within 3 cm and 3° of where they do at 60 | 30, and long and short frames in turn |
| The recorded film still ends | Within three minutes, with the old movement too | 60 frames a second |
| The meter works | It has to catch the old feet, turns, steps, hand changes, shoulders and landings, each on its own | Both |

Lower a limit when the walking gets better. Raise one only with a reason in the same commit.

## The switches

Every fix has a switch in [`StoryMoves`](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/StoryMoves.cs), on by default. `SpaceDragon.exe -storyOldMotion all` brings back the old movement, and `-storyOldMotion feet,turns` only those two. The parts are `feet`, `turns`, `steps`, `changes`, `shoulders`, `landings` and `hands`.

## Looking closer

`ArmProbe.cs` lists every person's hands by scene and recording, fastest first, and marks the ones the scene guides: `dotnet test -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Arms'"` (add `OLD=hands` for before, `PEAKS=1` for the moments).

`Peek.cs` has five reports to run by name. `Report` lists everybody in every scene with the worst moments, `Joint` and `Feet` follow one person frame by frame, and `Film` and `Prints` write files to draw:

```sh
cd tools/unity/walk-meter
OLD=all FIRST=2 LAST=2 RATE=240 dotnet test -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Report'"
```

- [`prints.mjs`](prints.mjs) draws where every foot stood, from above, before and after.
- [`film.mjs`](film.mjs) films the real bodies on a checkered floor, before above after. It's not a Unity picture.
