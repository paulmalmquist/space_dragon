# A brighter night in Luke's Playground

December 28, 2026 · SD-170 · PG-07 · **on since January 1, 2027**, when it [won its vote on frames from the Windows player](../2027-01-01-real-frames/README.md)

The [clip review](../2026-12-28-clip-review/README.md) found Luke's Playground too dark to see. A third of the film is nearly black, one wall is burned out to white, and the lake stops at a hard line. This is a new night that fixes all three.

Everything below was measured on sketches drawn outside Unity, before the switch. To see the old night now, start the Playground with `-playgroundOldLooks night`.

![Four pairs of pictures of a boy in a back yard at night. On the left the garage wall is a white glare, the lawn is almost black and the lake ends in a ruled line. On the right the wall shows its plaster, the lawn is a muted green, and the lake is dark blue with a wooded shore behind it.](night.jpg)

*Left: today. Right: the new night. Sketches drawn outside Unity from the game's own level, light and camera, at 0:05, 0:14, 0:18 and 0:42 of the filmed minute.*

## What changed

| | Today | New |
| --- | --- | --- |
| Nearly black, average of nine moments | 29% of the picture | 13% |
| Worst moment, 0:30 on the dock | 52% | 37% |
| Burned out, same nine moments | 0.4% | 0.2% |
| Moonlit lawn beside shaded lawn | 16 to 1 | 6 to 1 |
| Lamp light on the garage wall, at its strongest | 18 | 2 |
| Far edge of the lake | A ruled line | Trees, fading into the sky's own color |

- **Light:** a stronger moon, more light from the sky in the shade, and weaker lamps set a little farther from their walls.
- **Colors:** the lawn, water, hedges, leaves and tree trunks reflect more light. The trunks reflected 1 to 4%, so they looked like black cutouts.
- **Trees all the way round:** one strip of 2,724 triangles behind the lake and the houses.

It adds no lamp and no picture, and no lamp reaches farther than before. The web player, the Arena and the relay run keep today's light.

## Blind votes

Two agent sessions that saw only pictures judged shuffled pairs.

| Round | Result |
| --- | --- |
| First version against today, nine moments | 17 of 18 for the new night |
| Second version against today, five moments | 10 of 10 for the new night |
| Second version against the first, three moments | 5 of 6 for the second, 1 tie |

After the first round I fixed what they had found: the far trees stopped in a straight cut, the porch had lost its glow, trunks and hedges were flat black, and the lawn was too green for moonlight.

**They still see:** a lake with no ripples that doesn't mirror the shore's lights, posts that stay black against the sky, and a white screen on the garage that is close to blank.

## How far to trust the sketches

Beside the [TETHER film](https://github.com/paulmalmquist/space_dragon/tree/lenovo/results/docs/reports/clips/2026-12-28-tether-playground-ad37523), the sketch of today's night has the same shadows, lamps and clouds. The dock is 71, 38, 23 in the film and 77, 37, 21 in the sketch (red, green and blue out of 255). The film is a little darker: 35% nearly black at the same nine moments, with the text on screen left out. The sketch also misses some of the glare on the burned-out wall.

I found no source for how much light real bark, leaves and lawns reflect, or for how much shade a film leaves in a night scene. I chose those by eye.

## Checks

| Check | Result |
| --- | --- |
| [The night's own rules](../../../tools/unity/playground-night/README.md), 8 tests | PASS. Seven faults put in on purpose were each caught |
| Playground compile against Unity's reference files | PASS, 0 warnings |
| Web player compile check | PASS |
| Walking meter, which shares some stand-in code | PASS, 51 of 51 |
| All other steps of the `foundation` and `unity-csharp` jobs | See the pull request's own run |

## NOT TESTED in Unity

- How it looks in the player, and its frame time. The Playground runs at 5.2 ms today (95% of frames), and this adds one object and nine material copies.
- The switch itself in a built player.
- Playing in it: whether the next landing is easier to see.

**Next, on the Lenovo:** [prompt 19](../../plans/astra/19-visual-uplift-on-the-lenovo.md), part C, step 5.

Nothing was downloaded or bought, and no cloud build was used.
