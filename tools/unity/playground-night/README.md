# The Playground's night

Builds Luke's Playground outside Unity with the game's own scene builder, checks the brighter night, and draws both nights along the route the Lenovo films. It needs .NET 8. Drawing also needs `npm ci`.

```sh
dotnet test tools/unity/playground-night/PlaygroundNight.csproj     # the checks, a few seconds. GitHub runs them too

SKETCH=/tmp/night dotnet test tools/unity/playground-night/PlaygroundNight.csproj --filter Sketch
node tools/unity/playground-night/draw.mjs /tmp/night/pictures 2,5.4,10,14,18,24,30,42,50 /tmp/night/now /tmp/night/night
```

The second pair writes the level down and draws nine moments of each night in about 20 seconds, then prints how much of each picture is nearly black or burned out. Times are seconds into the film.

## The switch

[`PlaygroundNight`](../../../unity/SpaceDragon/Assets/SpaceDragon/Playground/Runtime/PlaygroundNight.cs) is on in the Windows player since January 1, when it [won its vote on real frames](../../../docs/reports/2027-01-01-real-frames/README.md). `-playgroundOldLooks night` (or `all`) brings the old night back. All its numbers are at the top of that file. It never runs in the web player, the Arena or the relay run.

## What it checks

| Check | Limit |
| --- | --- |
| The old night can come back | On by default outside the web player. With the switch, no light, color or thing in the level changes |
| Lamps don't burn the wall beside them | Power over distance squared from 1.5 to 6. The burned-out wall in the film gets 18 |
| Shade keeps some light | Moonlit grass 4 to 8 times brighter than shaded grass. It's 16 times in the old night |
| Distance ends in sky | The haze within 25% of the sky picture's own color above the lake |
| Trees all the way round | No gap in the far trees from the lawn, the dock, the swing or the street, and no sky showing under them, in under 3,000 triangles |
| It costs little to draw | No new lamp, no lamp reaching farther, one copied material for each thing repainted |
| Shared materials stay as they were | The Editor and the Arena use the same ones |

## How far to trust the drawings

`page.mjs` lights the level with the formulas of Unity's pipeline. Beside the TETHER film of December 28, the old night comes out with the same places, shadows and lamps, and colors within a few steps out of 255 on the dock and the lake. It misses glare around the brightest wall, anti-aliasing and small moving things. It's a sketch for choosing, so the player still decides.
