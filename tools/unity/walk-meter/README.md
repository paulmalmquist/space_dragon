# The walking meter

Plays all of chapter one outside Unity, with the game's own scripts, bodies and recorded movement, and measures what an eye would catch: feet that slide while they carry weight, hips that sink to let a foot reach the floor, bodies that jump from one frame to the next, turns that start or stop dead, arms that flap or whip across, hands that tremble or miss what they hold, and shots that cut off somebody's head. It needs .NET 8 and nothing else.

```sh
tools/unity/walk-meter/run.sh          # everything, in about two minutes
```

GitHub runs it in the `unity-csharp` job. It can't show how the light or a real frame rate look, and it has no physics, so a falling tower stays up. That still takes a build.

## What it checks

| Check | Limit | Where |
| --- | --- | --- |
| Feet stay where they're put | Under 1 m of sliding in the whole chapter and no slide of 2 cm | 60 frames a second |
| Hips stay up | On level ground, no dip of 10 cm for a grown-up's size, and under 1.5 seconds with anybody's hips more than 3 cm down | 60 frames a second |
| Somebody who walks has a foot on the ground | No foot standing still for under 5% of the time | 60 frames a second |
| Nobody stutters | At most 3 half steps, out of more than 50. At other rates 4 | 60 frames a second |
| Feet stay on the floor, shoulders stay on the body | 3.5 cm under, 4 cm out | 60 frames a second |
| Hands don't fling out | A hand the scene guides goes under 2.4 m/s for a grown-up's size, seen from the chest | 60 frames a second |
| Free hands don't whip across | A hand nobody guides goes under 2.8 m/s for a grown-up's size, seen from the chest. Gestures don't count | 60 frames a second |
| Elbows stay in | While somebody walks, nobody's elbow is more than 12 cm out for half a second, for a grown-up's size | 60 frames a second |
| Nothing trembles | Nothing turns back by a millimeter eight times within half a second, for longer than 0.3 seconds in all. Hands always count, the rest of the body only while it stands | 60 and 240 frames a second |
| Blocks stay in Lyla's hand | Under 2 mm from her skin, under 5 mm into her hand, at least 4 of its 6 parts on the block, and the rest of her under 12 mm into any block | 30, 60 and 240 frames a second |
| Held hands stay together | Under 5 mm apart. Into each other: under 7 mm half the time, 11 mm nine times in ten, 18 mm at worst, and 8 mm in flight | 30 and 60 frames a second |
| The camera keeps people in the picture | Nobody whose chest shows has their eyes cut off for half a second, and no shot turns by 110° a second | 60 frames a second |
| The looks that are off keep their shape | Palm shade within 0.08 of the real moon's. No corner over 16° on the puddle or 24° on its trail. Flames narrow to nothing | One moment at a time |
| Nothing snaps | No joint jumps 2 cm in one frame, no turn starts or stops by 60° a second, no slide of 2 cm | 240 frames a second, where only a real snap is that big |
| The same on every computer | Under 1.2 m of sliding, no slide of 2.1 cm (2.5 at 144, where two steps still go over 2), no dip of 13 cm, no trembling, and everyone ends each scene within 3 cm and 3° of where they do at 60 | 30, 144, and long and short frames in turn |
| The recorded film still ends | Within three minutes, with the old movement too | 60 frames a second |
| The meter works | It has to catch the old feet, hips, footing, turns, steps, walks, hand changes, arms, trembling, shoulders, landings, blocks, held hands, camera, shade and puddle, each on its own. A wave mustn't count as trembling | Both |

Lower a limit when the walking gets better. Raise one only with a reason in the same commit.

## The switches

Every fix has a switch in [`StoryMoves`](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/StoryMoves.cs), on by default. `SpaceDragon.exe -storyOldMotion all` brings back the old movement, and `-storyOldMotion feet,turns` only those two. The parts are `feet`, `landings`, `heels`, `pivots`, `turns`, `steps`, `gaits`, `changes`, `arms`, `shoulders`, `hands` and `touch`.

The camera and the looks have theirs in [`StoryEye`](../../../unity/SpaceDragon/Assets/SpaceDragon/Runtime/Story/StoryEye.cs). `-storyOldShots heads` brings back the old camera. `-storyNewLooks all` shows the looks that are still off: `moon`, `puddle` and `flames`.

## Looking closer

`ArmProbe.cs` lists every person's hands by scene and recording, fastest first, and marks the ones the scene guides: `dotnet test -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Arms'"` (add `OLD=hands` for before, `PEAKS=1` for the moments).

`HoldSearch.cs` looks for the hold that brings one hand's skin nearest to another's without passing through it. It needs a while: `HOLD=LittleHand SECONDS=60 dotnet test -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Search'"`.

`Peek.cs` has seven reports to run by name. `Report` lists everybody in every scene with the worst moments, and `Heads` every shot that cuts somebody off. `Joint` and `Feet` follow one person frame by frame. `Film`, `Prints` and `Board` write files to draw. `OLD` and `OLDSHOTS` name what to put back, and `NEWLOOKS` what to switch on:

```sh
cd tools/unity/walk-meter
OLD=all FIRST=2 LAST=2 RATE=240 dotnet test -c Release --logger "console;verbosity=detailed" -- "NUnit.Where=method == 'Report'"
```

- [`prints.mjs`](prints.mjs) draws where every foot stood, from above, before and after.
- [`film.mjs`](film.mjs) films the real bodies on a checkered floor, before above after. It's not a Unity picture.
- [`storyboard.mjs`](storyboard.mjs) sketches chosen moments with the chapter's own camera, places, people and lights, before beside after. It's for judging a shot, not the light. These sketches show the family's faces, so keep them out of the repo.
